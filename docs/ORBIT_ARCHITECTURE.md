# Orbit architecture

Orbit is a Windows-native personal intelligence **layer**, not a chat site.

```
USER INPUT (text / future voice / spotlight / vision)
        ↓
INPUT NORMALIZATION
        ↓
CONTEXT (permission-scoped)
        ↓
INTENT (deterministic router first)
        ↓
ENTITY / PRONOUN RESOLUTION (working memory)
        ↓
CAPABILITY DISCOVERY
        ↓
PLAN (structured steps only)
        ↓
PERMISSION GUARD
        ↓
EXECUTION (registered capabilities)
        ↓
OBSERVATION → working memory
        ↓
RESPONSE (overlay)
```

The model never calls Win32. It may only produce plans. Today the “model” is a deterministic intent router plus an `IOrbitModelRuntime` that is local and unloaded.

## Source map

| Tree | Project |
| --- | --- |
| `src/Orbit.Core` | Orchestrator, plans, permissions, memory, index, model interfaces |
| `src/Orbit.Windows` | Launch, UIA, files, clipboard, screen, Spotlight catalog |
| `src/Orbit.Shell` | Overlay, Spotlight, tray, hotkeys, settings |
| `tests/Orbit.Tests` | Unit + Notepad vertical slice |

## Invocation

| Shortcut | Surface |
| --- | --- |
| Ctrl+Alt+Space | Assistant overlay |
| Ctrl+Shift+Space | Orbit Search (Spotlight-style) |
| Win+Shift+O | Visual ask (capture path reserved; overlay opens) |

## Data

`%LOCALAPPDATA%\OrbitIntelligence\` — config, SQLite index, logs, scratch Notepad files, long-term memory. Override with `ORBIT_HOME`.
