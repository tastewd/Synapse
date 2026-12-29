using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Synapse;

public partial class CardArt : Viewbox
{
    public CardArt() => InitializeComponent();
}

public partial class Shell
{
    static string CountLabel(int n, string noun) => $"{n} {noun}{(n == 1 ? "" : "s")}";

    void EmptyLibrary()
    {
        var panel = Box();
        var center = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 24, 0, 36) };
        panel.Children.Add(center);
        center.Children.Add(new CardArt { Height = 184, Margin = new(0, 0, 0, 14) });
        Reading(center, s.Decks.Count == 0 ? "Create your first deck" : "No active decks", 29).TextAlignment = TextAlignment.Center;
        var label = T(center, "Write your own cards or try a math or language deck.", 16, "Muted");
        label.TextAlignment = TextAlignment.Center;
        label.Margin = new(0, 2, 0, 20);
        var actions = Row(center);
        actions.HorizontalAlignment = HorizontalAlignment.Center;
        var add = Btn(actions, "Create deck", () => DeckEditor(null), true);
        WithIcon(add, "\uE710");
        WithIcon(Btn(actions, "Starter decks", StarterPage), "\uE8F1");
        Hint(Body, s.Decks.Count == 0 ? "0 decks" : "0 active decks");
        if (s.Decks.Count > 0) Btn(Row(Body), "Recover hidden items in Settings", () => ShowPage("Settings"));
    }

    void Home()
    {
        int count = Cards.Count;
        var panel = Box();
        var hero = new DockPanel();
        panel.Children.Add(hero);
        var art = new CardArt { Width = 216, Margin = new(10, 0, 0, 0) };
        DockPanel.SetDock(art, Dock.Right);
        hero.Children.Add(art);
        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new(6) };
        hero.Children.Add(info);
        T(info, count == 0 ? "GET STARTED" : "CONTINUE STUDYING", 12, "Accent", true);
        Reading(info, D.Name, 32);
        Hint(info, string.Join("   ·   ", new[] { D.Subject, D.Topic, CountLabel(count, "card") }.Where(x => x != "")));
        var actions = Row(info);
        if (count == 0) WithIcon(Btn(actions, "Add a card", () => Edit(null), true), "\uE710");
        else WithIcon(Btn(actions, "Study now", () => ShowPage("Study"), true), "\uE768");
        Btn(actions, "Materials", () => ShowPage("Library"));

        var today = Box();
        var done = Learning.Week(s.History, DateTime.Today)[^1].Total;
        var goal = new DockPanel();
        today.Children.Add(goal);
        var score = T(goal, $"{done} / {s.Goal}", 16, "Accent", true);
        DockPanel.SetDock(score, Dock.Right);
        T(goal, "Daily goal", 17, "Ink", true);
        Bar(today, done, s.Goal);
        if (s.PendingExams().Any()) Btn(today, "Resume practice exam", () => ShowPage("Examinations"));

        var header = new DockPanel { Margin = new(0, 0, 0, 12) };
        Body.Children.Add(header);
        var create = Btn(header, "New deck", () => DeckEditor(null));
        WithIcon(create, "\uE710");
        DockPanel.SetDock(create, Dock.Right);
        var starters = Btn(header, "Starter decks", StarterPage);
        DockPanel.SetDock(starters, Dock.Right);
        var decks = s.ActiveDecks();
        Section(header, $"Your decks  ·  {decks.Count}").VerticalAlignment = VerticalAlignment.Center;

        var grid = new UniformGrid { Columns = 2, Margin = new(0, 0, -12, 0) };
        grid.SizeChanged += (_, _) => grid.Columns = grid.ActualWidth >= 760 ? 3 : 2;
        Body.Children.Add(grid);
        var active = s.Cards.Where(x => !x.Archived).ToLookup(x => x.Deck);
        string[] tones = ["Accent", "Good", "Miss"];
        int i = 0;
        foreach (var deck in decks)
        {
            var button = Btn(grid, deck.Name, () => { s.Current = deck.Id; ShowPage("Flashcards"); });
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.Margin = new(0, 0, 12, 12);
            button.Padding = new(18);
            button.Background = B("Surface");
            button.BorderBrush = B("Edge");
            var tile = new StackPanel();
            var mark = Glyph("\uE8F1", 21);
            mark.Foreground = B(tones[i++ % tones.Length]);
            mark.Margin = new(0, 0, 0, 12);
            tile.Children.Add(mark);
            T(tile, deck.Name, 18, "Ink", true);
            Hint(tile, CountLabel(active[deck.Id].Count(), "card"));
            button.Content = tile;
            if (i <= 6) Enter(button, 14, i * 35);
            System.Windows.Automation.AutomationProperties.SetName(button, "Open " + deck.Name);
        }
        if (Sources.Any())
        {
            Section(Body, "Recent materials").Margin = new(0, 16, 0, 8);
            foreach (var source in Sources.Reverse().Take(3))
            {
                var open = Btn(Body, source.Title, () => Note(source, source.Title, source.Body));
                open.Content = new TextBlock { Text = source.Title, TextTrimming = TextTrimming.CharacterEllipsis };
                open.HorizontalContentAlignment = HorizontalAlignment.Left;
            }
        }
    }
}
