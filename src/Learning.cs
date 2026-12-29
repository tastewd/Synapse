using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Synapse;

public record Deck(string Name, string Subject, string Topic, string Id, bool Archived = false);
public record Source(string Id, string Deck, string Title, string Body);
public record Card(string Id, string Deck, string Front, string Back, string Explanation = "", string Reference = "", string Form = "Recall", string Language = "English", string Difficulty = "Standard", string Origin = "Manual", string[]? Options = null, string Alternatives = "", string Tags = "", string SourceId = "", bool Archived = false, string Hint = "");
public record Attempt(string CardId, string Deck, DateTime At, string Mode, bool? Correct, int Rating, string Answer, string Prompt, string Expected, DateTime? Next = null, int Days = 0);
public record Message(string Deck, string Question, string Reply, string Citation, string Thread = "", string SourceId = "");
public record Profile(string Url = "", string Model = "", int Context = 8192, int Output = 1400, double Temperature = .3, int Timeout = 180, bool Enabled = false, bool Stream = false);
public class Exam
{
    public string Deck { get; set; } = "";
    public List<Card> Items { get; set; } = [];
    public Dictionary<int, string> Answers { get; set; } = [];
    public HashSet<int> Checked { get; set; } = [];
    public HashSet<int> Flags { get; set; } = [];
    public DateTime? SavedAt { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? Finished { get; set; }
    public bool Immediate { get; set; }
    public int Index { get; set; }
    public int Score => Items.Where((q, i) => Learning.Match(q, Answers.GetValueOrDefault(i, ""))).Count();
}
public class Library
{
    public int Version { get; set; } = 2;
    public List<Deck> Decks { get; set; } = [];
    public List<Card> Cards { get; set; } = [];
    public List<Card> Drafts { get; set; } = [];
    public List<Source> Sources { get; set; } = [];
    public List<Attempt> History { get; set; } = [];
    public List<Message> Chat { get; set; } = [];
    public List<Exam> Exams { get; set; } = [];
    public Profile AI { get; set; } = new();
    public int Goal { get; set; } = 10;
    public bool ReduceMotion { get; set; }
    public bool Dark { get; set; }
    public string Current { get; set; } = "";
    public string Language { get; set; } = "English";
    public static string Id() => Guid.NewGuid().ToString("N");
    public void SaveDeck(Deck deck, Card[]? initialCards = null)
    {
        var name = Learning.Key(deck.Name);
        if (name == "" || Decks.Any(d => d.Id != deck.Id && Learning.Key(d.Name) == name))
            throw new ArgumentException("Choose a distinct deck name.");
        int index = Decks.FindIndex(d => d.Id == deck.Id);
        if (initialCards != null && (index >= 0 || initialCards.Any(c => c.Deck != deck.Id)))
            throw new ArgumentException("Starter cards must belong to a new deck.");
        if (index < 0)
        {
            Decks.Add(deck);
            if (initialCards != null) Cards.AddRange(initialCards);
        }
        else Decks[index] = deck;
        Current = deck.Id;
    }

    // Older saves have no timestamp. Their list order is creation order.
    public IEnumerable<Exam> PendingExams() => Exams.AsEnumerable().Reverse()
        .Where(e => e.Finished == null && Decks.Any(d => d.Id == e.Deck && !d.Archived))
        .OrderByDescending(e => e.SavedAt);

    public List<Deck> ActiveDecks()
    {
        var active = Decks.Where(d => !d.Archived).ToList();
        if (!active.Any(d => d.Id == Current)) Current = active.FirstOrDefault()?.Id ?? "";
        return active;
    }

    // Earlier builds kept validated AI cards in a separate inbox. Retain IDs,
    // citations and edited answers when bringing those into the question list.
    public bool ImportPendingCards()
    {
        if (Drafts.Count == 0) return false;
        var ids = Cards.Select(c => c.Id).ToHashSet();
        foreach (var pending in Drafts)
            if (ids.Add(pending.Id)) Cards.Add(pending);
        Drafts.Clear();
        return true;
    }

    public void DeleteDeck(string id)
    {
        if (Decks.RemoveAll(d => d.Id == id) == 0) return;
        Cards.RemoveAll(c => c.Deck == id);
        Drafts.RemoveAll(c => c.Deck == id);
        Sources.RemoveAll(a => a.Deck == id);
        History.RemoveAll(a => a.Deck == id);
        Exams.RemoveAll(e => e.Deck == id);
        Chat.RemoveAll(m => m.Deck == id);
        ActiveDecks();
    }

    // v0.1 used random deck IDs. Match the original text and metadata before
    // removing any example, even if a user has a deck with the same name.
    public bool RemoveExamples()
    {
        bool Original(Deck deck)
        {
            var cards = Cards.Where(c => c.Deck == deck.Id).ToList();
            if (cards.Count != 4 || Sources.Any(x => x.Deck == deck.Id) ||
                Chat.Any(x => x.Deck == deck.Id) || Drafts.Any(x => x.Deck == deck.Id) ||
                Exams.Any(x => x.Deck == deck.Id && x.Finished == null && x.Answers.Values.Any(a => !string.IsNullOrWhiteSpace(a))))
                return false;
            var answers = cards.Select(c => c.Back).ToArray();
            if (cards.Any(c => c.Origin != "Starter" || c.Archived || c.Alternatives != "" || c.Tags != "" ||
                c.Reference != "" || c.SourceId != "" || c.Form != "Recall" || c.Difficulty != "Standard" ||
                c.Language != (deck.Subject == "Filipino" ? "Filipino" : "English") ||
                (c.Options != null && !c.Options.SequenceEqual(answers)))) return false;
            var rows = string.Join(';', cards.Select(c => $"{c.Front}|{c.Back}|{c.Explanation}"));
            var text = string.Join('\n', deck.Name, deck.Subject, deck.Topic, rows);
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))) is
                "70819725aa67edca10686f0fc403c2b8fe065c07e656d77c1a947f2bcf4bb24a" or
                "4a33817cc76e3130976272397d81946e7a90697accdf8821c963cd42cff78115" or
                "2c35f9a03524f9c8c5e1ddb154ca0afd4a93c2a2761c4f1c29d3933b4deac23e";
        }
        var ids = Decks.Where(Original).Select(d => d.Id).ToHashSet();
        if (ids.Count == 0) return false;
        Decks.RemoveAll(d => ids.Contains(d.Id));
        Cards.RemoveAll(c => ids.Contains(c.Deck));
        History.RemoveAll(a => ids.Contains(a.Deck));
        Exams.RemoveAll(e => ids.Contains(e.Deck));
        ActiveDecks();
        return true;
    }

    public static Library Read(string json)
    {
        var s = JsonSerializer.Deserialize<Library>(json) ?? throw new InvalidDataException();
        if (s.Version is not (1 or 2) || s.Decks.Select(d => d.Id).Distinct().Count() != s.Decks.Count ||
           s.Cards.Concat(s.Drafts).Any(c => !s.Decks.Any(d => d.Id == c.Deck) || string.IsNullOrWhiteSpace(c.Front) || string.IsNullOrWhiteSpace(c.Back)) ||
           s.Exams.Any(e => e.Items.Count == 0 || e.Index < 0 || e.Index >= e.Items.Count)) throw new InvalidDataException("Unsupported or damaged library");
        return s;
    }
}
public static class Learning
{
    public static string Key(string s) => Regex.Replace(s.Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ").ToUpperInvariant();
    public static bool Match(Card c, string input) => Key(input) != "" && c.Alternatives.Split('|').Append(c.Back).Any(x => Key(x) == Key(input));
    public static string[] Choices(Card card, IEnumerable<Card> deck)
    {
        var others = card.Options is { Length: > 1 }
            ? card.Options.AsEnumerable()
            : deck.Where(c => c.Deck == card.Deck && !c.Archived && c.Id != card.Id).Select(c => c.Back);
        var options = others.Where(a => !string.IsNullOrWhiteSpace(a) && !Match(card, a))
            .DistinctBy(Key).OrderBy(_ => Random.Shared.Next()).Take(card.Options?.Length ?? 2).ToList();
        if (options.Count == 0) return [];
        options.Insert(Random.Shared.Next(options.Count + 1), card.Back);
        return options.ToArray();
    }

    public static (DateTime Day, int Total, int Correct, int Scored)[] Week(IEnumerable<Attempt> attempts, DateTime today)
    {
        var days = attempts.Where(a => a.Mode != "Exam" || a.Correct.HasValue)
            .ToLookup(a => a.At.ToLocalTime().Date);
        return Enumerable.Range(-6, 7).Select(i =>
        {
            var day = today.Date.AddDays(i);
            var rows = days[day];
            return (day, rows.Count(), rows.Count(a => a.Correct == true), rows.Count(a => a.Correct.HasValue));
        }).ToArray();
    }

    public static Attempt Rate(Card c, int rating, Attempt? last, DateTime now)
    {
        var n = last?.Days ?? 0;
        int days = Math.Min(365, rating switch { 1 => 0, 2 => Math.Max(1, (int)Math.Ceiling(n * 1.2)), 3 => Math.Max(2, n * 2), 4 => Math.Max(4, n * 3), _ => throw new ArgumentOutOfRangeException() });
        return new(c.Id, c.Deck, now, "Recall", null, rating, "", c.Front, c.Back, days == 0 ? now.AddMinutes(10) : now.AddDays(days), days);
    }
    public static (string label, int total, int right) Evidence(IEnumerable<Attempt> history, DateTime now)
    {
        var a = history.Where(x => x.Correct != null && x.At >= now.AddDays(-30)).OrderBy(x => x.At)
            .DistinctBy(x => (x.CardId, x.At.ToLocalTime().Date)).TakeLast(20).ToList();
        int right = a.Count(x => x.Correct == true);
        var label = a.Count < 5 || a.DistinctBy(x => x.CardId).Count() < 3 || a.DistinctBy(x => x.At.ToLocalTime().Date).Count() < 2 ? "Building evidence" :
            right * 5 < a.Count * 3 ? "Needs practice" : right * 5 < a.Count * 4 || a.Where(x => x.Correct == true).DistinctBy(x => x.At.ToLocalTime().Date).Count() < 2 ? "Developing" : "Strong on tested items";
        return (label, a.Count, right);
    }
}
