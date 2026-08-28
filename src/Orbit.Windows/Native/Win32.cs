using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Orbit.Windows.Native;

public static class Win32
{
    public const int WmHotkey = 0x0312;
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;
    public const uint ModNorepeat = 0x4000;
    public const uint VkSpace = 0x20;
    public const uint VkO = 0x4F;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(nint hWnd, int id);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(nint hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(nint hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(nint hWnd);

    public static readonly nint HwndTopmost = new(-1);
    public const uint SwpNomove = 0x0002;
    public const uint SwpNosize = 0x0001;
    public const uint SwpNoactivate = 0x0010;
    public const uint SwpShowwindow = 0x0040;
    public const int GwlExstyle = -20;
    public const int WsExToolwindow = 0x00000080;
    public const int WsExTopmost = 0x00000008;
    public const int WsExNoactivate = 0x08000000;

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern int GetWindowLong(nint hWnd, int nIndex);

    [DllImport("user32.dll")]
    public static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);

    public static void PinTopmost(nint hwnd)
    {
        if (hwnd == 0) return;
        var ex = GetWindowLong(hwnd, GwlExstyle);
        SetWindowLong(hwnd, GwlExstyle, ex | WsExTopmost);
        SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNomove | SwpNosize | SwpNoactivate | SwpShowwindow);
    }

    public delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    public static WindowInfo? Foreground()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == 0) return null;
        return Describe(hwnd);
    }

    public static WindowInfo Describe(nint hwnd)
    {
        GetWindowThreadProcessId(hwnd, out var pid);
        var sb = new StringBuilder(512);
        GetWindowText(hwnd, sb, sb.Capacity);
        var name = "";
        try { name = Process.GetProcessById((int)pid).ProcessName; } catch { }
        return new WindowInfo(hwnd, (int)pid, sb.ToString(), name);
    }
}

public readonly record struct WindowInfo(nint Handle, int Pid, string Title, string ProcessName);
