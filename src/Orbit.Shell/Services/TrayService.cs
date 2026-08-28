using System.Drawing;
using System.Windows.Forms;
using Application = System.Windows.Application;

namespace Orbit.Shell.Services;

public sealed class TrayService : IDisposable
{
    private NotifyIcon? _icon;

    public event EventHandler? ShowAssistant;
    public event EventHandler? ShowSpotlight;
    public event EventHandler? ShowVoice;
    public event EventHandler? ShowSettings;
    public event EventHandler? ExitRequested;

    public void Install()
    {
        _icon = new NotifyIcon
        {
            Text = "Orbit Intelligence",
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip()
        };
        _icon.ContextMenuStrip.Items.Add("Open Orbit", null, (_, _) => ShowAssistant?.Invoke(this, EventArgs.Empty));
        _icon.ContextMenuStrip.Items.Add("Orbit Search", null, (_, _) => ShowSpotlight?.Invoke(this, EventArgs.Empty));
        _icon.ContextMenuStrip.Items.Add("Voice Assistant (Hey Orbit)", null, (_, _) => ShowVoice?.Invoke(this, EventArgs.Empty));
        _icon.ContextMenuStrip.Items.Add("Settings", null, (_, _) => ShowSettings?.Invoke(this, EventArgs.Empty));
        _icon.ContextMenuStrip.Items.Add("Start with Windows", null, (_, _) => StartupHelper.Toggle());
        _icon.ContextMenuStrip.Items.Add("Exit Orbit", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        _icon.DoubleClick += (_, _) => ShowAssistant?.Invoke(this, EventArgs.Empty);
    }

    public void ShowBalloon(string message)
    {
        if (_icon is null) return;
        _icon.ShowBalloonTip(3000, "Orbit Intelligence", message, ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_icon is null) return;
        _icon.Visible = false;
        _icon.Dispose();
    }
}

public static class StartupHelper
{
    public static void Toggle()
    {
        var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
        if (key is null) return;
        const string name = "OrbitIntelligence";
        var exe = Environment.ProcessPath ?? "";
        if (key.GetValue(name) is null)
            key.SetValue(name, $"\"{exe}\"");
        else
            key.DeleteValue(name, false);
    }
}
