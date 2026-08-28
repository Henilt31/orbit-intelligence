using System.Diagnostics;
using Orbit.Core;
using Orbit.Core.Security;
using Orbit.Windows;

namespace Orbit.Tests;

public class ClipboardWindowTests
{
    [Fact]
    public async Task Clipboard_write_and_read_roundtrip()
    {
        using var session = OrbitRuntime.Create(new AutoAllowPrompt());
        var write = await session.Orchestrator.HandleAsync(new OrbitRequest { Text = "copy OrbitClipTest" });
        Assert.Null(write.Error);
        var read = await session.Orchestrator.HandleAsync(new OrbitRequest { Text = "read clipboard" });
        Assert.True(read.Observations.Count > 0);
    }

    [Fact]
    public void App_catalog_resolves_notepad()
    {
        Assert.True(Orbit.Windows.AppCatalog.TryResolve("Notepad", out var spec));
        Assert.Equal("notepad.exe", spec.FileName);
    }
}
