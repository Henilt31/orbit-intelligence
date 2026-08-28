namespace Orbit.Core.Intelligence;

public sealed class ModelCapabilities
{
    public bool Generate { get; init; }
    public bool Stream { get; init; }
    public bool Structured { get; init; }
    public bool Embed { get; init; }
    public bool Vision { get; init; }
}

public sealed class GenerateRequest
{
    public required string Prompt { get; init; }
    public string? System { get; init; }
    public int MaxTokens { get; init; } = 512;
}

public interface IOrbitModelRuntime
{
    Task Initialize(CancellationToken cancellationToken = default);
    bool IsAvailable();
    ModelCapabilities Capabilities();
    Task<string> Generate(GenerateRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<string> GenerateStream(GenerateRequest request, CancellationToken cancellationToken = default);
    Task<string> GenerateStructured(GenerateRequest request, string schema, CancellationToken cancellationToken = default);
    Task<float[]> Embed(string text, CancellationToken cancellationToken = default);
    Task<string> Vision(byte[] image, string prompt, CancellationToken cancellationToken = default);
    Task Shutdown();
}

/// <summary>
/// Local-first runtime. No cloud, no Ollama, no third-party API.
/// Vertical slice uses the deterministic router; this runtime is the
/// extension point for a future Orbit-native model (ONNX).
/// </summary>
public sealed class DeterministicModelRuntime : IOrbitModelRuntime
{
    private bool _ready;

    public Task Initialize(CancellationToken cancellationToken = default)
    {
        _ready = true;
        return Task.CompletedTask;
    }

    public bool IsAvailable() => _ready;

    public ModelCapabilities Capabilities() => new()
    {
        Generate = true,
        Stream = true,
        Structured = true,
        Embed = false,
        Vision = false
    };

    public Task<string> Generate(GenerateRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(
            "Orbit is running in deterministic mode. A local language model is not loaded. Use application, file, and UI commands.");

    public async IAsyncEnumerable<string> GenerateStream(GenerateRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var text = await Generate(request, cancellationToken).ConfigureAwait(false);
        yield return text;
    }

    public Task<string> GenerateStructured(GenerateRequest request, string schema, CancellationToken cancellationToken = default)
        => Task.FromResult("""{"intent":"conversation.fallback","steps":[]}""");

    public Task<float[]> Embed(string text, CancellationToken cancellationToken = default)
        => Task.FromException<float[]>(new NotSupportedException("Embedding model is not loaded. Index uses lexical ranking until a local embedding model is approved."));

    public Task<string> Vision(byte[] image, string prompt, CancellationToken cancellationToken = default)
        => Task.FromException<string>(new NotSupportedException("Local vision model is not loaded."));

    public Task Shutdown()
    {
        _ready = false;
        return Task.CompletedTask;
    }
}

public sealed class OrbitModelRouter
{
    public IntelligenceClass Decide(IntentPlan plan, IOrbitModelRuntime runtime)
    {
        if (plan.Intent is "conversation.fallback" && runtime.IsAvailable() && runtime.Capabilities().Generate)
            return IntelligenceClass.LocalLanguageModel;
        return IntelligenceClass.Deterministic;
    }
}

/// <summary>Optional remote inference. Off by default. No provider is wired.</summary>
public interface IOrbitPrivateCompute
{
    bool Enabled { get; }
    Task<string> InferAsync(string payload, TimeSpan ttl, CancellationToken cancellationToken = default);
}

public sealed class DisabledPrivateCompute : IOrbitPrivateCompute
{
    public bool Enabled => false;

    public Task<string> InferAsync(string payload, TimeSpan ttl, CancellationToken cancellationToken = default)
        => Task.FromException<string>(new InvalidOperationException("Orbit Private Compute is off."));
}
