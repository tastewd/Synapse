using System.Windows;

namespace Synapse;

public partial class Shell
{
    // Runs only against the temporary store created by --smoke-test.
    internal async Task Smoke()
    {
        if (s.Decks.Count != 0 || s.Cards.Count != 0) throw new InvalidOperationException("Expected an empty library.");
        foreach (bool dark in new[] { true, false })
        {
            s.Dark = dark;
            s.ReduceMotion = true;
            s.Decks.Clear();
            s.Cards.Clear();
            s.History.Clear();
            foreach (var v in pages) { ShowPage(v); UpdateLayout(); }
            ShowPage("Home");
            UpdateLayout();
            DeckEditor(null);
            UpdateLayout();
            var deck = new Deck("Astronomy", "Science", "Solar system", Library.Id());
            s.Decks.Add(deck);
            s.Current = deck.Id;
            s.Cards.Add(new("a", deck.Id, "Which planet has the shortest year?", "Mercury", "Mercury takes just 88 Earth days to orbit the Sun."));
            s.Cards.Add(new("b", deck.Id, "Which planet is the largest?", "Jupiter"));
            s.Cards.Add(new("c", deck.Id, "Which planet has two moons?", "Mars"));
            for (int day = 0; day < 7; day++)
                for (int i = 0; i < new[] { 9, 4, 13, 0, 8, 5, 3 }[day]; i++)
                    s.History.Add(new("a", deck.Id, DateTime.Today.AddDays(-day).ToUniversalTime(), "Study", i % 4 != 0, 0, "", "", ""));
            foreach (var v in pages) { ShowPage(v); UpdateLayout(); }
            ShowPage("Study");
            Practice(Cards);
            UpdateLayout();
            if (shortcut == null || choose == null) throw new InvalidOperationException("Missing study controls.");
            shortcut();
            choose!(1);
            await WaitForSave();
            if (s.History.Last().Rating != 3 || s.History.Last().Correct != null) throw new InvalidOperationException("Rating not saved.");
            choose!(0);
            await WaitForSave();
            if (s.History.Last().Correct == null || shortcut == null) throw new InvalidOperationException("Study choice not saved.");
            shortcut();
            choose!(1);
            await WaitForSave();
            shortcut!();
            UpdateLayout();
            Edit(null); UpdateLayout();
            Note(null, "Science", "Example"); UpdateLayout();
            ExamPage(new Exam { Deck = s.Current, Items = Cards }); UpdateLayout();
            _ = Dispatcher.BeginInvoke(new Action(() =>
            {
                if (OwnedWindows.Count == 1) OwnedWindows[0].DialogResult = false;
            }));
            if (Confirm("Submit with unanswered questions?", "Submit", "Submit this exam?"))
                throw new InvalidOperationException("Confirmation was not cancelled.");
            ShowPage("Library");
            Width = MinWidth; Height = MinHeight; ShowPage("Study"); UpdateLayout();
            Width = 1180; Height = 810;
            s.ReduceMotion = false;
            ShowPage("Study");
            UpdateLayout();
            ShowPage("Analytics");
            UpdateLayout();
            s.Decks[0] = deck with { Archived = true };
            ShowPage("Library"); UpdateLayout();
            if (s.Current != "") throw new InvalidOperationException("Last deck remained selected.");
        }
    }

    async Task WaitForSave()
    {
        for (int i = 0; busy && i < 500; i++) await Task.Delay(10);
        if (busy || !string.IsNullOrEmpty(Status.Text)) throw new InvalidOperationException("Study save failed. " + Status.Text);
    }
}
