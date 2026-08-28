using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using Orbit.Core;
using Orbit.Core.Security;
using Orbit.Shell.Services;
using Orbit.Shell.Windows;
using Orbit.Windows;

namespace Orbit.Shell;

public partial class App : System.Windows.Application
{
    private Mutex? _mutex;
    private OrbitSession? _session;
    private SiriSearchWindow? _search;
    private VoiceAssistantWindow? _voiceAssistant;
    private SettingsWindow? _settings;
    private TrayService? _tray;
    private HotkeyService? _hotkeys;
    private LocalVoiceListener? _voice;
    private bool _startupDone;

    [DllImport("kernel32.dll")] private static extern bool AllocConsole();
    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int pid);

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        OrbitPaths.EnsureLayout();

        _mutex = new Mutex(true, OrbitPaths.MutexName, out var created);
        if (!created)
        {
            TrySignalRunningInstance();
            Shutdown();
            return;
        }

        var slice = e.Args.Any(a => a.Equals("--slice", StringComparison.OrdinalIgnoreCase));
        var sliceDesktop = e.Args.Any(a => a.Equals("--desktop", StringComparison.OrdinalIgnoreCase));

        if (slice)
        {
            AttachConsole(-1);
            AllocConsole();
            var prompt = new AutoAllowPrompt { AllowOnce = true };
            using var session = OrbitRuntime.Create(prompt);
            var fileName = sliceDesktop ? "orbit-test.txt" : "orbit-slice.txt";
            var report = await VerticalSlice.RunAsync(session.Orchestrator, sliceDesktop, fileName);
            var path = Path.Combine(OrbitPaths.LogsDir, "vertical-slice.txt");
            File.WriteAllText(path, report.Summary + Environment.NewLine +
                string.Join(Environment.NewLine, report.Steps.Select(s => $"{s.Ok} | {s.Intent} | {s.Input} => {s.Output}")));
            Console.WriteLine(report.Summary);
            Current.Shutdown(report.Passed ? 0 : 2);
            return;
        }

        IPermissionPrompt promptUi = new WpfPermissionPrompt();
        _session = OrbitRuntime.Create(promptUi);
        _search = new SiriSearchWindow(_session);
        _voiceAssistant = new VoiceAssistantWindow(_session);
        _settings = new SettingsWindow(_session);

        _voice = new LocalVoiceListener();
        _voiceAssistant.AttachVoice(_voice);
        _voice.Woke += (_, _) => Dispatcher.BeginInvoke(() => _voiceAssistant?.Wake());
        _voice.Command += (_, text) => Dispatcher.BeginInvoke(() => _ = _voiceAssistant?.HandleCommand(text));
        _voice.SpeakCompleted += (_, _) => Dispatcher.Invoke(() => _voiceAssistant?.OnSpeakCompleted());
        _search.Cancelled += (_, _) => _voice.StopSpeaking();
        _voice.Start();

        _tray = new TrayService();
        _tray.ShowAssistant += (_, _) => Dispatcher.Invoke(RevealSearch);
        _tray.ShowSpotlight += (_, _) => Dispatcher.Invoke(RevealSearch);
        _tray.ShowVoice += (_, _) => Dispatcher.Invoke(() => _voiceAssistant?.Wake());
        _tray.ShowSettings += (_, _) => { _settings.Show(); _settings.Activate(); };
        _tray.ExitRequested += (_, _) => Shutdown();
        _tray.Install();

        _hotkeys = new HotkeyService(_search);
        _hotkeys.AssistantRequested += (_, _) => Dispatcher.Invoke(RevealSearch);
        _hotkeys.SpotlightRequested += (_, _) => Dispatcher.Invoke(RevealSearch);
        _hotkeys.VisionRequested += (_, _) => Dispatcher.Invoke(RevealSearch);
        _hotkeys.VoiceWakeRequested += (_, _) => Dispatcher.Invoke(() => _voiceAssistant?.Wake());

        StartShowPipeServer();

        // ApplicationIdle — Loaded priority never runs until a window is shown (deadlock).
        Dispatcher.BeginInvoke(StartupUi, DispatcherPriority.ApplicationIdle);

        if (e.Args.Any(a => a.Equals("--demo", StringComparison.OrdinalIgnoreCase)))
            Dispatcher.BeginInvoke(() => _search?.RunDemo(), DispatcherPriority.ContextIdle);
    }

    private void StartupUi()
    {
        if (_startupDone) return;
        _startupDone = true;

        try
        {
            RevealSearch();
            _hotkeys?.Register();
            Dispatcher.BeginInvoke(RevealSearch, DispatcherPriority.ApplicationIdle);
            Dispatcher.BeginInvoke(RevealSearch, DispatcherPriority.ContextIdle);

            var voiceNote = _voice?.Available == true
                ? "Orbit ready. Ctrl+Alt+Space = search. Ctrl+Alt+V = voice. Say Hey Orbit."
                : "Orbit ready. Ctrl+Alt+Space = search. Ctrl+Alt+V = voice. (Mic unavailable)";
            _tray?.ShowBalloon(voiceNote);
            LogStartup("ui-ready");
        }
        catch (Exception ex)
        {
            LogStartup("startup-error: " + ex.Message);
            MessageBox.Show("Orbit failed to start: " + ex.Message, "Orbit Intelligence",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RevealSearch()
    {
        if (_search is null) return;
        _search.Reveal();
    }

    private static void LogStartup(string line)
    {
        try
        {
            var path = Path.Combine(OrbitPaths.LogsDir, "startup.log");
            File.AppendAllText(path, $"{DateTime.Now:O} {line}{Environment.NewLine}");
        }
        catch { }
    }

    private void StartShowPipeServer()
    {
        Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(
                        "OrbitIntelligence.Show", PipeDirection.In, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync();
                    Dispatcher.Invoke(RevealSearch);
                }
                catch { await Task.Delay(500); }
            }
        });
    }

    private static void TrySignalRunningInstance()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", "OrbitIntelligence.Show", PipeDirection.Out);
                client.Connect(800);
                using var writer = new StreamWriter(client) { AutoFlush = true };
                writer.WriteLine("show");
                return;
            }
            catch
            {
                Thread.Sleep(200);
            }
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _voice?.Dispose();
        _session?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}

public sealed class WpfPermissionPrompt : IPermissionPrompt
{
    public PermissionDecision Ask(PermissionRequest request)
    {
        var result = MessageBox.Show(
            request.Summary + "\n\nYes = Allow once\nNo = Deny\nCancel = Cancel",
            "Orbit permission",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);
        return result switch
        {
            MessageBoxResult.Yes => PermissionDecision.AllowOnce,
            MessageBoxResult.No => PermissionDecision.Deny,
            _ => PermissionDecision.Cancel
        };
    }
}
