using System.Globalization;

namespace Synapse.Mobile;

public sealed partial class MobileSession
{
    string NoCards() => Box(Head("Add your first card") + Hint("All you need is a question and its answer.") +
        Row(NewCard(style: "primary"), Link("Import notes", "Library")));

    void Study()
    {
        var schedule = Schedule;
        var now = Now;
        var queue = Cards.OrderBy(_ => Random.Shared.Next())
            .OrderByDescending(c => !schedule.TryGetValue(c.Id, out var a) || a.Next <= now)
            .ThenBy(c => schedule.GetValueOrDefault(c.Id)?.Next ?? DateTime.MaxValue).ToList();
        if (queue.Count == 0) Page("Study", NoCards);
        else Practice(queue);
    }

    void Practice(List<Card> queue, bool? typing = null)
    {
        section = "Study";
        bool typed = typing ?? queue.All(c => c.Form == "Math");
        int index = 0, right = 0, scored = 0;
        List<Card> revisit = [];
        var deck = Cards;
        var seen = s.History.Select(a => a.CardId).ToHashSet();
        var schedule = Schedule;
        void Next()
        {
            if (index == queue.Count)
            {
                Page("Study", () => Box(Head("Session complete") + Hint(Count(index, "card") + " reviewed" +
                    (scored > 0 ? $" · {right} of {scored} correct" : "")) +
                    Row(revisit.Count > 0 ? Btn($"Try {revisit.Count} again", () => Practice(revisit, typed), "primary") : "",
                        Link("Done", "Home", revisit.Count == 0 ? "primary" : ""))));
                return;
            }
            var card = queue[index];
            var options = Learning.Choices(card, deck);
            bool fresh = !seen.Contains(card.Id);
            string key = card.Back.Trim();
            int length = new StringInfo(key).LengthInTextElements;
            string hint = !string.IsNullOrWhiteSpace(card.Hint) ? card.Hint : length < 2 ? "The answer is a single character." :
                $"Starts with “{StringInfo.GetNextTextElement(key)}” · {Count(length, "character")}";
            string Top() => $"<div class='between'><b class='muted'>Card {index + 1} of {queue.Count}</b>{Link("End session","Home","plain")}</div>" +
                Bar(index + 1, queue.Count) + Box($"<b class='{(fresh ? "good" : "accent")}'>{Icon(fresh ? "spark" : "i2")} {(fresh ? "New card" : "Practice")}</b>" +
                    Reading(card.Front), "prompt");
            void Advance() { index++; Next(); }
            void Record(string? answer, bool correct)
            {
                var attempt = Learning.Rate(card, correct ? 3 : 1, schedule.GetValueOrDefault(card.Id), Now);
                if (answer != null) attempt = attempt with { Mode = "Study", Answer = answer, Correct = correct, Rating = 0 };
                s.History.Add(attempt); Save();
                schedule[card.Id] = attempt;
                if (!correct) revisit.Add(card);
                if (answer == null) { Advance(); return; }
                scored++;
                if (correct) right++;
                Feedback(answer, correct);
            }
            void Check(string answer) => Record(answer, Learning.Match(card, answer));
            void Feedback(string? answer, bool correct, string? explanation = null) => Page("Study", () =>
            {
                string state = answer == null ? "reveal" : correct ? "success" : "wrong";
                string content = Box($"<b>{(answer == null ? "Answer" : correct ? "Correct" : "Not quite")}</b>" +
                    (answer != null && !correct ? Hint("You chose · " + answer) : "") +
                    (card.Origin == "AI Tutor" ? Rich(card.Back) : Reading(card.Back)) + Rich(card.Explanation) +
                    (card.Reference == "" ? "" : Hint(card.Reference)), state);
                string controls = answer == null ?
                    Btn("1   Practice again", () => Record(null, false), attrs:"data-key='1'") +
                    Btn("2   Got it", () => Record(null, true), "primary", attrs:"data-key='2'") :
                    Btn(index + 1 == queue.Count ? "See results" : "Next card", Advance, "primary", attrs:"data-key='space'");
                if (s.AI.Enabled && explanation == null)
                    controls += AsyncBtn("Explain with AI", async () => Feedback(answer, correct, await Ask(
                        $"Explain this answer briefly in {s.Language}. Question: {card.Front} Key: {card.Back} Student response: {answer}")), "", "spark");
                return "<div class='study'>" + Top() + content + Row(controls) +
                    (explanation == null ? "" : Box("<details open><summary>AI explanation</summary>" + Rich(explanation) + "</details>")) + "</div>";
            });
            void Question() => Page("Study", () =>
            {
                string entries = typed || options.Length == 0 ?
                    (options.Length == 0 ? Hint("Type your answer or reveal the other side.") : "") +
                    "<div class='inline'>" + Field("answer", "", attrs:"placeholder='Your answer' aria-label='Your answer' enterkeyhint='done'") +
                    Btn("Check", () => Check(Need("answer")), "primary", attrs:"data-enter") + "</div>" :
                    string.Concat(options.Select((opt, i) =>
                        Button($"<span>{i+1}</span><b>{H(opt)}</b>", On(() => Check(opt)), "choice", $"data-key='{i+1}'")));
                return "<div class='study'>" + Top() + entries +
                    "<div class='row tools'><button type='button' data-toggle='hint'>" + Icon("bulb") + "Hint</button>" +
                    (options.Length > 0 ? Btn(typed ? "Show choices" : "Type answer", () => { typed = !typed; Question(); }) : "") +
                    Btn("Reveal", () => Feedback(null, false), "", "eye", "data-key='space'") +
                    $"</div><p id='hint' class='accent' hidden>{H(hint)}</p></div>";
            });
            Question();
        }
        Next();
    }

    void Exams() => Page("Examinations", () =>
    {
        var cards = Cards;
        string start = cards.Count == 0 ? NoCards() : Box(Head("New practice exam") +
            Hint("Written answers are matched against the saved key. Timers keep running when you leave.") +
            Grid(Numeric("questions", "Questions", Math.Min(10,cards.Count)), Numeric("minutes", "Minutes · 0 for untimed", 0)) +
            Grid(Pick("feedback","Feedback",["After submission","Immediate"]), Pick("level","Difficulty",["Any","Easy","Standard","Challenging"])) +
            Btn("Start exam", () =>
            {
                int total = Number("questions", 1, 10000), minutes = Number("minutes", 0, 600);
                var items = cards.Where(c => Value("level") == "Any" || c.Difficulty == Value("level"))
                    .OrderBy(_ => Random.Shared.Next()).Take(total).ToList();
                if (items.Count < total) throw new Exception($"Only {items.Count} matching cards. Reduce the count.");
                var attempt = new Exam { Deck = s.Current, Items = items, SavedAt = Now,
                    Immediate = Value("feedback") == "Immediate", Deadline = minutes == 0 ? null : Now.AddMinutes(minutes) };
                s.Exams.Add(attempt); Save(); ExamView(attempt);
            }, "primary"));
        var pending = s.PendingExams().Where(e => e.Deck == s.Current).ToArray();
        var results = s.Exams.Where(e => e.Deck == s.Current && e.Finished != null).Reverse().Take(30).ToList();
        return start + (pending.Length > 0 ? Head("In progress") : "") + string.Concat(pending.Select(e =>
            Btn($"Continue · Question {e.Index+1} of {e.Items.Count} · {e.SavedAt?.ToLocalTime():g}", () => Resume(e), "wide left"))) +
            (results.Count > 0 ? Head("Results") : "") + string.Concat(results.Select(e =>
            Btn($"{e.Finished?.ToLocalTime():g} · {e.Score} / {e.Items.Count}", () => Report(e), "wide left")));
    });

    void Resume(Exam e)
    {
        s.Current = e.Deck;
        e.SavedAt = Now;
        if (e.Deadline <= Now) Submit(e);
        else { Save(); ExamView(e); }
    }

    void ExamView(Exam e) => Page("Practice exam", () =>
    {
        int i = e.Index;
        var c = e.Items[i];
        bool locked = e.Immediate && e.Checked.Contains(i);
        void Move(int n) { e.Index = n; e.SavedAt = Now; Save(); ExamView(e); }
        string clock = e.Deadline is DateTime end ? $"<span id='clock' data-end='{new DateTimeOffset(end).ToUnixTimeMilliseconds()}'></span>" : "Untimed";
        return Box($"<div class='between'><b class='accent'>Question {i+1} of {e.Items.Count} · {clock}</b>{Btn("Save & exit", Exams)}</div>" +
            Bar(i + 1, e.Items.Count) + Reading(c.Front) +
            Field("response", "Answer", e.Answers.GetValueOrDefault(i,""), 3, attrs: locked ? "readonly" : "") +
            (locked ? Reading(c.Back) + Rich(c.Explanation) : "") +
            Row(i > 0 ? Btn("Previous", () => Move(i-1)) : "",
                e.Immediate && !locked ? Btn("Check", () => { Need("response"); e.Checked.Add(i); Move(i); }) : "",
                i+1 < e.Items.Count ? Btn("Next", () => Move(i + 1), "primary") : "",
                AsyncBtn("Submit", async () =>
                {
                    int blank = e.Items.Count - e.Answers.Values.Count(x => !string.IsNullOrWhiteSpace(x));
                    if (await device.Confirm("Submit this exam?", $"{blank} unanswered out of {e.Items.Count}. You won’t be able to change your answers after submitting.", "Submit") ||
                        e.Deadline <= Now) Submit(e);
                }, i == e.Items.Count-1 ? "primary" : "")) + "<small id='saved' aria-live='polite'></small>");
    }, Exams, false, e);

    void Submit(Exam e)
    {
        if (e.Finished == null)
        {
            e.Finished = Now;
            for (int j = 0; j < e.Items.Count; j++)
            {
                var q = e.Items[j];
                string a = e.Answers.GetValueOrDefault(j, "");
                s.History.Add(new(q.Id, e.Deck, Now, "Exam", string.IsNullOrWhiteSpace(a) ? null : Learning.Match(q,a), 0, a, q.Front, q.Back));
            }
            Save();
        }
        Report(e);
    }
    void Report(Exam e, int take = 40) => Page($"Result · {e.Score} / {e.Items.Count}", () =>
    {
        var missed = e.Items.Where((q,i) => !Learning.Match(q, e.Answers.GetValueOrDefault(i,""))).ToList();
        return Row(Btn("New exam & results", Exams), missed.Count > 0 ? Btn("Practice missed questions", () => Practice(missed),"primary") : "") +
            string.Concat(e.Items.Take(take).Select((q,i) =>
            {
                string a = e.Answers.GetValueOrDefault(i,"");
                bool ok = Learning.Match(q,a);
                return Box($"<b class='{(ok ? "good" : "miss")}'>{(ok ? "Correct" : "Needs review")}</b>" +
                    Head(q.Front) + Hint("Your answer · " + a) + $"<p>Key · {H(q.Back)}</p>" + Rich(q.Explanation));
            })) + (e.Items.Count > take ? Btn("Show more", () => Report(e,take+40), "wide", attrs:"data-keep") : "");
    }, Exams);

    void Analytics() => Page("Analytics", () =>
    {
        var history = s.History.Where(a => a.Deck == s.Current).ToList();
        var week = Learning.Week(history, DateTime.Today);
        int total = week.Sum(d => d.Total), scored = week.Sum(d => d.Scored), right = week.Sum(d => d.Correct);
        int peak = Math.Max(1, week.Max(d => d.Total));
        string Stat(string title, string value, string css) => $"<div><strong class='{css}'>{value}</strong>{Hint(title)}</div>";
        string chart = Box(Head("Last 7 days") + "<div class='stats'>" +
            Stat("Cards reviewed", total.ToString(), "accent") + Stat("Correct answers", scored == 0 ? "—" : $"{right} / {scored}", "good") +
            Stat("Days studied", $"{week.Count(d=>d.Total>0)} / 7", "") + "</div><div class='bars'>" +
            string.Concat(week.Select((d,i) => $"<div aria-label='{H($"{d.Day:D} · {d.Total} reviews · {d.Correct} of {d.Scored} correct")}'>" +
                $"<b>{d.Total}</b><div class='bar {(d.Total == 0 ? "zero" : "")}' style='height:{Math.Max(3,146*d.Total/peak)}px'></div>" +
                $"<span>{(i == 6 ? "Today" : H(d.Day.ToString("ddd")))}</span></div>")) +
            "</div>" + Hint(total == 0 ? "Study a card to start your graph." : "Each bar counts reviews. Only answers you type or select count toward accuracy."));
        var ids = history.Where(a => a.Correct != null || a.Rating > 0).GroupBy(a => a.CardId)
            .Select(g => g.Last()).Where(a => a.Correct == false || a.Rating == 1).Select(a => a.CardId).ToHashSet();
        var cards = Cards;
        var retry = cards.Where(c => ids.Contains(c.Id)).ToList();
        string review = retry.Count != 0 ? Box(Head("Worth another look") + string.Concat(retry.Take(3).Select(c => $"<p>{H(c.Front)}</p>")) +
            Btn("Practice " + Count(retry.Count,"card"), () => Practice(retry), "primary")) :
            cards.Count == 0 ? NoCards() : Link("Study now", "Study", "primary", "i3");
        string log = history.Count == 0 ? "" : "<details><summary>Study history</summary>" +
            Box(string.Concat(history.AsEnumerable().Reverse().Take(40).Select(a =>
            {
                string result = a.Correct switch { true => "Correct", false => "Missed", null when a.Mode == "Exam" => "Skipped",
                    null when a.Rating == 1 => "Practice again", _ => "Self-review" };
                return Hint($"{a.At.ToLocalTime():g} · {result}") + $"<strong>{H(a.Prompt)}</strong>";
            }))) + "</details>";
        return chart + review + log;
    });
}
