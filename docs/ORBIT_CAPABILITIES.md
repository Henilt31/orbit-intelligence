# Capabilities

Each `OrbitCapability` has: id, name, description, risk, permission, executor.

| Id | Risk | Slice |
| --- | --- | --- |
| app.open | Safe | **Working** |
| app.close | Destructive | Implemented |
| app.list | Safe | Implemented |
| app.focus | Safe | Implemented |
| ui.type | Safe | **Working** |
| ui.inspect | Sensitive | Implemented |
| filesystem.write | Destructive | **Working** (approved roots only) |
| filesystem.open | Safe | Implemented |
| filesystem.search | Safe | Implemented |
| index.search | Safe | Implemented |
| clipboard.read / write | Sensitive | Tested |
| windows.open_settings | Safe | Implemented |
| windows.lock | Critical | Refuses auto-run |
| process.list | Sensitive | Implemented |
| notification.show | Safe | Stub observation |
| screen.capture | Sensitive | Implemented (on demand) |

No arbitrary shell. Critical actions require explicit confirmation and do not auto-run.

Notepad launch uses a unique scratch file under Orbit's data directory so Orbit does not type into a Notepad window the user already had open.
