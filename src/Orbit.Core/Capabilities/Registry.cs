namespace Orbit.Core.Capabilities;

public delegate Task<ExecutionObservation> CapabilityExecutor(
    Dictionary<string, string> args,
    CancellationToken cancellationToken);

public sealed class OrbitCapability
{
    public required CapabilityDescriptor Descriptor { get; init; }
    public required CapabilityExecutor Executor { get; init; }
    public CapabilityExecutor? Undo { get; init; }
}

public sealed class CapabilityRegistry
{
    private readonly Dictionary<string, OrbitCapability> _map = new(StringComparer.OrdinalIgnoreCase);

    public void Register(OrbitCapability capability)
        => _map[capability.Descriptor.Id] = capability;

    public OrbitCapability? Get(string id)
        => _map.TryGetValue(id, out var c) ? c : null;

    public IReadOnlyList<CapabilityDescriptor> List()
        => _map.Values.Select(v => v.Descriptor).OrderBy(d => d.Id).ToList();

    public IEnumerable<OrbitCapability> Discover(string intentHint)
    {
        foreach (var cap in _map.Values)
        {
            if (cap.Descriptor.Id.Contains(intentHint, StringComparison.OrdinalIgnoreCase)
                || cap.Descriptor.Name.Contains(intentHint, StringComparison.OrdinalIgnoreCase)
                || cap.Descriptor.Description.Contains(intentHint, StringComparison.OrdinalIgnoreCase))
            {
                yield return cap;
            }
        }
    }
}
