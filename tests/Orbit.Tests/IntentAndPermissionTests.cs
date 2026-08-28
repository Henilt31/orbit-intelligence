using Orbit.Core;
using Orbit.Core.Intelligence;
using Orbit.Core.Memory;

namespace Orbit.Tests;

public class IntentRouterTests
{
    private readonly DeterministicIntentRouter _router = new();
    private readonly WorkingMemory _memory = new();

    [Fact]
    public void Open_notepad_routes_to_app_open()
    {
        var plan = _router.Route("Open Notepad", _memory);
        Assert.Equal("application.open", plan.Intent);
        Assert.Equal("app.open", plan.Steps[0].CapabilityId);
        Assert.Equal("Notepad", plan.Steps[0].Args["name"]);
    }

    [Fact]
    public void Type_routes_to_ui_type()
    {
        var plan = _router.Route("Type Hello Orbit", _memory);
        Assert.Equal("ui.type", plan.Intent);
        Assert.Equal("Hello Orbit", plan.Steps[0].Args["text"]);
    }

    [Fact]
    public void Save_this_to_desktop_uses_working_memory()
    {
        _memory.LastTypedText = "Hello Orbit";
        var plan = _router.Route("Save this to my Desktop as orbit-test.txt", _memory);
        Assert.Equal("filesystem.write", plan.Intent);
        Assert.Contains("orbit-test.txt", plan.Steps[0].Args["path"]);
        Assert.Equal("Hello Orbit", plan.Steps[0].Args["content"]);
        Assert.Contains("Desktop", plan.Steps[0].Args["path"], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Find_routes_to_index_search()
    {
        var plan = _router.Route("Find the PDF about Enterprise Java", _memory);
        Assert.Equal("index.search", plan.Intent);
        Assert.Equal("the PDF about Enterprise Java", plan.Steps[0].Args["query"]);
    }
}

public class IndexRankTests
{
    [Fact]
    public void Exact_name_ranks_highest()
    {
        var exact = Orbit.Core.Index.OrbitIndex.Rank("notepad", "notepad", "c:\\x");
        var fuzzy = Orbit.Core.Index.OrbitIndex.Rank("notepad", "node pad notes", "c:\\x");
        Assert.True(exact > fuzzy);
    }
}

public class PermissionTests
{
    [Fact]
    public void Safe_capabilities_auto_allow()
    {
        var store = new Orbit.Core.Security.PermissionStore(Path.Combine(OrbitPaths.TestRoot, "perm-test.json"));
        var guard = new Orbit.Core.Security.PermissionGuard(store, new Orbit.Core.Security.AutoAllowPrompt());
        var cap = new CapabilityDescriptor
        {
            Id = "app.open",
            Name = "Open",
            Description = "Open",
            Risk = RiskLevel.Safe,
            Permission = "apps.launch"
        };
        Assert.Equal(PermissionDecision.AllowOnce, guard.Evaluate(cap, "open"));
    }

    [Fact]
    public void Destructive_uses_prompt()
    {
        Directory.CreateDirectory(OrbitPaths.TestRoot);
        var store = new Orbit.Core.Security.PermissionStore(Path.Combine(OrbitPaths.TestRoot, "perm-test2.json"));
        var guard = new Orbit.Core.Security.PermissionGuard(store, new Orbit.Core.Security.AutoAllowPrompt { AllowOnce = false });
        var cap = new CapabilityDescriptor
        {
            Id = "filesystem.write",
            Name = "Write",
            Description = "Write",
            Risk = RiskLevel.Destructive,
            Permission = "fs.write"
        };
        Assert.Equal(PermissionDecision.Deny, guard.Evaluate(cap, "write"));
    }
}
