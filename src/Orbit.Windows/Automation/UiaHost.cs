using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.UIA3;
using Orbit.Windows.Native;

namespace Orbit.Windows.Automation;

public sealed class UiaHost : IDisposable
{
    private readonly UIA3Automation _automation = new();

    public UiaResult TypeText(int? pid, string text)
    {
        var window = FindTargetWindow(pid);
        if (window is null)
            return UiaResult.Fail("No target window. Open an application first.");

        try
        {
            window.SetForeground();
            Win32.SetForegroundWindow(window.Properties.NativeWindowHandle.Value);
            Thread.Sleep(120);

            var editor = FindEditor(window);
            if (editor is not null)
            {
                editor.Focus();
                Thread.Sleep(80);
                if (editor.Patterns.Value.IsSupported)
                {
                    var existing = "";
                    try { existing = editor.Patterns.Value.Pattern.Value ?? ""; } catch { }
                    if (string.IsNullOrWhiteSpace(existing))
                        editor.Patterns.Value.Pattern.SetValue(text);
                    else
                        Keyboard.Type(text);
                }
                else
                {
                    Keyboard.Type(text);
                }
            }
            else
            {
                Keyboard.Type(text);
            }

            var document = ReadDocument(window) ?? text;
            return new UiaResult(true, "Typed into the editor.", document, window.Name, PidOf(window));
        }
        catch (Exception ex)
        {
            return UiaResult.Fail(ex.Message);
        }
    }

    public UiaResult Read(int? pid)
    {
        var window = FindTargetWindow(pid);
        if (window is null)
            return UiaResult.Fail("No window to read.");
        var document = ReadDocument(window) ?? "";
        return new UiaResult(true, "Read the editor.", document, window.Name, PidOf(window));
    }

    public UiaResult Inspect(int? pid)
    {
        var window = FindTargetWindow(pid);
        if (window is null)
        {
            var fg = Win32.Foreground();
            if (fg is null) return UiaResult.Fail("Nothing is focused.");
            return new UiaResult(true, $"Active window: {fg.Value.Title} ({fg.Value.ProcessName}).", "", fg.Value.Title, fg.Value.Pid);
        }

        var focused = _automation.FocusedElement();
        var focusName = focused?.Name ?? "";
        var editor = FindEditor(window);
        var doc = ReadDocument(window) ?? "";
        var msg = $"Active: {window.Name}. Focused: {focusName}. Editor {(editor is null ? "not found" : "found")}.";
        return new UiaResult(true, msg, doc, window.Name, PidOf(window));
    }

    private AutomationElement? FindTargetWindow(int? pid)
    {
        var desktop = _automation.GetDesktop();
        var windows = desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window));
        AutomationElement? scratch = null;
        foreach (var w in windows)
        {
            try
            {
                var p = PidOf(w);
                if (pid is > 0 && p == pid) return w;
                var title = w.Name ?? "";
                if (title.Contains("orbit-", StringComparison.OrdinalIgnoreCase))
                    scratch = w;
            }
            catch { }
        }
        return scratch;
    }

    private static AutomationElement? FindEditor(AutomationElement window)
    {
        var doc = window.FindFirstDescendant(cf => cf.ByControlType(ControlType.Document));
        if (doc is not null) return doc;
        var edit = window.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit));
        return edit;
    }

    private static string? ReadDocument(AutomationElement window)
    {
        var editor = FindEditor(window);
        if (editor is null) return null;
        try
        {
            if (editor.Patterns.Value.IsSupported)
                return editor.Patterns.Value.Pattern.Value;
        }
        catch { }
        try
        {
            if (editor.Patterns.Text.IsSupported)
                return editor.Patterns.Text.Pattern.DocumentRange.GetText(4000);
        }
        catch { }
        return editor.Name;
    }

    private static int PidOf(AutomationElement element)
    {
        try { return element.Properties.ProcessId.Value; }
        catch { return 0; }
    }

    public void Dispose() => _automation.Dispose();
}

public readonly record struct UiaResult(bool Ok, string Message, string Document, string Title, int Pid)
{
    public static UiaResult Fail(string message) => new(false, message, "", "", 0);
}
