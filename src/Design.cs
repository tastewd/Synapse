using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Synapse;

public partial class Shell
{
    bool Motion => !s.ReduceMotion && SystemParameters.ClientAreaAnimation;

    void MinimizeWindow(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    void CloseWindow(object sender, RoutedEventArgs e) => Close();
    void ToggleSize(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    void UpdateChrome()
    {
        bool max = WindowState == WindowState.Maximized;
        Frame.Margin = max ? SystemParameters.WindowResizeBorderThickness : new Thickness(0);
        MaxButton.Content = max ? "\uE923" : "\uE922";
        AutomationProperties.SetName(MaxButton, max ? "Restore" : "Maximize");
    }

    internal static void Palette(bool dark)
    {
        var resources = Application.Current.Resources;
        void Set(string name, string light, string night) => resources[name] = ColorOf(dark ? night : light);
        Set("Canvas", "#FAF8F6", "#141421");
        resources["Sky"] = Glow(dark ? "#624F3C9B" : "#8CBDADFF", new(.82, .01), .68, .68);
        resources["Tide"] = Glow(dark ? "#422A8D9B" : "#7F90DEDD", new(.84, 1.11), .83, .55);
        Set("Rail", "#FEFDFB", "#191925");
        Set("Ink", "#1C1C33", "#F6F5FF");
        Set("Surface", "#FFFFFF", "#222331");
        Set("Field", "#FAFAFD", "#181923");
        Set("Soft", "#ECECF6", "#303143");
        Set("Muted", "#60627B", "#B0B2C9");
        Set("Edge", "#E1E2EE", "#303243");
        Set("Line", "#C8CADE", "#4C4F68");
        Set("Hover", "#125535DF", "#1ABDAFFF");
        Set("Selected", "#ECE8FF", "#373052");
        Set("Accent", "#5937CB", "#B7A6FF");
        Set("Primary", "#6242D8", "#7052DE");
        Set("Good", "#08715D", "#6FE3C2");
        Set("GoodTint", "#E2F7EF", "#173C39");
        Set("Miss", "#A23E2B", "#FFAE98");
        Set("MissTint", "#FFF0E9", "#462B2B");
    }

    void Hover(Button button, bool active)
    {
        if (!Motion || button.Template?.FindName("Tint", button) is not Border tint) return;
        tint.BeginAnimation(OpacityProperty, new DoubleAnimation(active ? 0 : 1, active ? 1 : 0, TimeSpan.FromMilliseconds(active ? 100 : 165))
        {
            FillBehavior = FillBehavior.Stop
        });
    }

    void Enter(FrameworkElement element, double offset = 12, int delay = 0)
    {
        element.BeginAnimation(OpacityProperty, null);
        element.Opacity = 1;
        var move = new TranslateTransform();
        element.RenderTransform = move;
        if (!Motion) return;
        element.Opacity = 0;
        element.BeginAnimation(OpacityProperty, Tween(0, 1, 175, delay));
        move.Y = offset;
        move.BeginAnimation(TranslateTransform.YProperty, Tween(offset, 0, 270, delay));
    }

    TextBlock Glyph(string glyph, int size = 17) => new()
    {
        FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        FontWeight = FontWeights.Normal, Text = glyph, FontSize = size, VerticalAlignment = VerticalAlignment.Center
    };

    void WithIcon(Button button, string glyph)
    {
        string label = (string)button.Content;
        AutomationProperties.SetName(button, label);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Glyph(glyph));
        row.Children.Add(new TextBlock { Text = label, Margin = new(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        button.Content = row;
    }

    void Bar(Panel parent, int value, int max)
    {
        double fraction = Math.Clamp((double)value / Math.Max(1, max), 0, 1);
        var scale = new ScaleTransform(fraction, 1);
        var fill = new Border { Background = B("Accent"), CornerRadius = new(4), RenderTransform = scale };
        var track = new Border { Child = fill, Background = B("Soft"), Height = 7, CornerRadius = new(4), Margin = new(0, 8, 0, 16) };
        AutomationProperties.SetName(track, $"{value} of {max}");
        parent.Children.Add(track);
        if (Motion)
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(Math.Max(0, fraction - 1.0 / Math.Max(1, max)), fraction, TimeSpan.FromMilliseconds(260)));
    }

    internal static bool Dialog(string title, string message, string accept, Window? owner = null, bool cancel = true)
    {
        var panel = new StackPanel { Margin = new(26) };
        var window = new Window
        {
            Owner = owner, Width = 430, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            ShowInTaskbar = owner == null, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            Title = title, FontFamily = new("Segoe UI Variable Text, Segoe UI"), FontSize = 15,
            Foreground = B("Ink"), Background = Brushes.Transparent, AllowsTransparency = true,
            Content = new Border { CornerRadius = new(18), Background = B("Surface"), BorderBrush = B("Line"), BorderThickness = new(1), Child = panel }
        };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 22, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = B("Muted"), Margin = new(0, 12, 0, 20) });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        panel.Children.Add(actions);
        if (cancel) actions.Children.Add(new Button { Content = "Cancel", MinWidth = 94, IsCancel = true });
        var ok = new Button { Content = accept, Background = B("Primary"), Foreground = Brushes.White, MinWidth = 94, Margin = new(0, 4, 0, 4) };
        ok.Click += (_, _) => window.DialogResult = true;
        actions.Children.Add(ok);
        window.Loaded += (_, _) => { actions.Children[0].Focus(); if (owner is Shell shell) shell.Enter(panel, 6); };
        return window.ShowDialog() == true;
    }

    bool Confirm(string msg, string accept = "Continue", string title = "Are you sure?") => Dialog(title, msg, accept, this);
}
