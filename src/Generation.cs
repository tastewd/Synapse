using System.Text;
using System.Text.Json;

namespace Synapse;

public record CardRequest(int Count, string Form, string Language, string Difficulty, string Goal);
public record Excerpt(Source Source, string Text);
public record Batch(int Count, string Prompt, Excerpt[] Evidence);

public static class Generation
{
    // Allocate the requested total once across the whole selection. With fewer
    // questions than sources, put several labeled extracts into one request.
    public static IEnumerable<Batch> Plan(Source[] sources, CardRequest request, Profile profile)
    {
        if (sources.Length == 0 || request.Count < 1) throw new ArgumentException("Choose at least one source and one card.");
        if (sources.Any(a => a.Deck != sources[0].Deck)) throw new ArgumentException("Choose sources from one deck.");
        int groups = Math.Min(sources.Length, request.Count);
        string goal = request.Goal[..Math.Min(300, request.Goal.Length)];
        string choices = request.Form switch
        {
            "Multiple choice" => "Include options, an array of four distinct strings including the exact answer.",
            "True or false" => "Include options, an array of two distinct strings including the exact answer.",
            "Flashcard" => "For short answers include options, an array with the exact answer and two plausible wrong choices of the same kind.",
            _ => ""
        };
        string Instruction(int count) =>
            $"Create {count} {request.Difficulty} {request.Form} questions in {request.Language}. Goal: {goal}\n" +
            "Use only the material below. Return a JSON array of objects with plain text fields: question, answer, alternatives (separate by | or leave empty), explanation, quote (at least 5 characters copied exactly from one excerpt). " +
            choices + "\n";
        int budget = profile.Context - profile.Output - 240 - Encoding.UTF8.GetByteCount(Instruction(4));
        for (int i = 0; i < groups; i++)
        {
            int start = i * sources.Length / groups;
            var group = sources[start..((i + 1) * sources.Length / groups)];
            int allocated = request.Count / groups + (i < request.Count % groups ? 1 : 0);
            // The provider uses a conservative UTF-8 byte ceiling. Budget for
            // each label and up to three bytes per UTF-16 code unit.
            int size = Math.Min(7000, (budget / group.Length - 24) / 3);
            if (size < 32) throw new ArgumentException("Choose fewer sources, shorten the objective or increase the context window.");
            var chunks = group.Select(a => Documents.Chunks(a.Body, size)
                .Where(x => !string.IsNullOrWhiteSpace(x)).ToArray()).ToArray();
            if (chunks.Any(c => c.Length == 0)) throw new ArgumentException("One of the selected sources has no text.");
            int jobs = Math.Max((allocated + 3) / 4, Math.Min(allocated, chunks.Max(c => c.Length)));
            for (int j = 0; j < jobs; j++)
            {
                int need = allocated / jobs + (j < allocated % jobs ? 1 : 0);
                var evidence = group.Select((a, k) => new Excerpt(a, chunks[k][(int)((long)j * chunks[k].Length / jobs)])).ToArray();
                string text = string.Join("\n", evidence.Select((e, n) => $"Excerpt {n + 1}:\n{e.Text}"));
                yield return new(need, Instruction(need) + text, evidence);
            }
        }
    }

    static IEnumerable<Card> Parse(string response, Batch batch, CardRequest request, string model)
    {
        var json = response.Trim().Trim('`').Trim();
        if (json.StartsWith("json", StringComparison.OrdinalIgnoreCase)) json = json[4..].TrimStart();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) yield break;
        foreach (var row in doc.RootElement.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object) continue;
            string Get(string k) => row.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()!.Trim() : "";
            string q = Get("question"), answer = Get("answer"), quote = Get("quote"), exp = Get("explanation");
            if (q.Length is < 3 or > 1000 || answer.Length is < 1 or > 2000 || exp.Length is < 1 or > 3000 || quote.Length is < 5 or > 1200) continue;
            var source = batch.Evidence.FirstOrDefault(e => e.Text.Contains(quote, StringComparison.Ordinal))?.Source;
            if (source == null) continue;
            string[]? options = null;
            int length = request.Form switch { "Multiple choice" => 4, "True or false" => 2, "Flashcard" => 3, _ => 0 };
            if (length > 0 && row.TryGetProperty("options", out var o) && o.ValueKind == JsonValueKind.Array && o.GetArrayLength() == length)
            {
                var values = o.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString()!.Trim() : "").ToArray();
                var aliases = Get("alternatives").Split('|').Select(Learning.Key).ToHashSet();
                if (values.All(x => x.Length is > 0 and <= 2000 && (x == answer || !aliases.Contains(Learning.Key(x)))) &&
                    values.DistinctBy(Learning.Key).Count() == length && values.Contains(answer)) options = values;
            }
            if (options == null && request.Form is ("Multiple choice" or "True or false")) continue;
            yield return new(Library.Id(), source.Deck, q, answer, exp, quote, request.Form, request.Language,
                request.Difficulty, model, options, Get("alternatives"), SourceId: source.Id);
        }
    }

    public static async Task<int> Create(Library library, Source[] sources, CardRequest request,
        Func<string, CancellationToken, Task<string>> ask, Func<Task> save, Action<int> progress, CancellationToken ct)
    {
        if (sources.Any(source => source.Deck != library.Current || !library.Sources.Contains(source)))
            throw new ArgumentException("Choose saved sources from the current deck.");
        var profile = library.AI;
        var known = library.Cards.Where(c => c.Deck == library.Current).Select(c => Learning.Key(c.Front)).ToHashSet();
        int made = 0;
        var batches = await Task.Run(() => Plan(sources, request, profile).ToArray(), ct);
        foreach (var batch in batches)
        {
            for (int retry = 0; retry < 2; retry++)
            {
                ct.ThrowIfCancellationRequested();
                progress(made);
                var reply = await ask(batch.Prompt, ct);
                ct.ThrowIfCancellationRequested();
                List<Card> cards;
                try
                {
                    cards = Parse(reply, batch, request, profile.Model).Where(c => known.Add(Learning.Key(c.Front))).Take(batch.Count).ToList();
                }
                catch (JsonException) { continue; }
                if (cards.Count == 0) continue;
                library.Cards.AddRange(cards);
                await save();
                made += cards.Count;
                break;
            }
        }
        return made;
    }
}
