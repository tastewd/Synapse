namespace Synapse.Mobile;

public sealed partial class MobileSession
{
    string NewDeck(string title = "New deck", string style = "") => Btn(title, () => DeckEditor(null), style, "plus");
    string NewCard(string title = "New card", string style = "") => Btn(title, () => CardEditor(null), style, "plus");
    string Starters() => Btn("Starter decks", () => Starter(), "", "i1");
    void Previous() => Go(section, true);

    void Empty() => Page(section, () =>
        Box(Art + Reading(s.Decks.Count == 0 ? "Create your first deck" : "No active decks") +
            Hint("Write your own cards or try a math or language deck.") +
            Row(NewDeck("Create deck", "primary"), Starters()), "empty") +
        (s.Decks.Count == 0 ? Hint("0 decks") : Link("Recover hidden items in Settings", "Settings")));

    void Home() => Page("Home", () =>
    {
        var cards = Cards;
        var decks = s.ActiveDecks();
        int today = Learning.Week(s.History, DateTime.Today)[^1].Total;
        string actions = Row(cards.Count == 0 ? NewCard("Add a card", "primary") : Link("Study now", "Study", "primary", "i3"),
            Link("Materials", "Library"));
        string hero = Box(Art + $"<small>{(cards.Count == 0 ? "GET STARTED" : "CONTINUE STUDYING")}</small>" +
            Reading(D.Name) + Hint(Join(D.Subject, D.Topic, Count(cards.Count,"card"))) + actions, "hero");
        string goal = Box($"<div class='between'><strong>Daily goal</strong><b class='accent'>{today} / {s.Goal}</b></div>" +
            Bar(today, s.Goal) + (s.PendingExams().Any() ? Link("Resume practice exam", "Examinations", "wide") : ""));
        var counts = s.Cards.Where(c => !c.Archived).ToLookup(c => c.Deck);
        string tiles = string.Concat(decks.Select(d =>
            Button(Icon("i1") + $"<strong>{H(d.Name)}</strong>" + Hint(Count(counts[d.Id].Count(), "card")),
                On(() => { s.Current = d.Id; Save(); Go("Flashcards"); }), "tile")));
        return hero + goal +
            $"<div class='between'>{Head($"Your decks · {decks.Count}")}{Row(Starters(), NewDeck())}</div><div class='tiles'>{tiles}</div>" +
            (Sources.Count == 0 ? "" : Head("Recent materials") + string.Concat(Sources.Take(3).Select(a =>
                Btn(a.Title, () => Note(a), "wide left", "i2"))));
    });

    void DeckEditor(Deck? old) => Page(old == null ? "New deck" : "Edit deck", () => Box(
        Field("name", "Deck name", old?.Name ?? "") + Field("subject", "Subject (optional)", old?.Subject ?? "") +
        Field("topic", "Topic (optional)", old?.Topic ?? "") +
        Row(Btn(old == null ? "Create deck" : "Save deck", () =>
        {
            s.SaveDeck(new Deck(Need("name"), Value("subject").Trim(), Value("topic").Trim(), old?.Id ?? Library.Id()));
            Save(); Go("Library");
        }, "primary"), Btn("Cancel", Previous), old == null ? Starters() : "")), Previous, false);

    void Starter(bool languages = false, string? lastName = null) => Page("Starter decks", () =>
    {
        string lang = Value("language", StarterDeck.Languages.Contains(s.Language) ? s.Language : StarterDeck.Languages[0]);
        string topic = Value("topic", StarterDeck.MathTopics[0]);
        if (!StarterDeck.MathTopics.Contains(topic)) topic = StarterDeck.MathTopics[0];
        string direction = Value("direction", "From English");
        var preview = languages ? StarterDeck.Vocabulary(lang, direction == "Into English") : StarterDeck.MathPractice(topic, Random.Shared);
        string suggested = preview.Deck.Name;
        var names = s.Decks.Select(d => Learning.Key(d.Name)).ToHashSet();
        for (int i = 2; names.Contains(Learning.Key(suggested)); i++) suggested = $"{preview.Deck.Name} ({i})";
        string name = Value("name");
        if (string.IsNullOrWhiteSpace(name) || name == lastName) name = suggested;
        var card = preview.Cards[0];
        string refresh = On(() => Starter(languages, suggested));
        string options = languages
            ? Hint("Practice everyday words with example sentences. Each deck works offline.") +
                Grid(Pick("language", "Language", StarterDeck.Languages, lang, refresh),
                    Pick("direction", "Translate", ["From English", "Into English"], direction, refresh))
            : Hint("Practice with hints and worked solutions. Each deck works offline.") +
                Pick("topic", "Topic", StarterDeck.MathTopics, topic, refresh) + Button(Icon("shuffle")+"New numbers", refresh, "wide");
        return Box(Grid(Btn("Math", () => Starter(false, suggested), languages ? "" : "active"),
                Btn("Languages", () => Starter(true, suggested), languages ? "active" : "")) + options +
            Field("name", "Deck name", name) + Row(Btn("Create & study", () =>
            {
                s.SaveDeck(preview.Deck with { Name = Need("name") }, preview.Cards);
                Save(); Go("Study");
            }, "primary", "i3"), Btn("Cancel", Previous))) +
            Box($"<small>PREVIEW · {preview.Cards.Length} CARDS</small>" + Reading(card.Front) +
                $"<b class='good'>{H(card.Back)}</b>" + Hint(card.Explanation));
    }, Previous, false);

    void LibraryPage(int take = 40, string query = "") => Page("Library", () =>
    {
        var deck = D;
        var sources = Sources;
        string summary = Box(Head(deck.Name) + Hint(Join(deck.Subject, deck.Topic, Count(Cards.Count, "card"), Count(sources.Count, "source"))) +
            Row(NewDeck(style: "primary"), Btn("Edit deck", () => DeckEditor(deck)),
                AsyncBtn("Delete deck", async () =>
                {
                    if (!await device.Confirm("Delete this deck?", $"This removes “{deck.Name}”, its {Count(s.Cards.Count(c=>c.Deck==deck.Id),"card")}, {Count(sources.Count,"source")}, tutor conversations, exams and study history. This can’t be undone.", "Delete deck")) return;
                    s.DeleteDeck(deck.Id); Save(); Go("Home");
                }, "miss")) + "<hr>" + Row(AsyncBtn("Import document", async () =>
                {
                    var file = await device.Import(false, token);
                    token.ThrowIfCancellationRequested();
                    Note(null, file.Name, file.Text);
                    status = "Check the text and page order before saving.";
                }, "", "import"), Btn("Paste or write notes", () => Note(null)), NewCard("Manual card")));
        if (sources.Count == 0) return summary + Head("Sources & notes") + Hint("Import a document or save a note to make cards from it.");
        var found = sources.Where(a => a.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            a.Body.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(take + 1).ToList();
        return summary + $"<div class='between'>{Head("Sources & notes")}{Btn("Make cards", Generate, "primary", "spark")}</div>" +
            Search("Find text in this deck", query, () => LibraryPage(40, Value("search"))) +
            (found.Count == 0 ? Hint("No sources match your search.") : "") +
            string.Concat(found.Take(take).Select(a => Box(Head(a.Title) + Hint(Cut(a.Body, 200).ReplaceLineEndings(" ")) +
                Row(Btn("Read / edit", () => Note(a)), AsyncBtn("Remove", async () =>
                {
                    if (s.Cards.Any(c => c.SourceId == a.Id)) throw new Exception("Cards still cite this version. Keep it for reference.");
                    if (!await device.Confirm("Remove this saved text?", "Existing tutor excerpts will remain.", "Remove")) return;
                    s.Sources.Remove(a); Save(); LibraryPage(take, query);
                }, "miss"))))) +
            (found.Count > take ? Btn("Show more", () => LibraryPage(take + 40, query), "wide", attrs:"data-keep") : "");
    });

    string Search(string label, string query, Action action) =>
        Field("search", label, query, type:"search", attrs:$"data-search='{On(action)}'");

    void Note(Source? src, string title = "", string body = "") => Page("Source editor", () =>
    {
        bool cited = src != null && s.Cards.Any(c => c.SourceId == src.Id);
        return Box(Field("title", "Title", src?.Title ?? title) + Field("body", "Extracted text or notes", src?.Body ?? body, 12) +
            Row(Btn(cited ? "Save as new copy" : "Save text", () =>
            {
                var note = new Source(cited || src == null ? Library.Id() : src.Id, s.Current, Need("title"), Need("body"));
                if (src == null || cited) s.Sources.Add(note);
                else s.Sources[s.Sources.IndexOf(src)] = note;
                Save(); Go("Library");
            }, "primary"), Btn("Cancel", Previous)));
    }, Previous, false);

    void Flashcards(int take = 30, string query = "") => Page("Flashcards", () =>
    {
        var cards = Cards;
        var schedule = Schedule;
        var all = cards.Where(c => $"{c.Front} {c.Tags}".Contains(query, StringComparison.OrdinalIgnoreCase)).Reverse().Take(take + 1).ToList();
        var row = Row(cards.Count > 0 ? Link("Study this deck", "Study", "primary", "i3") : "", NewCard(style: cards.Count == 0 ? "primary" : ""));
        return row + Search("Search questions and tags", query, () => Flashcards(30, Value("search"))) +
            (all.Count == 0 ? Hint(cards.Count == 0 ? "Add a question or make cards from your library." : "No matching questions.") : "") +
            string.Concat(all.Take(take).Select(c =>
            {
                string state = schedule.ContainsKey(c.Id) ? "Practiced" : "New";
                string label = Join(state, c.Origin switch { "Starter" => c.Form, "Manual" => "", _ => "AI generated" });
                return Box($"<small>{H(label)}</small>" + Reading(c.Front) + Row(Btn("Edit", () => CardEditor(c)),
                    AsyncBtn("Delete", async () =>
                    {
                        if (!await device.Confirm("Delete this card?", "Past study history and saved exam questions will remain.", "Delete")) return;
                        s.Cards.Remove(c); Save(); Flashcards(take, query);
                    }, "miss")), "card");
            })) + (all.Count > take ? Btn("Show more", () => Flashcards(take + 30, query), "wide", attrs:"data-keep") : "");
    });

    void CardEditor(Card? old, bool create = false) => Page(old == null || create ? "New card" : "Edit card", () =>
    {
        string meta = old == null ? "" : Hint(Join(old.Origin, old.Difficulty));
        if (old != null && old.Reference != "") meta += Head("Check against the source") +
            Hint(s.Sources.Find(a => a.Id == old.SourceId)?.Title ?? "Tutor") + $"<p>{H(old.Reference)}</p>";
        string save = Btn("Save card", () =>
        {
            var options = Value("options").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var c = (old ?? new Card(Library.Id(), s.Current, "", "", Language:s.Language)) with
            {
                Front = Need("front"), Back = Need("back"), Alternatives = Value("alt"), Hint = Value("hint").Trim(),
                Explanation = Value("explanation"), Tags = Value("tags"), Options = options.Length == 0 ? null : options
            };
            if (options.Length > 0 && (options.Length < 2 || options.DistinctBy(Learning.Key).Count() != options.Length || !options.Contains(c.Back)))
                throw new Exception("Include the exact answer and at least one distinct alternative.");
            if (Cards.Any(a => a.Id != c.Id && Learning.Key(a.Front) == Learning.Key(c.Front))) throw new Exception("This question already exists.");
            if (old == null || create) s.Cards.Add(c);
            else s.Cards[s.Cards.IndexOf(old)] = c;
            Save(); Go("Flashcards");
        }, "primary");
        return Box(meta + Field("front", "Question", old?.Front ?? "", 2) + Field("back", "Answer", old?.Back ?? "", 2) +
            $"<details {(old != null ? "open" : "")}><summary>More options</summary>" +
            Field("alt", "Alternative answers separated by |", old?.Alternatives ?? "") + Field("hint", "Hint (optional)", old?.Hint ?? "") +
            Field("explanation", "Explanation", old?.Explanation ?? "", 3) + Field("tags", "Tags", old?.Tags ?? "") +
            Field("options", "Choices, one per line · optional", string.Join("\n", old?.Options ?? []), 3) +
            "</details>" + Row(save, Btn("Cancel", Previous)));
    }, Previous, false);
}
