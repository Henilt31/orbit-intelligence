using Orbit.Core;
using Orbit.Core.Capabilities;
using Orbit.Core.Intelligence;
using Orbit.Core.Memory;
using Orbit.Core.Orchestrator;
using Orbit.Core.Security;
using Orbit.Windows.Spotlight;

namespace Orbit.Windows;

public static class OrbitRuntime
{
    public static OrbitSession Create(IPermissionPrompt prompt)
    {
        OrbitPaths.EnsureLayout();
        var index = new Orbit.Core.Index.OrbitIndex();
        index.Initialize();
        try { index.Rebuild(SpotlightCatalog.Collect()); } catch { }

        var working = new WorkingMemory();
        var registry = new CapabilityRegistry();
        var host = new WindowsCapabilityHost(
            index,
            () => working.LastOpenedPid,
            () => working.ResolveThis());
        host.Register(registry);

        var guard = new PermissionGuard(new PermissionStore(), prompt);
        var model = new DeterministicModelRuntime();
        model.Initialize().GetAwaiter().GetResult();

        var orch = new OrbitOrchestrator(registry, guard, model, working: working);
        return new OrbitSession(orch, host, index);
    }
}

public sealed class OrbitSession : IDisposable
{
    public OrbitOrchestrator Orchestrator { get; }
    public WindowsCapabilityHost Host { get; }
    public Orbit.Core.Index.OrbitIndex Index { get; }

    public OrbitSession(OrbitOrchestrator orchestrator, WindowsCapabilityHost host, Orbit.Core.Index.OrbitIndex index)
    {
        Orchestrator = orchestrator;
        Host = host;
        Index = index;
    }

    public void Dispose()
    {
        Host.Dispose();
        Index.Dispose();
    }
}
