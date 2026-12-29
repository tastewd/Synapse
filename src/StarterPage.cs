using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Synapse;

public partial class Shell
{
    void StarterPage()
    {
        Clear("Starter decks");
        Picker.Visibility = Visibility.Collapsed;
        Status.Text = "";
        var panel = Box();
        var subjects = new UniformGrid { Columns = 2, Margin = new(0, 0, 0, 12) };
        panel.Children.Add(subjects);
        var options = new StackPanel();
        panel.Children.Add(options);
        var name = Field(panel, "Deck name");
        var actions = Row(panel);
        StarterDeck preview = null!;
        var create = Btn(actions, "Create & study", () =>
        {
            var deck = preview.Deck with { Name = Required(name) };
            Change(() => s.SaveDeck(deck, preview.Cards), "Study");
        }, true);
        WithIcon(create, "\uE768");
        Btn(actions, "Cancel", () => ShowPage(page));
        var sample = Box();
        string suggested = "";
        Button? selected = null;
        Btn(subjects, "Math", () => Select(false));
        Btn(subjects, "Languages", () => Select(true));

        void Preview(StarterDeck set)
        {
            preview = set;
            Status.Text = "";
            if (name.Text == suggested || string.IsNullOrWhiteSpace(name.Text))
            {
                var names = s.Decks.Select(d => Learning.Key(d.Name)).ToHashSet();
                suggested = set.Deck.Name;
                for (int i = 2; names.Contains(Learning.Key(suggested)); i++)
                    suggested = $"{set.Deck.Name} ({i})";
                name.Text = suggested;
            }
            sample.Children.Clear();
            var card = set.Cards[0];
            T(sample, $"PREVIEW   ·   {set.Cards.Length} CARDS", 12, "Accent", true);
            Reading(sample, card.Front, 23);
            T(sample, card.Back, 18, "Good", true);
            Hint(sample, card.Explanation);
        }

        void Select(bool vocabulary)
        {
            var current = (Button)subjects.Children[vocabulary ? 1 : 0];
            if (selected == current) return;
            selected = current;
            foreach (Button button in subjects.Children)
            {
                bool active = button == current;
                button.Background = B(active ? "Selected" : "Field");
                button.Foreground = B(active ? "Accent" : "Muted");
                button.BorderBrush = B(active ? "Accent" : "Edge");
            }
            options.Children.Clear();
            if (vocabulary)
            {
                Hint(options, "Practice everyday words with example sentences. Each deck works offline.");
                var columns = new UniformGrid { Columns = 2 };
                options.Children.Add(columns);
                var left = new StackPanel();
                var right = new StackPanel();
                columns.Children.Add(left);
                columns.Children.Add(right);
                var language = Pick(left, "Language", StarterDeck.Languages, s.Language);
                var direction = Pick(right, "Translate", ["From English", "Into English"]);
                void Refresh() => Preview(StarterDeck.Vocabulary((string)language.SelectedItem, direction.SelectedIndex == 1));
                language.SelectionChanged += (_, _) => Refresh();
                direction.SelectionChanged += (_, _) => Refresh();
                Refresh();
            }
            else
            {
                Hint(options, "Practice with hints and worked solutions. Each deck works offline.");
                var row = new DockPanel();
                options.Children.Add(row);
                var cell = new StackPanel();
                var topic = Pick(cell, "Topic", StarterDeck.MathTopics);
                void Refresh() => Preview(StarterDeck.MathPractice((string)topic.SelectedItem, Random.Shared));
                var shuffle = Btn(row, "New numbers", Refresh);
                shuffle.VerticalAlignment = VerticalAlignment.Bottom;
                shuffle.Margin = new(0, 0, 8, 10);
                DockPanel.SetDock(shuffle, Dock.Right);
                row.Children.Add(cell);
                topic.SelectionChanged += (_, _) => Refresh();
                Refresh();
            }
        }
        Select(false);
    }
}
