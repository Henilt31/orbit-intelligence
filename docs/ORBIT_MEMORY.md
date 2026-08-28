# Memory

| Store | Lifetime | In every prompt? |
| --- | --- | --- |
| Working memory | Session | No — retrieved for pronouns (`this`, `it`) |
| Conversation | Last ~40 turns | No — recent only if a local LM is loaded |
| Long-term | `%LOCALAPPDATA%\OrbitIntelligence\memory\long-term.txt` | No |
| Personal index | SQLite | No — search on demand |

Long-term is visible (plain text), editable, deletable, and can be disabled (`Enabled = false`).

Sensitive content is not written to `requests.jsonl`.
