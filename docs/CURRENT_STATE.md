# Current state

## IMPLEMENTED

- Independent Orbit tree (no Friday runtime dependency)
- WPF overlay + Orbit Search + tray + hotkeys
- Orchestrator pipeline with capability registry
- Deterministic intent router + `IOrbitModelRuntime`
- **Web knowledge layer** — Wikipedia + DuckDuckGo (no API keys) for questions; images + source in reply bubble
- macOS-style Siri search UI (top-right, circular animated orb, frosted results)
- Permissions, audit, request traces
- Working / conversation / long-term memory files
- SQLite index + Spotlight-style search
- Win32 launch, UI Automation type/read, approved file write
- Notepad vertical slice (open → type → save)
- Settings text surface documenting all planned sections

## TESTED

- 15 automated tests including knowledge/IPL question + live Notepad slice
- Desktop save: `C:\Users\HP\Desktop\orbit-test.txt` = `Hello Orbit`
- Clipboard roundtrip
- File allowlist

## PARTIALLY TESTED

- Overlay process start (launched; hotkeys not separately instrumented)
- Orbit Search UI (index search tested; window not UI-automated)
- Screen capture capability (code present, not in slice)

## UNTESTED

- Voice, wake word, TTS
- Local ONNX models
- OCR / visual Q&A
- Automation scheduler
- Start-with-Windows toggle beyond registry write helper
- Chrome / Cursor / Spotify adapters beyond catalog launch

## BLOCKED

- WinUI 3: workload not installed (documented; WPF used instead)
- No Apple design skill file on disk (original Orbit visuals; HIG *principles* only)
- Cloud Private Compute: deliberately unwired
