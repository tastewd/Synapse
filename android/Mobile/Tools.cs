using System.Globalization;

namespace Synapse.Mobile;

public sealed partial class MobileSession
{
    Task<string> Ask(string? prompt, Message[]? recent = null) => ChatClient.Request(s.AI, prompt, token, recent,
        u => device.Confirm("Remote AI", $"Send this request, recent conversation context and selected text to {u.Host}? Provider fees and data retention may apply.", "Send"),
        device.ReadKey);

    void Generate() => Page("Make cards", () =>
    {
        var sources = Sources;
        string selection = $"<div class='between'><h2 id='sourceCount'>Sources · {sources.Count}</h2>" +
            "<button type='button' id='toggleAll'>Clear all</button></div><div id='sources'>" +
            string.Concat(sources.Select((a,i) => $"<label><input type='checkbox' name='src{i}' checked>{H(a.Title)}</label>")) + "</div>";
        return Box(selection) +
            Box(Hint("Only selected text and instructions go to your AI. Cards are saved directly to this deck. AI can make mistakes.") +
                Grid(Numeric("count", "Total cards", 5),
                    Pick("form","Question type",["Flashcard","Definition","Fill in the blank","True or false","Pick an answer","Concept explanation","Comparison","Application"]),
                    Pick("difficulty","Difficulty",["Standard","Easy","Challenging"]),
                    Pick("lang","Language",StarterDeck.StudyLanguages,s.Language)) +
                Field("goal", "Learning objective (optional)", D.Topic) +
                Row(AsyncBtn("Generate cards", async () =>
                {
                    if (!s.AI.Enabled) throw new Exception("Enable an AI connection in Settings to generate cards.");
                    var selected = sources.Where((_,i) => Value($"src{i}") == "on").ToArray();
                    var request = new CardRequest(Number("count",1,1000), Value("form") == "Pick an answer" ? "Multiple choice" : Value("form"),
                        Value("lang"), Value("difficulty"), Value("goal"));
                    int made = await Generation.Create(s, selected, request, (prompt, _) => Ask(prompt),
                        () => { Save(); return Task.CompletedTask; },
                        n => device.Progress($"Generating cards · {n} of {request.Count} saved"), token);
                    if (made > 0) Go("Flashcards");
                    status = $"{made} of {request.Count} cards saved." + (made < request.Count ? " Try a different source or objective." : "");
                }, "primary", attrs:"id='generate'"), Btn("Cancel", Previous)));
    }, Previous, false);

    void Tutor(string? thread = null, string style = "Answer naturally", string level = "Secondary school") => Page("AI Tutor", () =>
    {
        var chats = s.Chat.Where(m => m.Deck == D.Id).Reverse().GroupBy(m => m.Thread).ToList();
        thread ??= chats.FirstOrDefault()?.Key is { Length: > 0 } latest ? latest : Library.Id();
        var turns = s.Chat.Where(m => m.Deck == D.Id && m.Thread == thread).ToList();
        var choices = chats.Select(c => (c.Key, c.Key == "" ? "Earlier conversations" : Cut(c.Last().Question.ReplaceLineEndings(" "), 45))).ToList();
        if (turns.Count == 0) choices.Insert(0,(thread,"Chat history"));
        string history = chats.Count == 0 ? "" : "<div class='inline'>" +
            Select("Chat history", "", choices, thread, On(() => Tutor(Value("Chat history")))) +
            Btn("New chat", () => Tutor(Library.Id()), "", "plus") + "</div>";
        string messages = string.Concat(turns.Select(turn =>
            $"<p class='bubble'>{H(turn.Question)}</p><b class='accent'>Synapse</b>" + Rich(turn.Reply) +
            (turn.Citation == "" ? "" : $"<details><summary>Source</summary><p class='muted'>{H(turn.Citation)}</p></details>") +
            "<div class='row replies'>" +
            Btn("Copy", () => { device.Copy(turn.Reply); status = "Copied."; }) +
            Btn("Save as note", () => Note(null, turn.Question, turn.Reply + "\n" + turn.Citation)) +
            Btn("Make card", () => CardEditor(new(Library.Id(), s.Current, turn.Question, turn.Reply, Reference:turn.Citation, Origin:"AI Tutor"), true)) +
            AsyncBtn("Remove", async () =>
            {
                if (!await device.Confirm("Remove this exchange?", "Remove your question and the tutor’s reply?", "Remove")) return;
                s.Chat.RemoveAt(s.Chat.FindIndex(m => ReferenceEquals(m,turn)));
                Save(); Tutor(thread,style,level);
            }) + "</div>"));
        string welcome = turns.Count == 0 ? $"<div class='welcome'>{Mark}{Reading("What are you curious about?")}</div>" : "";
        var sources = Sources;
        string composer = thread == "" ? Hint("These questions were asked separately. Choose New chat to start a conversation.") :
            Box(Field("question","", "", 2, attrs:$"aria-label='Message AI Tutor' placeholder='Ask about {H(D.Name)}…' {(s.AI.Enabled ? "" : "readonly")}") +
                "<div id='teaching' hidden>" + Grid(
                    Pick("style","Teaching style",["Answer naturally","Give me a hint","Explain simply","Ask guiding questions","Give an example","Compare ideas","Explain a mistake","Summarize","Create practice"],style),
                    Field("level","Level",level)) + "</div><div class='inline'>" +
                Select("Tutor source","", sources.Select(src => (src.Id,src.Title)).Prepend(("","General knowledge")), turns.LastOrDefault()?.SourceId ?? "") +
                $"<button type='button' data-toggle='teaching' aria-label='Teaching options' class='plain'>{Icon("tune")}</button>" +
                Button(Icon("send"), Register(async () =>
                {
                    string q = Need("question");
                    var source = sources.Find(a => a.Id == Value("Tutor source"));
                    var context = TutorContext.Build(s,D,thread,source,q,Value("style"),Value("level"));
                    var answer = await Ask(context.Prompt, context.Recent);
                    token.ThrowIfCancellationRequested();
                    s.Chat.Add(new(D.Id,q,answer,context.Citation,thread,source?.Id ?? ""));
                    Save(); Tutor(thread, Value("style"),Value("level"));
                }), "primary", $"aria-label='Send' data-enter {(s.AI.Enabled ? "" : "disabled")}") + "</div>", "composer") +
            (s.AI.Enabled ? Hint("Enter to send · Shift + Enter for a new line · AI can make mistakes") :
                Link("Connect your AI in Settings","Settings","wide"));
        return $"<div class='chat'>{history}<div id='feed'>{messages}{welcome}</div>{composer}</div>";
    });

    void Settings() => Page("Settings", () =>
    {
        string preferences = Box(Head("Study preferences") +
            Grid(Pick("theme","Theme",["Light","Dark"],s.Dark ? "Dark" : "Light"),
                Pick("language","AI study language",StarterDeck.StudyLanguages,s.Language),
                Numeric("goal","Daily activity goal",s.Goal),
                Pick("motion","Motion",["Follow Android","Reduced"], s.ReduceMotion ? "Reduced" : "Follow Android")) +
            Btn("Save preferences", () =>
            {
                s.Goal = Number("goal",1,10000);
                s.Dark = Value("theme") == "Dark";
                s.Language = Value("language");
                s.ReduceMotion = Value("motion") == "Reduced";
                Save(); Settings();
                status = "Preferences saved.";
            }, "primary"));

        var a = s.AI;
        string ai = Box(Head("OpenAI-compatible server") +
            Hint("Start your model separately. Use its API base including /v1. Localhost means this phone. Local servers may forward requests.") +
            Field("url","Base URL", a.Url, attrs:"inputmode='url' autocapitalize='none'") +
            Field("model","Model ID",a.Model, attrs:"autocapitalize='none'") +
            Field("key","Optional key · blank keeps the saved key for this URL", type:"password",attrs:"autocomplete='off'") +
            Grid(Numeric("context","Context window",a.Context),Numeric("output","Output tokens",a.Output),
                Numeric("timeout","Timeout in seconds",a.Timeout),Field("temperature","Temperature",a.Temperature.ToString(CultureInfo.InvariantCulture),attrs:"inputmode='decimal'")) +
            Pick("transport","Transport · use SSE only on supported servers",["Standard","SSE stream"],a.Stream ? "SSE stream" : "Standard") +
            Row(Btn("Enable & save", () =>
            {
                string url = Need("url"); ChatClient.Base(url);
                int n = Number("context",2048,2000000);
                if (!double.TryParse(Value("temperature").Replace(',','.'), NumberStyles.Float,CultureInfo.InvariantCulture,out double t) || !double.IsFinite(t) || t is <0 or >2)
                    throw new Exception("Temperature must be 0–2.");
                var profile = new Profile(url,Value("model").Trim(),n,Number("output",128,n-1024),t,Number("timeout",5,1800),true,Value("transport") == "SSE stream");
                if (Value("key") != "") device.SetKey(url,Value("key"));
                s.AI = profile; Save(); Settings(); status = "AI configuration saved.";
            }, "primary"),
            AsyncBtn("List saved endpoint models", async () => status = await Ask(null)),
            AsyncBtn("Test saved model", async () => { await Ask("Reply with OK"); status = "Generation succeeded."; }),
            Btn("Disable AI", () => { s.AI = a with { Enabled = false }; Save(); Settings(); status = "AI disabled."; }),
            Btn("Forget key", () => { device.SetKey(Need("url"),""); status = "Key removed."; })));

        int decks = s.Decks.Count(d => d.Archived), cards = s.Cards.Count(c => c.Archived);
        string hidden = decks+cards == 0 ? "" : Box(Head("Hidden in an earlier version") + Hint($"{Count(decks,"deck")} and {Count(cards,"card")} are still hidden.") +
            Btn("Recover hidden items", () =>
            {
                s.Decks = s.Decks.Select(d => d with { Archived = false }).ToList();
                s.Cards = s.Cards.Select(c => c with { Archived = false }).ToList();
                Save(); Go("Library");
            }));
        string data = Box(Head("Library data") + Hint("Stored in this app on your device. Library data and JSON backups are unencrypted. Backups include tutor history and exclude AI settings and keys.") +
            Row(AsyncBtn("Export JSON backup", async () => { await device.Export(Store.Export(s), token); status = "Backup exported."; }),
                AsyncBtn("Restore backup", async () => await Restore((await device.Import(true,token)).Text)),
                File.Exists(Recovery) ? AsyncBtn("Recover previous library", async () => await Restore(await File.ReadAllTextAsync(Recovery,token))) : ""));
        return preferences + ai + hidden + data + Box(Head("Synapse for Android") + Hint("Version 0.5.0") +
            Btn("Third-party notices", () => Page("Third-party notices", () => Box(
                string.Concat(new[] {"Components","Dotnet","SQLite","Markdig","Apache-2.0"}.Select(name =>
                    $"<details><summary>{name}</summary><pre>{H(Asset(name+".txt"))}</pre></details>"))) +
                Btn("Back", Settings), Settings)));
    });

    string Recovery => Path.Combine(folder, "before-restore.json");
    async Task Restore(string json)
    {
        Library restored;
        try
        {
            using var parsed = System.Text.Json.JsonDocument.Parse(json);
            if (!parsed.RootElement.TryGetProperty("Decks", out _) || !parsed.RootElement.TryGetProperty("Cards", out _))
                throw new InvalidDataException();
            restored = Library.Read(json);
            restored.AI = new();
            restored.Version = 2;
            restored.ImportPendingCards();
            if (restored.Goal < 1 || restored.History.Any(x => x.Rating is < 0 or > 4) ||
                restored.Decks.Any(d => string.IsNullOrWhiteSpace(d.Name) || string.IsNullOrWhiteSpace(d.Id)) ||
                restored.Cards.Any(c => c.Alternatives == null || c.Tags == null || c.Id == null) ||
                restored.Sources.Any(a => a.Body == null || a.Title == null) ||
                restored.Chat.Any(m => m.Question == null || m.Reply == null || m.Citation == null) ||
                restored.Exams.Any(e => e.Answers == null || e.Checked == null ||
                    e.Items.Any(c => c.Front == null || c.Back == null || c.Alternatives == null))) throw new InvalidDataException();
            restored.ActiveDecks();
        }
        catch (Exception e) when (e is not OutOfMemoryException) { throw new InvalidDataException("Unsupported or damaged Synapse backup."); }
        if (!await device.Confirm("Restore backup?", $"Replace this library with {Count(restored.Cards.Count,"card")}? A recovery copy of the current library will be saved on this device.", "Restore")) return;
        await File.WriteAllTextAsync(Recovery+".tmp", Store.Export(s), token);
        File.Move(Recovery+".tmp",Recovery,true);
        s = restored; Save(); Go("Home"); status = "Library restored.";
    }
}
