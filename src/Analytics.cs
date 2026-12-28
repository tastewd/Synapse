using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Synapse;

public partial class Shell
{
    void Stats()
    {
        var history = s.History.Where(a => a.Deck == s.Current).ToList();
        var week = Learning.Week(history, DateTime.Today);
        int total = week.Sum(d => d.Total), scored = week.Sum(d => d.Scored), right = week.Sum(d => d.Correct);
        var chart = Box();
        Section(chart, "Last 7 days");
        var summary = new UniformGrid { Rows = 1, Margin = new(0, 16, 0, 12) };
        chart.Children.Add(summary);
        void Stat(string label, string value, string tone)
        {
            var cell = new StackPanel();
            summary.Children.Add(cell);
            T(cell, value, 28, tone, true).Margin = new(0, 0, 0, 2);
            Hint(cell, label);
        }
        Stat("Cards reviewed", total.ToString(), "Accent");
        Stat("Correct answers", scored == 0 ? "—" : $"{right} / {scored}", "Good");
        Stat("Days studied", $"{week.Count(d => d.Total > 0)} / 7", "Ink");
        int peak = Math.Max(1, week.Max(d => d.Total));
        var bars = new UniformGrid { Rows = 1, Margin = new(0, 10, 0, 8) };
        chart.Children.Add(bars);
        foreach (var day in week)
        {
            bool today = day.Day == DateTime.Today;
            var column = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
            bars.Children.Add(column);
            var label = $"{day.Day:D}  ·  {day.Total} reviews";
            if (day.Scored > 0) label += $"  ·  {day.Correct} of {day.Scored} correct";
            column.ToolTip = label;
            column.Background = Brushes.Transparent;
            AutomationProperties.SetName(column, label);
            var count = T(column, day.Total.ToString(), 15, today ? "Accent" : "Ink", true);
            count.TextAlignment = TextAlignment.Center;
            var scale = new ScaleTransform();
            var bar = new Border
            {
                CornerRadius = new(8, 8, 3, 3), Height = Math.Max(3, 146.0 * day.Total / peak),
                Margin = new(6, 0, 6, 9), MaxWidth = 58, Background = B(day.Total == 0 ? "Edge" : today ? "Primary" : "Accent"),
                Opacity = today ? 1 : .75, RenderTransform = scale, RenderTransformOrigin = new(.5, 1)
            };
            column.Children.Add(bar);
            if (Motion && day.Total != 0)
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(360))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
            var date = T(column, today ? "Today" : day.Day.ToString("ddd"), 14, today ? "Accent" : "Muted", today);
            date.TextAlignment = TextAlignment.Center;
        }
        Hint(chart, total == 0 ? "Study a card to start your graph." : "Each bar counts reviews. Only answers you type or select count toward accuracy.");
        var ids = history.Where(a => a.Correct != null || a.Rating > 0)
            .GroupBy(a => a.CardId).Select(group => group.Last())
            .Where(a => a.Correct == false || a.Rating == 1).Select(a => a.CardId).ToHashSet();
        var retry = Cards.Where(c => ids.Contains(c.Id)).ToList();
        if (retry.Count != 0)
        {
            var review = Box();
            Section(review, "Worth another look");
            foreach (var c in retry.Take(3)) T(review, c.Front);
            Btn(Row(review), "Practice " + CountLabel(retry.Count, "card"), () => Practice(retry), true);
        }
        var actions = Row(Body);
        if (Cards.Count == 0) NoCards();
        else if (retry.Count == 0) WithIcon(Btn(actions, "Study now", () => ShowPage("Study"), true), "\uE768");
        if (history.Count == 0) return;

        var log = new StackPanel { Margin = new(0, 14, 0, 0), Visibility = Visibility.Collapsed };
        Body.Children.Add(log);
        var toggle = Btn(actions, "Study history", () =>
        {
            log.Visibility = log.IsVisible ? Visibility.Collapsed : Visibility.Visible;
            if (!log.IsVisible || log.Children.Count != 0) return;
            var items = Box(log);
            foreach (var attempt in history.AsEnumerable().Reverse().Take(40))
            {
                string result = attempt.Correct switch
                {
                    true => "Correct",
                    false => "Missed",
                    null when attempt.Mode == "Exam" => "Skipped",
                    null when attempt.Rating == 1 => "Practice again",
                    _ => "Self-review"
                };
                Hint(items, $"{attempt.At.ToLocalTime():g}   ·   {result}");
                T(items, attempt.Prompt, 16, "Ink", true).Margin = new(0, 0, 0, 16);
            }
        });
        log.IsVisibleChanged += (_, _) => toggle.Content = log.IsVisible ? "Hide history" : "Study history";
    }
}
