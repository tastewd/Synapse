using Synapse;
using Xunit;

public class RedesignTests
{
    static Library Original()
    {
        var deck = new Deck("Life in a leaf", "Science", "Biology / Photosynthesis", "sample");
        var library = new Library { Version = 1, Decks = [deck], Current = deck.Id, Dark = true };
        void Add(string prompt, string answer, string explanation) =>
            library.Cards.Add(new(Library.Id(), deck.Id, prompt, answer, explanation, Origin: "Starter"));
        Add("What gas enters leaves for photosynthesis?", "Carbon dioxide", "Carbon dioxide supplies the carbon used to make sugars.");
        Add("Which organelle carries out photosynthesis?", "Chloroplast", "Chloroplasts contain the pigments that absorb light.");
        Add("Which green pigment absorbs light in leaves?", "Chlorophyll", "Chlorophyll absorbs much of the red and blue light.");
        Add("What gas is released when water splits in photosynthesis?", "Oxygen", "The oxygen released comes from water.");
        var answers = library.Cards.Select(c => c.Back).ToArray();
        library.Cards = library.Cards.Select(c => c with { Options = answers }).ToList();
        library.History.Add(Learning.Rate(library.Cards[0], 4, null, DateTime.UtcNow));
        return library;
    }

    [Fact]
    public void UpgradeRetainsCustomDeckAndCreatesOneRecoveryCopy()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var store = new Store(dir.FullName);
            var data = Original();
            data.Decks.Add(new("Mine", "", "", "keep"));
            data.Cards.Add(new("my-card", "keep", "Question", "Answer"));
            data.AI = new(Model: "private-model");
            store.Save(data);
            var upgraded = store.Load();
            Assert.Equal(2, upgraded.Version);
            Assert.Equal("keep", upgraded.Current);
            Assert.True(upgraded.Dark);
            Assert.Equal("my-card", Assert.Single(upgraded.Cards).Id);
            Assert.Empty(upgraded.History);
            Assert.Equal("private-model", upgraded.AI.Model);
            Assert.Single(store.Load().Decks);
            var backup = Library.Read(File.ReadAllText(Assert.Single(dir.GetFiles("before-upgrade-*.json")).FullName));
            Assert.Equal(2, backup.Decks.Count);
            Assert.Single(backup.History);
            Assert.Empty(backup.AI.Model);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void OnlyExamplesUpgradeToZero()
    {
        var data = Original();
        Assert.True(data.RemoveExamples());
        Assert.Empty(data.Decks);
        Assert.Empty(data.Cards);
        Assert.Equal("", data.Current);
    }

    [Theory]
    [InlineData("edited")]
    [InlineData("extra")]
    [InlineData("note")]
    [InlineData("chat")]
    [InlineData("manual")]
    [InlineData("exam")]
    public void UserChangesProtectExampleDeck(string change)
    {
        var data = Original();
        var first = data.Cards[0];
        switch (change)
        {
            case "edited": data.Cards[0] = first with { Back = "Updated" }; break;
            case "manual": data.Cards[0] = first with { Origin = "Manual" }; break;
            case "extra": data.Cards.Add(new("custom", data.Current, "Q", "A")); break;
            case "note": data.Sources.Add(new("id", data.Current, "Title", "Body")); break;
            case "chat": data.Chat.Add(new(data.Current, "Question", "Reply", "")); break;
            case "exam": data.Exams.Add(new() { Deck = data.Current, Items = [first], Answers = { [0] = "Draft" } }); break;
        }
        Assert.False(data.RemoveExamples());
        Assert.Single(data.Decks);
    }

    [Fact]
    public void AnyNumberOfActiveDecksIncludingZero()
    {
        var data = new Library();
        for (int i = 0; i < 150; i++) data.Decks.Add(new($"Deck {i}", "", "", Library.Id()));
        Assert.Equal(150, data.ActiveDecks().Count);
        data.Decks = data.Decks.Select(d => d with { Archived = true }).ToList();
        Assert.Empty(data.ActiveDecks());
        Assert.Equal("", data.Current);
        var restored = Library.Read(Store.Export(data));
        restored.Decks[0] = restored.Decks[0] with { Archived = false };
        Assert.Equal(Assert.Single(restored.ActiveDecks()).Id, restored.Current);
        Assert.Empty(Library.Read(Store.Export(new())).ActiveDecks());
    }

    [Fact]
    public void ChoicesExcludeOtherDecksArchivedDuplicatesAndSynonyms()
    {
        var card = new Card("1", "a", "Prompt", "Mercury", Alternatives: "Hermes");
        Assert.Empty(Learning.Choices(card, [card]));
        var choices = Learning.Choices(card, [card, new("2", "a", "Q", "HERMES"), new("3", "b", "Q", "Mars"),
            new("4", "a", "Q", "Earth", Archived: true), new("5", "a", "Q", "Venus"), new("6", "a", "Q", " VENUS ")]);
        Assert.Equal(["Mercury", "Venus"], choices.Order());
        Assert.Equal(["Mars", "Mercury"], Learning.Choices(card with { Options = ["Mars", "Mercury"] }, []).Order());
    }

    [Fact]
    public void WeekIsLocalAndIncludesZeroDaysWithoutScoringRevealsOrBlankExams()
    {
        var today = DateTime.Today;
        var answer = new Attempt("c", "d", today.ToUniversalTime(), "Study", true, 0, "", "", "");
        var days = Learning.Week([answer, answer with { At = today.AddDays(-7).ToUniversalTime() },
            answer with { Correct = null, Mode = "Exam" }, answer with { Correct = null, Rating = 3 },
            answer with { Correct = false, At = today.AddDays(-6).ToUniversalTime() }], today);
        Assert.Equal(7, days.Length);
        Assert.Equal((today.AddDays(-6), 1, 0, 1), days[0]);
        Assert.Equal((today.AddDays(-5), 0, 0, 0), days[1]);
        Assert.Equal((today, 2, 1, 1), days[6]);
    }
}
