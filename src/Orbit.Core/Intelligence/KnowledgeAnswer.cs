namespace Orbit.Core.Intelligence;

public sealed class KnowledgeAnswer
{
    /// <summary>Short Siri-style answer (spoken and shown).</summary>
    public required string Text { get; init; }
    /// <summary>Full text for browser / detail view.</summary>
    public string? DetailText { get; init; }
    public string? ImageUrl { get; init; }
    public string? Source { get; init; }
    public string? DetailUrl { get; init; }
}
