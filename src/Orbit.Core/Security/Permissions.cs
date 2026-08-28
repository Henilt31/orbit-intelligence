using System.Text.Json;

namespace Orbit.Core.Security;

public sealed class PermissionStore
{
    private readonly string _path;
    private readonly object _gate = new();
    private Dictionary<string, PermissionDecision> _always = new(StringComparer.OrdinalIgnoreCase);

    public PermissionStore(string? path = null)
    {
        _path = path ?? Path.Combine(OrbitPaths.Root, "permissions.json");
        Load();
    }

    public PermissionDecision? GetAlways(string permissionKey)
    {
        lock (_gate)
            return _always.TryGetValue(permissionKey, out var d) ? d : null;
    }

    public void SetAlways(string permissionKey, PermissionDecision decision)
    {
        lock (_gate)
        {
            if (decision is PermissionDecision.AlwaysAllow or PermissionDecision.Deny)
                _always[permissionKey] = decision;
            else
                _always.Remove(permissionKey);
            Save();
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            var json = File.ReadAllText(_path);
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (data is null) return;
            foreach (var kv in data)
            {
                if (Enum.TryParse<PermissionDecision>(kv.Value, out var d))
                    _always[kv.Key] = d;
            }
        }
        catch { }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var data = _always.ToDictionary(k => k.Key, v => v.Value.ToString());
            File.WriteAllText(_path, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}

public sealed class PermissionRequest
{
    public required string PermissionKey { get; init; }
    public required RiskLevel Risk { get; init; }
    public required string Summary { get; init; }
}

public interface IPermissionPrompt
{
    PermissionDecision Ask(PermissionRequest request);
}

public sealed class AutoAllowPrompt : IPermissionPrompt
{
    public bool AllowOnce { get; init; } = true;

    public PermissionDecision Ask(PermissionRequest request)
    {
        if (request.Risk == RiskLevel.Critical)
            return PermissionDecision.Cancel;
        return AllowOnce ? PermissionDecision.AllowOnce : PermissionDecision.Deny;
    }
}

public sealed class PermissionGuard
{
    private readonly PermissionStore _store;
    private readonly IPermissionPrompt _prompt;
    private readonly HashSet<string> _sessionAllow = new(StringComparer.OrdinalIgnoreCase);

    public PermissionGuard(PermissionStore store, IPermissionPrompt prompt)
    {
        _store = store;
        _prompt = prompt;
    }

    public PermissionDecision Evaluate(CapabilityDescriptor capability, string summary, RiskLevel? overrideRisk = null)
    {
        var risk = overrideRisk ?? capability.Risk;
        var key = capability.Permission;

        if (risk == RiskLevel.Safe)
            return PermissionDecision.AllowOnce;

        var always = _store.GetAlways(key);
        if (always is PermissionDecision.AlwaysAllow or PermissionDecision.Deny)
            return always.Value;

        if (_sessionAllow.Contains(key) && risk < RiskLevel.Critical)
            return PermissionDecision.AllowOnce;

        var decision = _prompt.Ask(new PermissionRequest
        {
            PermissionKey = key,
            Risk = risk,
            Summary = summary
        });

        if (decision == PermissionDecision.AlwaysAllow)
        {
            _store.SetAlways(key, PermissionDecision.AlwaysAllow);
            _sessionAllow.Add(key);
        }
        else if (decision == PermissionDecision.AllowOnce)
        {
            _sessionAllow.Add(key);
        }
        else if (decision == PermissionDecision.Deny)
        {
            _store.SetAlways(key, PermissionDecision.Deny);
        }

        return decision;
    }
}

public static class AuditLog
{
    public static void Write(string requestId, string action, string capabilityId, bool ok, string? error = null)
    {
        try
        {
            OrbitPaths.EnsureLayout();
            var line = JsonSerializer.Serialize(new
            {
                ts = DateTimeOffset.Now,
                requestId,
                action,
                capabilityId,
                ok,
                error
            });
            File.AppendAllText(OrbitPaths.AuditLog, line + Environment.NewLine);
        }
        catch { }
    }
}
