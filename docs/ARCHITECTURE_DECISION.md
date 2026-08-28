# Architecture decision

## Choice

**WPF (.NET 8) presentation + C# core + Win32 / UI Automation.**

Not Electron. Not Tauri. Not a mandatory WinUI 3 packaged app.

## Why this stack on this machine

| Option | Finding |
| --- | --- |
| Windows App SDK / WinUI 3 | No WinUI workload installed. `dotnet new` has WPF templates, not WinUI. |
| Electron | Friday's primary product uses it. Orbit must not copy that path, and it is a poor fit for UI Automation + tray + hotkeys as a *system* layer. |
| Tauri + React | Friday Unified already uses it. Extra WebView2 process for a small overlay. Fine later for settings web content; not required for the slice. |
| Pure Rust + windows-rs | Excellent for helpers. Slow to iterate a premium overlay and STA UI Automation in v0.1. |
| **WPF + .NET 8** | Installed, STA-native, transparent topmost windows, `NotifyIcon`, `RegisterHotKey`, FlaUI, SQLite, no extra runtime. |

## Process layout

| Process | Role |
| --- | --- |
| `OrbitIntelligence.exe` | Overlay, Spotlight, tray, hotkeys, orchestrator (in-process v1) |
| Future helper | Optional native C++/Rust for OCR / wake-word |

v1 keeps one process so the vertical slice is testable. IPC name reserved: `OrbitIntelligence.Ipc`. Mutex: `Local\OrbitIntelligence.Singleton`.

## Isolation from Friday

| Resource | Orbit | Friday |
| --- | --- | --- |
| Data | `%LOCALAPPDATA%\OrbitIntelligence\` | Friday's own folders / `.env` |
| Product | Orbit Intelligence | Friday |
| Hotkey | Ctrl+Alt+Space | Ctrl+Shift+F |
| Ports | None in v1 | Unified: 8000 / 8765 |
| Models | Deterministic router; no Groq/Gemini/Ollama | Cloud + Ollama chain |

## UI identity

Inspired by **interaction principles** (quiet overlay, on-demand, translucent, content over chrome) — **not** Apple assets, Siri orb, or Spotlight pixels.

Typography: Segoe UI Variable (Windows), not San Francisco.

## What comes after this decision

Voice, ONNX runtime, WinUI 3 settings if the workload is installed, optional Rust index daemon. None of those are required for the first vertical slice.
