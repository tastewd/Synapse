using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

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
            s.Sources.Clear();
            PlayIntro();
            if (Opening.IsVisible) throw new InvalidOperationException("Reduced motion did not suppress startup.");
            foreach (var v in pages) { ShowPage(v); UpdateLayout(); }
            ShowPage("Home");
            UpdateLayout();
            await CheckStarters();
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
            CheckStudyScreens();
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
            ShowPage("AI Tutor"); UpdateLayout();
            if (!Descendants<TextBox>(ChatHost).Any(t => AutomationProperties.GetName(t) == "Message AI Tutor"))
                throw new InvalidOperationException("Missing tutor composer.");
            ShowPage("Examinations");
            Click("Start exam");
            await WaitForSave();
            Click("Next");
            await WaitForSave();
            UpdateLayout();
            Descendants<TextBox>(Body).Single().Text = "Saved answer";
            Click("Save & exit");
            await WaitForSave();
            var saved = store.Load().PendingExams().Single();
            if (saved.Index != 1 || saved.Answers[1] != "Saved answer" || saved.SavedAt == null)
                throw new InvalidOperationException("Exam progress was not saved.");
            ShowPage("Examinations"); UpdateLayout();
            if (Descendants<TextBox>(Body).Single().Text != "Saved answer" ||
                Descendants<Button>(Body).Any(b => b.Content as string is "Flag" or "Go"))
                throw new InvalidOperationException("Wrong exam controls or answer after resume.");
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
            ShowPage("Library");
            PlayIntro();
            if (Motion && !Opening.IsVisible) throw new InvalidOperationException("Missing startup animation.");
            EndIntro();
            UpdateLayout();
            _ = Dispatcher.BeginInvoke(new Action(() =>
            {
                if (OwnedWindows.Count == 1) OwnedWindows[0].DialogResult = true;
            }));
            Click("Delete deck");
            await WaitForSave();
            if (s.Current != "" || s.Decks.Count > 0 || s.Sources.Count > 0 || store.Load().Cards.Count > 0)
                throw new InvalidOperationException("Last deck was not deleted.");
        }
    }

    async Task CheckStarters()
    {
        Width = MinWidth;
        Height = MinHeight;
        Click("Starter decks");
        Click("Languages");
        Descendants<ComboBox>(Body).Single(c => AutomationProperties.GetName(c) == "Language").SelectedItem = "French";
        Descendants<ComboBox>(Body).Single(c => AutomationProperties.GetName(c) == "Translate").SelectedIndex = 1;
        UpdateLayout();
        if (!Descendants<TextBlock>(Body).Any(t => t.Text.Contains("L’eau est froide.")) ||
            Descendants<TextBox>(Body).Single().Text != "French → English")
            throw new InvalidOperationException("Translation preview did not update.");
        Click("Cancel");
        if (s.Decks.Count != 0) throw new InvalidOperationException("Preview modified library.");
        Click("Starter decks");
        Descendants<ComboBox>(Body).Single().SelectedIndex = 2;
        Click("New numbers");
        var sample = Descendants<TextBlock>(Body).Single(t => t.Text.StartsWith("Solve for x.")).Text;
        Click("Create & study");
        await WaitForSave();
        UpdateLayout();
        if (store.Load().Cards.Count != 10 || Cards[0].Front != sample || choose != null)
            throw new InvalidOperationException("Math preview or default answer mode changed.");
        Click("Hint");
        var prompt = Cards.Single(c => Descendants<TextBlock>(Body).Any(t => t.Text == c.Front));
        if (!Descendants<TextBlock>(Body).Any(t => t.IsVisible && t.Text == prompt.Hint))
            throw new InvalidOperationException("Math hint missing.");
        Click("Show choices");
        if (choose == null) throw new InvalidOperationException("Missing choice shortcuts.");
        Click("Type answer");
        if (choose != null || Descendants<Button>(Body).Any(b => b.IsVisible && AutomationProperties.GetName(b).StartsWith("1. ")))
            throw new InvalidOperationException("Choices still active in typed mode.");
        Descendants<TextBox>(Body).Single().Text = "x = " + prompt.Back;
        Click("Check");
        await WaitForSave();
        Click("Next card");
        if (s.History.Single().Correct != true || choose != null || !Descendants<TextBox>(Body).Single().IsVisible)
            throw new InvalidOperationException("Typed practice did not continue.");
        ShowPage("Home");
        Click("Starter decks");
        Click("Languages");
        Click("Create & study");
        await WaitForSave();
        if (s.Decks.Count != 2 || Cards.Count != 10 || Cards.Any(c => c.Form != "Vocabulary") || choose == null)
            throw new InvalidOperationException("Language deck was not created separately.");
        foreach (var deck in s.Decks.ToArray()) s.DeleteDeck(deck.Id);
        await Save();
        Width = 1180;
        Height = 810;
        ShowPage("Home");
    }

    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    Button FindButton(string label) => Descendants<Button>(Body).Single(button =>
        button.Content as string == label || AutomationProperties.GetName(button) == label);

    void Click(string label)
    {
        UpdateLayout();
        var button = FindButton(label);
        if (!button.IsEnabled) throw new InvalidOperationException("Button disabled: " + label);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        UpdateLayout();
    }

    void CheckStudyScreens()
    {
        s.Sources.Add(new("1", s.Current, "Planets", "The planets orbit the Sun."));
        s.Sources.Add(new("2", s.Current, "Stars", "The Sun is a star."));
        ShowPage("Library");
        Click("Make cards");
        var language = Descendants<ComboBox>(Body).Single(c => AutomationProperties.GetName(c) == "Language");
        if (!language.Items.Cast<string>().SequenceEqual(StarterDeck.StudyLanguages))
            throw new InvalidOperationException("Missing study language.");
        if (Descendants<CheckBox>(Body).Count(b => b.IsChecked == true) != 2) throw new InvalidOperationException("Source selection failed.");
        Click("Clear all");
        if (FindButton("Generate cards").IsEnabled) throw new InvalidOperationException("Empty selection accepted.");
        Click("Select all");
        if (!FindButton("Generate cards").IsEnabled) throw new InvalidOperationException("Select all failed.");

        ShowPage("Flashcards");
        UpdateLayout();
        if (Descendants<TextBlock>(Body).Any(t => Cards.Any(card => t.Text.Contains(card.Back)) || t.Text is "Review" or "Archive"))
            throw new InvalidOperationException("Flashcard list leaked an answer or exposed an obsolete action.");

        Clear("Study");
        RichText(Body, "**Question:** What is a *star*?\n\n- **Example:** The Sun.");
        UpdateLayout();
        var spans = Descendants<TextBlock>(Body).SelectMany(t => t.Inlines).ToList();
        if (spans.OfType<Bold>().Count() != 2 || !spans.OfType<Italic>().Any())
            throw new InvalidOperationException("Markdown emphasis was not rendered.");
    }

    async Task WaitForSave()
    {
        for (int i = 0; busy && i < 500; i++) await Task.Delay(10);
        if (busy || !string.IsNullOrEmpty(Status.Text)) throw new InvalidOperationException("Study save failed. " + Status.Text);
    }
}
