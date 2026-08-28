using System.Text.Json.Serialization;

namespace Orbit.Core;

public sealed class CapabilityCall
{
    public required string CapabilityId { get; init; }
    public Dictionary<string, string> Args { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class IntentPlan
{
    public required string Intent { get; init; }
    public IntelligenceClass Route { get; init; } = IntelligenceClass.Deterministic;
    public List<CapabilityCall> Steps { get; init; } = [];
    public string SpokenPreview { get; init; } = "";
    public bool NeedsConfirmation { get; init; }
}

public sealed class ExecutionObservation
{
    public required string CapabilityId { get; init; }
    public bool Ok { get; init; }
    public string Message { get; init; } = "";
    public Dictionary<string, string> Data { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public TimeSpan Latency { get; init; }
}

public sealed class OrbitResponse
{
    public required string RequestId { get; init; }
    public required AssistantState State { get; init; }
    public required string Text { get; init; }
    public string Intent { get; init; } = "";
    public List<string> Capabilities { get; init; } = [];
    public List<ExecutionObservation> Observations { get; init; } = [];
    public bool NeedsConfirmation { get; init; }
    public IntentPlan? PendingPlan { get; init; }
    public TimeSpan TotalLatency { get; init; }
    public string? Error { get; init; }
    public string? ImageUrl { get; init; }
    public string? Source { get; init; }
    public string? DetailUrl { get; init; }
}

public sealed class OrbitRequest
{
    public required string Text { get; init; }
    public InputKind Kind { get; init; } = InputKind.Text;
    public bool AutoConfirmSafe { get; init; }
    public bool AutoAllowOnce { get; init; }
    public string? RequestId { get; init; }
}

public sealed class CapabilityDescriptor
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required RiskLevel Risk { get; init; }
    public required string Permission { get; init; }
    public bool Available { get; init; } = true;
    public bool CanUndo { get; init; }
}

public sealed class RequestTrace
{
    public required string RequestId { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public string InputType { get; init; } = "text";
    public string Intent { get; init; } = "";
    public List<string> Capabilities { get; init; } = [];
    public string Status { get; init; } = "";
    public long LatencyMs { get; init; }
    public string? Error { get; init; }
    [JsonIgnore] public string? SensitivePreview { get; init; }
}
