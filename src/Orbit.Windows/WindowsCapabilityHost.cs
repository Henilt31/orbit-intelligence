using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Orbit.Core;
using Orbit.Core.Capabilities;
using Orbit.Core.Index;
using Orbit.Windows.Automation;
using Orbit.Windows.Files;
using Orbit.Windows.Native;

namespace Orbit.Windows;

public sealed class WindowsCapabilityHost : IDisposable
{
    private readonly UiaHost _uia = new();
    private readonly OrbitIndex _index;
    private readonly Func<int?> _lastPid;
    private readonly Func<string?> _lastDocument;

    public WindowsCapabilityHost(OrbitIndex index, Func<int?> lastPid, Func<string?> lastDocument)
    {
        _index = index;
        _lastPid = lastPid;
        _lastDocument = lastDocument;
    }

    public void Register(CapabilityRegistry registry)
    {
        registry.Register(Cap("app.open", "Open application", "Launch a known application.", RiskLevel.Safe, "apps.launch",
            async (args, ct) =>
            {
                var name = args.GetValueOrDefault("name", "");
                var result = await StaTask.Run(() => AppLauncher.Open(name)).ConfigureAwait(false);
                return Obs("app.open", result.Ok, result.Message, new()
                {
                    ["app"] = result.App,
                    ["pid"] = result.Pid.ToString(),
                    ["title"] = result.Title
                });
            }));

        registry.Register(Cap("app.close", "Close application", "Close a running application.", RiskLevel.Destructive, "apps.close",
            async (args, ct) =>
            {
                var name = args.GetValueOrDefault("name", "");
                var ok = await Task.Run(() => AppLauncher.Close(name), ct).ConfigureAwait(false);
                return Obs("app.close", ok, ok ? $"Closed {name}." : $"Could not close {name}.");
            }));

        registry.Register(Cap("app.list", "List applications", "List known launchers.", RiskLevel.Safe, "apps.list",
            (_, _) => Task.FromResult(Obs("app.list", true, string.Join(", ", AppCatalog.Names)))));

        registry.Register(Cap("app.focus", "Focus application", "Bring an application window forward.", RiskLevel.Safe, "apps.focus",
            async (args, ct) =>
            {
                var name = args.GetValueOrDefault("name", "");
                if (!AppCatalog.TryResolve(name, out var spec))
                    return Obs("app.focus", false, "Unknown app.");
                var win = await Task.Run(() => AppLauncher.WaitForWindow(spec, 0, TimeSpan.FromSeconds(2)), ct).ConfigureAwait(false);
                if (win is null) return Obs("app.focus", false, "Window not found.");
                Win32.ShowWindow(win.Value.Handle, 9);
                Win32.SetForegroundWindow(win.Value.Handle);
                return Obs("app.focus", true, $"Focused {spec.DisplayName}.", new() { ["title"] = win.Value.Title, ["pid"] = win.Value.Pid.ToString() });
            }));

        registry.Register(Cap("ui.type", "Type text", "Type into the active editor via UI Automation.", RiskLevel.Safe, "ui.input",
            async (args, ct) =>
            {
                var text = args.GetValueOrDefault("text", "");
                var result = await StaTask.Run(() => _uia.TypeText(_lastPid(), text)).ConfigureAwait(false);
                return Obs("ui.type", result.Ok, result.Ok ? "Typed into Notepad." : result.Message, new()
                {
                    ["typed"] = text,
                    ["document"] = result.Document,
                    ["title"] = result.Title,
                    ["pid"] = result.Pid.ToString()
                });
            }));

        registry.Register(Cap("ui.inspect", "Inspect UI", "Inspect the active window accessibility tree.", RiskLevel.Sensitive, "ui.inspect",
            async (_, ct) =>
            {
                var result = await StaTask.Run(() => _uia.Inspect(_lastPid())).ConfigureAwait(false);
                return Obs("ui.inspect", result.Ok, result.Message, new()
                {
                    ["document"] = result.Document,
                    ["title"] = result.Title,
                    ["pid"] = result.Pid.ToString()
                });
            }));

        registry.Register(Cap("filesystem.write", "Write file", "Write a file in an approved location.", RiskLevel.Destructive, "fs.write",
            async (args, ct) =>
            {
                var path = args.GetValueOrDefault("path", "");
                var content = args.GetValueOrDefault("content", "") ;
                if (string.IsNullOrEmpty(content))
                {
                    var read = await StaTask.Run(() => _uia.Read(_lastPid())).ConfigureAwait(false);
                    content = string.IsNullOrEmpty(read.Document) ? (_lastDocument() ?? "") : read.Document;
                    if (read.Ok && !string.IsNullOrEmpty(read.Document))
                    {
                        // keep
                    }
                }
                var result = FileHost.Write(path, content);
                return Obs("filesystem.write", result.Ok, result.Message, new()
                {
                    ["path"] = result.Path,
                    ["document"] = content
                });
            }));

        registry.Register(Cap("filesystem.open", "Open file", "Open a file with the default handler.", RiskLevel.Safe, "fs.open",
            (args, _) =>
            {
                var result = FileHost.Open(args.GetValueOrDefault("path", ""));
                return Task.FromResult(Obs("filesystem.open", result.Ok, result.Message, new() { ["path"] = result.Path }));
            }));

        registry.Register(Cap("filesystem.search", "Search files", "Filename search over the approved index.", RiskLevel.Safe, "fs.search",
            (args, _) =>
            {
                var q = args.GetValueOrDefault("query", "");
                var hits = _index.Search(q);
                var msg = hits.Count == 0 ? "No files matched." : string.Join("; ", hits.Select(h => h.Title));
                return Task.FromResult(Obs("filesystem.search", true, msg));
            }));

        registry.Register(Cap("index.search", "Spotlight search", "Search apps and approved files.", RiskLevel.Safe, "index.search",
            (args, _) =>
            {
                var q = args.GetValueOrDefault("query", "");
                var hits = _index.Search(q);
                var msg = hits.Count == 0 ? $"No results for {q}." : string.Join("; ", hits.Take(5).Select(h => $"{h.Title} ({h.Kind})"));
                return Task.FromResult(Obs("index.search", true, msg));
            }));

        registry.Register(Cap("clipboard.read", "Read clipboard", "Read clipboard text.", RiskLevel.Sensitive, "clipboard.read",
            (_, _) =>
            {
                var text = "";
                var thread = new Thread(() =>
                {
                    try { text = Clipboard.GetText() ?? ""; } catch { }
                });
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                thread.Join();
                return Task.FromResult(Obs("clipboard.read", true, string.IsNullOrEmpty(text) ? "Clipboard is empty." : "Clipboard read.", new() { ["document"] = text }));
            }));

        registry.Register(Cap("clipboard.write", "Write clipboard", "Write clipboard text.", RiskLevel.Sensitive, "clipboard.write",
            (args, _) =>
            {
                var text = args.GetValueOrDefault("text", "");
                var thread = new Thread(() =>
                {
                    try { Clipboard.SetText(text); } catch { }
                });
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                thread.Join();
                return Task.FromResult(Obs("clipboard.write", true, "Copied to the clipboard.", new() { ["typed"] = text }));
            }));

        registry.Register(Cap("windows.open_settings", "Open Settings", "Open Windows Settings.", RiskLevel.Safe, "windows.settings",
            (_, _) =>
            {
                Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true });
                return Task.FromResult(Obs("windows.open_settings", true, "Opened Windows Settings."));
            }));

        registry.Register(Cap("windows.lock", "Lock workstation", "Lock Windows.", RiskLevel.Critical, "windows.lock",
            (_, _) => Task.FromResult(Obs("windows.lock", false, "Lock is a critical action and is not auto-run."))));

        registry.Register(Cap("process.list", "List processes", "List running processes.", RiskLevel.Sensitive, "process.list",
            (_, _) =>
            {
                var names = Process.GetProcesses()
                    .Select(p => { try { return p.ProcessName; } catch { return ""; } })
                    .Where(n => n.Length > 0)
                    .Distinct()
                    .OrderBy(n => n)
                    .Take(40);
                return Task.FromResult(Obs("process.list", true, string.Join(", ", names)));
            }));

        registry.Register(Cap("weather.current", "Weather", "Current weather from Open-Meteo.", RiskLevel.Safe, "weather.current",
            async (args, ct) =>
            {
                var query = args.GetValueOrDefault("query", "");
                var answer = await Orbit.Core.Intelligence.OrbitWeather.AnswerAsync(query, ct).ConfigureAwait(false);
                if (answer is null)
                    return Obs("weather.current", false, "I couldn't get the weather right now. Try again in a moment.");
                return Obs("weather.current", true, answer);
            }));

        registry.Register(Cap("knowledge.answer", "Answer question", "Look up facts from Wikipedia and DuckDuckGo.", RiskLevel.Safe, "knowledge.answer",
            async (args, ct) =>
            {
                var query = args.GetValueOrDefault("query", "");
                var answer = await Orbit.Core.Intelligence.OrbitKnowledge.AskAsync(query, ct).ConfigureAwait(false);
                if (answer is null)
                    return Obs("knowledge.answer", false, "I couldn't find a clear answer. Try rephrasing or be more specific.");
                var data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["source"] = answer.Source ?? "Web"
                };
                if (!string.IsNullOrWhiteSpace(answer.ImageUrl))
                    data["image"] = answer.ImageUrl!;
                if (!string.IsNullOrWhiteSpace(answer.DetailUrl))
                    data["detailUrl"] = answer.DetailUrl!;
                if (!string.IsNullOrWhiteSpace(answer.DetailText))
                    data["detail"] = answer.DetailText!;
                return Obs("knowledge.answer", true, answer.Text, data);
            }));

        registry.Register(Cap("notification.show", "Show notification", "Show a tray balloon.", RiskLevel.Safe, "notify.show",
            (args, _) => Task.FromResult(Obs("notification.show", true, args.GetValueOrDefault("text", "Orbit")))));

        registry.Register(Cap("screen.capture", "Capture screen", "Capture the virtual screen on request.", RiskLevel.Sensitive, "screen.capture",
            (_, _) =>
            {
                var path = Path.Combine(OrbitPaths.CaptureDir, $"capture-{DateTime.Now:yyyyMMdd-HHmmss}.png");
                Directory.CreateDirectory(OrbitPaths.CaptureDir);
                var bounds = SystemInformation.VirtualScreen;
                using var bmp = new Bitmap(bounds.Width, bounds.Height);
                using (var g = Graphics.FromImage(bmp))
                    g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bmp.Size);
                bmp.Save(path, ImageFormat.Png);
                return Task.FromResult(Obs("screen.capture", true, "Captured the screen.", new() { ["path"] = path }));
            }));
    }

    private static OrbitCapability Cap(
        string id, string name, string description, RiskLevel risk, string permission, CapabilityExecutor exec)
        => new()
        {
            Descriptor = new CapabilityDescriptor
            {
                Id = id,
                Name = name,
                Description = description,
                Risk = risk,
                Permission = permission
            },
            Executor = exec
        };

    private static ExecutionObservation Obs(string id, bool ok, string message, Dictionary<string, string>? data = null)
        => new()
        {
            CapabilityId = id,
            Ok = ok,
            Message = message,
            Data = data ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        };

    public void Dispose() => _uia.Dispose();
}
