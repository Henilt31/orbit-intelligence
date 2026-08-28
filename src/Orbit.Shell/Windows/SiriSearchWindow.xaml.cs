using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using Key = System.Windows.Input.Key;
using Orbit.Core;
using Orbit.Core.Index;
using Orbit.Shell.Controls;
using Orbit.Windows;
using Orbit.Windows.Native;

namespace Orbit.Shell.Windows;

public partial class SiriSearchWindow : Window
{
    /// macOS Spotlight panel width (≈680px).
    public const double SpotlightPanelWidth = 680;
    public const double SpotlightWindowWidth = 704;
    public const double SpotlightWindowHeight = 488;
    public const double MacSearchBarHeight = 56;

    private readonly OrbitSession _session;
    private readonly SiriOrb _orb = new(SiriOrb.PillSize);
    private readonly DispatcherTimer _idleTimer = new();
    private readonly DispatcherTimer _autoQueryTimer = new() { Interval = TimeSpan.FromMilliseconds(750) };
    private readonly DispatcherTimer _fileSearchTimer = new() { Interval = TimeSpan.FromMilliseconds(650) };
    private CancellationTokenSource? _queryCts;
    private string? _detailUrl;
    private bool _busy;
    private bool _listening;
    private bool _pendingReveal;

    public SiriSearchWindow(OrbitSession session)
    {
        InitializeComponent();
        _session = session;
        OrbHost.Content = _orb;
        Width = SpotlightWindowWidth;
        Height = SpotlightWindowHeight;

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

        _idleTimer.Tick += (_, _) => DismissIfIdle();
        _idleTimer.Interval = TimeSpan.FromSeconds(10);

        _autoQueryTimer.Tick += (_, _) =>
        {
            _autoQueryTimer.Stop();
            var t = QueryBox.Text.Trim();
            if (t.Length < 4 || _busy) return;
            if (Orbit.Core.Intelligence.OrbitKnowledge.LooksLikeQuestion(t))
                _ = RunQuery(t, speakAnswer: false);
        };

        _fileSearchTimer.Tick += (_, _) =>
        {
            _fileSearchTimer.Stop();
            var t = QueryBox.Text.Trim();
            if (t.Length < 2 || _busy) return;
            if (Orbit.Core.Intelligence.OrbitKnowledge.LooksLikeQuestion(t)
                || Orbit.Core.Intelligence.OrbitDictionary.LooksLikeDictionaryQuery(t))
                return;
            RefreshFileResults(t);
            ShowResultsChip.Visibility = ResultsStack.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateResultsBodyVisibility();
        };
    }

    public event EventHandler? Cancelled;

    public void WakeListening()
    {
        _listening = true;
        _orb.SetState(AssistantState.Listening);
        Reveal();
        QueryBox.Text = "";
        UpdateGhost();
        HideAnswer();
        ArmIdleDismiss(8);
    }

    public void Reveal()
    {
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

        Dispatcher.BeginInvoke(() =>
        {
            if (_pendingReveal)
                CompleteReveal();
        }, DispatcherPriority.ApplicationIdle);
    }

    private void CompleteReveal()
    {
        if (!_pendingReveal) return;
        PositionCenter();
        Activate();
        Topmost = true;
        ShowActivated = true;
        Pin();
        ApplyHwndShow();
        QueryBox.Focus();
        _orb.SetState(AssistantState.Activating);
        _idleTimer.Stop();
        _pendingReveal = false;
        LogUi($"spotlight visible={IsVisible} opacity={Opacity} hwnd={new WindowInteropHelper(this).Handle} at=({Left},{Top})");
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

    private void ApplyHwndShow()
    {
        if (!IsVisible) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == 0) return;
        Win32.ShowWindow(hwnd, 5);
        Win32.SetForegroundWindow(hwnd);
        Win32.PinTopmost(hwnd);
    }

    public void Dismiss()
    {
        _listening = false;
        _idleTimer.Stop();
        _autoQueryTimer.Stop();
        _fileSearchTimer.Stop();
        _queryCts?.Cancel();
        _detailUrl = null;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
        fade.Completed += (_, _) =>
        {
            Hide();
            HideAnswer();
            ClearFileResults();
            ShowResultsChip.Visibility = Visibility.Collapsed;
            QueryBox.Text = "";
            _orb.SetState(AssistantState.Idle);
        };
        BeginAnimation(OpacityProperty, fade);
    }

    public void CancelAll()
    {
        _queryCts?.Cancel();
        _busy = false;
        _listening = false;
        _idleTimer.Stop();
        _autoQueryTimer.Stop();
        _fileSearchTimer.Stop();
        _detailUrl = null;
        Cancelled?.Invoke(this, EventArgs.Empty);
        Opacity = 0;
        Hide();
        HideAnswer();
        ClearFileResults();
        ShowResultsChip.Visibility = Visibility.Collapsed;
        QueryBox.Text = "";
        _orb.SetState(AssistantState.Idle);
    }

    private void HideAnswer()
    {
        ReplyPanel.Visibility = Visibility.Collapsed;
        ReplyStack.Children.Clear();
        UpdateResultsBodyVisibility();
    }

    private void ClearFileResults()
    {
        ResultsStack.Children.Clear();
    }

    public void ArmIdleDismiss(int seconds = 10)
    {
        _idleTimer.Stop();
        _idleTimer.Interval = TimeSpan.FromSeconds(seconds);
        _idleTimer.Start();
    }

    private void DismissIfIdle()
    {
        if (_busy) return;
        if (string.IsNullOrWhiteSpace(QueryBox.Text) && _listening)
            Dismiss();
        else if (!string.IsNullOrWhiteSpace(QueryBox.Text))
            ArmIdleDismiss(15);
    }

    private void PositionCenter()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }

    private void Pin()
    {
        Topmost = true;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != 0) Win32.PinTopmost(hwnd);
    }

    private void UpdateResultsBodyVisibility()
    {
        var hasReply = ReplyPanel.Visibility == Visibility.Visible;
        var hasFiles = ResultsStack.Children.Count > 0;
        ResultsBody.Visibility = (hasReply || hasFiles) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void QueryBox_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateGhost();
        var t = QueryBox.Text.Trim();
        HideAnswer();

        var isQuestion = Orbit.Core.Intelligence.OrbitKnowledge.LooksLikeQuestion(t);
        var isDictionary = Orbit.Core.Intelligence.OrbitDictionary.LooksLikeDictionaryQuery(t);
        ShowResultsChip.Visibility = Visibility.Collapsed;
        ArmIdleDismiss(15);

        ClearFileResults();
        ResultsBody.Visibility = Visibility.Collapsed;
        _fileSearchTimer.Stop();

        if (t.Length > 1 && !isQuestion && !isDictionary)
            _fileSearchTimer.Start();

        if ((isQuestion && (t.Length >= 8 || Orbit.Core.Intelligence.OrbitMathSolver.CanSolve(t)))
            || (isDictionary && t.Length >= 4))
        {
            _autoQueryTimer.Stop();
            _autoQueryTimer.Start();
        }
        else
            _autoQueryTimer.Stop();
    }

    private void UpdateGhost()
        => GhostHint.Visibility = string.IsNullOrEmpty(QueryBox.Text) ? Visibility.Visible : Visibility.Collapsed;

    private void QueryBox_OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CancelAll();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Enter && !_busy)
        {
            e.Handled = true;
            _ = RunQuery(QueryBox.Text.Trim(), speakAnswer: false);
        }
    }

    private void ShowResults_OnClick(object sender, MouseButtonEventArgs e)
        => _ = RunQuery(QueryBox.Text.Trim(), speakAnswer: false);

    public void RunDemo()
    {
        _idleTimer.Stop();
        Dispatcher.InvokeAsync(async () =>
        {
            await Task.Delay(300);
            QueryBox.Text = "open notepad";
            ShowResultsChip.Visibility = Visibility.Visible;
            await RunQuery("open notepad", speakAnswer: false);
        });
    }

    public async Task<string?> RunQuery(string text, bool speakAnswer = false)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        _queryCts?.Cancel();
        _queryCts = new CancellationTokenSource();
        var ct = _queryCts.Token;

        _busy = true;
        _listening = false;
        _orb.SetState(AssistantState.Thinking);
        ArmIdleDismiss(30);
        try
        {
            var response = await _session.Orchestrator.HandleAsync(new OrbitRequest { Text = text }, ct);
            if (ct.IsCancellationRequested) return null;

            _orb.SetState(response.State);
            _detailUrl = response.DetailUrl;
            ShowAnswer(response.Text, response.ImageUrl, response.Source, response.DetailUrl);

            if (speakAnswer)
                Spoke?.Invoke(this, SpeakBrief(response.Text));

            ArmIdleDismiss(12);
            return response.Text;
        }
        catch (OperationCanceledException)
        {
            _orb.SetState(AssistantState.Idle);
            return null;
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested) return null;
            _orb.SetState(AssistantState.Error);
            ShowAnswer(ex.Message, null, null, null);
            ArmIdleDismiss(6);
            return ex.Message;
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                _busy = false;
                _listening = false;
            }
        }
    }

    private void ShowAnswer(string text, string? imageUrl, string? source, string? detailUrl)
    {
        ReplyStack.Children.Clear();

        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            try
            {
                var img = new System.Windows.Controls.Image
                {
                    Width = 64,
                    Height = 64,
                    Margin = new Thickness(0, 0, 0, 10),
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left
                };
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri(imageUrl, UriKind.Absolute);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.DecodeFailed += (_, _) => { };
                bi.EndInit();
                img.Source = bi;
                ReplyStack.Children.Add(img);
            }
            catch { }
        }

        ReplyStack.Children.Add(new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 18,
            Foreground = new SolidColorBrush(Color.FromRgb(245, 245, 247)),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI")
        });

        if (!string.IsNullOrWhiteSpace(source))
        {
            ReplyStack.Children.Add(new TextBlock
            {
                Text = source,
                Margin = new Thickness(0, 8, 0, 0),
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(130, 130, 135))
            });
        }

        if (!string.IsNullOrWhiteSpace(detailUrl))
        {
            var more = new TextBlock
            {
                Text = "Show more",
                Margin = new Thickness(0, 10, 0, 0),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(100, 180, 255)),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            more.MouseLeftButtonUp += (_, _) =>
            {
                try { Process.Start(new ProcessStartInfo(detailUrl) { UseShellExecute = true }); }
                catch { }
            };
            ReplyStack.Children.Add(more);
        }

        ReplyPanel.Visibility = Visibility.Visible;
        ResultsScroller.ScrollToTop();
        UpdateResultsBodyVisibility();
    }

    private void RefreshFileResults(string query)
    {
        var groups = _session.Index.SearchGrouped(OrbitIndex.ExtractSearchQuery(query), 8);
        ResultsStack.Children.Clear();

        if (groups.All(g => g.Items.Count == 0))
            return;

        foreach (var group in groups)
        {
            if (group.Items.Count == 0) continue;
            ResultsStack.Children.Add(new TextBlock
            {
                Text = group.Title.ToUpperInvariant(),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(130, 130, 135)),
                Margin = new Thickness(8, 10, 8, 4)
            });
            foreach (var hit in group.Items)
            {
                var row = BuildRow(hit);
                row.MouseLeftButtonUp += (_, _) => Launch(hit);
                ResultsStack.Children.Add(row);
            }
        }
        ResultsScroller.ScrollToTop();
    }

    private Border BuildRow(SpotlightHit hit)
    {
        var sp = new StackPanel { Margin = new Thickness(4, 2, 4, 2) };
        sp.Children.Add(new TextBlock
        {
            Text = hit.Title,
            FontSize = 15,
            Foreground = new SolidColorBrush(Color.FromRgb(245, 245, 247))
        });
        sp.Children.Add(new TextBlock
        {
            Text = hit.Kind is "launcher" or "app" ? "Application" : hit.Path,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(130, 130, 135)),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        return new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(4, 2, 4, 2),
            Background = System.Windows.Media.Brushes.Transparent,
            Child = sp,
            Cursor = System.Windows.Input.Cursors.Hand
        };
    }

    private void Launch(SpotlightHit hit)
    {
        try
        {
            if (hit.Kind is "launcher" or "app")
                _ = _session.Orchestrator.HandleAsync(new OrbitRequest { Text = "open " + hit.Title });
            else
                Process.Start(new ProcessStartInfo(hit.Path) { UseShellExecute = true });
        }
        catch { }
        Dismiss();
    }

    public event EventHandler<string>? Spoke;

    private static string SpeakBrief(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var t = text.Trim();
        var ellipsis = t.IndexOf('…');
        if (ellipsis > 10) t = t[..ellipsis].TrimEnd('.', ',', ';', ':');
        t = t.Replace("…", "").Trim();
        if (t.Length > 120)
        {
            var cut = t[..120];
            var last = cut.LastIndexOf(' ');
            if (last > 40) cut = cut[..last];
            t = cut.TrimEnd('.', ',') + ".";
        }
        return t;
    }
}
