using Orbit.Core;
using Orbit.Core.Security;
using Orbit.Windows;
using Orbit.Windows.Files;

namespace Orbit.Tests;

public class FileAndSliceTests
{
    [Fact]
    public void Writes_only_inside_approved_test_root()
    {
        var path = Path.Combine(OrbitPaths.TestRoot, "unit-write.txt");
        var result = FileHost.Write(path, "hello");
        Assert.True(result.Ok);
        Assert.True(File.Exists(path));
        File.Delete(path);
    }

    [Fact]
    public void Blocks_windows_directory()
    {
        var result = FileHost.Write(@"C:\Windows\orbit-should-not-write.txt", "no");
        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Vertical_slice_opens_notepad_types_and_saves_to_temp()
    {
        OrbitPaths.EnsureLayout();
        using var session = OrbitRuntime.Create(new AutoAllowPrompt());
        var report = await VerticalSlice.RunAsync(session.Orchestrator, toDesktop: false, fileName: "orbit-slice.txt");
        Assert.True(report.Passed, report.Summary);
        Assert.True(File.Exists(report.SavedPath));
        var body = await File.ReadAllTextAsync(report.SavedPath!);
        Assert.Contains("Hello Orbit", body);
    }
}
