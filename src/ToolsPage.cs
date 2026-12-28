using System.IO;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Synapse;

public partial class Shell
{
    void Tutor()
    {
        var p = Box(); Section(p, "Ask about " + D.Name);
        Hint(p, "AI answers can be wrong. Check the selected excerpt. Each question is sent separately.");
        var docs = Sources.ToList();
        var source = Pick(p, "Source", new[] { "General knowledge" }.Concat(docs.Select(d => d.Title)));
        var mode = Pick(p, "Approach", ["Give me a hint", "Explain simply", "Ask guiding questions", "Give an example", "Compare ideas", "Explain a mistake", "Summarize", "Create practice"]);
        var level = Field(p, "Level", "Secondary school"); var input = Field(p, "Question", "", 3);
        Btn(p, "Ask tutor", () => _ = Run(async ct =>
        {
            var q = Required(input); var src = source.SelectedIndex > 0 ? docs[source.SelectedIndex - 1] : null;
            int budget = Math.Min(6000, (s.AI.Context - s.AI.Output - 400) / 3);
            if (q.Length + level.Text.Length > budget / 2) throw new Exception("Shorten the question or increase context in Settings.");
            var excerpt = "";
            if (src != null)
            {
                string[] terms = q.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 4).Take(12).ToArray();
                excerpt = await Task.Run(() => Documents.Chunks(src.Body, budget - q.Length - level.Text.Length).MaxBy(x => terms.Count(t => x.Contains(t, StringComparison.OrdinalIgnoreCase))) ?? "");
            }
            var reply = await Provider.Request(s.AI, $"{mode.Text} in {s.Language}, level {level.Text}. Encourage understanding. If evidence is supplied use only that excerpt and acknowledge missing information. Question: {q}\nEvidence: {excerpt}", ct);
            ct.ThrowIfCancellationRequested(); s.Chat.Add(new(s.Current, q, reply, src == null ? "" : src.Title + "\n" + excerpt)); await Save(); ShowPage("AI Tutor");
        }, true), true);
        foreach (var msg in s.Chat.Where(m => m.Deck == s.Current).Reverse().Take(15))
        {
            var v = Box();
            if (busy && msg == s.Chat.LastOrDefault())
                v.Loaded += (_, _) => v.BringIntoView(new System.Windows.Rect(0, 0, 1, Math.Min(v.ActualHeight, Scroll.ViewportHeight)));
            Section(v, msg.Question);
            Hint(v, msg.Citation == "" ? "AI • General knowledge" : "AI • Verify against this excerpt");
            RichText(v, msg.Reply);
            if (msg.Citation != "") Hint(v, msg.Citation);
            var row = Row(v); Btn(row, "Save as note", () => Note(null, msg.Question, msg.Reply + "\n" + msg.Citation));
            Btn(row, "Make editable card", () => Edit(new Card(Library.Id(), s.Current, msg.Question, msg.Reply, Reference: msg.Citation, Origin: "AI Tutor"), create: true));
            Btn(row, "Remove", () => Change(() => s.Chat.Remove(msg)));
        }
    }
    void Settings()
    {
        var p = Box(); Section(p, "Study preferences"); var theme = Pick(p, "Theme", ["Light", "Dark"], s.Dark ? "Dark" : "Light"); var language = Pick(p, "AI study language", ["English", "Filipino"], s.Language);
        var goal = Field(p, "Daily activity goal", s.Goal.ToString()); var motion = Pick(p, "Motion", ["Follow Windows", "Reduced"], s.ReduceMotion ? "Reduced" : "Follow Windows");
        Btn(p, "Save preferences", () => { int n = N(goal, 1, 10000); Change(() => { s.Dark = theme.SelectedIndex == 1; s.Language = language.Text; s.Goal = n; s.ReduceMotion = motion.SelectedIndex == 1; }); }, true);
        p = Box(); Section(p, "OpenAI-compatible server"); Hint(p, "Start your model separately. Use its actual API base including /v1. No automatic network calls. Local servers may forward requests.");
        var a = s.AI;
        var url = Field(p, "Base URL", a.Url); var id = Field(p, "Model ID", a.Model);
        Hint(p, "Optional key • blank preserves the saved key for this URL"); PasswordBox pw = new() { Padding = new(10) }; System.Windows.Automation.AutomationProperties.SetName(pw, "Optional API key"); p.Children.Add(pw);
        var ctx = Field(p, "Context window", a.Context.ToString()); var output = Field(p, "Output tokens", a.Output.ToString()); var timeout = Field(p, "Timeout in seconds", a.Timeout.ToString());
        var temp = Field(p, "Temperature", a.Temperature.ToString());
        var streaming = Pick(p, "Transport • use SSE only on supported servers", ["Standard", "SSE stream"], a.Stream ? "SSE stream" : "Standard");
        Profile Get()
        {
            var u = Required(url); Provider.Base(u); int n = N(ctx, 2048, 2000000);
            if (!double.TryParse(temp.Text, out var t) || !double.IsFinite(t) || t < 0 || t > 2) throw new Exception("Temperature must be 0–2.");
            return new(u, id.Text.Trim(), n, N(output, 128, n - 1024), t, N(timeout, 5, 1800), true, streaming.SelectedIndex == 1);
        }
        var r = Row(p); Btn(r, "Enable & save", () => { var config = Get(); if (pw.Password != "") Provider.Key(config.Url, pw.Password); Change(() => s.AI = config); }, true);
        Btn(r, "List saved endpoint models", () => _ = Run(async ct => { Status.Text = await Provider.Request(s.AI, null, ct); }, true));
        Btn(r, "Test saved model", () => _ = Run(async ct => { await Provider.Request(s.AI, "Reply with OK", ct); Status.Text = "Generation succeeded."; }, true));
        Btn(r, "Disable AI", () => Change(() => s.AI = a with { Enabled = false }));
        Btn(r, "Forget key", () => { Provider.Key(Required(url), ""); Status.Text = "Key removed."; });
        int hiddenDecks = s.Decks.Count(d => d.Archived), hiddenCards = s.Cards.Count(c => c.Archived);
        if (hiddenDecks + hiddenCards > 0)
        {
            p = Box();
            Section(p, "Hidden in an earlier version");
            Hint(p, $"{CountLabel(hiddenDecks, "deck")} and {CountLabel(hiddenCards, "card")} are still hidden. You can return them to your library.");
            Btn(Row(p), "Recover hidden items", () => Change(() =>
            {
                s.Decks = s.Decks.Select(d => d with { Archived = false }).ToList();
                s.Cards = s.Cards.Select(c => c with { Archived = false }).ToList();
            }, "Library"));
        }
        p = Box(); Section(p, "Library data"); Hint(p, App.Folder + "   •   Study data and exports are unencrypted. Backups include tutor history and exclude provider settings and keys.");
        r = Row(p);
        Btn(r, "Export JSON backup", () =>
        {
            SaveFileDialog f = new() { FileName = "Synapse-backup.json", Filter = "JSON|*.json" };
            if (f.ShowDialog() == true) _ = Run(async _ => { var json = await Task.Run(() => Store.Export(s)); await File.WriteAllTextAsync(f.FileName, json); Status.Text = "Backup exported."; });
        });
        Btn(r, "Restore backup", () =>
        {
            OpenFileDialog f = new() { Filter = "JSON|*.json" };
            if (f.ShowDialog() != true) return;
            _ = Run(async _ =>
            {
                var lib = await Task.Run(() => Library.Read(File.ReadAllText(f.FileName)));
                lib.AI = new(); lib.Version = 2; lib.ImportPendingCards();
                if (lib.History.Any(x => x.Rating is < 0 or > 4)) throw new InvalidDataException();
                if (!Confirm($"Replace this library with {lib.Cards.Count} cards? A recovery copy will be stored locally.")) return;
                var path = Path.Combine(App.Folder, "before-restore-" + Library.Id() + ".json");
                await Task.Run(() => File.WriteAllText(path, Store.Export(s))); s = lib; await Save(); ShowPage("Home");
            });
        });
    }
}
