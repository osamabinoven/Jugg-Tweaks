using System;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;

namespace JuggTweaks.Views;

public partial class StarFieldBackground : System.Windows.Controls.UserControl
{
    private DispatcherTimer? _timer;
    private readonly Random _rng = new();
    private bool _active;

    private static readonly Color[] _colors =
    {
        Color.FromRgb(200, 100, 255), Color.FromRgb(160, 80, 240),
        Color.FromRgb(100, 180, 255), Color.FromRgb(80, 140, 240),
        Color.FromRgb(255, 100, 200), Color.FromRgb(240, 80, 180),
        Color.FromRgb(180, 200, 255), Color.FromRgb(140, 160, 240),
    };

    public StarFieldBackground()
    {
        InitializeComponent();
    }

    public void Activate()
    {
        try { Deactivate(); }
        catch { }
        try
        {
            _active = true;
            if (_timer == null) { _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) }; _timer.Tick += Tick; }
            Rebuild();
            _timer.Start();
        }
        catch { _active = false; }
    }

    public void Deactivate()
    {
        _active = false;
        try { _timer?.Stop(); }
        catch { }
        try { StarCanvas.Children.Clear(); }
        catch { }
    }

    private void Rebuild()
    {
        try { StarCanvas.Children.Clear(); } catch { }
        var w = Math.Max(ActualWidth, 1);
        var h = Math.Max(ActualHeight, 1);
        if (w < 1) w = 1200;
        if (h < 1) h = 800;
        int count = Math.Clamp(App.StarCount, 10, 200);
        double sm = Math.Clamp(App.StarSizeMult, 0.2, 5.0);
        double vm = Math.Clamp(App.StarSpeedMult, 0.2, 5.0);
        for (int i = 0; i < count; i++)
        {
            var color = _colors[_rng.Next(_colors.Length)];
            int pts = 4 + _rng.Next(2);
            double r = (2 + _rng.NextDouble() * 5) * sm;
            double blur = (4 + _rng.NextDouble() * 6) * sm;
            double op = 0.3 + _rng.NextDouble() * 0.4;
            var star = new Path
            {
                Data = StarShape(pts, r),
                Fill = new SolidColorBrush(color) { Opacity = op },
                Opacity = op,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = new RotateTransform(_rng.NextDouble() * 360),
                Effect = new DropShadowEffect { Color = color, BlurRadius = blur, ShadowDepth = 0, Opacity = 0.6 + _rng.NextDouble() * 0.3 },
                Stretch = Stretch.Uniform,
                Width = r * 2 + 4, Height = r * 2 + 4
            };
            double x = _rng.NextDouble() * w, y = _rng.NextDouble() * h;
            star.Tag = new double[] { x, y, (_rng.NextDouble() - 0.5) * 1.2 * vm, (_rng.NextDouble() - 0.5) * 1.2 * vm, (_rng.NextDouble() - 0.5) * 3 * vm, op, _rng.NextDouble() * Math.PI * 2 };
            try { StarCanvas.Children.Add(star); } catch { }
            Canvas.SetLeft(star, x);
            Canvas.SetTop(star, y);
        }
    }

    private static Geometry StarShape(int pts, double r)
    {
        var s = new PathSegmentCollection();
        for (int i = 1; i <= pts * 2; i++)
        {
            double a = i * Math.PI / pts - Math.PI / 2, d = i % 2 == 0 ? r : r * 0.35;
            s.Add(new LineSegment(new System.Windows.Point(Math.Cos(a) * d, Math.Sin(a) * d), true));
        }
        return new PathGeometry(new[] { new PathFigure(new System.Windows.Point(0, -r), s, true) });
    }

    private void Tick(object? sender, EventArgs e)
    {
        if (!_active) return;
        try
        {
            var w = Math.Max(ActualWidth, 1);
            var h = Math.Max(ActualHeight, 1);
            if (w < 1) w = 1200;
            if (h < 1) h = 800;
            foreach (var c in StarCanvas.Children)
            {
                if (c is not Path star || star.Tag is not double[] d) continue;
                d[0] += d[2]; d[1] += d[3];
                if (d[0] < -30) d[0] = w + 30; if (d[0] > w + 30) d[0] = -30;
                if (d[1] < -30) d[1] = h + 30; if (d[1] > h + 30) d[1] = -30;
                Canvas.SetLeft(star, d[0]);
                Canvas.SetTop(star, d[1]);
                if (star.RenderTransform is RotateTransform rt) rt.Angle = (rt.Angle + d[4]) % 360;
                d[6] += 0.04;
                star.Opacity = d[5] + Math.Sin(d[6]) * 0.12;
            }
        }
        catch { }
    }
}
