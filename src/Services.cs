using System.IO;
using System.IO.Compression;
using System.Xml;
using System.Text;
using System.Text.Json;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
namespace Synapse;

public class Store(string folder)
{
    SqliteConnection Open()
    {
        Directory.CreateDirectory(folder);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "library.db"), Pooling = false }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS snapshot(id INTEGER PRIMARY KEY, data TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
        return db;
    }
    public Library Load()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT data FROM snapshot ORDER BY id DESC LIMIT 1";
        if (cmd.ExecuteScalar() is not string data)
        {
            var empty = new Library();
            Save(empty);
            return empty;
        }
        var library = Library.Read(data);
        bool upgrade = library.Version == 1;
        if (upgrade)
        {
            if (library.RemoveExamples())
                File.WriteAllText(Path.Combine(folder, "before-upgrade-" + Library.Id() + ".json"), Export(Library.Read(data)));
            library.Version = 2;
        }
        if (library.ImportPendingCards() || upgrade) Save(library);
        return library;
    }
    public void Save(Library s)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO snapshot(data) VALUES($json);DELETE FROM snapshot WHERE id < (SELECT max(id)-2 FROM snapshot)";
        cmd.Parameters.AddWithValue("$json", JsonSerializer.Serialize(s));
        cmd.ExecuteNonQuery(); tx.Commit();
    }
    public static string Export(Library s)
    {
        var safe = Library.Read(JsonSerializer.Serialize(s)); safe.AI = new();
        return JsonSerializer.Serialize(safe, new JsonSerializerOptions { WriteIndented = true });
    }
}
public static class Documents
{
    public static string Extract(string file, CancellationToken ct)
    {
        if (new FileInfo(file).Length > 25 * 1024 * 1024) throw new Exception("Split files larger than 25 MiB before importing.");
        var b = new StringBuilder();
        void Add(string t)
        {
            ct.ThrowIfCancellationRequested();
            if (b.Length + t.Length > 2_000_000) throw new Exception("Please split this large document into sections.");
            b.AppendLine(t);
        }
        switch (Path.GetExtension(file).ToLowerInvariant())
        {
            case ".pdf":
                using (var pdf = PdfDocument.Open(file))
                {
                    if (pdf.NumberOfPages > 500) throw new Exception("Split PDFs into sections of up to 500 pages.");
                    bool found = false;
                    foreach (var page in pdf.GetPages())
                    {
                        ct.ThrowIfCancellationRequested();
                        string t = ContentOrderTextExtractor.GetText(page);
                        found |= !string.IsNullOrWhiteSpace(t);
                        Add($"[Page {page.Number}]\n" + (string.IsNullOrWhiteSpace(t) ? "[No text • OCR needed]" : t));
                    }
                    if (!found) throw new Exception("No text found. This PDF may be scanned. Paste text or use a searchable copy.");
                }
                break;
            case ".docx":
                using (var zip = ZipFile.OpenRead(file))
                using (var part = (zip.GetEntry("word/document.xml") ?? throw new InvalidDataException()).Open())
                using (var xml = XmlReader.Create(part, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 30000000 }))
                {
                    StringBuilder p = new();
                    while (xml.Read())
                    {
                        ct.ThrowIfCancellationRequested();
                        if (xml.NodeType == XmlNodeType.Text) p.Append(xml.Value);
                        if (xml.NodeType == XmlNodeType.EndElement && xml.LocalName == "p") { Add(p.ToString()); p.Clear(); }
                    }
                }
                break;
            case ".txt": case ".md": foreach (var line in File.ReadLines(file)) Add(line); break;
            default: throw new Exception("Choose TXT, MD, PDF or DOCX.");
        }
        return b.ToString();
    }
    public static IEnumerable<string> Chunks(string text, int max)
    {
        for (int i = 0; i < text.Length;)
        {
            int n = Math.Min(max, text.Length - i);
            if (i + n < text.Length)
            {
                int split = text.LastIndexOfAny(['\n', '.', ' '], i + n - 1, n / 2);
                if (split > i) n = split - i + 1;
                if (char.IsHighSurrogate(text[i + n - 1])) n--;
            }
            yield return text.Substring(i, n); i += n;
        }
    }
}
