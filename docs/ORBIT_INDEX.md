# Index and Orbit Search

SQLite at `%LOCALAPPDATA%\OrbitIntelligence\orbit.db`.

Indexed (filename / shortcut name):

- Start Menu `.lnk` (apps)
- Desktop, Documents, Downloads, Pictures, Videos (top-level files)
- Built-in launchers

Ignored: Windows, Program Files, AppData, `.git`, `node_modules`, `target`, `build`, `dist`, credential-like names.

Ranking: exact > prefix > contains > path > light fuzzy.

Semantic embeddings: interface exists; **not loaded** until the user approves a local model. Hybrid ranking is lexical today.

Orbit Search (Ctrl+Shift+Space) queries this index. It is an original command surface, not a copy of Apple Spotlight chrome.
