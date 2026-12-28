using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;

namespace Synapse;

public partial class Shell : Window
{
    readonly Store store;
    Library s;
    string page = "Home";
    bool loading, busy;
    bool? darkTheme;
    CancellationTokenSource? cancel;
    readonly string[] pages = ["Home", "Library", "Flashcards", "Study", "AI Tutor", "Examinations", "Analytics", "Settings"];
    readonly string[] icons = ["\uE80F", "\uE8F1", "\uE8A5", "\uE768", "\uE8BD", "\uE9D5", "\uE9D9", "\uE713"];
    static Brush ColorOf(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
    static Brush B(string k) => (Brush)Application.Current.Resources[k];
    Deck D => s.Decks.First(d => d.Id == s.Current);
    List<Card> Cards => s.Cards.Where(c => c.Deck == s.Current && !c.Archived).ToList();
    IEnumerable<Source> Sources => s.Sources.Where(x => x.Deck == s.Current);
    Dictionary<string, Attempt> schedule = [];
    DateTime Now => DateTime.UtcNow;
    bool Due(Card c) => !schedule.TryGetValue(c.Id, out var a) || a.Next <= Now;
    public Shell(Store db, Library data)
    {
        store = db; s = data; InitializeComponent();
        BuildContours();
        Brand.MouseEnter += (_, _) => AnimateBrand();
        Opening.MouseLeftButtonDown += (_, e) => { e.Handled = true; EndIntro(); };
        StateChanged += (_, _) => UpdateChrome();
        SizeChanged += (_, _) => PageHeader.Margin = ActualHeight < 650 ? new(32, 0, 32, 6) : new(32, 6, 32, 24);
        Picker.SelectionChanged += (_, _) => { if (!loading && !busy && Picker.SelectedItem is Deck d) { s.Current = d.Id; ShowPage(page, examList: true); } };
        Cancel.Click += (_, _) => cancel?.Cancel();
        Closing += (_, e) => { if (flushDraft != null && !busy) { e.Cancel = true; var f = flushDraft; flushDraft = null; f(); return; } if (busy) { cancel?.Cancel(); e.Cancel = true; Status.Text = "Wait for the current operation to finish, then close again."; } };
        PreviewKeyDown += Keys;
        ShowPage("Home");
    }
    Action? flushDraft;
    void ShowPage(string name, bool examList = false)
    {
        flushDraft = null;
        bool moved = page != name;
        page = name;
        loading = true;
        if (darkTheme != s.Dark)
        {
            darkTheme = s.Dark;
            Palette(s.Dark);
        }
        if (moved)
        {
            AnimateBrand();
            var drift = new TranslateTransform();
            Contours.RenderTransform = drift;
            if (Motion) drift.BeginAnimation(TranslateTransform.YProperty, Tween(22, 0, 900));
        }
        timer.Stop();
        Clear(name);
        Nav.Children.Clear();
        Preferences.Children.Clear();
        Status.Text = "";
        var decks = s.ActiveDecks();
        Picker.DisplayMemberPath = "Name";
        Picker.ItemsSource = decks;
        Picker.SelectedItem = decks.Find(d => d.Id == s.Current);
        Picker.Visibility = decks.Count == 0 || name == "Settings" ? Visibility.Collapsed : Visibility.Visible;
        Picker.IsEnabled = true;
        Nav.IsEnabled = Preferences.IsEnabled = true;
        Connection.Text = s.AI.Enabled ? "AI configured" : "Local library";
        Connection.ToolTip = s.AI.Enabled ? s.AI.Model : "AI is off";
        Dot.Fill = B(s.AI.Enabled ? "Good" : "Muted");
        schedule = s.History.Where(x => x.Next != null).GroupBy(x => x.CardId).ToDictionary(x => x.Key, x => x.Last());
        for (int i = 0; i < pages.Length; i++)
        {
            var p = pages[i];
            bool active = p == name;
            if (i == 3) Nav.Children.Add(new Border { Height = 1, Background = B("Edge"), Margin = new(12, 7, 12, 7) });
            var b = Btn(p == "Settings" ? Preferences : Nav, p, () => ShowPage(p));
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Margin = new(0, 2, 0, 2);
            b.Padding = new(14, 9, 6, 9);
            b.Foreground = B(active ? "Accent" : "Muted");
            b.Background = active ? B("Selected") : Brushes.Transparent;
            b.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            WithIcon(b, icons[i]);
        }
        loading = false;
        if (decks.Count == 0 && name != "Settings") { EmptyLibrary(); return; }
        switch (name)
        {
            case "Home": Home(); break;
            case "Library": LibraryPage(); break;
            case "Flashcards": Flashcards(); break;
            case "Study": Study(); break;
            case "AI Tutor": Tutor(); break;
            case "Examinations": Exams(examList); break;
            case "Analytics": Stats(); break;
            case "Settings": Settings(); break;
        }
    }

    void Clear(string h)
    {
        if (Heading.Text != h) Enter(Heading, 7);
        ChatHost.Children.Clear();
        ChatHost.Visibility = Visibility.Collapsed;
        Scroll.Visibility = Visibility.Visible;
        Heading.Text = h;
        Body.Children.Clear();
        Scroll.ScrollToTop();
        shortcut = null;
        choose = null;
        Enter(Body);
    }

    StackPanel Box(Panel? parent = null)
    {
        var p = new StackPanel();
        (parent ?? Body).Children.Add(new Border { CornerRadius = new(16), Padding = new(22), BorderThickness = new(1), BorderBrush = B("Edge"), Background = B("Surface"), Child = p, Margin = new(0, 0, 0, 15) });
        return p;
    }
    TextBlock T(Panel p, string t, int size = 15, string key = "Ink", bool bold = false)
    {
        var a = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, FontSize = size, Foreground = B(key), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new(0, 2, 0, 8) };
        p.Children.Add(a); return a;
    }
    TextBlock Section(Panel p, string t) => T(p, t, 20, "Ink", true);
    void Hint(Panel p, string t) => T(p, t, 14, "Muted");
    WrapPanel Row(Panel p) { WrapPanel w = new(); p.Children.Add(w); return w; }
    Button Btn(Panel p, string text, Action action, bool primary = false)
    {
        Button b = new() { Content = text };
        b.MouseEnter += (_, _) => Hover(b, true);
        b.MouseLeave += (_, _) => Hover(b, false);
        if (primary) { b.Background = B("Primary"); b.Foreground = Brushes.White; }
        b.Click += (_, _) =>
        {
            if (!busy) try
                {
                    if (flushDraft != null && (p == Nav || p == Preferences))
                    {
                        flushDraft = null; timer.Stop();
                        _ = Run(async _ => { await Save(); action(); });
                    }
                    else action();
                }
                catch (Exception e) { Error(e); }
        }; p.Children.Add(b); return b;
    }
    TextBox Field(Panel p, string label, string value = "", int lines = 1)
    {
        Hint(p, label); var b = new TextBox { Text = value, AcceptsReturn = lines > 1, TextWrapping = lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap, MinLines = lines, MaxLines = Math.Max(lines, 12), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxLength = 2000000 };
        AutomationProperties.SetName(b, label); p.Children.Add(b); return b;
    }
    ComboBox Pick(Panel p, string label, IEnumerable<string> values, string? chosen = null)
    {
        Hint(p, label); var b = new ComboBox { ItemsSource = values.ToArray(), Padding = new(9), Margin = new(0, 0, 8, 10) };
        b.SelectedItem = chosen; if (b.SelectedIndex < 0) b.SelectedIndex = 0; AutomationProperties.SetName(b, label); p.Children.Add(b); return b;
    }
    static int N(TextBox b, int min, int max) => int.TryParse(b.Text, out int n) && n >= min && n <= max ? n : throw new Exception($"Enter a number between {min} and {max}.");
    static string Required(TextBox b) => !string.IsNullOrWhiteSpace(b.Text) ? b.Text.Trim() : throw new Exception("Complete the required fields.");
    void Error(Exception ex) => Status.Text = ex is OperationCanceledException ? "Cancelled or timed out." : ex.Message;
    async Task Run(Func<CancellationToken, Task> task, bool stoppable = false)
    {
        if (busy) return;
        busy = true; using var c = new CancellationTokenSource(); cancel = c;
        ChatHost.IsEnabled = Body.IsEnabled = Preferences.IsEnabled = Nav.IsEnabled = Picker.IsEnabled = false; Cancel.Visibility = stoppable ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = "Working…";
        try { await task(c.Token); if (Status.Text == "Working…") Status.Text = ""; }
        catch (Exception ex) { Error(ex); }
        finally { busy = false; cancel = null; ChatHost.IsEnabled = Body.IsEnabled = Preferences.IsEnabled = Nav.IsEnabled = true; Picker.IsEnabled = flushDraft == null; Cancel.Visibility = Visibility.Collapsed; }
    }
    async Task Save()
    {
        try { await Task.Run(() => store.Save(s)); }
        catch { s = await Task.Run(store.Load); ShowPage("Home"); throw new Exception("Save failed. Previous saved library reloaded. Check disk space."); }
    }
    void Change(Action act, string? target = null) => _ = Run(async _ => { act(); await Save(); ShowPage(target ?? page); });
}
