using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace Synapse;

public partial class Shell
{
    void LibraryPage()
    {
        var p = Box(); Section(p, D.Name); Hint(p, string.Join("   /   ", new[] { D.Subject, D.Topic }.Where(x => x != "")));
        var r = Row(p);
        Btn(r, "+ New deck", () => DeckEditor(null), true); Btn(r, "Edit deck", () => DeckEditor(D));
        Btn(r, "Archive", () =>
        {
            if (Confirm($"Hide {Cards.Count} cards and {Sources.Count()} sources? You can restore this deck from your library.", "Archive", "Archive this deck?")) Change(() => s.Decks[s.Decks.IndexOf(D)] = D with { Archived = true });
        });
        ArchivedDecks(p);
        p = Box(); Section(p, "Add to this deck"); Hint(p, "Use a trusted file. Check text order and page labels before generating cards.");
        r = Row(p); Btn(r, "Import document", () =>
        {
            OpenFileDialog f = new() { Filter = "Study materials|*.txt;*.md;*.docx;*.pdf" };
            if (f.ShowDialog() == true) _ = Run(async ct => { var body = await Task.Run(() => Documents.Extract(f.FileName, ct)); ct.ThrowIfCancellationRequested(); Note(null, Path.GetFileName(f.FileName), body); Status.Text = "Preview • Save to keep this text."; }, true);
        }, true); Btn(r, "Paste or write notes", () => Note(null, "", "")); Btn(r, "Manual card", () => Edit(null));
        Section(Body, "Sources & notes");
        var find = Field(Body, "Find text in this deck"); var list = new StackPanel(); Body.Children.Add(list);
        void Filter()
        {
            list.Children.Clear();
            foreach (var a in Sources.Reverse().Where(a => a.Title.Contains(find.Text, StringComparison.OrdinalIgnoreCase) || a.Body.Contains(find.Text, StringComparison.OrdinalIgnoreCase)).Take(40))
            {
                var v = Box(list); Section(v, a.Title); Hint(v, a.Body[..Math.Min(200, a.Body.Length)]);
                var line = Row(v); Btn(line, "Make cards", () => Generate(a), true); Btn(line, "Read / edit", () => Note(a, a.Title, a.Body));
                Btn(line, "Remove", () =>
                {
                    if (s.Cards.Concat(s.Drafts).Any(c => c.SourceId == a.Id)) throw new Exception("Cards still cite this version. Keep it for reference.");
                    if (Confirm("Remove this saved text? Existing tutor excerpts will remain.")) Change(() => s.Sources.Remove(a));
                });
            }
        }
        find.TextChanged += (_, _) => Filter(); Filter();
    }
    void DeckEditor(Deck? old)
    {
        Clear(old == null ? "New deck" : "Edit deck"); var p = Box(); var name = Field(p, "Deck name", old?.Name ?? "");
        var subject = Field(p, "Subject (optional)", old?.Subject ?? ""); var topic = Field(p, "Topic (optional)", old?.Topic ?? "");
        var actions = Row(p);
        Btn(actions, old == null ? "Create deck" : "Save deck", () =>
        {
            var d = new Deck(Required(name), subject.Text.Trim(), topic.Text.Trim(), old?.Id ?? Library.Id());
            if (s.Decks.Any(x => x.Id != d.Id && Learning.Key(x.Name) == Learning.Key(d.Name))) throw new Exception("Choose a distinct deck name.");
            Change(() => { if (old == null) s.Decks.Add(d); else s.Decks[s.Decks.IndexOf(old)] = d; s.Current = d.Id; }, "Library");
        }, true);
        Btn(actions, "Cancel", () => ShowPage(page));
        name.Loaded += (_, _) => name.Focus();
    }
    void Note(Source? src, string name, string text)
    {
        Clear("Source editor"); var p = Box(); var title = Field(p, "Title", name); var body = Field(p, "Extracted text or notes", text, 10);
        bool cited = src != null && s.Cards.Concat(s.Drafts).Any(c => c.SourceId == src.Id);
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
        foreach (var c in s.Drafts.Where(x => x.Deck == s.Current).Take(25))
        {
            var p = Box(); Hint(p, "DRAFT   •   " + c.Origin); Section(p, c.Front); T(p, c.Back); Hint(p, c.Reference);
            var r = Row(p); Btn(r, "Review", () => Edit(c, true), true); Btn(r, "Discard", () => Change(() => s.Drafts.Remove(c)));
        }
        var query = Field(Body, "Search prompts, answers and tags"); var list = new StackPanel(); Body.Children.Add(list);
        int take = 30;
        void Filter()
        {
            list.Children.Clear();
            var all = s.Cards.Where(x => x.Deck == s.Current && ($"{x.Front} {x.Back} {x.Tags}").Contains(query.Text, StringComparison.OrdinalIgnoreCase)).Reverse().ToList();
            foreach (var c in all.Take(take))
            {
                var p = Box(list); Hint(p, c.Archived ? "Archived" : (schedule.ContainsKey(c.Id) ? "Practiced" : "New"));
                Section(p, c.Front); T(p, c.Back); var r = Row(p); Btn(r, "Edit", () => Edit(c));
                Btn(r, c.Archived ? "Restore" : "Archive", () => Change(() => s.Cards[s.Cards.IndexOf(c)] = c with { Archived = !c.Archived }));
                Btn(r, "Delete", () => { if (Confirm("Delete this card? Past reviews and saved exam questions remain.")) Change(() => s.Cards.Remove(c)); });
            }
            if (all.Count > take) Btn(list, "Show more", () => { take += 30; Filter(); });
        }
        query.TextChanged += (_, _) => Filter(); Filter();
    }
    void Edit(Card? old, bool draft = false)
    {
        Clear(draft ? "Review draft" : "Card editor"); var p = Box();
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
        var ex = Field(more, "Explanation", old?.Explanation ?? "", 2); var tags = Field(more, "Tags", old?.Tags ?? "");
        var choices = Field(more, "Choices, one per line • optional", string.Join("\n", old?.Options ?? []), 2);
        Btn(actions, draft ? "Approve & add" : "Save card", () =>
        {
            var opts = choices.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var card = (old ?? new Card(Library.Id(), s.Current, "", "", Language: s.Language)) with { Front = Required(q), Back = Required(a), Alternatives = alt.Text, Explanation = ex.Text, Tags = tags.Text, Options = opts.Length == 0 ? null : opts };
            if (opts.Length > 0 && (opts.Length < 2 || opts.DistinctBy(Learning.Key).Count() != opts.Length || !opts.Contains(card.Back))) throw new Exception("Include the exact answer and at least one distinct alternative.");
            if (Cards.Any(c => c.Id != card.Id && Learning.Key(c.Front) == Learning.Key(card.Front))) throw new Exception("This question already exists.");
            Change(() => { if (draft) s.Drafts.Remove(old!); if (draft || old == null) s.Cards.Add(card); else s.Cards[s.Cards.IndexOf(old)] = card; }, "Flashcards");
        }, true);
        var toggle = Btn(actions, "More options", () => more.Visibility = more.IsVisible ? Visibility.Collapsed : Visibility.Visible);
        more.IsVisibleChanged += (_, _) => toggle.Content = more.IsVisible ? "Fewer options" : "More options";
        if (old != null) more.Visibility = Visibility.Visible;
        Btn(actions, "Cancel", () => ShowPage(page));
        q.Loaded += (_, _) => q.Focus();
    }
    void Generate(Source src)
    {
        Clear("Create a practice set"); var p = Box(); Section(p, src.Title); Hint(p, "AI drafts need your approval. Only the selected source and these instructions are sent.");
        var count = Field(p, "Number of drafts", "5"); var form = Pick(p, "Question type", ["Flashcard", "Definition", "Fill in the blank", "True or false", "Pick an answer", "Concept explanation", "Comparison", "Application"]);
        var difficulty = Pick(p, "Difficulty", ["Standard", "Easy", "Challenging"]); var goal = Field(p, "Learning objective", D.Topic);
        var lang = Pick(p, "Language", ["English", "Filipino"], s.Language);
        Btn(p, "Generate drafts", () => _ = Run(async ct =>
        {
            int target = N(count, 1, 1000), made = 0; string type = form.SelectedIndex == 4 ? "Multiple choice" : form.Text, language = lang.Text, level = difficulty.Text;
            int size = Math.Clamp((s.AI.Context - s.AI.Output - 600) / 3, 100, 7000);
            var parts = Documents.Chunks(src.Body, size).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            int jobs = Math.Min(parts.Length, target);
            for (int i = 0; i < Math.Max(jobs, (target + 3) / 4) && made < target; i++)
            {
                var chunk = parts[(int)((long)(i % jobs) * parts.Length / jobs)];
                int need = Math.Min(4, (int)Math.Ceiling((target - made) / (double)Math.Max(1, jobs - i)));
                Status.Text = $"Saved {made} of {target} drafts. Reading section {i + 1}…";
                for (int retry = 0; retry < 2; retry++)
                {
                    string prompt = $"Create {need} {level} {type} questions in {language}. Goal: {goal.Text[..Math.Min(300, goal.Text.Length)]}. Return only a JSON array of objects. Fields: question, answer, alternatives (string separated by | or empty), explanation, quote (verbatim substring of source, at least 5 characters), options (array of four unique strings for multiple choice, two for true or false, including exact answer). Source:\n" + chunk;
                    var reply = await Provider.Request(s.AI, prompt, ct); ct.ThrowIfCancellationRequested();
                    List<Card> drafts;
                    try { drafts = Provider.Parse(reply, src, chunk, language, type, level, s.AI.Model); } catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException) { drafts = []; }
                    int before = made;
                    foreach (var c in drafts.Take(need))
                    {
                        if (s.Cards.Concat(s.Drafts).Any(x => x.Deck == s.Current && Learning.Key(x.Front) == Learning.Key(c.Front))) continue;
                        s.Drafts.Add(c); made++;
                    }
                    if (made > before) { await Save(); break; }
                }
            }
            ShowPage("Flashcards"); Status.Text = $"{made} of {target} drafts saved. Missing items were invalid, duplicates or unsupported. Review before studying.";
        }, true), true);
    }
}
