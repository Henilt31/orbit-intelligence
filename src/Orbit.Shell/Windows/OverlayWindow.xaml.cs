using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using Key = System.Windows.Input.Key;
using Orbit.Core;
using Orbit.Shell.Controls;
using Orbit.Windows;
using Orbit.Windows.Native;

namespace Orbit.Shell.Windows;

public partial class OverlayWindow : System.Windows.Window
{
    private readonly OrbitSession _session;
    private readonly DynamicOrb _orb = new();
    private readonly DispatcherTimer _pin = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private bool _expanded;
    private bool _busy;

    public OverlayWindow(OrbitSession session)
    {
        InitializeComponent();
        _session = session;
        OrbHost.Children.Add(_orb);
        Canvas.SetLeft(_orb, 8);
        Canvas.SetTop(_orb, 8);
        Loaded += (_, _) =>
        {
            Pin();
            PositionTopRight();
            _pin.Tick += (_, _) => Pin();
            _pin.Start();
        };
        LocationChanged += (_, _) => { };
        SourceInitialized += (_, _) => Pin();
    }

    public bool IsExpanded => _expanded;

    public void ShowOrb()
    {
        Show();
        Pin();
        PositionTopRight();
        _orb.Apply(AssistantState.Idle);
    }

    public void Expand(string? seed = null)
    {
        _expanded = true;
        Width = 400;
        Height = 460;
        Sheet.Visibility = Visibility.Visible;
        Show();
        Activate();
        Pin();
        PositionTopRight();
        InputBox.Focus();
        _orb.Apply(AssistantState.Activating);
        if (!string.IsNullOrWhiteSpace(seed))
            AddLine("orbit", seed);
    }

    public void Collapse()
    {
        _expanded = false;
        Sheet.Visibility = Visibility.Collapsed;
        Width = 128;
        Height = 128;
        PositionTopRight();
        _orb.Apply(AssistantState.Idle);
        Pin();
    }

    public void SetListening(bool on)
    {
        _orb.Apply(on ? AssistantState.Listening : AssistantState.Idle);
        _orb.Amplitude = on ? 0.8 : 0;
        if (on) Expand();
        Hint.Text = on ? "LISTENING" : "HEY ORBIT";
    }

    public async Task Submit(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || _busy) return;
        _busy = true;
        Expand();
        AddLine("you", text);
        Hint.Text = "THINKING";
        _orb.Apply(AssistantState.Thinking);
        try
        {
            var response = await _session.Orchestrator.HandleAsync(new OrbitRequest { Text = text });
            _orb.Apply(response.State);
            Hint.Text = response.State.ToString().ToUpperInvariant();
            AddLine("orbit", response.Text);
            Spoke?.Invoke(this, response.Text);
        }
        catch (Exception ex)
        {
            _orb.Apply(AssistantState.Error);
            AddLine("orbit", ex.Message);
        }
        finally
        {
            _busy = false;
            InputBox.Clear();
            InputBox.Focus();
        }
    }

    public event EventHandler<string>? Spoke;
    public event EventHandler? MicPressed;

    private void AddLine(string who, string text)
    {
        var bubble = new Border
        {
            CornerRadius = new CornerRadius(who == "you" ? 14 : 16),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(who == "you" ? 40 : 0, 0, who == "you" ? 0 : 40, 8),
            HorizontalAlignment = who == "you"
                ? System.Windows.HorizontalAlignment.Right
                : System.Windows.HorizontalAlignment.Left,
            Background = who == "you"
                ? new SolidColorBrush(Color.FromArgb(40, 126, 231, 242))
                : new SolidColorBrush(Color.FromArgb(28, 255, 255, 255))
        };
        bubble.Child = new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(244, 247, 251)),
            FontSize = 14,
            FontWeight = FontWeights.Light
        };
        Chat.Children.Add(bubble);
        ChatScroll.ScrollToEnd();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    private void PositionTopRight()
    {
        var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
        var wa = screen.WorkingArea;
        double scale = 1;
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != 0)
            {
                var dpi = GetDpiForWindow(hwnd);
                if (dpi > 0) scale = dpi / 96.0;
            }
            if (scale <= 1)
            {
                var d = VisualTreeHelper.GetDpi(this);
                if (d.DpiScaleX > 1) scale = d.DpiScaleX;
            }
        }
        catch { }
        if (scale < 0.5) scale = 1;
        Left = wa.Right / scale - Width - 12;
        Top = wa.Top / scale + 10;
    }

    private void Pin()
    {
        Topmost = true;
        var hwnd = new WindowInteropHelper(this).Handle;
        Win32.PinTopmost(hwnd);
        PositionTopRight();
    }

    private void Orb_OnClick(object sender, MouseButtonEventArgs e)
    {
        if (_expanded) Collapse();
        else Expand();
    }

    private void Mic_OnClick(object sender, RoutedEventArgs e) => MicPressed?.Invoke(this, EventArgs.Empty);

    private async void InputBox_OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Collapse(); return; }
        if (e.Key != Key.Enter || _busy) return;
        e.Handled = true;
        await Submit(InputBox.Text.Trim());
    }
}
