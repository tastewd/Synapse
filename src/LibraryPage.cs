using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
namespace Synapse;

public partial class Shell
{
    void LibraryPage()
    {
        var p = Box();
        Section(p, D.Name);
        var details = new[] { D.Subject, D.Topic, CountLabel(Cards.Count, "card"), CountLabel(Sources.Count(), "source") };
        Hint(p, string.Join("   ·   ", details.Where(x => x.Length > 0)));
        var r = Row(p);
        WithIcon(Btn(r, "New deck", () => DeckEditor(null), true), "\uE710");
        Btn(r, "Edit deck", () => DeckEditor(D));
        var delete = Btn(r, "Delete deck", () =>
        {
            var deck = D;
            string message = $"This removes “{deck.Name}”, its {CountLabel(s.Cards.Count(c => c.Deck == deck.Id), "card")}, " +
                $"{CountLabel(Sources.Count(), "source")}, tutor conversations, exams and study history. This can’t be undone.";
            if (Confirm(message, "Delete deck", "Delete this deck?")) Change(() => s.DeleteDeck(deck.Id));
        });
        delete.Foreground = B("Miss");

        p.Children.Add(new Border { Height = 1, Background = B("Edge"), Margin = new(0, 14, 0, 14) });
        r = Row(p);
        WithIcon(Btn(r, "Import document", () =>
        {
            OpenFileDialog f = new() { Filter = "Study materials|*.txt;*.md;*.docx;*.pdf" };
            if (f.ShowDialog() == true) _ = Run(async ct =>
            {
                var body = await Task.Run(() => Documents.Extract(f.FileName, ct));
                ct.ThrowIfCancellationRequested();
                Note(null, Path.GetFileName(f.FileName), body);
                Status.Text = "Check the text and page order before saving.";
            }, true);
        }), "\uE8E5");
        Btn(r, "Paste or write notes", () => Note(null, "", ""));
        Btn(r, "Manual card", () => Edit(null));

        var header = new DockPanel { Margin = new(0, 4, 0, 12) };
        Body.Children.Add(header);
        var sources = Sources.Reverse().ToArray();
        if (sources.Length > 0)
        {
            var make = Btn(header, "Make cards", () => Generate(sources), true);
            WithIcon(make, "\uE7B8");
            DockPanel.SetDock(make, Dock.Right);
        }
        Section(header, "Sources & notes").VerticalAlignment = VerticalAlignment.Center;
        if (sources.Length == 0) { Hint(Body, "Import a document or save a note to make cards from it."); return; }
        var find = Field(Body, "Find text in this deck");
        var list = new StackPanel();
        Body.Children.Add(list);
        int take = 40;
        void Filter()
        {
            list.Children.Clear();
            var found = sources.Where(a => a.Title.Contains(find.Text, StringComparison.OrdinalIgnoreCase) ||
                a.Body.Contains(find.Text, StringComparison.OrdinalIgnoreCase)).Take(take + 1).ToArray();
            if (found.Length == 0) Hint(list, "No sources match your search.");
            foreach (var a in found.Take(take))
            {
                var v = Box(list);
                T(v, a.Title, 17, "Ink", true);
                var preview = a.Body[..Math.Min(200, a.Body.Length)].ReplaceLineEndings(" ").Trim();
                T(v, preview + (a.Body.Length > 200 ? "…" : ""), 15, "Muted");
                var line = Row(v);
                Btn(line, "Read / edit", () => Note(a, a.Title, a.Body));
                Btn(line, "Remove", () =>
                {
                    if (s.Cards.Any(c => c.SourceId == a.Id)) throw new Exception("Cards still cite this version. Keep it for reference.");
                    if (Confirm("Existing tutor excerpts will remain.", "Remove", "Remove this saved text?")) Change(() => s.Sources.Remove(a));
                });
            }
            if (found.Length > take) Btn(list, "Show more", () => { take += 40; Filter(); });
        }
        find.TextChanged += (_, _) => { take = 40; Filter(); };
        Filter();
    }

    void DeckEditor(Deck? old)
    {
        Clear(old == null ? "New deck" : "Edit deck"); var p = Box(); var name = Field(p, "Deck name", old?.Name ?? "");
        var subject = Field(p, "Subject (optional)", old?.Subject ?? ""); var topic = Field(p, "Topic (optional)", old?.Topic ?? "");
        var actions = Row(p);
        Btn(actions, old == null ? "Create deck" : "Save deck", () =>
        {
            var d = new Deck(Required(name), subject.Text.Trim(), topic.Text.Trim(), old?.Id ?? Library.Id());
            Change(() => s.SaveDeck(d), "Library");
        }, true);
        Btn(actions, "Cancel", () => ShowPage(page));
        if (old == null) Btn(actions, "Starter decks", StarterPage);
        name.Loaded += (_, _) => name.Focus();
    }
    void Note(Source? src, string name, string text)
    {
        Clear("Source editor"); var p = Box(); var title = Field(p, "Title", name); var body = Field(p, "Extracted text or notes", text, 10);
        bool cited = src != null && s.Cards.Any(c => c.SourceId == src.Id);
        Btn(p, cited ? "Save as new copy" : "Save text", () =>
        {
            var a = new Source(cited || src == null ? Library.Id() : src.Id, s.Current, Required(title), Required(body));
            Change(() => { if (cited || src == null) s.Sources.Add(a); else s.Sources[s.Sources.IndexOf(src)] = a; }, "Library");
        }, true);
    }
    void Flashcards()
    {
        var row = Row(Body);
        if (Cards.Count > 0) WithIcon(Btn(row, "Study this deck", () => ShowPage("Study"), true), "\uE768");
        WithIcon(Btn(row, "New card", () => Edit(null), Cards.Count == 0), "\uE710");
        row.Margin = new(0, 0, 0, 16);
        var query = Field(Body, "Search questions and tags");
        var list = new StackPanel();
        Body.Children.Add(list);
        int take = 30;
        void Filter()
        {
            list.Children.Clear();
            var all = Cards.Where(x => $"{x.Front} {x.Tags}".Contains(query.Text, StringComparison.OrdinalIgnoreCase)).Reverse().ToList();
            if (all.Count == 0) Hint(list, Cards.Count == 0 ? "Add a question or make cards from your library." : "No matching questions.");
            foreach (var c in all.Take(take))
            {
                var p = Box(list);
                var layout = new DockPanel();
                p.Children.Add(layout);
                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(actions, Dock.Right);
                layout.Children.Add(actions);
                var details = new StackPanel { Margin = new(0, 0, 20, 0) };
                layout.Children.Add(details);
                string status = schedule.ContainsKey(c.Id) ? "Practiced" : "New";
                string label = c.Origin switch { "Manual" => status, "Starter" => $"{status}   ·   {c.Form}", _ => $"{status}   ·   AI generated" };
                T(details, label, 13, "Accent", true);
                Reading(details, c.Front, 20).Margin = new(0);
                if (list.Children.Count <= 5) Enter((Border)p.Parent, 10, list.Children.Count * 25);
                Btn(actions, "Edit", () => Edit(c));
                Btn(actions, "Delete", () =>
                {
                    if (Confirm("Past study history and saved exam questions will remain.", "Delete", "Delete this card?"))
                        Change(() => s.Cards.Remove(c));
                }).Foreground = B("Miss");
            }
            if (all.Count > take) Btn(list, "Show more", () => { take += 30; Filter(); });
        }
        query.TextChanged += (_, _) => { take = 30; Filter(); };
        Filter();
    }

    void Edit(Card? old, bool create = false)
    {
        Clear(old == null || create ? "New card" : "Edit card"); var p = Box();
        if (old != null)
        {
            Hint(p, old.Origin + "   •   " + old.Difficulty);
            if (old.Reference != "") { Section(p, "Check against the source"); T(p, s.Sources.Find(a => a.Id == old.SourceId)?.Title ?? "Tutor"); T(p, old.Reference); }
        }
        var q = Field(p, "Question", old?.Front ?? "", 2); var a = Field(p, "Answer", old?.Back ?? "", 2);
        var actions = Row(p);
        var more = new StackPanel { Visibility = Visibility.Collapsed };
        p.Children.Add(more);
        var alt = Field(more, "Alternative answers separated by |", old?.Alternatives ?? "");
        var hint = Field(more, "Hint (optional)", old?.Hint ?? "");
        var ex = Field(more, "Explanation", old?.Explanation ?? "", 2); var tags = Field(more, "Tags", old?.Tags ?? "");
        var choices = Field(more, "Choices, one per line • optional", string.Join("\n", old?.Options ?? []), 2);
        Btn(actions, "Save card", () =>
        {
            var opts = choices.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var card = (old ?? new Card(Library.Id(), s.Current, "", "", Language: s.Language)) with { Front = Required(q), Back = Required(a), Alternatives = alt.Text, Hint = hint.Text.Trim(), Explanation = ex.Text, Tags = tags.Text, Options = opts.Length == 0 ? null : opts };
            if (opts.Length > 0 && (opts.Length < 2 || opts.DistinctBy(Learning.Key).Count() != opts.Length || !opts.Contains(card.Back))) throw new Exception("Include the exact answer and at least one distinct alternative.");
            if (Cards.Any(c => c.Id != card.Id && Learning.Key(c.Front) == Learning.Key(card.Front))) throw new Exception("This question already exists.");
            Change(() => { if (create || old == null) s.Cards.Add(card); else s.Cards[s.Cards.IndexOf(old)] = card; }, "Flashcards");
        }, true);
        var toggle = Btn(actions, "More options", () => more.Visibility = more.IsVisible ? Visibility.Collapsed : Visibility.Visible);
        more.IsVisibleChanged += (_, _) => toggle.Content = more.IsVisible ? "Fewer options" : "More options";
        if (old != null) more.Visibility = Visibility.Visible;
        Btn(actions, "Cancel", () => ShowPage(page));
        q.Loaded += (_, _) => q.Focus();
    }
    void Generate(Source[] sources)
    {
        Clear("Make cards");
        var p = Box();
        var header = new DockPanel();
        p.Children.Add(header);
        var selection = new List<CheckBox>();
        var all = Btn(header, "Clear all", () =>
        {
            bool check = selection.Any(c => c.IsChecked != true);
            foreach (var box in selection) box.IsChecked = check;
        });
        DockPanel.SetDock(all, Dock.Right);
        var label = Section(header, "Sources");
        label.VerticalAlignment = VerticalAlignment.Center;
        var choices = new StackPanel();
        p.Children.Add(new ScrollViewer { Content = choices, MaxHeight = 168, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        foreach (var src in sources)
        {
            var check = new CheckBox
            {
                Content = new TextBlock { Text = src.Title, TextWrapping = TextWrapping.Wrap },
                IsChecked = true, Tag = src
            };
            System.Windows.Automation.AutomationProperties.SetName(check, src.Title);
            selection.Add(check);
            choices.Children.Add(check);
        }

        p = Box();
        Hint(p, "Only selected text and instructions go to your AI. Cards are saved directly to this deck. AI can make mistakes.");
        var options = new UniformGrid { Columns = 2 };
        p.Children.Add(options);
        StackPanel Cell()
        {
            var cell = new StackPanel { Margin = new(0, 0, 6, 0) };
            options.Children.Add(cell);
            return cell;
        }
        var count = Field(Cell(), "Total cards", "5");
        var form = Pick(Cell(), "Question type", ["Flashcard", "Definition", "Fill in the blank", "True or false", "Pick an answer", "Concept explanation", "Comparison", "Application"]);
        var difficulty = Pick(Cell(), "Difficulty", ["Standard", "Easy", "Challenging"]);
        var lang = Pick(Cell(), "Language", StarterDeck.StudyLanguages, s.Language);
        var goal = Field(p, "Learning objective (optional)", D.Topic);
        var actions = Row(p);
        var generate = Btn(actions, "Generate cards", () => _ = Run(async ct =>
        {
            if (!s.AI.Enabled) throw new Exception("Enable an AI connection in Settings to generate cards.");
            var selected = selection.Where(b => b.IsChecked == true).Select(b => (Source)b.Tag).ToArray();
            var request = new CardRequest(N(count, 1, 1000), form.SelectedIndex == 4 ? "Multiple choice" : form.Text,
                lang.Text, difficulty.Text, goal.Text);
            int made = await Generation.Create(s, selected, request, (prompt, token) => Provider.Request(s.AI, prompt, token),
                Save, n => Status.Text = $"Generating cards   ·   {n} of {request.Count} saved", ct);
            if (made > 0) ShowPage("Flashcards");
            Status.Text = $"{made} of {request.Count} cards saved." +
                (made < request.Count ? " The model returned too few usable questions. Try another source or objective." : "");
        }, true), true);
        Btn(actions, "Cancel", () => ShowPage("Library"));
        void UpdateSelection()
        {
            int n = selection.Count(b => b.IsChecked == true);
            label.Text = $"Sources   ·   {n} of {sources.Length}";
            all.Content = n == sources.Length ? "Clear all" : "Select all";
            generate.IsEnabled = n > 0;
        }
        foreach (var box in selection) box.Click += (_, _) => UpdateSelection();
        all.Click += (_, _) => UpdateSelection();
        UpdateSelection();
    }
}
