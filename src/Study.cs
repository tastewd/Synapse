using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
namespace Synapse;

public partial class Shell
{
    Action? shortcut; Action<int>? rate;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    void Keys(object sender, KeyEventArgs e)
    {
        if (busy || e.IsRepeat || Keyboard.FocusedElement is TextBox or ComboBox || Keyboard.Modifiers != ModifierKeys.None) return;
        if (e.Key == Key.Space && shortcut != null) { e.Handled = true; shortcut(); }
        else if (e.Key >= Key.D1 && e.Key <= Key.D4 && rate != null) { e.Handled = true; rate(e.Key - Key.D1 + 1); }
    }
    void Study()
    {
        var p = Box(); Section(p, D.Name); Hint(p, $"{Cards.Count(Due)} new or due · {Cards.Count} active cards");
        var n = Field(p, "Session length in questions", s.Goal.ToString());
        var r = Row(p);
        foreach (var m in new[] { "Due", "Recall", "Multiple choice", "Written", "Mixed", "Weakness review" })
            Btn(r, m, () => Start(m, N(n, 1, 10000)), m == "Due");
        p = Box(); Section(p, "Quick review"); var time = Field(p, "Available minutes", "5"); Btn(p, "Start quick review", () => Start("Due", Math.Max(1, N(time, 1, 240) * 60 / 45)));
        Hint(p, "Due uses Basic intervals v1. Only the ratings you give after reveal change a card’s due date. Written answers use exact matching and saved alternatives.");
    }
    void Start(string mode, int max)
    {
        var cards = Cards; Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(cards));
        var pool = cards.Where(Due).OrderBy(x => schedule.GetValueOrDefault(x.Id)?.Next ?? DateTime.MaxValue).ToList();
        var recent = s.History.Where(a => a.Deck == s.Current).GroupBy(a => a.CardId).ToDictionary(g => g.Key, g => g.TakeLast(5).Count(a => a.Correct == false || a.Rating == 1));
        if (mode == "Due")
        {
            int used = s.History.Where(a => a.Rating > 0 && a.Deck == s.Current).GroupBy(a => a.CardId).Count(g => g.First().At.ToLocalTime().Date == DateTime.Today);
            cards = pool.Where(c => schedule.ContainsKey(c.Id)).Concat(pool.Where(c => !schedule.ContainsKey(c.Id)).Take(Math.Max(0, s.NewLimit - used))).ToList();
        }
        if (mode == "Weakness review") cards = cards.Where(c => recent.GetValueOrDefault(c.Id) > 0).OrderByDescending(c => recent[c.Id]).ToList();
        if (mode == "Mixed") cards = cards.OrderByDescending(c => Due(c)).ThenByDescending(c => recent.GetValueOrDefault(c.Id)).ToList();
        var queue = cards.Take(max).ToList();
        if (queue.Count == 0) { Status.Text = "No matching cards. Try Recall for extra practice or add a card."; return; }
        int index = 0, correct = 0, scored = 0;
        void Next()
        {
            if (index >= queue.Count)
            {
                Clear("Session complete"); var done = Box(); Section(done, $"{index} reviewed  ·  {correct} of {scored} scored answers correct");
                Hint(done, "Your work is saved. This is a good place to stop."); Btn(done, "Done", () => ShowPage("Home"), true); return;
            }
            Clear("Study"); var c = queue[index]; var p = Box();
            string kind = mode == "Mixed" ? new[] { "Recall", "Written", "Multiple choice" }[index % 3] : mode is "Due" or "Weakness review" ? "Recall" : mode;
            Hint(p, $"{kind}     /     {index + 1} of {queue.Count}     ·     {D.Name}");
            Bar(p, index, queue.Count);
            if (mode == "Weakness review") Hint(p, $"{recent[c.Id]} recent misses or Again ratings");
            T(p, c.Front, 27, "Ink", true).Margin = new(0, 25, 0, 30);
            var area = new StackPanel(); p.Children.Add(area);
            void Record(Attempt a) => _ = Run(async _ =>
            {
                s.History.Add(a); await Save();
                if (a.Rating != 0) schedule[c.Id] = a;
                if (a.Correct.HasValue) { scored++; if (a.Correct.Value) correct++; }
                index++; Next();
            });
            void Reveal(string? answer)
            {
                shortcut = null; area.Children.Clear();
                bool ok = answer != null && Learning.Match(c, answer);
                if (answer != null) Section(area, ok ? "Correct" : "Review this answer");
                if (answer != null) Hint(area, "Your answer   ·   " + answer);
                T(area, c.Back, 23, "Accent", true); T(area, c.Explanation);
                if (c.Reference != "") Hint(area, c.Reference);
                var row = Row(area);
                if (answer == null)
                {
                    rate = n => Record(Learning.Rate(c, n, schedule.GetValueOrDefault(c.Id), Now));
                    for (int i = 1; i <= 4; i++) { int n = i; Btn(row, n + "   " + new[] { "Again", "Hard", "Good", "Easy" }[n - 1], () => rate?.Invoke(n), n == 3); }
                }
                else
                {
                    Btn(row, "Save & continue", () => Record(new(c.Id, c.Deck, Now, kind, ok, 0, answer, c.Front, c.Back)), true);
                    if (s.AI.Enabled)
                    {
                        Btn(row, "Ask AI for feedback", () => _ = Run(async ct =>
                        {
                            var advice = await Provider.Request(s.AI, $"In {s.Language}, compare the student answer with the key. Give a short constructive suggestion. Never change grades. Question: {c.Front} Key: {c.Back} Student: {answer}", ct);
                            T(area, "AI suggestion • " + advice); Status.Text = "You decide whether to count this as self-review.";
                        }, true));
                    }
                    Btn(row, "Mark for self-review", () => Record(new(c.Id, c.Deck, Now, "Self-review", null, 0, answer, c.Front, c.Back)));
                }
            }
            if (kind == "Recall") { shortcut = () => Reveal(null); Btn(area, "Reveal answer    Space", shortcut, true); }
            else if (kind == "Multiple choice" && c.Options != null)
            {
                foreach (var a in c.Options.OrderBy(_ => Random.Shared.Next())) Btn(area, a, () => Reveal(a));
            }
            else
            {
                if (kind == "Multiple choice") Hint(area, "No reviewed choices. Using written practice.");
                var field = Field(area, "Your answer"); Btn(area, "Check", () => Reveal(Required(field)), true);
            }
            Btn(Body, "End session", () => ShowPage("Home"));
        }
        Next();
    }
    void Stats()
    {
        var h = s.History.Where(x => x.Deck == s.Current).ToList(); var p = Box(); Section(p, D.Name);
        var ev = Learning.Evidence(h, Now); T(p, ev.label, 23, "Accent", true); Hint(p, $"{ev.right} of {ev.total} recent independent answers correct. First scored answer per card per day, last 20 in 30 days. Requires 5 answers, 3 questions and 2 days.");
        Bar(p, ev.right, ev.total);
        Hint(p, $"{Cards.Count(Due)} new or due   ·   {h.Count(a => a.Rating > 0)} ratings   ·   {s.Exams.Count(x => x.Deck == s.Current && x.Finished != null)} exams");
        Hint(p, $"{Sources.Count(x => Cards.Any(c => c.SourceId == x.Id))} of {Sources.Count()} sources linked to active cards.");
        Btn(p, "Review recent misses", () => Start("Weakness review", s.Goal), true);
        p = Box(); Section(p, "Accuracy by day");
        foreach (var g in h.Where(a => a.Correct != null).GroupBy(a => a.At.ToLocalTime().Date).Reverse().Take(7))
        {
            int n = g.Count(a => a.Correct == true); Hint(p, $"{g.Key:d}     {n} / {g.Count()}"); Bar(p, n, g.Count());
        }
        Section(Body, "Study history");
        foreach (var a in h.AsEnumerable().Reverse().Take(40)) Hint(Body, $"{a.At.ToLocalTime():g}  ·  {(a.Rating > 0 ? new[] { "", "Again", "Hard", "Good", "Easy" }[a.Rating] : a.Correct?.ToString() ?? "Self-review")}    {a.Prompt}");
    }
    void Exams()
    {
        var pending = s.Exams.FirstOrDefault(e => e.Finished == null);
        if (pending != null) Btn(Body, "Resume saved exam", () => { s.Current = pending.Deck; ExamPage(pending); }, true);
        else
        {
            var p = Box(); Section(p, "Practice paper   ·   Unofficial"); Hint(p, "Free response with exact grading. May include AI-generated questions. Closing the window does not pause the timer.");
            var n = Field(p, "Questions", Math.Min(10, Cards.Count).ToString()); var time = Field(p, "Minutes • 0 for untimed", "0");
            var feedback = Pick(p, "Feedback", ["After submission", "Immediate"]); var difficulty = Pick(p, "Difficulty", ["Any", "Easy", "Standard", "Challenging"]);
            Btn(p, "Start exam", () =>
            {
                var total = N(n, 1, 10000); var minutes = N(time, 0, 600);
                var items = Cards.Where(x => difficulty.Text == "Any" || x.Difficulty == difficulty.Text).OrderBy(_ => Random.Shared.Next()).Take(total).ToList();
                if (items.Count < total) throw new Exception($"Only {items.Count} matching cards. Reduce the count.");
                var e = new Exam { Deck = s.Current, Items = items, Immediate = feedback.SelectedIndex == 1, Deadline = minutes == 0 ? null : Now.AddMinutes(minutes) };
                _ = Run(async _ => { s.Exams.Add(e); await Save(); ExamPage(e); });
            }, true);
        }
        foreach (var e in s.Exams.Where(x => x.Finished != null && x.Deck == s.Current).Reverse().Take(30)) Btn(Body, $"{e.Finished?.ToLocalTime():g}    •    {e.Score} / {e.Items.Count}", () => Report(e));
    }
    EventHandler? tick;
    void ExamPage(Exam e)
    {
        Clear("Practice exam"); timer.Stop(); if (tick != null) timer.Tick -= tick;
        var p = Box(); int i = e.Index; var c = e.Items[i];
        var clock = T(p, "", 16, "Accent", true); Section(p, $"Question {i + 1} of {e.Items.Count}"); T(p, c.Front, 24);
        var a = Field(p, "Answer", e.Answers.GetValueOrDefault(i, ""), 2);
        Picker.IsEnabled = false;
        bool dirty = false;
        flushDraft = () => _ = Run(async _ => { await Save(); await Task.Yield(); var closing = Dispatcher.BeginInvoke(new Action(Close)); });
        a.TextChanged += (_, _) => { e.Answers[i] = a.Text; dirty = true; };
        if (e.Immediate && e.Checked.Contains(i)) { a.IsReadOnly = true; T(p, c.Back + "   ·   " + c.Explanation); }
        void Go(int next) => _ = Run(async _ => { e.Index = next; await Save(); ExamPage(e); });
        void Submit()
        {
            timer.Stop(); flushDraft = null;
            _ = Run(async _ =>
            {
                e.Finished = Now;
                for (int j = 0; j < e.Items.Count; j++)
                {
                    var q = e.Items[j]; var response = e.Answers.GetValueOrDefault(j, "");
                    s.History.Add(new(q.Id, e.Deck, Now, "Exam", string.IsNullOrWhiteSpace(response) ? null : Learning.Match(q, response), 0, response, q.Front, q.Back));
                }
                await Save(); Report(e);
            });
        }
        var row = Row(p);
        if (i > 0) Btn(row, "Previous", () => Go(i - 1));
        Btn(row, e.Flags.Contains(i) ? "Unflag" : "Flag", () => { if (!e.Flags.Remove(i)) e.Flags.Add(i); Go(i); });
        if (e.Immediate && !e.Checked.Contains(i)) Btn(row, "Check", () => { Required(a); e.Checked.Add(i); Go(i); });
        if (i + 1 < e.Items.Count) Btn(row, "Next", () => Go(i + 1), true);
        Btn(row, "Submit", () => { if (Confirm($"Submit with {e.Flags.Count} flagged and {e.Items.Count - e.Answers.Values.Count(x => !string.IsNullOrWhiteSpace(x))} blank?")) Submit(); });
        var jump = Field(p, "Go to question", (i + 1).ToString()); Btn(p, "Go", () => Go(N(jump, 1, e.Items.Count) - 1));
        Hint(p, "Flagged    " + string.Join(", ", e.Flags.Select(x => x + 1)));
        tick = (_, _) =>
        {
            if (busy) return;
            clock.Text = e.Deadline == null ? "Untimed" : (e.Deadline.Value - Now).ToString(@"hh\:mm\:ss");
            if (e.Deadline <= Now) { Submit(); return; }
            if (dirty) { dirty = false; _ = SaveExamDraft(); }
        };
        timer.Tick += tick; timer.Start();
        async Task SaveExamDraft()
        {
            busy = true;
            try { string data = System.Text.Json.JsonSerializer.Serialize(s); await Task.Run(() => store.Save(Library.Read(data))); Status.Text = "Autosaved"; }
            catch (Exception ex) { dirty = true; Error(ex); }
            finally { busy = false; }
        }
    }
    void Report(Exam e)
    {
        Clear($"Result   ·   {e.Score} / {e.Items.Count}"); Btn(Body, "Review missed questions", () => Start("Weakness review", s.Goal), true);
        for (int i = 0; i < e.Items.Count; i++)
        {
            var q = e.Items[i]; string ans = e.Answers.GetValueOrDefault(i, ""); var p = Box();
            Hint(p, Learning.Match(q, ans) ? "Correct" : "Needs review"); Section(p, q.Front); T(p, "Your answer   ·   " + ans); T(p, "Key   ·   " + q.Back); Hint(p, q.Explanation);
        }
    }
}
