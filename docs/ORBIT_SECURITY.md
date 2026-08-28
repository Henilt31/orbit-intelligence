# Security

Risk: Safe / Sensitive / Destructive / Critical.

Decisions: Allow once / Always allow / Deny / Cancel.

Safe auto-runs. Destructive (including writing files) prompts in the interactive overlay. The automated slice uses Allow-once for tests only.

Approved write roots: Desktop, Documents, Downloads, Pictures, Videos, `%TEMP%\OrbitIntelligenceTest`.

`C:\Windows` writes are blocked.

Critical (lock, shutdown, install) will not auto-execute.

Audit: `logs\audit.jsonl` (capability id, ok/fail, no file contents).
