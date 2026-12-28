using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Synapse;

public partial class Shell
{
    static Brush Glow(string color, Point point, double rx, double ry)
    {
        var shade = (Color)ColorConverter.ConvertFromString(color);
        var glow = new RadialGradientBrush(shade, Color.FromArgb(0, shade.R, shade.G, shade.B))
        {
            GradientOrigin = point, Center = point, RadiusX = rx, RadiusY = ry
        };
        glow.Freeze();
        return glow;
    }

    static DoubleAnimation Tween(double from, double to, int ms, int delay = 0, EasingMode mode = EasingMode.EaseOut) =>
        new(from, to, TimeSpan.FromMilliseconds(ms))
        {
            BeginTime = TimeSpan.FromMilliseconds(delay),
            EasingFunction = new CubicEase { EasingMode = mode }
        };

    static void PointOfLight(Canvas canvas, Point at, double radius, string tone, double opacity)
    {
        var dot = new Ellipse { Width = 2 * radius, Height = 2 * radius, Opacity = opacity };
        dot.SetResourceReference(Shape.FillProperty, tone);
        Canvas.SetLeft(dot, at.X - radius);
        Canvas.SetTop(dot, at.Y - radius);
        canvas.Children.Add(dot);
    }

    // The curves are defined in a fixed coordinate system and scale with the page.
    void BuildContours()
    {
        for (int n = 0; n < 11; n++)
        {
            var curve = new PathGeometry();
            var figure = new PathFigure { StartPoint = new(-80, 644 + 19 * n) };
            figure.Segments.Add(new BezierSegment(new(230, 555 + 15 * n), new(314, 825 - 5 * n), new(620, 710 - 9 * n), true));
            figure.Segments.Add(new BezierSegment(new(885, 603 - 12 * n), new(874, 345 + 12 * n), new(1130, 355 - 18 * n), true));
            curve.Figures.Add(figure);
            curve.Freeze();
            var path = new Path { Data = curve, Opacity = .10, StrokeThickness = 1 };
            path.SetResourceReference(Shape.StrokeProperty, n < 5 ? "Good" : "Accent");
            Contours.Children.Add(path);
            if (n % 2 == 0)
            {
                curve.GetPointAtFractionLength(.22 + .069 * n, out var position, out _);
                PointOfLight(Contours, position, n % 4 == 0 ? 3.5 : 2, "Accent", .32);
            }
        }
    }

    void AnimateBrand()
    {
        if (!Motion || !IsLoaded || Opening.IsVisible) return;
        var tilt = new RotateTransform();
        BrandMark.RenderTransform = tilt;
        tilt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new SplineDoubleKeyFrame(-10, TimeSpan.FromMilliseconds(115), new KeySpline(.3, 0, .3, 1)),
                new SplineDoubleKeyFrame(4, TimeSpan.FromMilliseconds(280), new KeySpline(.3, 0, .3, 1)),
                new SplineDoubleKeyFrame(0, TimeSpan.FromMilliseconds(490), new KeySpline(.3, 0, .3, 1))
            }
        });
        var slide = new TranslateTransform();
        BrandName.RenderTransform = slide;
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, 3, TimeSpan.FromMilliseconds(210))
        {
            AutoReverse = true, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
    }

    void DrawOrbits()
    {
        Orbits.Children.Clear();
        for (int i = 0; i < 3; i++)
        {
            var ellipse = new EllipseGeometry(new Point(310, 200), 182 + i * 32, 76 + i * 22)
            {
                Transform = new RotateTransform(-20 + i * 18, 310, 200)
            };
            var path = new Path { Data = ellipse, Stroke = B("Accent"), Opacity = .26, StrokeThickness = 1.3 };
            Orbits.Children.Add(path);
            var orbit = ellipse.GetFlattenedPathGeometry();
            for (int j = 0; j < 4; j++)
            {
                orbit.GetPointAtFractionLength((.09 * i + j * .25) % 1, out Point point, out _);
                PointOfLight(Orbits, point, 3 + (i + j) % 4, j % 2 == 0 ? "Accent" : "Good", .92);
            }
        }
        var rotate = new RotateTransform();
        var scale = new ScaleTransform();
        Orbits.RenderTransform = new TransformGroup { Children = { scale, rotate } };
        rotate.BeginAnimation(RotateTransform.AngleProperty, Tween(-60, 7, 1320));
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, Tween(.23, 1, 740));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, Tween(.23, 1, 740));
        Orbits.BeginAnimation(OpacityProperty, Tween(0, 1, 410));
    }

    internal void PlayIntro()
    {
        if (!Motion) return;
        Opening.Visibility = Visibility.Visible;
        OpeningMark.ApplyTemplate();
        Opening.UpdateLayout();
        DrawOrbits();
        var titleOffset = new TranslateTransform(0, 16);
        OpeningTitle.RenderTransform = titleOffset;
        titleOffset.BeginAnimation(TranslateTransform.YProperty, Tween(16, 0, 430, 220));
        OpeningTitle.Opacity = 0;
        OpeningTitle.BeginAnimation(OpacityProperty, Tween(0, 1, 320, 220));

        var mark = (Path)OpeningMark.Template.FindName("Stroke", OpeningMark);
        mark.StrokeDashArray = new DoubleCollection { 24, 24 };
        mark.StrokeDashOffset = 24;
        mark.BeginAnimation(Shape.StrokeDashOffsetProperty, Tween(24, 0, 590, 100));

        var scale = new ScaleTransform();
        var offset = new TranslateTransform();
        var target = BrandMark.TranslatePoint(new(18, 18), Frame) - OpeningMark.TranslatePoint(new(50, 50), Frame);
        OpeningMark.RenderTransform = new TransformGroup { Children = { scale, offset } };
        var zoom = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new LinearDoubleKeyFrame(.48, TimeSpan.Zero),
                new SplineDoubleKeyFrame(1.08, TimeSpan.FromMilliseconds(330), new KeySpline(.18, .8, .3, 1)),
                new SplineDoubleKeyFrame(1, TimeSpan.FromMilliseconds(560), new KeySpline(.25, 0, .35, 1)),
                new LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(920)),
                new SplineDoubleKeyFrame(.36, TimeSpan.FromMilliseconds(1420), new KeySpline(.55, 0, .2, 1))
            }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, zoom);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, zoom);
        offset.BeginAnimation(TranslateTransform.XProperty, Tween(0, target.X, 500, 920, EasingMode.EaseInOut));
        var fly = Tween(0, target.Y, 500, 920, EasingMode.EaseInOut);
        fly.Completed += (_, _) => EndIntro();
        offset.BeginAnimation(TranslateTransform.YProperty, fly);
        BrandMark.Opacity = 0;
        Veil.BeginAnimation(OpacityProperty, Tween(1, 0, 390, 970, EasingMode.EaseInOut));
    }

    void EndIntro()
    {
        if (Opening.Visibility != Visibility.Visible) return;
        Opening.Visibility = Visibility.Collapsed;
        BrandMark.Opacity = 1;
        AnimateBrand();
    }
}
