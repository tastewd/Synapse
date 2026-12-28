using System.Text;

namespace Synapse;

public static class TutorContext
{
    // Keep whole turns, newest first when budgeting. The wire order is chronological.
    public static Message[] Recent(IEnumerable<Message> history, string deck, string thread, string sourceId, int bytes)
    {
        // Pre-chat history consists of independent questions, never context for a new request.
        if (string.IsNullOrEmpty(thread)) return [];
        List<Message> selected = [];
        foreach (var m in history.Reverse().Where(m => m.Deck == deck && m.Thread == thread).Take(8))
        {
            if (m.SourceId != sourceId || (sourceId == "" && m.Citation != "")) break;
            bytes -= Encoding.UTF8.GetByteCount(m.Question) + Encoding.UTF8.GetByteCount(m.Reply) + 64;
            if (bytes < 0) break;
            selected.Add(m);
        }
        selected.Reverse();
        return selected.ToArray();
    }

    public static (string Prompt, string Citation, Message[] Recent) Build(Library library, Deck deck,
        string thread, Source? source, string question, string approach, string level)
    {
        if (source != null && source.Deck != deck.Id) throw new ArgumentException("Choose a source from this deck.");
        string topic = string.Join(" / ", new[] { deck.Name, deck.Subject, deck.Topic }.Where(t => t.Length > 0));
        string prompt = $"Tutor the student in {library.Language}. Deck: {topic}. Level: {level}. {approach}.\n" +
            (source == null ? "Use general knowledge. You have not been given the deck contents."
                : "Use the supplied excerpt as evidence. If it is insufficient, say what is missing.") +
            $"\nStudent question: {question}";
        int available = library.AI.Context - library.AI.Output - 240 - Encoding.UTF8.GetByteCount(prompt);
        if (available < (source == null ? 0 : 180))
            throw new ArgumentException("Shorten your message or increase the context window in Settings.");
        var recent = Recent(library.Chat, deck.Id, thread, source?.Id ?? "", source == null ? available : available / 2);
        if (source == null) return (prompt, "", recent);
        int size = Math.Min(6000, (available / 2 - 20) / 3);
        var terms = (question + " " + recent.LastOrDefault()?.Question).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 4).Distinct(StringComparer.OrdinalIgnoreCase).Take(14).ToArray();
        string excerpt = Documents.Chunks(source.Body, size)
            .MaxBy(x => terms.Count(t => x.Contains(t, StringComparison.OrdinalIgnoreCase))) ?? "";
        return (prompt + "\nExcerpt:\n" + excerpt, source.Title + "\n" + excerpt, recent);
    }
}
