using System.Windows;
using System.Windows.Controls;
namespace Synapse;

public partial class Shell
{
    void Exams(bool showList)
    {
        if (!showList && s.PendingExams().FirstOrDefault() is Exam latest)
        {
            Resume(latest);
            return;
        }

        if (Cards.Count == 0) NoCards();
        else
        {
            var p = Box(); Section(p, "New practice exam"); Hint(p, "Written answers are matched against the saved key. Timers keep running when you leave.");
            var n = Field(p, "Questions", Math.Min(10, Cards.Count).ToString()); var time = Field(p, "Minutes • 0 for untimed", "0");
            var feedback = Pick(p, "Feedback", ["After submission", "Immediate"]); var difficulty = Pick(p, "Difficulty", ["Any", "Easy", "Standard", "Challenging"]);
            Btn(p, "Start exam", () =>
            {
                var total = N(n, 1, 10000); var minutes = N(time, 0, 600);
                var items = Cards.Where(x => difficulty.Text == "Any" || x.Difficulty == difficulty.Text).OrderBy(_ => Random.Shared.Next()).Take(total).ToList();
                if (items.Count < total) throw new Exception($"Only {items.Count} matching cards. Reduce the count.");
                var e = new Exam { Deck = s.Current, SavedAt = Now, Items = items, Immediate = feedback.SelectedIndex == 1, Deadline = minutes == 0 ? null : Now.AddMinutes(minutes) };
                _ = Run(async _ => { s.Exams.Add(e); await Save(); ExamPage(e); });
            }, true);
        }
        var pending = s.PendingExams().Where(e => e.Deck == s.Current).ToArray();
        if (pending.Length > 0) Section(Body, "In progress");
        foreach (var exam in pending)
        {
            string when = exam.SavedAt?.ToLocalTime().ToString("g") ?? "Saved previously";
            Btn(Body, $"Continue   ·   Question {exam.Index + 1} of {exam.Items.Count}   ·   {when}", () => Resume(exam));
        }
        if (s.Exams.Any(x => x.Finished != null && x.Deck == s.Current)) Section(Body, "Results");
        foreach (var e in s.Exams.Where(x => x.Finished != null && x.Deck == s.Current).Reverse().Take(30)) Btn(Body, $"{e.Finished?.ToLocalTime():g}    •    {e.Score} / {e.Items.Count}", () => Report(e));
    }
    void Resume(Exam exam)
    {
        loading = true;
        s.Current = exam.Deck;
        Picker.SelectedItem = D;
        loading = false;
        ExamPage(exam);
    }

    EventHandler? tick;
    void ExamPage(Exam e)
    {
        Clear("Practice exam"); timer.Stop(); if (tick != null) timer.Tick -= tick;
        var p = Box(); int i = e.Index; var c = e.Items[i];
        e.SavedAt = Now;
        var top = new DockPanel();
        p.Children.Add(top);
        var leave = Btn(top, "Save & exit", () =>
        {
            timer.Stop();
            flushDraft = null;
            e.SavedAt = Now;
            _ = Run(async _ => { await Save(); ShowPage("Examinations", examList: true); });
        });
        leave.ToolTip = "Save this attempt and see other exams and results";
        DockPanel.SetDock(leave, Dock.Right);
        var clock = T(top, "", 15, "Accent", true);
        clock.VerticalAlignment = VerticalAlignment.Center;
        void Clock()
        {
            var remaining = e.Deadline is DateTime end ? (end > Now ? end - Now : TimeSpan.Zero).ToString(@"hh\:mm\:ss") : "Untimed";
            clock.Text = $"Question {i + 1} of {e.Items.Count}   ·   {remaining}";
        }
        Clock();
        Bar(p, i + 1, e.Items.Count);
        Reading(p, c.Front, 24);
        var a = Field(p, "Answer", e.Answers.GetValueOrDefault(i, ""), 2);
        Picker.IsEnabled = false;
        bool dirty = false;
        flushDraft = () => _ = Run(async _ => { await Save(); await Task.Yield(); var closing = Dispatcher.BeginInvoke(new Action(Close)); });
        a.IsReadOnly = e.Deadline <= Now;
        a.TextChanged += (_, _) =>
        {
            if (e.Deadline <= Now) return;
            e.Answers[i] = a.Text;
            e.SavedAt = Now;
            dirty = true;
        };
        if (e.Immediate && e.Checked.Contains(i)) { a.IsReadOnly = true; RichText(p, c.Back + "\n\n" + c.Explanation); }
        void Go(int next) => _ = Run(async _ => { e.Index = next; e.SavedAt = Now; await Save(); ExamPage(e); });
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
        if (e.Immediate && !e.Checked.Contains(i)) Btn(row, "Check", () => { Required(a); e.Checked.Add(i); Go(i); });
        if (i + 1 < e.Items.Count) Btn(row, "Next", () => Go(i + 1), true);
        Btn(row, "Submit", () =>
        {
            timer.Stop();
            int blank = e.Items.Count - e.Answers.Values.Count(x => !string.IsNullOrWhiteSpace(x));
            if (e.Deadline <= Now || Confirm($"{blank} unanswered out of {e.Items.Count}. You won’t be able to change your answers after submitting.", "Submit", "Submit this exam?")) Submit();
            else timer.Start();
        }, i == e.Items.Count - 1);
        tick = (_, _) =>
        {
            if (busy) return;
            Clock();
            if (e.Deadline <= Now) { Submit(); return; }
            if (dirty) { dirty = false; _ = SaveExamDraft(); }
        };
        timer.Tick += tick;
        timer.Start();
        if (e.Deadline <= Now)
        {
            p.IsEnabled = false;
            _ = Dispatcher.BeginInvoke(new Action(() => { if (timer.IsEnabled && !busy && p.IsLoaded) Submit(); }));
        }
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
        Clear($"Result   ·   {e.Score} / {e.Items.Count}");
        Btn(Body, "New exam & results", () => ShowPage("Examinations", examList: true));
        var missed = e.Items.Where((q, i) => !Learning.Match(q, e.Answers.GetValueOrDefault(i, ""))).ToList();
        if (missed.Count > 0) Btn(Body, "Practice missed questions", () => Practice(missed), true);
        for (int i = 0; i < e.Items.Count; i++)
        {
            var q = e.Items[i]; string ans = e.Answers.GetValueOrDefault(i, ""); var p = Box();
            Hint(p, Learning.Match(q, ans) ? "Correct" : "Needs review"); Section(p, q.Front); T(p, "Your answer   ·   " + ans); T(p, "Key   ·   " + q.Back); RichText(p, q.Explanation);
        }
    }
}
