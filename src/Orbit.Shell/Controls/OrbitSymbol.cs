using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;
using Orbit.Core;

namespace Orbit.Shell.Controls;

public sealed class OrbitSymbol : Canvas
{
    private readonly RotateTransform _a = new();
    private readonly RotateTransform _b = new();
    private readonly Ellipse _pulse;
    private Storyboard? _board;

    public OrbitSymbol()
    {
        Width = 84;
        Height = 84;
        var ring = new Ellipse
        {
            Width = 70,
            Height = 70,
            Stroke = new SolidColorBrush(Color.FromArgb(40, 126, 231, 242)),
            StrokeThickness = 1.2
        };
        SetLeft(ring, 7);
        SetTop(ring, 7);

        var orbitA = new Ellipse
        {
            Width = 70,
            Height = 22,
            Stroke = new SolidColorBrush(Color.FromArgb(210, 126, 231, 242)),
            StrokeThickness = 1.5,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = _a
        };
        SetLeft(orbitA, 7);
        SetTop(orbitA, 31);

        var orbitB = new Ellipse
        {
            Width = 22,
            Height = 70,
            Stroke = new SolidColorBrush(Color.FromArgb(160, 167, 139, 250)),
            StrokeThickness = 1.2,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = _b
        };
        SetLeft(orbitB, 31);
        SetTop(orbitB, 7);

        _pulse = new Ellipse
        {
            Width = 10,
            Height = 10,
            Fill = new SolidColorBrush(Color.FromRgb(230, 248, 255))
        };
        SetLeft(_pulse, 37);
        SetTop(_pulse, 37);

        Children.Add(ring);
        Children.Add(orbitA);
        Children.Add(orbitB);
        Children.Add(_pulse);
        Apply(AssistantState.Idle);
    }

    public void Apply(AssistantState state)
    {
        _board?.Stop();
        _board = new Storyboard();
        var duration = state switch
        {
            AssistantState.Listening => TimeSpan.FromSeconds(1.2),
            AssistantState.Thinking or AssistantState.Planning => TimeSpan.FromSeconds(4.2),
            AssistantState.Executing => TimeSpan.FromSeconds(1.6),
            AssistantState.Success => TimeSpan.FromSeconds(0.8),
            AssistantState.Error => TimeSpan.FromSeconds(0.6),
            _ => TimeSpan.FromSeconds(8)
        };
        var a = new DoubleAnimation(0, 360, duration) { RepeatBehavior = RepeatBehavior.Forever };
        var b = new DoubleAnimation(360, 0, TimeSpan.FromSeconds(duration.TotalSeconds * 1.35)) { RepeatBehavior = RepeatBehavior.Forever };
        Storyboard.SetTarget(a, _a);
        Storyboard.SetTargetProperty(a, new PropertyPath(RotateTransform.AngleProperty));
        Storyboard.SetTarget(b, _b);
        Storyboard.SetTargetProperty(b, new PropertyPath(RotateTransform.AngleProperty));
        _board.Children.Add(a);
        _board.Children.Add(b);
        _board.Begin();
        _pulse.Fill = new SolidColorBrush(state switch
        {
            AssistantState.Error => Color.FromRgb(255, 176, 132),
            AssistantState.Success => Color.FromRgb(168, 255, 214),
            AssistantState.Executing => Color.FromRgb(167, 139, 250),
            _ => Color.FromRgb(230, 248, 255)
        });
    }
}
