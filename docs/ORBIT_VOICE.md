# Voice

Designed, not enabled in the first slice.

```
MIC → wake word (Hey Orbit) → VAD → local STT → orchestrator → TTS (SAPI)
```

Optional. Text always works. No cloud STT/TTS requirement.

Push-to-talk, mute, device picker, interrupt, and cancel are planned in Settings.

Do not implement wake-word until the text vertical slice stays green.
