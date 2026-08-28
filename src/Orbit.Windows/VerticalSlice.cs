using Orbit.Core.Orchestrator;

namespace Orbit.Windows;

public sealed class SliceStepResult
{
    public required string Input { get; init; }
    public required string Intent { get; init; }
    public required bool Ok { get; init; }
    public required string Output { get; init; }
}

public sealed class SliceReport
{
    public List<SliceStepResult> Steps { get; } = [];
    public bool Passed { get; set; }
    public string Summary { get; set; } = "";
    public string? SavedPath { get; set; }
}

public static class VerticalSlice
{
    public static async Task<SliceReport> RunAsync(OrbitOrchestrator orch, bool toDesktop, string fileName)
    {
        var report = new SliceReport();

        async Task Step(string input)
        {
            var response = await orch.HandleAsync(new Orbit.Core.OrbitRequest
            {
                Text = input,
                AutoAllowOnce = true,
                AutoConfirmSafe = true
            }).ConfigureAwait(false);
            var ok = response.Error is null && response.State != Orbit.Core.AssistantState.Error;
            report.Steps.Add(new SliceStepResult
            {
                Input = input,
                Intent = response.Intent,
                Ok = ok,
                Output = response.Text
            });
        }

        await Step("Open Notepad");
        await Task.Delay(700);
        await Step("Type Hello Orbit");
        await Task.Delay(500);
        var save = toDesktop
            ? $"Save this to my Desktop as {fileName}"
            : $"Save this to temp as {fileName}";
        await Step(save);

        report.SavedPath = orch.Working.LastSavedPath;
        var fileOk = !string.IsNullOrWhiteSpace(report.SavedPath) && File.Exists(report.SavedPath);
        var contentOk = false;
        if (fileOk)
        {
            var body = await File.ReadAllTextAsync(report.SavedPath!);
            contentOk = body.Contains("Hello Orbit", StringComparison.Ordinal);
        }

        report.Passed = report.Steps.Count == 3 && report.Steps.All(s => s.Ok) && fileOk && contentOk;
        report.Summary = report.Passed
            ? $"Vertical slice passed. File: {report.SavedPath}"
            : $"Vertical slice failed. File exists={fileOk}, content={contentOk}. Last: {report.Steps.LastOrDefault()?.Output}";
        return report;
    }
}
