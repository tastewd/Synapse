using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Synapse.Mobile;

public interface IDevice
{
    Task<bool> Confirm(string title, string message, string accept);
    Task<(string Name, string Text)> Import(bool backup, CancellationToken token);
    Task Export(string json, CancellationToken token);
    string? ReadKey(string url);
    void SetKey(string url, string key);
    void Copy(string text);
    void Progress(string text);
    bool ReducedMotion { get; }
}

public sealed partial class MobileSession
{
    readonly IDevice device;
    readonly string folder;
    readonly Store store;
    Library s;
    readonly Dictionary<string, Func<Task>> actions = [];
    Dictionary<string, string> input = [];
    CancellationToken token;
    string? html;
    string status = "", section = "Home";
    bool exit;
    int serial;
    Exam? exam;
    Action? leave;
    static DateTime Now => DateTime.UtcNow;
    Deck D => s.Decks.First(d => d.Id == s.Current);
    List<Card> Cards => s.Cards.Where(c => c.Deck == s.Current && !c.Archived).ToList();
    List<Source> Sources => s.Sources.Where(a => a.Deck == s.Current).Reverse().ToList();
    Dictionary<string, Attempt> Schedule => s.History.Where(x => x.Next != null).GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.Last());

    public MobileSession(IDevice device, string folder)
    {
        this.device = device;
        this.folder = folder;
        store = new(folder);
        s = store.Load();
    }

    static string Asset(string file)
    {
        using var reader = new StreamReader(typeof(MobileSession).Assembly.GetManifestResourceStream(file)!);
        return reader.ReadToEnd();
    }

    public static string Document() => Asset("index.html").Replace("@MARK@", Mark)
        .Replace("@CSS@", Asset("style.css")).Replace("@JS@", Asset("app.js"));
    static readonly string Art = Asset("cards.svg");
    static readonly string Mark = Asset("mark.svg");
    static readonly string[] Pages = ["Home", "Library", "Flashcards", "Study", "AI Tutor", "Examinations", "Analytics", "Settings"];

    // Only actions registered on the currently visible screen are callable.
    public async Task<string> Handle(string id, string payload, CancellationToken ct)
    {
        token = ct;
        html = null;
        status = "";
        exit = false;
        try
        {
            input = JsonSerializer.Deserialize<Dictionary<string, string>>(payload) ?? [];
            if (exam != null && exam.Finished == null)
            {
                if (exam.Deadline <= Now) Submit(exam);
                else
                {
                    if (!exam.Checked.Contains(exam.Index) && input.TryGetValue("response", out var response))
                        exam.Answers[exam.Index] = response;
                    exam.SavedAt = Now;
                    Save();
                }
            }
            if (html == null)
            {
                if (id == "init") Go("Home");
                else if (id == "back") leave?.Invoke();
                else if (id == "draft") status = "Autosaved";
                else if (id == "timeout" && exam != null) ExamView(exam);
                else if (actions.TryGetValue(id, out var handler)) await handler();
            }
        }
        catch (OperationCanceledException) { status = "Cancelled or timed out."; }
        catch (Exception e) { status = e.Message; }
        finally { input.Clear(); }
        return JsonSerializer.Serialize(new { html, status, dark = s.Dark, reduced = s.ReduceMotion || device.ReducedMotion, exit });
    }

    void Save()
    {
        try { store.Save(s); }
        catch
        {
            s = store.Load();
            Go("Home");
            throw new IOException("Save failed. Your previous library was reloaded. Check available storage.");
        }
    }

    string Value(string key, string fallback = "") => input.GetValueOrDefault(key, fallback);
    string Need(string key)
    {
        string v = Value(key).Trim();
        return v.Length != 0 ? v : throw new ArgumentException("Complete the required fields.");
    }
    int Number(string key, int min, int max) =>
        int.TryParse(Value(key), out int n) && n >= min && n <= max ? n : throw new ArgumentException($"Enter a number between {min} and {max}.");
    static string H(string? text) => WebUtility.HtmlEncode(text ?? "");
    static string Count(int n, string unit) => $"{n} {unit}{(n == 1 ? "" : "s")}";
    static string Join(params string[] items) => string.Join(" · ", items.Where(x => x != ""));
    static string Cut(string text, int length) => text.Length > length ? text[..length] + "…" : text;
    static string Icon(string id) => $"<svg class='icon' viewBox='0 0 24 24' aria-hidden='true'><use href='#{id}'/></svg>";
    static string Box(string content, string css = "") => $"<section class='{css}'>{content}</section>";
    static string Head(string text) => $"<h2>{H(text)}</h2>";
    static string Hint(string text) => $"<p class='muted'>{H(text)}</p>";
    static string Reading(string text) => $"<p class='reading'>{H(text)}</p>";
    static string Row(params string[] items) => $"<div class='row'>{string.Concat(items)}</div>";
    static string Grid(params string[] items) => $"<div class='grid'>{string.Concat(items)}</div>";
    static string Bar(int n, int total) => $"<progress value='{Math.Min(n,total)}' max='{Math.Max(1,total)}' aria-label='{n} of {total}'></progress>";
    static string Field(string key, string label, string value = "", int rows = 1, string type = "text", string attrs = "") =>
        $"<label>{H(label)}" + (rows > 1
            ? $"<textarea name='{key}' rows='{rows}' maxlength='2000000' {attrs}>{H(value)}</textarea>"
            : $"<input name='{key}' type='{type}' value='{H(value)}' maxlength='2000000' {attrs}>") + "</label>";
    static string Numeric(string key, string label, int n) => Field(key, label, n.ToString(), attrs:"inputmode='numeric'");
    static string Select(string key, string label, IEnumerable<(string value, string label)> options, string selected, string change = "") =>
        $"<label>{H(label)}<select aria-label='{H(label == "" ? key : label)}' name='{key}' data-change='{change}'>" +
        string.Concat(options.Select(o => $"<option value='{H(o.value)}' {(selected == o.value ? "selected" : "")}>{H(o.label)}</option>")) + "</select></label>";
    static string Pick(string key, string label, IEnumerable<string> options, string selected = "", string change = "") =>
        Select(key, label, options.Select(x => (x, x)), selected, change);

    string Register(Func<Task> action)
    {
        string id = (++serial).ToString();
        actions[id] = action;
        return id;
    }
    string On(Action action) => Register(() => { action(); return Task.CompletedTask; });
    static string Button(string contents, string id, string css = "", string attrs = "") =>
        $"<button type='button' class='{css}' data-act='{id}' {attrs}>{contents}</button>";
    string Btn(string text, Action action, string css = "", string icon = "", string attrs = "") =>
        Button((icon == "" ? "" : Icon(icon)) + H(text), On(action), css, attrs);
    string AsyncBtn(string text, Func<Task> action, string css = "", string icon = "", string attrs = "") =>
        Button((icon == "" ? "" : Icon(icon)) + H(text), Register(action), css, attrs);
    string Link(string text, string page, string css = "", string icon = "") => Btn(text, () => Go(page), css, icon);

    void Go(string page, bool list = false)
    {
        section = page;
        if (s.ActiveDecks().Count == 0 && page != "Settings") { Empty(); return; }
        switch (page)
        {
            case "Home": Home(); break;
            case "Library": LibraryPage(); break;
            case "Flashcards": Flashcards(); break;
            case "Study": Study(); break;
            case "AI Tutor": Tutor(); break;
            case "Examinations":
                if (!list && s.PendingExams().FirstOrDefault() is Exam latest) Resume(latest);
                else Exams();
                break;
            case "Analytics": Analytics(); break;
            case "Settings": Settings(); break;
        }
    }

    void Page(string title, Func<string> build, Action? back = null, bool picker = true, Exam? current = null)
    {
        actions.Clear();
        exam = current;
        leave = back ?? (() => { if (section == "Home") exit = true; else Go("Home"); });
        var decks = s.ActiveDecks();
        var nav = new StringBuilder();
        for (int i = 0; i < Pages.Length; i++)
        {
            string name = Pages[i];
            if (i == 3) nav.Append("<hr>");
            if (i == 7) nav.Append("<div class='grow'></div>");
            nav.Append(Link(name, name, section == name ? "selected" : "", "i"+i));
        }
        string brand = $"<div class='brand'>{Mark}Synapse</div>";
        string connection = s.AI.Enabled ? "AI configured" : "Local library";
        string choose = picker && decks.Count > 0 && current == null && section != "Settings"
            ? Select("Current deck", "", decks.Select(d => (d.Id, d.Name)), s.Current, On(() =>
            {
                s.Current = Value("Current deck");
                s.ActiveDecks();
                Save();
                Go(section, true);
            })) : "";
        string body = build();
        html = $"""
            <header><button type="button" id="menu" aria-label="Navigation">{Icon("menuIcon")}</button>{brand}
            {Button(Icon("i7"), On(() => Go("Settings")), "", "aria-label='Settings'")}</header>
            <div id="shade"></div>
            <nav>{brand}{nav}<div class="connection {(s.AI.Enabled ? "online" : "")}">{connection}</div></nav>
            <main><div class="top"><h1>{H(title)}</h1>{choose}</div>
            <div class="body">{body}</div></main>
            """;
    }

    // Limit Markdown to text and formatting. Imported links, images and HTML cannot load content.
    static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();
    static string Rich(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var b = new StringBuilder("<div class='rich'>");
        void Inline(ContainerInline items, int depth)
        {
            if (depth > 32) return;
            foreach (var node in items)
            {
                switch (node)
                {
                    case LiteralInline t: b.Append(H(t.Content.ToString())); break;
                    case LineBreakInline: b.Append("<br>"); break;
                    case AutolinkInline l: b.Append(H(l.Url)); break;
                    case HtmlEntityInline e: b.Append(H(e.Transcoded.ToString())); break;
                    case CodeInline c: b.Append("<code>").Append(H(c.Content)).Append("</code>"); break;
                    case ContainerInline sub:
                        string tag = sub switch { EmphasisInline { DelimiterCount: 2 } => "strong", EmphasisInline => "em", _ => "span" };
                        b.Append($"<{tag}>"); Inline(sub, depth + 1); b.Append($"</{tag}>");
                        break;
                }
            }
        }
        void Blocks(ContainerBlock blocks, int depth)
        {
            if (depth > 32) return;
            foreach (var item in blocks)
            {
                string tag = item switch { ListBlock { IsOrdered:true } => "ol", ListBlock => "ul", ListItemBlock => "li",
                    HeadingBlock => "h3", CodeBlock => "pre", ContainerBlock => "div", _ => "p" };
                b.Append($"<{tag}>");
                if (item is ContainerBlock sub) Blocks(sub, depth + 1);
                else if (item is LeafBlock leaf)
                {
                    if (leaf.Inline != null) Inline(leaf.Inline, 0);
                    else b.Append(H(leaf.Lines.ToString()));
                }
                b.Append($"</{tag}>");
            }
        }
        Blocks(Markdown.Parse(text, Pipeline), 0);
        return b.Append("</div>").ToString();
    }
}
