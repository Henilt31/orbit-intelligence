# Privacy

- Local-first. No mandatory cloud.
- Data: `%LOCALAPPDATA%\OrbitIntelligence\` only.
- Friday directories, `.env`, and API keys are never read or written.
- Observability logs omit utterance bodies by default.
- Screen and clipboard are sensitive capabilities.
- Scratch Notepad files live under Orbit's own folder so user documents are not used as a dumping ground.
- Privacy mode flag exists on the orchestrator for stricter logging.
