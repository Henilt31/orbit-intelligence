using System.Text.Json;
using Orbit.Core.Capabilities;
using Orbit.Core.Intelligence;
using Orbit.Core.Memory;
using Orbit.Core.Security;

namespace Orbit.Core.Orchestrator;

public sealed class OrbitOrchestrator
{
    private readonly CapabilityRegistry _registry;
    private readonly DeterministicIntentRouter _router = new();
    private readonly OrbitModelRouter _modelRouter = new();
    private readonly IOrbitModelRuntime _runtime;
    private readonly PermissionGuard _permissions;
    private readonly CancellationTokenSource _run = new();

    public WorkingMemory Working { get; }
    public ConversationMemory Conversation { get; } = new();
    public LongTermMemory LongTerm { get; }
    public bool PrivacyMode { get; set; }

    public OrbitOrchestrator(
        CapabilityRegistry registry,
        PermissionGuard permissions,
        IOrbitModelRuntime? runtime = null,
        LongTermMemory? longTerm = null,
        WorkingMemory? working = null)
    {
        _registry = registry;
        _permissions = permissions;
        _runtime = runtime ?? new DeterministicModelRuntime();
        LongTerm = longTerm ?? new LongTermMemory();
        Working = working ?? new WorkingMemory();
    }

    public CancellationToken RunToken => _run.Token;

    public void Cancel()
    {
        try { _run.Cancel(); } catch { }
    }

    public async Task<OrbitResponse> HandleAsync(OrbitRequest request, CancellationToken cancellationToken = default)
    {
        var started = DateTime.UtcNow;
        var id = request.RequestId ?? Guid.NewGuid().ToString("N")[..12];
        var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _run.Token);

        try
        {
            var normalized = DeterministicIntentRouter.Normalize(request.Text);
            Conversation.Add("user", normalized);

            var plan = _router.Route(normalized, Working);
            plan = ApplyPronouns(plan);

            if (plan.Intent == "system.cancel")
            {
                Cancel();
                return Finish(id, started, plan, AssistantState.Idle, "Cancelled.", []);
            }

            if (plan.Intent.StartsWith("conversation.", StringComparison.Ordinal))
            {
                if (plan.Intent == "conversation.fallback")
                {
                    var know = await OrbitKnowledge.AskAsync(normalized, linked.Token).ConfigureAwait(false);
                    if (know is not null)
                    {
                        Conversation.Add("orbit", know.Text, "knowledge.query");
                        return Finish(id, started, new IntentPlan { Intent = "knowledge.query" },
                            AssistantState.Responding, know.Text, [],
                            imageUrl: know.ImageUrl, source: know.Source, detailUrl: know.DetailUrl);
                    }
                }

                var text = plan.SpokenPreview;
                Conversation.Add("orbit", text, plan.Intent);
                return Finish(id, started, plan, AssistantState.Responding, text, []);
            }

            if (plan.Steps.Count == 0)
                return Finish(id, started, plan, AssistantState.Error, "I could not plan that action.", []);

            var observations = new List<ExecutionObservation>();
            foreach (var step in plan.Steps)
            {
                var cap = _registry.Get(step.CapabilityId);
                if (cap is null)
                {
                    observations.Add(new ExecutionObservation
                    {
                        CapabilityId = step.CapabilityId,
                        Ok = false,
                        Message = "Capability is not registered."
                    });
                    continue;
                }

                var summary = $"{cap.Descriptor.Name}: {plan.SpokenPreview}";
                var decision = _permissions.Evaluate(cap.Descriptor, summary);
                if (decision is PermissionDecision.Deny or PermissionDecision.Cancel)
                {
                    var msg = decision == PermissionDecision.Cancel ? "Cancelled." : "Permission denied.";
                    AuditLog.Write(id, "deny", cap.Descriptor.Id, false, msg);
                    return Finish(id, started, plan, AssistantState.Error, msg, observations, error: msg);
                }

                var execStarted = DateTime.UtcNow;
                ExecutionObservation obs;
                try
                {
                    obs = await cap.Executor(step.Args, linked.Token).ConfigureAwait(false);
                    obs = new ExecutionObservation
                    {
                        CapabilityId = obs.CapabilityId,
                        Ok = obs.Ok,
                        Message = obs.Message,
                        Data = obs.Data,
                        Latency = DateTime.UtcNow - execStarted
                    };
                }
                catch (OperationCanceledException)
                {
                    obs = new ExecutionObservation
                    {
                        CapabilityId = cap.Descriptor.Id,
                        Ok = false,
                        Message = "Cancelled.",
                        Latency = DateTime.UtcNow - execStarted
                    };
                }
                catch (Exception ex)
                {
                    obs = new ExecutionObservation
                    {
                        CapabilityId = cap.Descriptor.Id,
                        Ok = false,
                        Message = ex.Message,
                        Latency = DateTime.UtcNow - execStarted
                    };
                }

                observations.Add(obs);
                AuditLog.Write(id, "execute", cap.Descriptor.Id, obs.Ok, obs.Ok ? null : obs.Message);
                Absorb(obs);

                if (!obs.Ok)
                {
                    var fail = obs.Message;
                    Conversation.Add("orbit", fail, plan.Intent);
                    return Finish(id, started, plan, AssistantState.Error, fail, observations, error: fail);
                }
            }

            var reply = observations.LastOrDefault()?.Message ?? plan.SpokenPreview;
            string? imageUrl = null;
            string? source = null;
            string? detailUrl = null;
            foreach (var o in observations)
            {
                if (o.Data.TryGetValue("image", out var img)) imageUrl = img;
                if (o.Data.TryGetValue("source", out var src)) source = src;
                if (o.Data.TryGetValue("detailUrl", out var du)) detailUrl = du;
            }
            Conversation.Add("orbit", reply, plan.Intent);
            return Finish(id, started, plan, AssistantState.Success, reply, observations,
                imageUrl: imageUrl, source: source, detailUrl: detailUrl);
        }
        catch (Exception ex)
        {
            return Finish(id, started, new IntentPlan { Intent = "error" }, AssistantState.Error, "Something went wrong.", [], error: ex.Message);
        }
        finally
        {
            linked.Dispose();
        }
    }

    private IntentPlan ApplyPronouns(IntentPlan plan)
    {
        foreach (var step in plan.Steps)
        {
            if (step.CapabilityId == "filesystem.write"
                && !step.Args.ContainsKey("content")
                && Working.ResolveThis() is { } body)
            {
                step.Args["content"] = body;
            }

            if (step.CapabilityId is "app.close" or "app.focus"
                && step.Args.TryGetValue("name", out var name)
                && name.Equals("it", StringComparison.OrdinalIgnoreCase)
                && Working.LastOpenedApp is { } last)
            {
                step.Args["name"] = last;
            }
        }
        return plan;
    }

    private void Absorb(ExecutionObservation obs)
    {
        if (obs.Data.TryGetValue("app", out var app))
            Working.LastOpenedApp = app;
        if (obs.Data.TryGetValue("pid", out var pid) && int.TryParse(pid, out var n))
            Working.LastOpenedPid = n;
        if (obs.Data.TryGetValue("title", out var title))
            Working.LastWindowTitle = title;
        if (obs.Data.TryGetValue("typed", out var typed))
            Working.LastTypedText = typed;
        if (obs.Data.TryGetValue("document", out var doc))
            Working.LastDocumentText = doc;
        if (obs.Data.TryGetValue("path", out var path))
            Working.LastSavedPath = path;
    }

    private OrbitResponse Finish(
        string id,
        DateTime started,
        IntentPlan plan,
        AssistantState state,
        string text,
        List<ExecutionObservation> observations,
        string? error = null,
        string? imageUrl = null,
        string? source = null,
        string? detailUrl = null)
    {
        foreach (var o in observations)
        {
            if (imageUrl is null && o.Data.TryGetValue("image", out var img)) imageUrl = img;
            if (source is null && o.Data.TryGetValue("source", out var src)) source = src;
            if (detailUrl is null && o.Data.TryGetValue("detailUrl", out var du)) detailUrl = du;
        }

        var response = new OrbitResponse
        {
            RequestId = id,
            State = state,
            Text = text,
            Intent = plan.Intent,
            Capabilities = plan.Steps.Select(s => s.CapabilityId).ToList(),
            Observations = observations,
            NeedsConfirmation = plan.NeedsConfirmation,
            PendingPlan = plan.NeedsConfirmation ? plan : null,
            TotalLatency = DateTime.UtcNow - started,
            Error = error,
            ImageUrl = imageUrl,
            Source = source,
            DetailUrl = detailUrl
        };
        WriteTrace(response, error);
        return response;
    }

    private void WriteTrace(OrbitResponse response, string? error)
    {
        try
        {
            OrbitPaths.EnsureLayout();
            var trace = new RequestTrace
            {
                RequestId = response.RequestId,
                Timestamp = DateTimeOffset.Now,
                InputType = "text",
                Intent = response.Intent,
                Capabilities = response.Capabilities,
                Status = response.State.ToString(),
                LatencyMs = (long)response.TotalLatency.TotalMilliseconds,
                Error = error
            };
            var json = JsonSerializer.Serialize(trace);
            File.AppendAllText(OrbitPaths.ObservabilityLog, json + Environment.NewLine);
        }
        catch { }
    }
}
