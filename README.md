<div align="center">

# Orbit Intelligence

**A local-first Windows intelligence layer — search, voice, knowledge, and desktop automation in one quiet overlay.**

[![Build](https://github.com/Henilt31/orbit-intelligence/actions/workflows/ci.yml/badge.svg)](https://github.com/Henilt31/orbit-intelligence/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows_10%2F11-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://www.microsoft.com/windows)
[![WPF](https://img.shields.io/badge/UI-WPF-512BD4?style=for-the-badge)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

[![Quick Start](#quick-start)](https://img.shields.io/badge/▶_Quick_Start-512BD4?style=for-the-badge)
[![Docs](docs/ORBIT_ARCHITECTURE.md)](https://img.shields.io/badge/📖_Architecture-0078D4?style=for-the-badge)
[![Tests](#testing)](https://img.shields.io/badge/✓_24_Tests-22C55E?style=for-the-badge)

</div>

---

Orbit Intelligence sits on top of Windows as a **permission-guarded personal assistant**. Ask questions, search files and apps, launch programs, check weather and time, solve math, and control the desktop — without sending your screen to the cloud by default.

Built with **.NET 8**, **WPF**, and a deterministic intent router. No mandatory LLM. No chat website. Just a fast overlay when you need it.

## Highlights

| Surface | What it does |
| --- | --- |
| **Orbit Search** | Center-screen command bar with debounced file search, dictionary, math, and knowledge answers |
| **Voice assistant** | Top-right animated orb — wake with *Hey Orbit*, speak naturally, hear spoken replies |
| **System tray** | Always available; double-click to open search |
| **Hotkeys** | Global shortcuts from anywhere on the desktop |
| **Capabilities** | App launch, UIA typing, file search, clipboard, screen capture — all behind a permission gate |
| **Local index** | SQLite-backed launcher and file catalog for instant Spotlight-style results |

## Screenshots

> Transparent WPF overlays — dark frosted panels, animated glass orb, scrollable results panel.

```
┌─────────────────────────────────────────────┐
│  ●  Ask Orbit                          ◉   │  ← Search bar
├─────────────────────────────────────────────┤
│  Dictionary · Math · Weather · Wikipedia    │  ← Answers (on demand)
│  APPLICATIONS · FILES                       │
└─────────────────────────────────────────────┘

                                    ◉  ← Voice orb (top-right)
```

## Quick start

**Requirements:** Windows 10/11 · [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

```powershell
git clone https://github.com/Henilt31/orbit-intelligence.git
cd orbit-intelligence
powershell -ExecutionPolicy Bypass -File .\scripts\run-orbit.ps1
```

Or build manually:

```powershell
dotnet build OrbitIntelligence.sln -c Release
.\src\Orbit.Shell\bin\Release\net8.0-windows\OrbitIntelligence.exe
```

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl` + `Alt` + `Space` | Open Orbit Search |
| `Ctrl` + `Shift` + `Space` | Open Orbit Search (alternate) |
| `Ctrl` + `Alt` + `V` | Open voice assistant |
| `Win` + `Shift` + `O` | Visual ask overlay |
| `Esc` | Dismiss search |

**Voice wake phrases:** *Hey Orbit*, *Hello Orbit*, *Okay Orbit*, and more.

## What Orbit can answer (built-in)

- **Time & timezone** — local clock, world cities
- **Weather** — current conditions via Open-Meteo (no API key)
- **Dictionary** — definitions (*define curious*, *angry meaning*)
- **Math** — arithmetic and expressions
- **Knowledge** — Wikipedia summaries for factual questions
- **Apps & files** — indexed search with grouped results
- **Automation** — open apps, type into UI, write approved files (with permission prompts)

## Architecture

```
User input (search / voice / hotkey)
        ↓
Intent router (deterministic, local)
        ↓
Permission guard
        ↓
Capability execution (Windows host)
        ↓
Response (overlay + optional speech)
```

| Project | Role |
| --- | --- |
| `Orbit.Core` | Orchestrator, intents, permissions, memory, SQLite index, intelligence modules |
| `Orbit.Windows` | Win32, UIA automation, app launcher, file system, Spotlight catalog |
| `Orbit.Shell` | WPF UI, tray, hotkeys, voice listener, search window |
| `Orbit.Tests` | Unit tests for math, dictionary, knowledge, permissions |

See [docs/ORBIT_ARCHITECTURE.md](docs/ORBIT_ARCHITECTURE.md) for the full design.

## Testing

```powershell
dotnet test tests/Orbit.Tests/Orbit.Tests.csproj -c Release
```

Vertical slice (opens Notepad, types text, writes a file):

```powershell
.\src\Orbit.Shell\bin\Release\net8.0-windows\OrbitIntelligence.exe --slice --desktop
```

## Data & privacy

All runtime data lives under:

```
%LOCALAPPDATA%\OrbitIntelligence\
```

Override with the `ORBIT_HOME` environment variable. Config, SQLite index, logs, and memory are stored locally. See [docs/ORBIT_PRIVACY.md](docs/ORBIT_PRIVACY.md).

## Project layout

```
orbit-intelligence/
├── src/
│   ├── Orbit.Core/          # Brain — orchestrator, intelligence, index
│   ├── Orbit.Windows/       # Windows capabilities & native interop
│   └── Orbit.Shell/         # WPF shell, UI, tray, voice
├── tests/Orbit.Tests/       # Automated tests
├── docs/                    # Architecture & capability docs
└── scripts/run-orbit.ps1    # Clean build + launch helper
```

## Documentation

- [Architecture](docs/ORBIT_ARCHITECTURE.md)
- [Capabilities](docs/ORBIT_CAPABILITIES.md)
- [Security model](docs/ORBIT_SECURITY.md)
- [Privacy](docs/ORBIT_PRIVACY.md)
- [Voice design](docs/ORBIT_VOICE.md)
- [Current state](docs/CURRENT_STATE.md)

## License

MIT — see [LICENSE](LICENSE).

---

<div align="center">

**Built for Windows power users who want intelligence on the desktop, not in a browser tab.**

</div>
