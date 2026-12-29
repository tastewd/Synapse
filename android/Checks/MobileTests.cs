using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Synapse;
using Synapse.Mobile;
using Xunit;

public sealed class MobileTests : IDisposable, IDevice
{
    readonly DirectoryInfo temporary = Directory.CreateTempSubdirectory("synapse-android-");
    MobileSession app = null!;
    Store Store => new(temporary.FullName);
    string html = "", backup = "", status = "";
    bool approve = true;
    public bool ReducedMotion => true;
    public Task<bool> Confirm(string title, string message, string accept) => Task.FromResult(approve);
    void IDevice.Progress(string text) { }
    void IDevice.Copy(string text) { }
    void IDevice.SetKey(string url, string key) => throw new InvalidOperationException();
    public string? ReadKey(string url) => null;
    public Task<(string,string)> Import(bool json, CancellationToken token) => Task.FromResult(json ? ("save.json",backup) : ("notes.md","Sample notes"));
    Task IDevice.Export(string json, CancellationToken token) { backup = json; return Task.CompletedTask; }
    public void Dispose() => temporary.Delete(true);

    async Task Open()
    {
        app = new MobileSession(this,temporary.FullName);
        await Send("init");
    }
    async Task Send(string action, object? data = null)
    {
        using var result = JsonDocument.Parse(await app.Handle(action,JsonSerializer.Serialize(data ?? new {}),default));
        html = result.RootElement.GetProperty("html").GetString() ?? html;
        status = result.RootElement.GetProperty("status").GetString()!;
    }
    Task Click(string label, object? data = null)
    {
        foreach (Match button in Regex.Matches(html,@"<button[^>]*data-act='(\d+)'[^>]*>(.*?)</button>", RegexOptions.Singleline))
            if (WebUtility.HtmlDecode(Regex.Replace(button.Groups[2].Value, "<[^>]+>", "")) == label)
                return Send(button.Groups[1].Value,data);
        throw new Exception($"Missing button {label}. Status was {status}.");
    }

    [Fact]
    public async Task ManualCardsAndNotesUseSameWindowsStore()
    {
        Assert.DoesNotContain("@JS@", MobileSession.Document());
        await Open();
        await Click("Create deck");
        await Click("Create deck",new {name="Biology"});
        await Click("Import document");
        Assert.Contains("Sample notes",html);
        await Click("Save text",new {title="notes.md",body="Sample notes"});
        await Click("Manual card");
        await Click("Save card",new {front="Organelle?",back="Nucleus",alt="Noyau",hint="DNA"});
        await Click("Study this deck");
        Assert.Contains("DNA",html);
        await Click("Check",new {answer=" noyau "});
        Assert.Contains("Correct",html);
        await Click("See results");
        Assert.Contains("Session complete",html);
        var library = Store.Load();
        Assert.Equal("Sample notes",Assert.Single(library.Sources).Body);
        Assert.True(Assert.Single(library.History).Correct);
        await Click("Analytics");
        Assert.Contains("1 / 1", html);
    }

    [Fact]
    public async Task StarterDeckPreviewCanBeSavedAndSelfRated()
    {
        await Open();
        await Click("Starter decks");
        await Click("Languages");
        await Click("Create & study",new {name="Everyday words"});
        Assert.Equal(10,Store.Load().Cards.Count);
        Assert.Contains("class='choice'",html);
        await Click("Reveal");
        await Click("1   Practice again");
        Assert.Contains("Card 2 of 10", html);
        var attempt = Assert.Single(Store.Load().History);
        Assert.Null(attempt.Correct);
        Assert.Equal(1,attempt.Rating);
        Assert.True(attempt.Next > DateTime.UtcNow);
    }

    [Fact]
    public async Task AutosavedExamSurvivesRestartAndMissingCards()
    {
        await Open();
        await Click("Starter decks");
        await Click("Create & study", new {name="Math"});
        await Click("Examinations");
        await Click("Start exam",new {questions="2",minutes="0",feedback="Immediate",level="Any"});
        string answer = Store.Load().Exams[0].Items[0].Back;
        await Click("Check",new {response=answer});
        Assert.Contains("readonly",html);
        await Click("Next",new {response="ignored"});
        await Send("draft",new {response="unfinished"});
        var lib = Store.Load();
        lib.Cards.Clear();
        Store.Save(lib);
        await Open();
        await Click("Resume practice exam");
        Assert.Contains("Question 2 of 2", html);
        Assert.Contains("unfinished",html);
        await Click("Submit",new {response=""});
        Assert.Contains("Result · 1 / 2",WebUtility.HtmlDecode(html));
        var saved = Store.Load();
        Assert.True(saved.History[0].Correct);
        Assert.Null(saved.History[1].Correct);
        Assert.NotNull(saved.Exams[0].Finished);
        await Click("Practice missed questions");
        Assert.Contains("Card 1 of 1",html);
    }

    [Fact]
    public async Task ExpiredExamRejectsLateEditsAndSubmitsOnlyOnce()
    {
        var lib = Store.Load();
        var starter = StarterDeck.MathPractice(StarterDeck.MathTopics[0], Random.Shared);
        lib.SaveDeck(starter.Deck, starter.Cards);
        lib.Exams.Add(new Exam { Deck=lib.Current, Deadline=DateTime.UtcNow.AddSeconds(-1), Items=[starter.Cards[0]] });
        Store.Save(lib);
        await Open();
        await Click("Examinations");
        Assert.Contains("Result · 0 / 1",WebUtility.HtmlDecode(html));
        await Send("timeout",new {response="late"});
        Assert.Null(Assert.Single(Store.Load().History).Correct);
    }

    [Fact]
    public async Task RestoringWindowsBackupNeedsConfirmationAndCreatesRecovery()
    {
        var lib = Store.Load();
        lib.SaveDeck(new Deck("Current","","","d"));
        lib.AI = new Profile("https://example.invalid/v1","secretModel",Enabled:true);
        Store.Save(lib);
        await Open();
        await Click("Settings");
        await Click("Export JSON backup");
        Assert.DoesNotContain("secretModel",backup);
        Assert.False(Library.Read(backup).AI.Enabled);
        var incoming = new Library { Decks = [new Deck("Transfer","","","new")], Current = "new", AI = lib.AI };
        backup = JsonSerializer.Serialize(incoming);
        approve=false;
        await Click("Restore backup");
        Assert.Equal("d",Store.Load().Current);
        approve=true;
        await Click("Restore backup");
        Assert.False(Store.Load().AI.Enabled);
        Assert.Equal("new",Store.Load().Current);
        await Click("Settings");
        await Click("Recover previous library");
        Assert.Equal("d",Store.Load().Current);
        await Click("Settings");
        backup = "{broken";
        await Click("Restore backup");
        Assert.Contains("damaged",status);
        Assert.Equal("d",Store.Load().Current);
        backup = "{}";
        await Click("Restore backup");
        Assert.Contains("damaged",status);
        Assert.Equal("d",Store.Load().Current);
    }

    [Fact]
    public async Task TestModelUsesSavedLoopbackProfileAndDoesNotExportIt()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var server = new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);
        server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;
        await Open();
        await Click("Settings");
        await Click("Enable & save", new { url=$"http://127.0.0.1:{port}/v1", model="local-test", context="8192",
            output="1400", timeout="8", temperature="0.3", transport="Standard" });
        Assert.True(Store.Load().AI.Enabled);
        var request = Click("Test saved model");
        using var client = await server.AcceptTcpClientAsync(timeout.Token);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream);
        Assert.StartsWith("POST /v1/chat/completions ",await reader.ReadLineAsync(timeout.Token));
        while (await reader.ReadLineAsync(timeout.Token) is {Length:>0}) { }
        const string body = """{"choices":[{"message":{"content":"OK"}}]}""";
        byte[] response = System.Text.Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}");
        await stream.WriteAsync(response,timeout.Token);
        await request;
        Assert.Equal("Generation succeeded.",status);
        await Click("Export JSON backup");
        Assert.DoesNotContain("local-test",backup);
    }

    [Fact]
    public async Task TutorSourcesAndNotesAreInert()
    {
        const string markup = "</textarea><script>alert(1)</script>";
        var lib = Store.Load();
        lib.SaveDeck(new Deck(markup,"","","d"));
        lib.Sources.Add(new Source("a","d",markup,markup));
        lib.Chat.Add(new Message("d",markup,markup+" **bold** [link](https://example.invalid) ![image](x)",markup,"thread","a"));
        Store.Save(lib);
        await Open();
        Assert.DoesNotContain("<script>",html);
        await Click("AI Tutor");
        Assert.DoesNotContain("<script>",html);
        Assert.DoesNotContain("<img",html);
        Assert.DoesNotContain("href='https",html);
        Assert.Contains("<strong>bold</strong>",html);
        await Click("Save as note");
        Assert.DoesNotContain("<script>",html);
        await Click("Settings");
        await Click("Third-party notices");
        Assert.Contains("PdfPig",html);
    }
}
