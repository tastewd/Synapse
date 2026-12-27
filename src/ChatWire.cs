using System.IO;
using System.Text;
using System.Text.Json;

namespace Synapse;

public static class ChatWire
{
    // Parse bounded SSE frames, never show partial JSON or reasoning deltas.
    public static async Task<string> ReadEvents(Stream stream, CancellationToken token)
    {
        var result = new StringBuilder();
        using var input = new StreamReader(stream, Encoding.UTF8, false, 4096, true);
        int count = 0;
        bool done = false;
        char[] buffer = new char[4096];
        var line = new StringBuilder();
        while (!done)
        {
            int n = await input.ReadAsync(buffer, token).ConfigureAwait(false);
            if (n == 0) break;
            if ((count += n) > 2_097_152) throw new InvalidDataException("Response too large.");
            for (int i = 0; i < n; i++)
            {
                if (buffer[i] != '\n') { line.Append(buffer[i]); continue; }
                string value = line.ToString().Trim();
                line.Clear();
                if (!value.StartsWith("data:", StringComparison.Ordinal)) continue;
                value = value[5..].Trim();
                if (value == "[DONE]") { done = true; break; }
                using var message = JsonDocument.Parse(value);
                var choices = message.RootElement.GetProperty("choices");
                if (choices.GetArrayLength() == 0) continue;
                var delta = choices[0].GetProperty("delta");
                if (delta.TryGetProperty("content", out var text)) result.Append(text.GetString());
                if (result.Length > 100000) throw new InvalidDataException("Answer too long.");
            }
        }
        if (!done || result.ToString().Trim().Length == 0)
            throw new InvalidDataException("Incomplete stream. Switch to a standard response in Settings.");
        return result.ToString().Trim();
    }
}
