using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
namespace Synapse;

public partial class Shell : Window
{
    readonly Store store;
    Library s;
    string page = "Home";
    bool loading, busy;
    CancellationTokenSource? cancel;
    readonly string[] pages = ["Home", "Library", "Flashcards", "Study", "AI Tutor", "Examinations", "Analytics", "Settings"];
    readonly string[] icons = ["\uE80F", "\uE8F1", "\uE8A5", "\uE768", "\uE8BD", "\uE9D5", "\uE9D9", "\uE713"];
    readonly string[] colors = ["#6441D9", "#117768", "#B44935", "#345CB7", "#9B3987"];
    static Brush ColorOf(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
    Brush B(string k) => (Brush)Resources[k];
    Deck D => s.Decks.First(d => d.Id == s.Current);
    List<Card> Cards => s.Cards.Where(c => c.Deck == s.Current && !c.Archived).ToList();
    IEnumerable<Source> Sources => s.Sources.Where(x => x.Deck == s.Current);
    Dictionary<string, Attempt> schedule = [];
    DateTime Now => DateTime.UtcNow;
    bool Due(Card c) => !schedule.TryGetValue(c.Id, out var a) || a.Next <= Now;
    public Shell(Store db, Library data)
    {
        store = db; s = data; InitializeComponent();
        Picker.SelectionChanged += (_, _) => { if (!loading && !busy && Picker.SelectedItem is Deck d) { s.Current = d.Id; ShowPage(page); } };
        Cancel.Click += (_, _) => cancel?.Cancel();
        Closing += (_, e) => { if (flushDraft != null && !busy) { e.Cancel = true; var f = flushDraft; flushDraft = null; f(); return; } if (busy) { cancel?.Cancel(); e.Cancel = true; Status.Text = "Wait for the current operation to finish, then close again."; } };
        PreviewKeyDown += Keys;
        ShowPage("Home");
    }
    internal void Smoke()
    {
        foreach (bool dark in new[] { true, false })
        {
            s.Dark = dark;
            foreach (var v in pages) { ShowPage(v); UpdateLayout(); }
            Start("Recall", 3); shortcut?.Invoke(); UpdateLayout();
            Edit(null); UpdateLayout();
            Note(null, "Science", "Example"); UpdateLayout();
            ExamPage(new Exam { Deck = s.Current, Items = Cards }); UpdateLayout();
        }
    }
    void Theme()
    {
        bool n = s.Dark;
        Resources["Canvas"] = ColorOf(n ? "#111421" : "#F5F6FB"); Resources["Ink"] = ColorOf(n ? "#F4F4FC" : "#1D2038");
        Resources["Surface"] = ColorOf(n ? "#1E2334" : "#FFFFFF"); Resources["Soft"] = ColorOf(n ? "#32374F" : "#EBECF7");
        Resources["Muted"] = ColorOf(n ? "#B6BBD5" : "#606680"); Resources["Edge"] = ColorOf(n ? "#454A62" : "#DCDFEB");
        Resources["Accent"] = ColorOf(n ? "#B9AAFF" : "#5835C2");
    }
    Action? flushDraft;
    void ShowPage(string name)
    {
        flushDraft = null;
        page = name; loading = true; Theme(); timer.Stop(); shortcut = null; rate = null;
        Body.Children.Clear(); Nav.Children.Clear(); Scroll.ScrollToTop(); Heading.Text = name; Status.Text = "";
        var decks = s.Decks.Where(x => !x.Archived).ToList();
        if (!decks.Any(x => x.Id == s.Current)) s.Current = decks.First().Id;
        Picker.DisplayMemberPath = "Name"; Picker.ItemsSource = decks; Picker.SelectedItem = D; Picker.IsEnabled = true; Nav.IsEnabled = true;
        Connection.Text = s.AI.Enabled ? "●  AI configured\n" + s.AI.Model : "○  AI off  ·  Local library";
        schedule = s.History.Where(x => x.Next != null).GroupBy(x => x.CardId).ToDictionary(x => x.Key, x => x.Last());
        for (int i = 0; i < pages.Length; i++)
        {
            var p = pages[i]; var b = Btn(Nav, p, () => ShowPage(p), p == name);
            b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(12, 11, 6, 11);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), Text = icons[i], Margin = new Thickness(0, 4, 12, 0) });
            row.Children.Add(new TextBlock { Text = p }); b.Content = row; AutomationProperties.SetName(b, p);
            if (p != name) b.Background = Brushes.Transparent;
        }
        loading = false;
        switch (name)
        {
            case "Home": Home(); break;
            case "Library": LibraryPage(); break;
            case "Flashcards": Flashcards(); break;
            case "Study": Study(); break;
            case "AI Tutor": Tutor(); break;
            case "Examinations": Exams(); break;
            case "Analytics": Stats(); break;
            case "Settings": Settings(); break;
        }
    }
    void Clear(string h) { Heading.Text = h; Body.Children.Clear(); Scroll.ScrollToTop(); shortcut = null; rate = null; }
    StackPanel Box(Panel? parent = null, string? color = null)
    {
        var p = new StackPanel();
        (parent ?? Body).Children.Add(new Border { CornerRadius = new(16), Padding = new(22), BorderThickness = new(1), BorderBrush = B("Edge"), Background = color == null ? B("Surface") : ColorOf(color), Child = p, Margin = new(0, 0, 0, 15) });
        return p;
    }
    TextBlock T(Panel p, string t, int size = 15, string key = "Ink", bool bold = false)
    {
        var a = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, FontSize = size, Foreground = key.StartsWith("#") ? ColorOf(key) : B(key), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new(0, 2, 0, 8) };
        p.Children.Add(a); return a;
    }
    void Section(Panel p, string t) => T(p, t, 20, "Ink", true);
    void Hint(Panel p, string t) => T(p, t, 14, "Muted");
    WrapPanel Row(Panel p) { WrapPanel w = new(); p.Children.Add(w); return w; }
    Button Btn(Panel p, string text, Action action, bool primary = false)
    {
        Button b = new() { Content = text };
        if (primary) { b.Background = ColorOf("#6244D7"); b.Foreground = Brushes.White; }
        b.Click += (_, _) =>
        {
            if (!busy) try
                {
                    if (flushDraft != null && p == Nav)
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
    bool Confirm(string msg) => MessageBox.Show(this, msg, "Synapse", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
    void Error(Exception ex) => Status.Text = ex is OperationCanceledException ? "Cancelled or timed out." : ex.Message;
    async Task Run(Func<CancellationToken, Task> task, bool stoppable = false)
    {
        if (busy) return;
        busy = true; using var c = new CancellationTokenSource(); cancel = c;
        Body.IsEnabled = Nav.IsEnabled = Picker.IsEnabled = false; Cancel.Visibility = stoppable ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = "Working…";
        try { await task(c.Token); if (Status.Text == "Working…") Status.Text = "Saved locally"; }
        catch (Exception ex) { Error(ex); }
        finally { busy = false; cancel = null; Body.IsEnabled = Nav.IsEnabled = true; Picker.IsEnabled = flushDraft == null; Cancel.Visibility = Visibility.Collapsed; }
    }
    async Task Save()
    {
        try { await Task.Run(() => store.Save(s)); }
        catch { s = await Task.Run(store.Load); ShowPage("Home"); throw new Exception("Save failed. Previous saved library reloaded. Check disk space."); }
    }
    void Change(Action act, string? target = null) => _ = Run(async _ => { act(); await Save(); ShowPage(target ?? page); });
    void Home()
    {
        var p = Box(null, "#4934AD"); var done = s.History.Count(a => a.At.ToLocalTime().Date == DateTime.Today);
        T(p, "YOUR NEXT SESSION", 13, "#E2DCFF", true); T(p, D.Name, 32, "#FFFFFF", true);
        T(p, $"{D.Subject}   /   {D.Topic}     •     {Cards.Count(Due)} new or due", 16, "#FFFFFF");
        var r = Row(p); Btn(r, "Start review   →", () => Start("Due", s.Goal));
        Btn(r, "Add materials", () => ShowPage("Library"));
        p = Box(); Section(p, $"Today     {done} / {s.Goal} activities"); Bar(p, done, s.Goal);
        Hint(p, done >= s.Goal ? "Goal reached. This is a good stopping point." : "Choose a comfortable goal in Settings. Missing a day costs nothing.");
        if (s.Exams.Any(e => e.Finished == null)) Btn(p, "Resume practice exam", () => ShowPage("Examinations"), true);
        Section(Body, "Your decks");
        var grid = Row(Body); int i = 0;
        var active = s.Cards.Where(x => !x.Archived).ToLookup(x => x.Deck);
        foreach (var d in s.Decks.Where(x => !x.Archived))
        {
            var panel = new StackPanel { Width = 207, Margin = new(0, 0, 14, 0) }; grid.Children.Add(panel);
            var box = Box(panel); var c = colors[i++ % colors.Length];
            box.Children.Add(new Border { Height = 7, Background = ColorOf(c), CornerRadius = new(4), Margin = new(0, 0, 0, 12) });
            Hint(box, d.Subject); Section(box, d.Name); Hint(box, $"{active[d.Id].Count()} cards · {active[d.Id].Count(Due)} ready");
            Btn(box, "Open deck", () => { s.Current = d.Id; ShowPage("Study"); });
        }
        Section(Body, "Recent activity");
        foreach (var a in s.History.AsEnumerable().Reverse().Take(3)) Hint(Body, $"{a.At.ToLocalTime():g}    {a.Mode}   ·   {a.Prompt}");
        foreach (var a in s.Sources.AsEnumerable().Reverse().Take(3)) Hint(Body, "Imported   ·   " + a.Title);
    }
    void Bar(Panel p, int n, int max) => p.Children.Add(new ProgressBar { Height = 8, Maximum = Math.Max(1, max), Value = Math.Min(n, max), Foreground = B("Accent"), Background = B("Soft"), Margin = new(0, 6, 0, 13) });
}
