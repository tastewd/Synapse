using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Synapse;

public partial class Shell
{
    void Tutor(string? thread = null, string? style = null, string audienceLevel = "Secondary school")
    {
        Scroll.Visibility = Visibility.Collapsed;
        ChatHost.Visibility = Visibility.Visible;
        ChatHost.Children.Clear();
        Status.Text = "";
        var deck = D;
        var chats = s.Chat.Where(m => m.Deck == deck.Id).Reverse().GroupBy(m => m.Thread).ToList();
        thread ??= chats.FirstOrDefault()?.Key is { Length: > 0 } latest ? latest : Library.Id();
        var turns = s.Chat.Where(m => m.Deck == deck.Id && m.Thread == thread).ToList();
        var root = new DockPanel { MaxWidth = 800 };
        ChatHost.Children.Add(root);

        var bar = new DockPanel { Margin = new(0, 0, 0, 12) };
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        var fresh = Btn(bar, "New chat", () => Tutor(Library.Id()));
        WithIcon(fresh, "\uE710");
        fresh.Margin = new(0);
        DockPanel.SetDock(fresh, Dock.Right);
        if (chats.Count > 0)
        {
            string Title(IGrouping<string, Message> chat)
            {
                var title = chat.Last().Question.ReplaceLineEndings(" ");
                return chat.Key == "" ? "Earlier conversations" : title.Length > 45 ? title[..45] + "…" : title;
            }
            int current = chats.FindIndex(c => c.Key == thread);
            int offset = current < 0 ? 1 : 0;
            var history = new ComboBox
            {
                ItemsSource = new[] { "Chat history" }.Take(offset).Concat(chats.Select(Title)).ToArray(),
                SelectedIndex = current + offset,
                HorizontalAlignment = HorizontalAlignment.Left, Width = 240
            };
            AutomationProperties.SetName(history, "Chat history");
            history.SelectionChanged += (_, _) => { if (!busy && history.SelectedIndex >= offset) Tutor(chats[history.SelectedIndex - offset].Key); };
            bar.Children.Add(history);
        }
        else fresh.Visibility = Visibility.Collapsed;

        var stage = new DockPanel { VerticalAlignment = turns.Count == 0 ? VerticalAlignment.Center : VerticalAlignment.Stretch };
        root.Children.Add(stage);
        var bottom = new StackPanel { Margin = new(2, 10, 2, 0) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        stage.Children.Add(bottom);
        var welcome = new StackPanel { Visibility = turns.Count == 0 ? Visibility.Visible : Visibility.Collapsed };
        bottom.Children.Add(welcome);
        welcome.Children.Add(new Control
        {
            Template = (ControlTemplate)FindResource("SynapseMark"), Width = 48, Height = 48,
            Focusable = false, Margin = new(0, 0, 0, 16)
        });
        Reading(welcome, "What are you curious about?", 30).TextAlignment = TextAlignment.Center;

        var messages = new StackPanel { Margin = new(4, 4, 14, 6) };
        var feed = new ScrollViewer { Content = messages, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        stage.Children.Add(feed);
        void ToEnd() => feed.Dispatcher.InvokeAsync(feed.ScrollToEnd, DispatcherPriority.Loaded);
        void UserBubble(string question)
        {
            var content = new StackPanel();
            var bubble = new Border
            {
                Background = B("Selected"), CornerRadius = new(19, 19, 5, 19),
                Padding = new(18, 12, 18, 12), Margin = new(56, 12, 0, 20),
                MaxWidth = 620, HorizontalAlignment = HorizontalAlignment.Right, Child = content
            };
            T(content, question, 16).Margin = new(0);
            messages.Children.Add(bubble);
        }
        void Reply(Message turn)
        {
            var item = new StackPanel { Margin = new(0, 0, 18, 16) };
            messages.Children.Add(item);
            T(item, "Synapse", 15, "Accent", true);
            RichText(item, turn.Reply);
            var row = Row(item);
            void ActionButton(string name, Action action)
            {
                var button = Btn(row, name, action);
                button.FontSize = 13;
                button.Padding = new(10, 5, 10, 5);
                button.MinHeight = 32;
                button.Foreground = B("Muted");
                button.Margin = new(0, 2, 6, 2);
            }
            if (turn.Citation.Length != 0)
            {
                var quote = T(item, turn.Citation, 14, "Muted");
                quote.Visibility = Visibility.Collapsed;
                ActionButton("Source", () => quote.Visibility = quote.IsVisible ? Visibility.Collapsed : Visibility.Visible);
            }
            ActionButton("Copy", () => Clipboard.SetText(turn.Reply));
            ActionButton("Save as note", () => Note(null, turn.Question, turn.Reply + "\n" + turn.Citation));
            ActionButton("Make card", () => Edit(new Card(Library.Id(), s.Current, turn.Question, turn.Reply,
                Reference: turn.Citation, Origin: "AI Tutor"), create: true));
            ActionButton("Remove", () =>
            {
                if (!Confirm("Remove your question and the tutor’s reply?", "Remove", "Remove this exchange?")) return;
                _ = Run(async _ =>
                {
                    s.Chat.RemoveAt(s.Chat.FindIndex(m => ReferenceEquals(m, turn)));
                    await Save();
                    Tutor(thread);
                });
            });
        }
        foreach (var turn in turns) { UserBubble(turn.Question); Reply(turn); }
        ToEnd();

        if (thread == "")
        {
            T(bottom, "These questions were asked separately. Choose New chat to start a conversation.", 14, "Muted");
            return;
        }

        var composer = new StackPanel();
        var outline = new Border
        {
            Background = B("Surface"), BorderBrush = B("Line"), BorderThickness = new(1),
            CornerRadius = new(24), Padding = new(14, 10, 14, 12), Child = composer
        };
        bottom.Children.Add(outline);
        var input = new TextBox
        {
            FontSize = 17, MinLines = 1, MaxLines = 5, AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.Wrap,
            Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, BorderThickness = new(0),
            Margin = new(0), Padding = new(6, 8, 6, 8), MaxLength = 100000, Style = (Style)FindResource("ComposerInput")
        };
        AutomationProperties.SetName(input, "Message AI Tutor");
        var field = new Grid();
        composer.Children.Add(field);
        field.Children.Add(input);
        var placeholder = T(field, "Ask about " + deck.Name + "…", 17, "Muted");
        placeholder.TextWrapping = TextWrapping.NoWrap;
        placeholder.TextTrimming = TextTrimming.CharacterEllipsis;
        placeholder.Margin = new(7, 8, 8, 0);
        placeholder.IsHitTestVisible = false;
        input.TextChanged += (_, _) => placeholder.Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        input.IsKeyboardFocusedChanged += (_, _) => outline.BorderBrush = B(input.IsKeyboardFocused ? "Accent" : "Line");

        var options = new Grid { Visibility = Visibility.Collapsed };
        composer.Children.Add(options);
        options.ColumnDefinitions.Add(new());
        options.ColumnDefinitions.Add(new());
        var styles = new StackPanel();
        var levels = new StackPanel();
        Grid.SetColumn(levels, 1);
        options.Children.Add(styles);
        options.Children.Add(levels);
        var mode = Pick(styles, "Teaching style", ["Answer naturally", "Give me a hint", "Explain simply", "Ask guiding questions", "Give an example", "Compare ideas", "Explain a mistake", "Summarize", "Create practice"], style);
        var level = Field(levels, "Level", audienceLevel);
        var controls = new DockPanel { Margin = new(0, 5, 0, 0) };
        composer.Children.Add(controls);
        var docs = Sources.ToList();
        var source = new ComboBox
        {
            ItemsSource = new[] { "General knowledge" }.Concat(docs.Select(d => d.Title)).ToList(),
            SelectedIndex = docs.FindIndex(d => d.Id == turns.LastOrDefault()?.SourceId) + 1,
            Width = 200, MinHeight = 36, FontSize = 14, Background = B("Soft"), BorderBrush = Brushes.Transparent
        };
        AutomationProperties.SetName(source, "Tutor source");
        controls.Children.Add(source);
        var tune = Btn(controls, "Teaching options", () =>
        {
            options.Visibility = options.IsVisible ? Visibility.Collapsed : Visibility.Visible;
            welcome.Visibility = turns.Count == 0 && !options.IsVisible ? Visibility.Visible : Visibility.Collapsed;
            if (options.IsVisible) Enter(options, 5);
        });
        tune.Content = Glyph("\uE9E9");
        AutomationProperties.SetName(tune, "Teaching options");
        tune.ToolTip = "Teaching style and level";
        tune.Padding = new(10);
        tune.Background = Brushes.Transparent;
        tune.Margin = new(4, 0, 0, 0);

        void Send()
        {
            if (busy || !s.AI.Enabled) return;
            var question = input.Text.Trim();
            if (question.Length == 0) { input.Focus(); return; }
            var doc = source.SelectedIndex > 0 ? docs[source.SelectedIndex - 1] : null;
            var approach = mode.Text;
            var audience = level.Text;
            options.Visibility = welcome.Visibility = Visibility.Collapsed;
            stage.VerticalAlignment = VerticalAlignment.Stretch;
            input.Clear();
            UserBubble(question);
            var pending = T(messages, "Thinking…", 16, "Accent", true);
            Enter(pending);
            ToEnd();
            _ = Run(async ct =>
            {
                try
                {
                    var context = await Task.Run(() => TutorContext.Build(s, deck, thread, doc, question, approach, audience), ct);
                    ct.ThrowIfCancellationRequested();
                    var answer = await Provider.Request(s.AI, context.Prompt, ct, context.Recent);
                    ct.ThrowIfCancellationRequested();
                    s.Chat.Add(new(deck.Id, question, answer, context.Citation, thread, doc?.Id ?? ""));
                    await Save();
                    Tutor(thread, approach, audience);
                }
                catch
                {
                    if (page == "AI Tutor")
                    {
                        messages.Children.Remove(pending);
                        messages.Children.RemoveAt(messages.Children.Count - 1);
                        input.Text = question;
                        if (turns.Count == 0)
                        {
                            stage.VerticalAlignment = VerticalAlignment.Center;
                            welcome.Visibility = Visibility.Visible;
                        }
                    }
                    throw;
                }
            }, true);
        }
        var send = Btn(controls, "Send", Send, true);
        send.Content = Glyph("\uE74A", 19);
        send.ToolTip = "Send (Enter)";
        AutomationProperties.SetName(send, "Send");
        send.Width = 44;
        send.Padding = new(0);
        send.Margin = new(0);
        send.HorizontalAlignment = HorizontalAlignment.Right;
        send.IsEnabled = s.AI.Enabled;
        input.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
            e.Handled = true;
            if (!e.IsRepeat) Send();
        };
        if (s.AI.Enabled)
        {
            var tip = T(bottom, "Enter to send    ·    Shift + Enter for a new line    ·    AI can make mistakes", 13, "Muted");
            tip.TextAlignment = TextAlignment.Center;
            tip.Margin = new(0, 10, 0, 0);
            input.Loaded += (_, _) => input.Focus();
        }
        else
        {
            var connect = Btn(bottom, "Connect your AI in Settings", () => ShowPage("Settings"));
            connect.HorizontalAlignment = HorizontalAlignment.Center;
            input.IsReadOnly = true;
        }
        Enter(root, 6);
    }
}
