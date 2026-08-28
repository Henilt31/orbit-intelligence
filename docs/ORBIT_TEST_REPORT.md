# Test report

Machine: Windows 10/11, .NET 8, real desktop session.

## Unit tests (`dotnet test`)

**12 passed, 0 failed.**

- Intent routing: Open Notepad, Type Hello Orbit, save-this-to-desktop, find/search
- Index ranking
- Permissions (safe auto-allow, destructive deny via prompt)
- Approved-root file write; `C:\Windows` blocked
- Clipboard write/read
- App catalog

## Vertical slice (temp)

`FileAndSliceTests.Vertical_slice_opens_notepad_types_and_saves_to_temp`

**Passed** on this machine. File: `%TEMP%\OrbitIntelligenceTest\orbit-slice.txt` containing `Hello Orbit`.

## Vertical slice (Desktop)

`OrbitIntelligence.exe --slice --desktop`

**Passed.** Created `C:\Users\HP\Desktop\orbit-test.txt` with:

```
Hello Orbit
```

## Overlay launch

`OrbitIntelligence.exe` was started after the test run (tray + overlay). Hotkeys: Ctrl+Alt+Space, Ctrl+Shift+Space, Win+Shift+O.

## Not claimed

- Voice wake-word / STT / TTS pipeline
- Local LLM / embeddings / OCR
- Pixel-perfect Siri clone (intentionally original Orbit identity)
- Application adapters beyond launch + Notepad UIA
- Automation scheduler
