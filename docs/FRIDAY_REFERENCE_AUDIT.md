# Friday reference audit

**Classification key**

| Tag | Meaning |
| --- | --- |
| SAFE TO REIMPLEMENT | General Windows engineering pattern. Reimplement from first principles in Orbit. |
| REFERENCE ONLY | Useful as a problem statement. Do not copy code, prompts, or product identity. |
| DO NOT COPY | Friday-specific product, prompts, UI, or conversation system. |
| MODEL/API DEPENDENT | Tied to Friday's intelligence stack. Forbidden to copy. |

**Orbit isolation:** this audit is read-only. No Friday files were modified.

---

## Friday roots discovered (untouched)

| Location | Role |
| --- | --- |
| `C:\Users\HP\friday` | **Primary runnable product.** Electron app. Desktop shortcut `C:\Users\HP\Desktop\Friday.lnk`. |
| `C:\Users\HP\friday-core` | Node CLI/core package. |
| `C:\Users\HP\friday-web` | Vite web UI. |
| `E:\friday-unified` | Tauri overlay + Python LiveKit/MCP backend. Ports 8765 / 8000. |
| `E:\friday-tauri` | Tauri 2 + React overlay. |
| `E:\friday-v2` … `E:\friday-v4`, `E:\friday-phase1` | Older data/app folders. |
| `D:\friday-final`, `D:\friday-os`, `D:\friday-os-final` | Additional Friday trees. |
| `E:\friday-tauri-upgraded-source` | Cargo/build artifacts (not a clean source root). |

Primary reference for this audit: **`C:\Users\HP\friday`** (what the user actually launches) plus **`E:\friday-unified`** (later architecture).

---

## Component inventory

### Frontend technology

- **Primary:** Electron 32 + HTML/CSS/JS renderer (`renderer/index.html`, `ring.js`). Transparent frameless always-on-top window.
- **Later:** Tauri 2 + React + Vite (`E:\friday-tauri`, `E:\friday-unified\overlay`).
- **Classification:** REFERENCE ONLY for overlay-window *problems* (topmost, skip taskbar, center-top placement). DO NOT COPY renderer, ring, cards, or copy.

### Backend technology

- **Primary:** Electron main process (`src/main.js`).
- **Unified:** Python (`server.py`, `ws_bridge.py`, `agent_friday.py`) + MCP tools.
- **Classification:** REFERENCE ONLY. Orbit uses its own .NET process, not Electron/Python/LiveKit.

### IPC architecture

- Electron `ipcMain.handle` / preload `contextIsolation`.
- Unified: WebSocket `ws://127.0.0.1:8765/ws` plus HTTP MCP on port 8000.
- **Classification:** SAFE TO REIMPLEMENT the *idea* of a typed command channel between UI and core. DO NOT COPY channel names, ports, or payloads. Orbit uses in-process commands in v1 and named pipe `OrbitIntelligence.Ipc` if split later.

### Windows integration

- `shell.openExternal` for URIs (`ms-settings:`).
- `child_process.exec('start "" …')` for classic apps.
- `desktopCapturer` for screen vision.
- PowerShell notification reader.
- **Classification:** SAFE TO REIMPLEMENT via Win32 / `Process.Start` / `ms-settings:` / UI Automation. Do not copy Friday's app alias table or "boss" speech strings.

### Process management

- Electron single-instance lock.
- Unified: multiple processes (overlay, WS bridge, MCP, LiveKit agent).
- **Classification:** SAFE TO REIMPLEMENT (Orbit mutex `Global\OrbitIntelligence.Singleton`).

### Global hotkey

- Electron `globalShortcut.register('CommandOrControl+Shift+F')`.
- **Classification:** SAFE TO REIMPLEMENT with Win32 `RegisterHotKey`. Orbit keys: `Ctrl+Alt+Space` (assistant), `Ctrl+Shift+Space` (Spotlight), `Win+Shift+O` (visual).

### Tray implementation

- Electron `Tray` + context menu (provider picker, start with Windows, quit).
- **Classification:** SAFE TO REIMPLEMENT with `NotifyIcon`. DO NOT COPY Friday menu items or provider list.

### Permissions

- No capability/permission model observed in the primary Electron app. App launch is unconstrained.
- **Classification:** REFERENCE ONLY as a gap. Orbit implements explicit risk + Allow Once / Always / Deny.

### Startup behavior

- `app.setLoginItemSettings({ openAtLogin })`.
- `Start Friday.vbs` / desktop shortcut.
- **Classification:** SAFE TO REIMPLEMENT via Orbit's own Run key / Startup folder. Never touch Friday's login items.

### Audio

- Primary: Groq Whisper STT (cloud) + Windows SAPI TTS (`tts.js`, Zira).
- Unified: LiveKit + Sarvam/Groq voice pipeline.
- **Classification:** MODEL/API DEPENDENT for STT/LLM. SAFE TO REIMPLEMENT local SAPI TTS and WASAPI capture later. Voice is **after** the text vertical slice.

### Filesystem integration

- Primary app launch only; no personal index observed in Electron main.
- **Classification:** Orbit Index is original (SQLite under `%LOCALAPPDATA%\OrbitIntelligence`).

### UI integration / native Windows

- Overlay window flags; notification polling via PowerShell.
- **Classification:** SAFE TO REIMPLEMENT overlay flags and (later) notification listeners. Prefer UI Automation over screenshots.

### Model architecture / API providers / cloud

- Documented chain: NVIDIA Maverick → Groq → Gemini → NVIDIA Qwen → Ollama.
- Groq Whisper, NVIDIA vision, Gemini, Ollama llava.
- Unified: LiveKit, Sarvam, Groq, MCP.
- **Classification:** MODEL/API DEPENDENT. **DO NOT COPY.** Orbit has no OpenAI/Claude/Gemini/Ollama/Groq/NVIDIA/LiveKit requirement.

### Database / configuration

- `.env` API keys in Friday trees.
- **Classification:** DO NOT COPY. Orbit config: `%LOCALAPPDATA%\OrbitIntelligence\config.json`. Database: `orbit.db`.

### Useful non-AI utilities

| Idea | Classification |
| --- | --- |
| Frameless topmost overlay that hides when idle | SAFE TO REIMPLEMENT |
| Tray as always-available control surface | SAFE TO REIMPLEMENT |
| Optional start-with-Windows | SAFE TO REIMPLEMENT |
| App launch via process + URI schemes | SAFE TO REIMPLEMENT (own catalog) |
| Windows TTS via SAPI | SAFE TO REIMPLEMENT later |
| Screen capture on demand only | SAFE TO REIMPLEMENT later |
| Fallback when a subsystem is missing | SAFE TO REIMPLEMENT |

### Reusable architectural ideas (not code)

1. Keep the intelligence surface small; do not occupy the desktop.
2. Separate invocation (hotkey/tray) from execution.
3. Fail closed when a tool is unavailable; do not crash the shell.
4. Do **not** let a language model call the OS directly — Orbit uses a capability registry (Friday did not; that is a gap we fix).

---

## What Orbit must never take from Friday

- Product name, ring/card UI, "boss" voice, wake-word list.
- `providers.js`, LLM chain, prompts, `.env` keys.
- Electron IPC method names.
- Ports 8000 / 8765 if still used by Friday Unified.
- Any runtime path under `C:\Users\HP\friday*` or `E:\friday*`.
