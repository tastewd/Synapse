using System.Text.Json;
using Synapse;
using Xunit;

public class ContinuationTests
{
    static readonly Deck Astronomy = new("Astronomy", "Science", "Planets", "a");
    static Exam Attempt(string id, DateTime? saved = null) => new()
    {
        Deck = id, SavedAt = saved, Index = 1, Answers = { [1] = "Mars" },
        Items = [new("1", id, "Largest planet?", "Jupiter"), new("2", id, "Red planet?", "Mars")]
    };

    [Fact]
    public void LastSavedAcrossDecksWinsEvenWhenCreatedFirst()
    {
        var now = DateTime.UtcNow;
        var completed = Attempt("b", now);
        completed.Finished = now;
        var library = new Library
        {
            Current = "b",
            Decks = [Astronomy, new("Math", "", "", "b"), new("Hidden", "", "", "c", true)],
            Exams = [Attempt("a", now.AddMinutes(-1)), Attempt("b", now.AddMinutes(-2)), completed, Attempt("c", now), Attempt("missing", now)]
        };
        var pending = Library.Read(JsonSerializer.Serialize(library)).PendingExams().ToList();
        Assert.Equal(new[] { "a", "b" }, pending.Select(e => e.Deck));
        Assert.Equal(1, pending[0].Index);
        Assert.Equal("Mars", pending[0].Answers[1]);
    }

    [Fact]
    public void OlderLibrariesFallBackToNewestUnfinishedAttempt()
    {
        var library = new Library { Decks = [Astronomy], Exams = [Attempt("a"), Attempt("a")] };
        Assert.Same(library.Exams.Last(), library.PendingExams().First());
        library.Exams.Last().Finished = DateTime.UtcNow;
        Assert.Same(library.Exams.First(), library.PendingExams().Single());
    }

    [Fact]
    public void TutorOnlyContinuesTheCurrentConversationAndSource()
    {
        Message[] messages = [
            new("a", "earlier", "reply", "", "t"),
            new("a", "source question", "reply", "excerpt", "t", "doc"),
            new("a", "first", "reply", "", "t"),
            new("a", "other thread", "reply", "", "u"),
            new("b", "other deck", "reply", "", "t"),
            new("a", "second", "reply", "", "t")];
        var turns = TutorContext.Recent(messages, "a", "t", "", 3000);
        Assert.Equal(new[] { "first", "second" }, turns.Select(t => t.Question));
        Assert.Empty(TutorContext.Recent(messages, "a", "t", "doc", 3000));
        Assert.Empty(TutorContext.Recent(messages, "a", "new", "", 3000));
        var legacy = JsonSerializer.Deserialize<Message>("""{"Deck":"a","Question":"old","Reply":"answer","Citation":""}""")!;
        Assert.Equal("", legacy.Thread);
        Assert.Empty(TutorContext.Recent([legacy], "a", "", "", 3000));
    }

    [Fact]
    public void TutorBudgetKeepsOnlyWholeRecentExchangesInOrder()
    {
        var turns = Enumerable.Range(0, 11).Select(i => new Message("a", i.ToString(), "世界", "", "t")).ToList();
        Assert.Equal(turns.Skip(3), TutorContext.Recent(turns, "a", "t", "", 5000));
        Assert.Equal(turns.TakeLast(1), TutorContext.Recent(turns, "a", "t", "", 72));
        Assert.Empty(TutorContext.Recent(turns, "a", "t", "", 71));
    }

    [Fact]
    public void SourceChatUsesSelectedMaterialOnlyAndRejectsOversizeRequests()
    {
        var library = new Library();
        var doc = new Source("s", "a", "Notes", "Mercury orbits the Sun.");
        var result = TutorContext.Build(library, Astronomy, "t", doc, "Mercury?", "Explain", "Beginner");
        Assert.Contains(doc.Body, result.Prompt);
        Assert.Contains(doc.Title, result.Citation);
        Assert.Throws<ArgumentException>(() => TutorContext.Build(library, Astronomy, "t", doc with { Deck = "b" }, "Why?", "", ""));
        Assert.Throws<ArgumentException>(() => TutorContext.Build(library, Astronomy, "t", doc, new string('x', 9000), "", ""));
    }
}
