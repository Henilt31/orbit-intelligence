using Orbit.Core;
using System.Diagnostics;
using Orbit.Core.Context;
using Orbit.Windows.Native;

namespace Orbit.Windows;

public sealed class Win32ContextSource : IContextSource
{
    public WindowSnapshot? GetActiveWindow()
    {
        var info = Win32.Foreground();
        if (info is null) return null;
        return new WindowSnapshot
        {
            Title = info.Value.Title,
            ProcessName = info.Value.ProcessName,
            Pid = info.Value.Pid,
            Handle = info.Value.Handle
        };
    }
}

public static class AppCatalog
{
    private static readonly Dictionary<string, AppSpec> Apps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["notepad"] = new("Notepad", "notepad.exe", null),
        ["calculator"] = new("Calculator", "calc.exe", null),
        ["calc"] = new("Calculator", "calc.exe", null),
        ["paint"] = new("Paint", "mspaint.exe", null),
        ["explorer"] = new("File Explorer", "explorer.exe", null),
        ["file explorer"] = new("File Explorer", "explorer.exe", null),
        ["terminal"] = new("Windows Terminal", "wt.exe", null),
        ["windows terminal"] = new("Windows Terminal", "wt.exe", null),
        ["cmd"] = new("Command Prompt", "cmd.exe", null),
        ["settings"] = new("Windows Settings", null, "ms-settings:"),
        ["windows settings"] = new("Windows Settings", null, "ms-settings:"),
        ["cursor"] = new("Cursor", "cursor", null),
        ["vs code"] = new("Visual Studio Code", "code", null),
        ["vscode"] = new("Visual Studio Code", "code", null),
        ["chrome"] = new("Google Chrome", "chrome", null),
        ["edge"] = new("Microsoft Edge", "msedge", null),
        ["spotify"] = new("Spotify", "spotify", null),
    };

    public static bool TryResolve(string name, out AppSpec spec)
    {
        spec = default!;
        var key = name.Trim().ToLowerInvariant();
        if (Apps.TryGetValue(key, out spec!)) return true;
        foreach (var kv in Apps)
        {
            if (key.Contains(kv.Key) || kv.Key.Contains(key))
            {
                spec = kv.Value;
                return true;
            }
        }
        return false;
    }

    public static IReadOnlyList<string> Names => Apps.Keys.OrderBy(k => k).ToList();
}

public sealed record AppSpec(string DisplayName, string? FileName, string? Uri);

public static class AppLauncher
{
    public static LaunchResult Open(string name)
    {
        if (!AppCatalog.TryResolve(name, out var spec))
        {
            return LaunchResult.Fail($"I do not have a launcher for {name}.");
        }

        try
        {
            var before = VisibleHandles();
            string? scratchName = null;
            ProcessStartInfo psi;
            if (!string.IsNullOrWhiteSpace(spec.Uri))
            {
                psi = new ProcessStartInfo(spec.Uri) { UseShellExecute = true };
            }
            else if (string.Equals(spec.FileName, "notepad.exe", StringComparison.OrdinalIgnoreCase))
            {
                var scratchDir = Path.Combine(OrbitPaths.Root, "scratch");
                Directory.CreateDirectory(scratchDir);
                var scratch = Path.Combine(scratchDir, $"orbit-{DateTime.Now:HHmmss}-{Random.Shared.Next(1000, 9999)}.txt");
                File.WriteAllText(scratch, "");
                scratchName = Path.GetFileName(scratch);
                psi = new ProcessStartInfo("notepad.exe")
                {
                    Arguments = $"\"{scratch}\"",
                    UseShellExecute = true
                };
            }
            else
            {
                psi = new ProcessStartInfo(spec.FileName!) { UseShellExecute = true };
            }

            var proc = Process.Start(psi);
            var pid = proc?.Id ?? 0;
            var seen = WaitForNewWindow(spec, before, pid, scratchName, TimeSpan.FromSeconds(10));
            return new LaunchResult(true, $"Opened {spec.DisplayName}.", spec.DisplayName, seen?.Pid ?? pid, seen?.Title ?? spec.DisplayName);
        }
        catch (Exception ex)
        {
            return LaunchResult.Fail($"Could not open {spec.DisplayName}: {ex.Message}");
        }
    }

    public static HashSet<nint> VisibleHandles()
    {
        var set = new HashSet<nint>();
        Win32.EnumWindows((h, _) =>
        {
            if (Win32.IsWindowVisible(h)) set.Add(h);
            return true;
        }, 0);
        return set;
    }

    public static WindowInfo? WaitForNewWindow(AppSpec spec, HashSet<nint> before, int pid, string? titleHint, TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        WindowInfo? found = null;
        while (DateTime.UtcNow < until)
        {
            Win32.EnumWindows((h, _) =>
            {
                if (!Win32.IsWindowVisible(h)) return true;
                var info = Win32.Describe(h);
                if (info.Title.Length == 0) return true;
                var isNew = !before.Contains(h);
                var hint = titleHint is not null && info.Title.Contains(titleHint, StringComparison.OrdinalIgnoreCase);
                var matchPid = pid != 0 && info.Pid == pid;
                var notepad = info.ProcessName.Contains("notepad", StringComparison.OrdinalIgnoreCase);
                if ((isNew && (matchPid || hint || notepad && spec.DisplayName == "Notepad")) || hint)
                {
                    found = info;
                    return false;
                }
                return true;
            }, 0);
            if (found is not null) return found;
            Thread.Sleep(120);
        }
        return found;
    }

    public static bool Close(string name)
    {
        if (!AppCatalog.TryResolve(name, out var spec))
            return false;
        var procName = spec.FileName is null ? name : Path.GetFileNameWithoutExtension(spec.FileName);
        var closed = false;
        foreach (var p in Process.GetProcessesByName(procName))
        {
            try
            {
                if (!p.CloseMainWindow())
                    p.Kill(entireProcessTree: false);
                closed = true;
            }
            catch { }
        }
        return closed;
    }

    public static WindowInfo? WaitForWindow(AppSpec spec, int pid, TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        WindowInfo? found = null;
        while (DateTime.UtcNow < until)
        {
            Win32.EnumWindows((h, _) =>
            {
                if (!Win32.IsWindowVisible(h)) return true;
                var info = Win32.Describe(h);
                if (info.Title.Length == 0) return true;
                var matchPid = pid != 0 && info.Pid == pid;
                var matchName = info.ProcessName.Contains("notepad", StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(spec.FileName)
                        && info.ProcessName.Contains(Path.GetFileNameWithoutExtension(spec.FileName), StringComparison.OrdinalIgnoreCase))
                    || info.Title.Contains(spec.DisplayName, StringComparison.OrdinalIgnoreCase);
                if (matchPid || matchName)
                {
                    found = info;
                    return false;
                }
                return true;
            }, 0);
            if (found is not null) return found;
            Thread.Sleep(150);
        }
        return found;
    }
}

public readonly record struct LaunchResult(bool Ok, string Message, string App, int Pid, string Title)
{
    public static LaunchResult Fail(string message) => new(false, message, "", 0, "");
}
