using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Orbit.Core;
using Orbit.Shell.Controls;
using Orbit.Shell.Services;
using Orbit.Windows;
using Orbit.Windows.Native;

namespace Orbit.Shell.Windows;

public partial class VoiceAssistantWindow : Window
{
    public const double WindowWidth = 300;
    public const double WindowHeight = 168;
    public const double OrbSize = SiriOrb.VoiceSize;

    private readonly OrbitSession _session;
    private readonly SiriOrb _orb = new(OrbSize);
    private readonly DispatcherTimer _hideTimer = new();
    private readonly DispatcherTimer _listenIdleTimer = new();
    private LocalVoiceListener? _voice;
    private bool _pendingReveal;
    private bool _busy;

    public VoiceAssistantWindow(OrbitSession session)
    {
        InitializeComponent();
        _session = session;
        OrbHost.Content = _orb;
        Width = WindowWidth;
        Height = WindowHeight;

        Loaded += (_, _) =>
        {
            if (_pendingReveal)
                CompleteReveal();
        };
        SourceInitialized += (_, _) =>
        {
            if (IsVisible)
                ApplyHwndShow();
        };

        _hideTimer.Tick += (_, _) => HideOrb();
        _listenIdleTimer.Tick += (_, _) =>
        {
            if (!_busy)
                HideOrb();
        };
    }

    public void AttachVoice(LocalVoiceListener voice) => _voice = voice;

    public void Wake()
    {
        _hideTimer.Stop();
        _listenIdleTimer.Stop();
        _pendingReveal = true;
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        Visibility = Visibility.Visible;
        WindowState = WindowState.Normal;
        ShowActivated = true;

        if (!IsVisible)
            Show();

        Topmost = true;
        Activate();

        _orb.SetState(AssistantState.Listening);
        CaptionPanel.Visibility = Visibility.Collapsed;

        Dispatcher.BeginInvoke(() =>
        {
            if (_pendingReveal)
                CompleteReveal();
        }, DispatcherPriority.ApplicationIdle);
    }

    public async Task HandleCommand(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || _busy) return;

        _hideTimer.Stop();
        _listenIdleTimer.Stop();
        _busy = true;
        _orb.SetState(AssistantState.Thinking);
        ShowCaption("…");

        try
        {
            var response = await _session.Orchestrator.HandleAsync(new OrbitRequest { Text = text });
            var detail = response.Observations
                .Select(o => o.Data.GetValueOrDefault("detail"))
                .LastOrDefault(d => !string.IsNullOrWhiteSpace(d));
            var display = Orbit.Core.Intelligence.OrbitVoicePhrases.ForDisplay(text, response.Text, detail);
            var spoken = Orbit.Core.Intelligence.OrbitVoicePhrases.ForSpeech(text, response.Text, detail);
            _orb.SetState(response.State is AssistantState.Error ? AssistantState.Error : AssistantState.Responding);
            ShowCaption(display);
            _voice?.Speak(spoken);
            ArmHide(16);
        }
        catch (Exception ex)
        {
            _orb.SetState(AssistantState.Error);
            var msg = Orbit.Core.Intelligence.OrbitVoicePhrases.ForSpeech(text, ex.Message);
            ShowCaption(msg);
            _voice?.Speak(msg);
            ArmHide(10);
        }
        finally
        {
            _busy = false;
        }
    }

    public void OnSpeakCompleted()
    {
        _orb.SetState(AssistantState.Idle);
        ArmHide(2.5);
    }

    public void HideOrb()
    {
        _hideTimer.Stop();
        _listenIdleTimer.Stop();
        _voice?.CancelListen();
        _pendingReveal = false;
        _busy = false;
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        Hide();
        CaptionPanel.Visibility = Visibility.Collapsed;
        _orb.SetState(AssistantState.Idle);
    }

    private void ArmHide(double seconds)
    {
        _hideTimer.Stop();
        _hideTimer.Interval = TimeSpan.FromSeconds(seconds);
        _hideTimer.Start();
    }

    private void ShowCaption(string text)
    {
        CaptionText.Text = text;
        CaptionPanel.Visibility = string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void CompleteReveal()
    {
        if (!_pendingReveal) return;
        PositionTopRight();
        Topmost = true;
        ShowActivated = true;
        Activate();
        Pin();
        ApplyHwndShow();
        _pendingReveal = false;
        _voice?.BeginCommandListen();
        ArmListenIdle(7);
        LogUi($"voice visible={IsVisible} opacity={Opacity} hwnd={new WindowInteropHelper(this).Handle} at=({Left},{Top})");
    }

    private static void LogUi(string line)
    {
        try
        {
            OrbitPaths.EnsureLayout();
            File.AppendAllText(Path.Combine(OrbitPaths.LogsDir, "startup.log"),
                $"{DateTime.Now:O} {line}{Environment.NewLine}");
        }
        catch { }
    }

    private void ArmListenIdle(double seconds)
    {
        _listenIdleTimer.Stop();
        _listenIdleTimer.Interval = TimeSpan.FromSeconds(seconds);
        _listenIdleTimer.Start();
    }

    private void ApplyHwndShow()
    {
        if (!IsVisible) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == 0) return;
        Win32.ShowWindow(hwnd, 5);
        Win32.PinTopmost(hwnd);
    }

    private void PositionTopRight()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 8;
        Top = area.Top + 10;
    }

    private void Pin()
    {
        Topmost = true;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != 0)
            Win32.PinTopmost(hwnd);
    }
}
