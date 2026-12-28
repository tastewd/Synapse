using System.Text;
using System.Text.Json;
using Synapse;
using Xunit;

public class WorkflowTests
{
    static readonly CardRequest Request = new(2, "Flashcard", "English", "Standard", "");
    static readonly Source First = new("a", "d", "Planets", "Mercury is closest to the Sun.");
    static readonly Source Second = new("b", "d", "Moons", "Mars has two moons.");
    static Library Sample() => new()
    {
        Decks = [new("Astronomy", "", "", "d"), new("Language", "", "", "keep")],
        Sources = [First, Second, new("other", "keep", "Notes", "unselected text")],
        Current = "d", AI = new(Model: "mock", Enabled: true)
    };

    static string Reply(string question, string answer, string quote, string[]? options = null) =>
        JsonSerializer.Serialize(new[] { new { question, answer, quote, explanation = "Explanation.", options } });

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(19)]
    public void OneTotalAcrossAllSelectedSources(int count)
    {
        var batches = Generation.Plan([First, Second], Request with { Count = count }, new()).ToArray();
        Assert.Equal(count, batches.Sum(x => x.Count));
        Assert.All(batches, batch => Assert.InRange(batch.Count, 1, 4));
        Assert.Equal(["a", "b"], batches.SelectMany(b => b.Evidence.Select(e => e.Source.Id)).Distinct().ToArray());
    }

    [Fact]
    public async Task MultiSourceAddsStudyReadyCardsWithVerifiedAttribution()
    {
        var s = Sample();
        int saves = 0;
        Task<string> Model(string prompt, CancellationToken token)
        {
            Assert.DoesNotContain("unselected text", prompt);
            var reply = prompt.Contains(First.Body)
                ? Reply("Closest planet?", "Mercury", First.Body, ["Venus", "Mercury", "Mars"])
                : Reply("Moons of Mars?", "Two", Second.Body);
            return Task.FromResult("```json\r\n" + reply + "\r\n```");
        }
        int made = await Generation.Create(s, [First, Second], Request, Model,
            () => { saves++; return Task.CompletedTask; }, _ => { }, default);
        Assert.Equal(2, made);
        Assert.Equal(2, saves);
        Assert.Equal(["a", "b"], s.Cards.Select(c => c.SourceId));
        Assert.Equal(["Venus", "Mercury", "Mars"], s.Cards[0].Options!);
        Assert.Empty(s.Drafts);
    }

    [Fact]
    public async Task CombinedRequestUsesSourceOfQuoteAndRejectsDuplicateAndUnsupportedClaims()
    {
        var s = Sample();
        async Task<int> Ask(string reply) => await Generation.Create(s, [First, Second], Request with { Count = 1 },
            (prompt, _) =>
            {
                Assert.Contains(First.Body, prompt);
                Assert.Contains(Second.Body, prompt);
                return Task.FromResult(reply);
            }, () => Task.CompletedTask, _ => { }, default);
        Assert.Equal(0, await Ask("not JSON"));
        Assert.Equal(0, await Ask("[null,9,{}]"));
        Assert.Equal(0, await Ask(Reply("What moon?", "Moon", "not from the selection")));
        Assert.Equal(1, await Ask(Reply("Number of moons?", "Two", Second.Body)));
        Assert.Equal(0, await Ask(Reply("NUMBER  of moons?", "two", Second.Body)));
        Assert.Equal(Second.Id, Assert.Single(s.Cards).SourceId);
    }

    [Fact]
    public async Task NeverSendAnUnselectedDeckOrSaveAfterCancel()
    {
        var s = Sample();
        int calls = 0;
        using var stop = new CancellationTokenSource();
        Task<int> Create(Source[] sources) => Generation.Create(s, sources, Request,
            (_, _) => { calls++; stop.Cancel(); return Task.FromResult(Reply("Planet?", "Mercury", First.Body)); },
            () => Task.CompletedTask, _ => { }, stop.Token);
        await Assert.ThrowsAsync<ArgumentException>(() => Create([s.Sources.Last()]));
        Assert.Equal(0, calls);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create([First]));
        Assert.Equal(1, calls);
        Assert.Empty(s.Cards);
    }

    [Fact]
    public void BatchesRespectTheProviderBudget()
    {
        var source = First with { Body = string.Concat(Enumerable.Repeat("月亮🌙 mga salita ", 3500)) };
        var profile = new Profile(Context: 4096, Output: 1800);
        var batches = Generation.Plan([source], Request with { Count = 8 }, profile);
        foreach (var batch in batches)
            Assert.True(Encoding.UTF8.GetByteCount(batch.Prompt) + 240 + profile.Output <= profile.Context);
    }

    [Fact]
    public void DeleteOneDeckAndAllItsChildrenWithoutChangingNeighbors()
    {
        var s = Sample();
        foreach (var deck in s.Decks)
        {
            var card = new Card(Library.Id(), deck.Id, "Question?", "Answer");
            s.Cards.Add(card);
            s.Drafts.Add(card with { Id = Library.Id() });
            s.Exams.Add(new() { Deck = deck.Id, Items = [card] });
            s.History.Add(Learning.Rate(card, 3, null, DateTime.UtcNow));
            s.Chat.Add(new(deck.Id, "Question?", "Answer", ""));
        }
        s.DeleteDeck("d");
        Assert.Equal("keep", s.Current);
        Assert.Equal("keep", Assert.Single(s.Cards).Deck);
        Assert.Equal("keep", Assert.Single(s.Drafts).Deck);
        Assert.Equal("keep", Assert.Single(s.Sources).Deck);
        Assert.Equal("keep", Assert.Single(s.Exams).Deck);
        Assert.Equal("keep", Assert.Single(s.Chat).Deck);
        Assert.Equal("keep", Assert.Single(s.History).Deck);
        s.DeleteDeck("keep");
        Assert.Empty(s.Decks);
        Assert.Empty(s.Current);
        Assert.Empty(Library.Read(Store.Export(s)).Cards);
    }

    [Fact]
    public void ImportPastDraftsOnceAndPreserveHiddenCards()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var store = new Store(dir.FullName);
            var s = Sample();
            s.Cards.Add(new("old", "d", "Hidden?", "Yes", Archived: true));
            s.Drafts.Add(new("draft", "d", "Closest planet?", "Mercury", Reference: First.Body, SourceId: First.Id));
            store.Save(s);
            var updated = store.Load();
            Assert.Empty(updated.Drafts);
            Assert.Equal("draft", Assert.Single(updated.Cards, c => !c.Archived).Id);
            Assert.Equal(First.Body, updated.Cards.Last().Reference);
            Assert.Equal(2, store.Load().Cards.Count);
        }
        finally { dir.Delete(true); }
    }
}
