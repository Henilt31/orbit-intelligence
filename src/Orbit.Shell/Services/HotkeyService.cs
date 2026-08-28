using System.Windows.Interop;
using Orbit.Windows.Native;

namespace Orbit.Shell.Services;

public sealed class HotkeyService : IDisposable
{
    public const int IdAssistant = 0x4F01;
    public const int IdSpotlight = 0x4F02;
    public const int IdVision = 0x4F03;
    public const int IdVoiceWake = 0x4F04;
    private const uint VkV = 0x56;

    private readonly System.Windows.Window _host;
    private HwndSource? _source;
    private nint _hwnd;
    private bool _registered;

    public event EventHandler? AssistantRequested;
    public event EventHandler? SpotlightRequested;
    public event EventHandler? VisionRequested;
    public event EventHandler? VoiceWakeRequested;

    public HotkeyService(System.Windows.Window host) => _host = host;

    public void Register()
    {
        if (_registered) return;

        void TryRegister()
        {
            if (_registered) return;
            _hwnd = new WindowInteropHelper(_host).Handle;
            if (_hwnd == 0) return;
            _registered = true;
            _source = HwndSource.FromHwnd(_hwnd);
            _source?.AddHook(Hook);
            Win32.RegisterHotKey(_hwnd, IdAssistant, Win32.ModControl | Win32.ModAlt | Win32.ModNorepeat, Win32.VkSpace);
            Win32.RegisterHotKey(_hwnd, IdSpotlight, Win32.ModControl | Win32.ModShift | Win32.ModNorepeat, Win32.VkSpace);
            Win32.RegisterHotKey(_hwnd, IdVision, Win32.ModWin | Win32.ModShift | Win32.ModNorepeat, Win32.VkO);
            Win32.RegisterHotKey(_hwnd, IdVoiceWake, Win32.ModControl | Win32.ModAlt | Win32.ModNorepeat, VkV);
        }

        if (_host.IsLoaded)
            TryRegister();

        if (!_registered)
        {
            _host.SourceInitialized += (_, _) => TryRegister();
            _host.Dispatcher.BeginInvoke(TryRegister, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
    }

    private nint Hook(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg != Win32.WmHotkey) return 0;
        var id = wParam.ToInt32();
        if (id == IdAssistant) AssistantRequested?.Invoke(this, EventArgs.Empty);
        if (id == IdSpotlight) SpotlightRequested?.Invoke(this, EventArgs.Empty);
        if (id == IdVision) VisionRequested?.Invoke(this, EventArgs.Empty);
        if (id == IdVoiceWake) VoiceWakeRequested?.Invoke(this, EventArgs.Empty);
        handled = true;
        return 1;
    }

    public void Dispose()
    {
        if (_hwnd == 0) return;
        Win32.UnregisterHotKey(_hwnd, IdAssistant);
        Win32.UnregisterHotKey(_hwnd, IdSpotlight);
        Win32.UnregisterHotKey(_hwnd, IdVision);
        Win32.UnregisterHotKey(_hwnd, IdVoiceWake);
        _source?.RemoveHook(Hook);
    }
}

internal static class WindowHandleExtensions
{
    public static void EnsureHandle(this System.Windows.Window window)
    {
        var helper = new WindowInteropHelper(window);
        if (helper.Handle == 0)
            helper.EnsureHandle();
    }
}
