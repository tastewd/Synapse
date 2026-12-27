using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Synapse;

public record Deck(string Name, string Subject, string Topic, string Id, bool Archived = false);
public record Source(string Id, string Deck, string Title, string Body);
public record Card(string Id, string Deck, string Front, string Back, string Explanation = "", string Reference = "", string Form = "Recall", string Language = "English", string Difficulty = "Standard", string Origin = "Manual", string[]? Options = null, string Alternatives = "", string Tags = "", string SourceId = "", bool Archived = false);
public record Attempt(string CardId, string Deck, DateTime At, string Mode, bool? Correct, int Rating, string Answer, string Prompt, string Expected, DateTime? Next = null, int Days = 0);
public record Message(string Deck, string Question, string Reply, string Citation);
public record Profile(string Url = "", string Model = "", int Context = 8192, int Output = 1400, double Temperature = .3, int Timeout = 180, bool Enabled = false, bool Stream = false);
public class Exam
{
    public string Deck { get; set; } = "";
    public List<Card> Items { get; set; } = [];
    public Dictionary<int, string> Answers { get; set; } = [];
    public HashSet<int> Checked { get; set; } = [];
    public HashSet<int> Flags { get; set; } = [];
    public DateTime? Deadline { get; set; }
    public DateTime? Finished { get; set; }
    public bool Immediate { get; set; }
    public int Index { get; set; }
    public int Score => Items.Where((q, i) => Learning.Match(q, Answers.GetValueOrDefault(i, ""))).Count();
}
public class Library
{
    public int Version { get; set; } = 1;
    public List<Deck> Decks { get; set; } = [];
    public List<Card> Cards { get; set; } = [];
    public List<Card> Drafts { get; set; } = [];
    public List<Source> Sources { get; set; } = [];
    public List<Attempt> History { get; set; } = [];
    public List<Message> Chat { get; set; } = [];
    public List<Exam> Exams { get; set; } = [];
    public Profile AI { get; set; } = new();
    public int Goal { get; set; } = 10;
    public int NewLimit { get; set; } = 10;
    public bool Dark { get; set; }
    public string Current { get; set; } = "";
    public string Language { get; set; } = "English";
    public static string Id() => Guid.NewGuid().ToString("N");
    public static Library Seed()
    {
        var s = new Library();
        void Add(string name, string subject, string topic, string rows)
        {
            var d = new Deck(name, subject, topic, Id());
            s.Decks.Add(d);
            foreach (var row in rows.Split(';'))
            {
                var fields = row.Split('|');
                s.Cards.Add(new(Id(), d.Id, fields[0], fields[1], fields[2], Origin: "Starter"));
            }
        }
        Add("Life in a leaf", "Science", "Biology / Photosynthesis", "What gas enters leaves for photosynthesis?|Carbon dioxide|Carbon dioxide supplies the carbon used to make sugars.;Which organelle carries out photosynthesis?|Chloroplast|Chloroplasts contain the pigments that absorb light.;Which green pigment absorbs light in leaves?|Chlorophyll|Chlorophyll absorbs much of the red and blue light.;What gas is released when water splits in photosynthesis?|Oxygen|The oxygen released comes from water.");
        Add("Speed & motion", "Science", "Physics", "What measures distance traveled per unit time?|Speed|Average speed is total distance divided by elapsed time.;What describes a change in position with direction?|Displacement|Only the start and end positions determine displacement.;What is the SI unit of distance?|Meter|One kilometer contains 1000 meters.;What measures the rate of change of velocity?|Acceleration|A change in direction also changes velocity.");
        Add("Mga bahagi ng pananalita", "Filipino", "Wika", "Ano ang tawag sa salitang nagsasaad ng kilos?|Pandiwa|Halimbawa ang tumakbo.;Anong salita ang pamalit sa pangngalan?|Panghalip|Halimbawa ang siya.;Ano ang tawag sa ngalan ng tao, bagay, hayop o lugar?|Pangngalan|Halimbawa ang aklat.;Ano ang tawag sa salitang naglalarawan sa pangngalan?|Pang-uri|Halimbawa ang maganda.");
        s.Cards = s.Cards.Select(c => c with
        {
            Options = s.Cards.Where(x => x.Deck == c.Deck).Select(x => x.Back).ToArray(),
            Language = c.Deck == s.Decks[2].Id ? "Filipino" : "English"
        }).ToList();
        s.Current = s.Decks[0].Id;
        return s;
    }
    public static Library Read(string json)
    {
        var s = JsonSerializer.Deserialize<Library>(json) ?? throw new InvalidDataException();
        if (s.Version != 1 || s.Decks.Select(d => d.Id).Distinct().Count() != s.Decks.Count ||
           s.Cards.Concat(s.Drafts).Any(c => !s.Decks.Any(d => d.Id == c.Deck) || string.IsNullOrWhiteSpace(c.Front) || string.IsNullOrWhiteSpace(c.Back)) ||
           s.Exams.Any(e => e.Items.Count == 0 || e.Index < 0 || e.Index >= e.Items.Count)) throw new InvalidDataException("Unsupported or damaged library");
        return s;
    }
}
public static class Learning
{
    public static string Key(string s) => Regex.Replace(s.Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ").ToUpperInvariant();
    public static bool Match(Card c, string input) => Key(input) != "" && c.Alternatives.Split('|').Append(c.Back).Any(x => Key(x) == Key(input));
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
