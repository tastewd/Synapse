using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Synapse;

public partial class Shell
{
    Action? shortcut;
    Action<int>? choose;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };

    void Keys(object sender, KeyEventArgs e)
    {
        if (Opening.IsVisible) { EndIntro(); e.Handled = true; return; }
        if (busy || e.IsRepeat || Keyboard.FocusedElement is TextBox or ComboBox or PasswordBox ||
            Picker.IsDropDownOpen || Keyboard.Modifiers != ModifierKeys.None) return;
        if (e.Key == Key.Space && shortcut != null && Keyboard.FocusedElement is not Button)
        {
            e.Handled = true;
            shortcut();
        }
        else if (e.Key >= Key.D1 && e.Key <= Key.D9 && choose != null)
        {
            e.Handled = true;
            choose(e.Key - Key.D1);
        }
    }

    void NoCards()
    {
        var panel = Box();
        Section(panel, "Add your first card");
        Hint(panel, "All you need is a question and its answer.");
        var actions = Row(panel);
        WithIcon(Btn(actions, "New card", () => Edit(null), true), "\uE710");
        Btn(actions, "Import notes", () => ShowPage("Library"));
    }

    void Study()
    {
        var cards = Cards.OrderBy(_ => Random.Shared.Next()).OrderByDescending(Due)
            .ThenBy(c => schedule.GetValueOrDefault(c.Id)?.Next ?? DateTime.MaxValue).ToList();
        if (cards.Count == 0) NoCards();
        else Practice(cards);
    }

    void Practice(List<Card> queue, bool? initialTyping = null)
    {
        bool typeAnswers = initialTyping ?? queue.All(c => c.Form == "Math");
        int index = 0, right = 0, scored = 0;
        var revisit = new List<Card>();
        var deck = Cards;
        var seen = s.History.Select(a => a.CardId).ToHashSet();
        void Next()
        {
            Clear("Study");
            if (index >= queue.Count)
            {
                var done = Box();
                T(done, "Session complete", 28, "Ink", true);
                T(done, CountLabel(index, "card") + " reviewed" + (scored > 0 ? $"   ·   {right} of {scored} correct" : ""));
                var actions = Row(done);
                if (revisit.Count > 0) Btn(actions, $"Try {revisit.Count} again", () => Practice(revisit, typeAnswers), true);
                Btn(actions, "Done", () => ShowPage("Home"), revisit.Count == 0);
                return;
            }
            var card = queue[index];
            var column = new StackPanel { MaxWidth = 716 };
            Body.Children.Add(column);
            var top = new DockPanel();
            column.Children.Add(top);
            var end = Btn(top, "End session", () => ShowPage("Home"));
            end.Background = System.Windows.Media.Brushes.Transparent;
            end.Foreground = B("Muted");
            end.Padding = new(8, 4, 0, 4);
            end.MinHeight = 32;
            DockPanel.SetDock(end, Dock.Right);
            var number = T(top, $"Card {index + 1} of {queue.Count}", 15, "Muted", true);
            number.VerticalAlignment = VerticalAlignment.Center;
            number.Margin = new(0);
            Bar(column, index + 1, queue.Count);
            var prompt = Box(column);
            var border = (Border)prompt.Parent;
            border.BorderBrush = B("Accent");
            border.BorderThickness = new(1.5);
            border.CornerRadius = new(20);
            var tag = new StackPanel { Orientation = Orientation.Horizontal };
            prompt.Children.Add(tag);
            bool fresh = !seen.Contains(card.Id);
            string tone = fresh ? "Good" : "Accent";
            var symbol = Glyph(fresh ? "\uE945" : "\uE8EE", 16);
            symbol.Foreground = B(tone);
            tag.Children.Add(symbol);
            T(tag, fresh ? "New card" : "Practice", 14, tone, true).Margin = new(8, 0, 0, 0);
            Reading(prompt, card.Front, 25).Margin = new(0, 15, 0, 0);

            var area = new StackPanel();
            column.Children.Add(area);
            void Record(string? answer, bool correct)
            {
                shortcut = null;
                choose = null;
                _ = Run(async _ =>
                {
                    var attempt = Learning.Rate(card, correct ? 3 : 1, schedule.GetValueOrDefault(card.Id), Now);
                    if (answer != null) attempt = attempt with { Mode = "Study", Answer = answer, Correct = correct, Rating = 0 };
                    s.History.Add(attempt);
                    await Save();
                    schedule[card.Id] = attempt;
                    if (!correct) revisit.Add(card);
                    if (answer != null)
                    {
                        scored++;
                        if (correct) right++;
                    }
                    index++;
                    if (answer == null) Next();
                    else Feedback(answer, correct);
                });
            }

            void Feedback(string? answer, bool correct)
            {
                shortcut = null;
                choose = null;
                area.Children.Clear();
                Enter(area, 8);
                var lower = Box(area);
                string key = answer == null ? "Accent" : correct ? "Good" : "Miss";
                ((Border)lower.Parent).Background = B(answer == null ? "Selected" : key + "Tint");
                T(lower, answer == null ? "Answer" : correct ? "Correct" : "Not quite", 16, key, true);
                if (answer != null && !correct) Hint(lower, "You chose  ·  " + answer);
                if (card.Origin == "AI Tutor") RichText(lower, card.Back);
                else Reading(lower, card.Back, 21, true);
                if (card.Explanation != "") RichText(lower, card.Explanation);
                if (card.Reference != "") Hint(lower, card.Reference);

                var actions = Row(area);
                if (answer == null)
                {
                    choose = n => { if (n is 0 or 1) Record(null, n == 1); };
                    Btn(actions, "1   Practice again", () => Record(null, false));
                    Btn(actions, "2   Got it", () => Record(null, true), true);
                }
                else
                {
                    shortcut = Next;
                    Btn(actions, index == queue.Count ? "See results" : "Next card", Next, true);
                }
                if (s.AI.Enabled)
                {
                    Border? details = null;
                    Button? explain = null;
                    explain = Btn(actions, "Explain with AI", () =>
                    {
                        if (details != null)
                        {
                            bool hide = details.Visibility == Visibility.Visible;
                            details.Visibility = hide ? Visibility.Collapsed : Visibility.Visible;
                            explain!.Content = hide ? "Show explanation" : "Hide explanation";
                            if (!hide) Enter(details);
                            return;
                        }
                        _ = Run(async ct =>
                        {
                            var reply = await Provider.Request(s.AI, $"Explain this answer briefly in {s.Language}. Question: {card.Front} Key: {card.Back} Student response: {answer}", ct);
                            ct.ThrowIfCancellationRequested();
                            var explanation = Box(area);
                            details = (Border)explanation.Parent;
                            details.Margin = new(0, 16, 0, 0);
                            T(explanation, "AI explanation", 14, "Accent", true);
                            RichText(explanation, reply);
                            explain!.Content = "Hide explanation";
                            Enter(details);
                            details.Loaded += (_, _) => details.BringIntoView(new Rect(0, 0, 1,
                                Math.Min(details.ActualHeight, Math.Max(100, Scroll.ViewportHeight - 90))));
                        }, true);
                    });
                }
            }

            var options = Learning.Choices(card, deck);
            void Check(string answer) => Record(answer, Learning.Match(card, answer));
            var choices = new StackPanel();
            area.Children.Add(choices);
            var buttons = new List<Button>();
            for (int i = 0; i < options.Length; i++)
            {
                var text = options[i];
                var button = Btn(choices, text, () => Check(text));
                buttons.Add(button);
                Enter(button, 10 + i * 3, Math.Min(i * 42, 168));
                button.Background = B("Surface");
                button.BorderBrush = B("Line");
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                button.Margin = new(0, 4, 0, 5);
                var content = new DockPanel();
                var digit = new Border
                {
                    Background = B("Soft"), CornerRadius = new(7), Width = 30, Height = 30,
                    Child = new TextBlock { Text = (i + 1).ToString(), Foreground = B("Muted"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                content.Children.Add(digit);
                var value = T(content, text, 17, "Ink", true);
                value.Margin = new(14, 0, 44, 0);
                value.TextAlignment = TextAlignment.Center;
                value.VerticalAlignment = VerticalAlignment.Center;
                button.Content = content;
                AutomationProperties.SetName(button, $"{i + 1}. {text}");
            }
            var typed = new DockPanel { Margin = new(0, 10, 0, 8) };
            var entry = new TextBox { Margin = new(0, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(entry, "Your answer");
            void Submit()
            {
                if (string.IsNullOrWhiteSpace(entry.Text)) { Status.Text = "Type an answer first."; return; }
                Check(entry.Text.Trim());
            }
            var check = Btn(typed, "Check", Submit, true);
            check.Margin = new(0);
            DockPanel.SetDock(check, Dock.Right);
            typed.Children.Add(entry);
            entry.KeyDown += (_, e) => { if (e.Key == Key.Enter && !e.IsRepeat) { e.Handled = true; Submit(); } };
            if (options.Length == 0) Hint(area, "Type your answer or reveal the other side.");
            area.Children.Add(typed);
            var tools = new UniformGrid { Rows = 1, Margin = new(0, 14, -8, 0) };
            area.Children.Add(tools);
            var hint = T(area, "", 16, "Accent", true);
            hint.Visibility = Visibility.Collapsed;
            WithIcon(Btn(tools, "Hint", () =>
            {
                string key = card.Back.Trim();
                int length = new StringInfo(key).LengthInTextElements;
                hint.Text = !string.IsNullOrWhiteSpace(card.Hint) ? card.Hint :
                    length == 1 ? "The answer is a single character." :
                    $"Starts with “{StringInfo.GetNextTextElement(key)}”   ·   {CountLabel(length, "character")}";
                hint.Visibility = Visibility.Visible;
                Enter(hint, 5);
            }), "\uEA80");
            Button? toggle = null;
            void AnswerMode()
            {
                bool typing = typeAnswers || options.Length == 0;
                choices.Visibility = typing ? Visibility.Collapsed : Visibility.Visible;
                typed.Visibility = typing ? Visibility.Visible : Visibility.Collapsed;
                choose = typing ? null : i => { if (i < options.Length) Check(options[i]); };
                if (toggle != null)
                {
                    toggle.Content = typing ? "Show choices" : "Type answer";
                    WithIcon(toggle, typing ? "\uE8FD" : "\uE765");
                }
                if (typing && entry.IsLoaded) entry.Focus();
            }
            if (options.Length > 0) toggle = Btn(tools, "Type answer", () =>
            {
                Status.Text = "";
                typeAnswers = !typeAnswers;
                AnswerMode();
            });
            AnswerMode();
            entry.Loaded += (_, _) => { if (entry.IsVisible) entry.Focus(); };
            shortcut = () => Feedback(null, false);
            WithIcon(Btn(tools, "Reveal", shortcut), "\uE7B3");
            void Fit()
            {
                bool compact = Scroll.ActualHeight < 495;
                foreach (var button in buttons)
                    button.Padding = new(16, compact ? 7 : 13, 16, compact ? 7 : 13);
                border.Padding = compact ? new(20, 13, 20, 15) : new(26, 20, 26, 26);
                tools.Margin = new(0, compact ? 3 : 14, -8, 0);
            }
            void Resize(object sender, SizeChangedEventArgs e) => Fit();
            column.Loaded += (_, _) => { Fit(); Scroll.SizeChanged += Resize; };
            column.Unloaded += (_, _) => Scroll.SizeChanged -= Resize;
            Fit();
        }
        Next();
    }
}
