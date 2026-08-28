# Orbit model plan

Do **not** start training from this document.

## Runtime (built)

`IOrbitModelRuntime`: initialize, is_available, capabilities, generate, generate_stream, generate_structured, embed, vision, shutdown.

`OrbitModelRouter` classes: DETERMINISTIC, LOCAL_LANGUAGE_MODEL, LOCAL_VISION_MODEL, LOCAL_EMBEDDING_MODEL, REMOTE_OPTIONAL.

v1 uses DETERMINISTIC for all actionable commands.

## Future Orbit-native model

| Dataset | Purpose |
| --- | --- |
| Instruction | Short OS-assistant replies |
| Tool-calling | JSON plans that match `OrbitCapability` ids only |
| Intent | Map utterances → intent ids |
| Entity | App names, paths, pronouns |
| Evaluation | Vertical slice + held-out commands |
| Safety | Refuse destructive/critical without confirm |

Hardware: consumer GPU optional; CPU ONNX INT4/INT8 first.

Quantization: GGUF or ONNX Runtime with user-approved download. No silent multi-GB fetch.

Export: train elsewhere → ONNX → `%LOCALAPPDATA%\OrbitIntelligence\models\`.

Inference: in-process ONNX or a dedicated Orbit process, never Friday's providers.

Private Compute: encrypted, authenticated, TTL, no persistent personal logs, **off by default**, no paid provider wired.
