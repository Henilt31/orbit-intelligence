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

/// <summary>Apple-style glass orb — sharp iridescent ribbon lights, transparent outside sphere.</summary>
public sealed class SiriOrb : System.Windows.Controls.UserControl
{
    private readonly double _size;
    private readonly Canvas _canvas;
    private readonly Ellipse _sphereBase;
    private readonly Ellipse[] _folds = new Ellipse[4];
    private readonly Path[] _ribbonGlow = new Path[4];
    private readonly Path[] _ribbonSharp = new Path[4];
    private readonly Ellipse _coreFlash;
    private readonly Ellipse _specTop;
    private readonly Ellipse _specRim;
    private readonly Ellipse _glassRim;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private double _phase;
    private AssistantState _state = AssistantState.Idle;

    public const double DefaultSize = 34;
    public const double PillSize = 40;
    public const double VoiceSize = 62;

    public SiriOrb(double size = PillSize)
    {
        _size = size;
        Width = size;
        Height = size;
        Clip = new EllipseGeometry(new Rect(0, 0, size, size));
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;

        _canvas = new Canvas
        {
            Width = size,
            Height = size,
            Clip = new EllipseGeometry(new Rect(0, 0, size, size))
        };

        _sphereBase = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.34, 0.28),
                Center = new Point(0.34, 0.28),
                RadiusX = 1,
                RadiusY = 1,
                GradientStops = new GradientStopCollection
                {
                    new(Color.FromArgb(255, 28, 16, 62), 0),
                    new(Color.FromArgb(255, 14, 8, 36), 0.5),
                    new(Color.FromArgb(255, 6, 4, 16), 1)
                }
            }
        };
        _canvas.Children.Add(_sphereBase);

        var foldColors = new[]
        {
            (Color.FromArgb(220, 255, 80, 200), Color.FromArgb(0, 255, 80, 200)),
            (Color.FromArgb(200, 100, 60, 255), Color.FromArgb(0, 100, 60, 255)),
            (Color.FromArgb(190, 40, 140, 255), Color.FromArgb(0, 40, 140, 255)),
            (Color.FromArgb(170, 255, 160, 80), Color.FromArgb(0, 255, 160, 80)),
        };

        for (var i = 0; i < _folds.Length; i++)
        {
            var (c0, c1) = foldColors[i];
            var w = size * (0.62 - i * 0.04);
            var h = size * (0.44 - i * 0.03);
            _folds[i] = new Ellipse
            {
                Width = w,
                Height = h,
                Fill = new RadialGradientBrush
                {
                    GradientOrigin = new Point(0.4, 0.35),
                    Center = new Point(0.4, 0.35),
                    RadiusX = 0.8,
                    RadiusY = 0.8,
                    GradientStops = new GradientStopCollection { new(c0, 0), new(c1, 0.85) }
                },
                Effect = new BlurEffect { Radius = 3.5 },
                Opacity = 0.9 - i * 0.08
            };
            _canvas.Children.Add(_folds[i]);
        }

        var sharpColors = new[]
        {
            new[] { Color.FromArgb(255, 255, 200, 255), Color.FromArgb(200, 255, 60, 180) },
            new[] { Color.FromArgb(255, 200, 180, 255), Color.FromArgb(180, 120, 60, 255) },
            new[] { Color.FromArgb(255, 180, 220, 255), Color.FromArgb(160, 40, 120, 255) },
            new[] { Color.FromArgb(255, 255, 220, 160), Color.FromArgb(150, 255, 120, 80) },
        };

        for (var i = 0; i < _ribbonGlow.Length; i++)
        {
            var (a, b) = (sharpColors[i][0], sharpColors[i][1]);
            _ribbonGlow[i] = new Path
            {
                Stroke = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection { new(a, 0), new(b, 1) }
                },
                StrokeThickness = size * 0.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Effect = new BlurEffect { Radius = 5 },
                Opacity = 0.65
            };
            _ribbonSharp[i] = new Path
            {
                Stroke = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 1),
                    EndPoint = new Point(1, 0),
                    GradientStops = new GradientStopCollection
                    {
                        new(Color.FromArgb(255, 255, 255, 255), 0),
                        new(Color.FromArgb(220, 255, 180, 255), 0.4),
                        new(Color.FromArgb(100, 180, 100, 255), 1)
                    }
                },
                StrokeThickness = size * 0.07,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = 0.95
            };
            _canvas.Children.Add(_ribbonGlow[i]);
            _canvas.Children.Add(_ribbonSharp[i]);
        }

        _coreFlash = new Ellipse
        {
            Width = size * 0.35,
            Height = size * 0.35,
            Fill = new RadialGradientBrush
            {
                GradientStops = new GradientStopCollection
                {
                    new(Color.FromArgb(140, 255, 120, 220), 0),
                    new(Color.FromArgb(0, 80, 40, 200), 1)
                }
            },
            Effect = new BlurEffect { Radius = 4 },
            Opacity = 0.7
        };
        _canvas.Children.Add(_coreFlash);

        _specTop = new Ellipse
        {
            Width = size * 0.5,
            Height = size * 0.26,
            Fill = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new(Color.FromArgb(90, 255, 255, 255), 0),
                    new(Color.FromArgb(0, 255, 255, 255), 1)
                }
            }
        };
        Canvas.SetLeft(_specTop, size * 0.14);
        Canvas.SetTop(_specTop, size * 0.05);
        _canvas.Children.Add(_specTop);

        _specRim = new Ellipse
        {
            Width = size * 0.22,
            Height = size * 0.1,
            Fill = new SolidColorBrush(Color.FromArgb(50, 200, 220, 255)),
            Opacity = 0.5
        };
        Canvas.SetLeft(_specRim, size * 0.62);
        Canvas.SetTop(_specRim, size * 0.78);
        _canvas.Children.Add(_specRim);

        _glassRim = new Ellipse
        {
            Width = size - 1,
            Height = size - 1,
            StrokeThickness = 1.2,
            Stroke = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new(Color.FromArgb(120, 255, 255, 255), 0),
                    new(Color.FromArgb(40, 160, 200, 255), 0.35),
                    new(Color.FromArgb(20, 255, 255, 255), 0.6),
                    new(Color.FromArgb(70, 255, 180, 255), 0.85),
                    new(Color.FromArgb(30, 255, 255, 255), 1)
                }
            },
            Fill = System.Windows.Media.Brushes.Transparent
        };
        Canvas.SetLeft(_glassRim, 0.5);
        Canvas.SetTop(_glassRim, 0.5);
        _canvas.Children.Add(_glassRim);

        Content = _canvas;

        _timer.Tick += (_, _) => Animate();
        _timer.Start();
        Unloaded += (_, _) => _timer.Stop();
    }

    public void SetState(AssistantState state) => _state = state;

    private void Animate()
    {
        _phase += 0.032;
        var listen = _state is AssistantState.Listening or AssistantState.Transcribing or AssistantState.Activating;
        var think = _state is AssistantState.Thinking or AssistantState.Planning;
        var speed = listen ? 2.1 : think ? 1.35 : 0.95;
        var cx = _size * 0.5;
        var cy = _size * 0.5;

        for (var i = 0; i < _folds.Length; i++)
        {
            var a = _phase * speed + i * 1.45;
            var orbit = _size * (0.1 + i * 0.022);
            var x = cx + orbit * Math.Cos(a * 1.15) + Math.Sin(_phase * 1.3 + i) * 1.8 - _folds[i].Width / 2;
            var y = cy + orbit * 0.68 * Math.Sin(a * 0.92 + i * 0.35) + Math.Cos(_phase * 1.1 + i) * 1.4 - _folds[i].Height / 2;
            Canvas.SetLeft(_folds[i], x);
            Canvas.SetTop(_folds[i], y);
            _folds[i].Opacity = (listen ? 0.95 : think ? 0.85 : 0.78) - i * 0.06
                + 0.1 * Math.Sin(_phase * 3 + i * 0.8);
        }

        for (var i = 0; i < _ribbonGlow.Length; i++)
        {
            var geom = BuildRibbon(_phase * speed, i);
            _ribbonGlow[i].Data = geom;
            _ribbonSharp[i].Data = geom;
            var pulse = 0.55 + 0.35 * Math.Sin(_phase * 3.5 + i * 1.2);
            _ribbonGlow[i].Opacity = pulse * (listen ? 0.85 : 0.6);
            _ribbonSharp[i].Opacity = 0.7 + 0.3 * Math.Sin(_phase * 4 + i);
        }

        _coreFlash.Opacity = listen ? 0.65 + 0.35 * Math.Sin(_phase * 4.5)
            : think ? 0.55 + 0.2 * Math.Sin(_phase * 3.2) : 0.45 + 0.15 * Math.Sin(_phase * 2);
        Canvas.SetLeft(_coreFlash, cx - _coreFlash.Width / 2 + Math.Sin(_phase) * 2);
        Canvas.SetTop(_coreFlash, cy - _coreFlash.Height / 2 + Math.Cos(_phase * 0.85) * 1.5);

        _glassRim.Opacity = 0.8 + 0.15 * Math.Sin(_phase * 1.5);
        _specTop.Opacity = 0.5 + 0.25 * Math.Sin(_phase * 1.2);
        _specRim.Opacity = 0.35 + 0.2 * Math.Sin(_phase * 0.9 + 1);
    }

    private PathGeometry BuildRibbon(double phase, int index)
    {
        var s = _size;
        var cx = s * 0.5;
        var cy = s * 0.5;
        var a = phase + index * 1.57;
        var spread = 0.85 + index * 0.12;

        var x0 = cx + s * 0.12 * Math.Cos(a) * spread;
        var y0 = cy + s * 0.1 * Math.Sin(a) * spread;

        var x1 = cx + s * 0.34 * Math.Cos(a + 0.7 + index * 0.25);
        var y1 = cy - s * 0.24 * Math.Sin(a + 0.35);

        var x2 = cx - s * 0.28 * Math.Cos(a + 1.1 + index * 0.2);
        var y2 = cy + s * 0.3 * Math.Sin(a + 0.75 + index * 0.15);

        var x3 = cx + s * 0.2 * Math.Cos(a + 1.9 + index * 0.3);
        var y3 = cy + s * 0.34 * Math.Sin(a + 1.4 + index * 0.2);

        var fig = new PathFigure { StartPoint = new Point(x0, y0), IsClosed = false };
        fig.Segments.Add(new BezierSegment(new Point(x1, y1), new Point(x2, y2), new Point(x3, y3), true));
        return new PathGeometry { Figures = { fig }, FillRule = FillRule.Nonzero };
    }
}
