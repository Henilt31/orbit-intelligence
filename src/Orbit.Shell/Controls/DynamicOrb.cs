using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;
using Orbit.Core;

namespace Orbit.Shell.Controls;

public sealed class DynamicOrb : Canvas
{
    private readonly Ellipse _core;
    private readonly Ellipse _halo;
    private readonly Ellipse _ringA;
    private readonly Ellipse _ringB;
    private readonly Ellipse _ringC;
    private readonly RotateTransform _ra = new();
    private readonly RotateTransform _rb = new();
    private readonly ScaleTransform _pulse = new(1, 1);
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private double _t;
    private AssistantState _state = AssistantState.Idle;
    public double Amplitude { get; set; }

    public DynamicOrb()
    {
        Width = 112;
        Height = 112;
        ClipToBounds = false;

        _halo = Ball(118, Color.FromArgb(50, 120, 200, 255), Color.FromArgb(0, 80, 40, 180));
        SetLeft(_halo, -3);
        SetTop(_halo, -3);

        _ringA = StrokeEllipse(96, 28, Color.FromArgb(200, 110, 230, 255), _ra);
        SetLeft(_ringA, 8);
        SetTop(_ringA, 42);
        _ringB = StrokeEllipse(28, 96, Color.FromArgb(180, 200, 120, 255), _rb);
        SetLeft(_ringB, 42);
        SetTop(_ringB, 8);
        _ringC = StrokeEllipse(88, 88, Color.FromArgb(70, 255, 210, 160), null);
        SetLeft(_ringC, 12);
        SetTop(_ringC, 12);

        _core = new Ellipse
        {
            Width = 54,
            Height = 54,
            Fill = CoreBrush(),
            Effect = new BlurEffect { Radius = 0.4 },
            RenderTransform = _pulse,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        SetLeft(_core, 29);
        SetTop(_core, 29);

        Children.Add(_halo);
        Children.Add(_ringC);
        Children.Add(_ringA);
        Children.Add(_ringB);
        Children.Add(_core);

        _timer.Tick += (_, _) => Frame();
        _timer.Start();
        Unloaded += (_, _) => _timer.Stop();
    }

    public void Apply(AssistantState state) => _state = state;

    private void Frame()
    {
        _t += 0.045;
        var listen = _state is AssistantState.Listening or AssistantState.Transcribing;
        var think = _state is AssistantState.Thinking or AssistantState.Planning;
        var exec = _state == AssistantState.Executing;
        var speed = listen ? 2.4 : think ? 0.55 : exec ? 1.8 : 0.7;
        var amp = listen ? 0.18 + Amplitude * 0.35 : think ? 0.08 : 0.05;
        _ra.Angle += speed * 2.2;
        _rb.Angle -= speed * 1.6;
        var s = 1 + amp * (0.5 + 0.5 * Math.Sin(_t * (listen ? 6 : 2)));
        _pulse.ScaleX = s;
        _pulse.ScaleY = s;
        _halo.Opacity = 0.45 + 0.35 * (0.5 + 0.5 * Math.Sin(_t * 1.4));
        _core.Fill = _state switch
        {
            AssistantState.Error => WarmBrush(255, 140, 110),
            AssistantState.Success => WarmBrush(160, 255, 210),
            AssistantState.Listening => CoreBrush(),
            AssistantState.Executing => WarmBrush(190, 150, 255),
            _ => CoreBrush()
        };
    }

    private static Ellipse StrokeEllipse(double w, double h, Color c, RotateTransform? rot)
    {
        var e = new Ellipse
        {
            Width = w,
            Height = h,
            Stroke = new SolidColorBrush(c),
            StrokeThickness = 1.6,
            Fill = System.Windows.Media.Brushes.Transparent,
            RenderTransformOrigin = new Point(0.5, 0.5),
            Effect = new BlurEffect { Radius = 1.2 }
        };
        if (rot is not null) e.RenderTransform = rot;
        return e;
    }

    private static Ellipse Ball(double size, Color a, Color b)
    {
        var g = new RadialGradientBrush(a, b) { GradientOrigin = new Point(0.35, 0.3) };
        return new Ellipse
        {
            Width = size,
            Height = size,
            Fill = g,
            Effect = new BlurEffect { Radius = 14 }
        };
    }

    private static RadialGradientBrush CoreBrush()
        => new(Color.FromRgb(236, 252, 255), Color.FromRgb(70, 140, 220))
        {
            GradientOrigin = new Point(0.32, 0.28)
        };

    private static RadialGradientBrush WarmBrush(byte r, byte g, byte b)
        => new(Color.FromRgb(255, 255, 255), Color.FromRgb(r, g, b))
        {
            GradientOrigin = new Point(0.32, 0.28)
        };
}
