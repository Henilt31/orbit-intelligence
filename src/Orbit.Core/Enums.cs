namespace Orbit.Core;

public enum RiskLevel
{
    Safe = 0,
    Sensitive = 1,
    Destructive = 2,
    Critical = 3
}

public enum PermissionDecision
{
    AllowOnce,
    AlwaysAllow,
    Deny,
    Cancel
}

public enum ContextScope
{
    None,
    Session,
    ActiveApp,
    ScreenRequest,
    PersistentAllowed
}

public enum AssistantState
{
    Idle,
    Activating,
    Listening,
    Transcribing,
    Thinking,
    Planning,
    Confirming,
    Executing,
    Responding,
    Success,
    Error
}

public enum IntelligenceClass
{
    Deterministic,
    LocalLanguageModel,
    LocalVisionModel,
    LocalEmbeddingModel,
    RemoteOptional
}

public enum InputKind
{
    Text,
    Voice,
    Vision,
    Spotlight,
    System
}
