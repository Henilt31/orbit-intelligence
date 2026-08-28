# Context

`OrbitContextEngine` + `ContextScope`:

- NONE — no OS sampling
- SESSION — conversation + working memory
- ACTIVE_APP — foreground window via Win32
- SCREEN_REQUEST — capture only when asked
- PERSISTENT_ALLOWED — long-term facts the user can edit

v1 session memory tracks last opened app, pid, typed text, document text, saved path.

Orbit does **not** continuously record the screen or keystrokes.
