namespace Orbit.Core.Index;

public sealed class SearchResultGroup
{
    public required string Title { get; init; }
    public List<SpotlightHit> Items { get; init; } = [];
}

public sealed partial class OrbitIndex
{
    public IReadOnlyList<SpotlightHit> GetSuggestions(int limit = 10)
    {
        if (_db is null) Initialize();
        var hits = new List<SpotlightHit>();
        using var cmd = _db!.CreateCommand();
        cmd.CommandText =
            "SELECT path, name, kind FROM files WHERE kind IN ('launcher','app') ORDER BY name LIMIT $n;";
        cmd.Parameters.AddWithValue("$n", limit * 3);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var path = reader.GetString(0);
            var name = reader.GetString(1);
            var kind = reader.GetString(2);
            hits.Add(new SpotlightHit { Title = name, Path = path, Kind = kind, Score = 1 });
        }
        var launchers = hits.Where(h => h.Kind is "launcher" or "app").Take(limit).ToList();
        if (launchers.Count >= limit) return launchers;
        foreach (var h in hits.Where(h => h.Kind != "launcher" && h.Kind != "app").Take(limit - launchers.Count))
            launchers.Add(h);
        return launchers;
    }

    public IReadOnlyList<SearchResultGroup> SearchGrouped(string query, int perSection = 6)
    {
        var hits = Search(query, perSection * 4);
        if (hits.Count == 0) return [];

        var groups = new List<SearchResultGroup>();
        var folders = hits.Where(h => h.Kind == "folder" || Directory.Exists(h.Path)).Take(perSection).ToList();
        var apps = hits.Where(h => h.Kind is "launcher" or "app").Take(perSection).ToList();
        var docs = hits.Where(h => h.Kind == "file" && File.Exists(h.Path)).Take(perSection).ToList();
        var shortcuts = hits.Where(h => h.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)).Take(perSection).ToList();

        if (folders.Count > 0) groups.Add(new SearchResultGroup { Title = "Folders", Items = folders });
        if (shortcuts.Count > 0) groups.Add(new SearchResultGroup { Title = "Applications", Items = shortcuts });
        if (apps.Count > 0) groups.Add(new SearchResultGroup { Title = "Suggestions", Items = apps });
        if (docs.Count > 0) groups.Add(new SearchResultGroup { Title = "Documents", Items = docs });

        if (groups.Count == 0)
            groups.Add(new SearchResultGroup { Title = "Results", Items = hits.Take(perSection).ToList() });

        return groups;
    }

    public static string ExtractSearchQuery(string natural)
    {
        var t = natural.Trim();
        var patterns = new[]
        {
            @"^(show|find|search|look for|open)\s+(the\s+)?(?<q>.+)$",
            @"^(show|find)\s+(me\s+)?(?<q>files?.*)$",
            @"^which\s+(?<q>.+)$"
        };
        foreach (var p in patterns)
        {
            var m = System.Text.RegularExpressions.Regex.Match(t, p, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups["q"].Value.Trim();
        }
        return t;
    }
}
