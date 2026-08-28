using Microsoft.Data.Sqlite;

namespace Orbit.Core.Index;

public sealed class SpotlightHit
{
    public required string Title { get; init; }
    public required string Path { get; init; }
    public required string Kind { get; init; }
    public double Score { get; init; }
}

public sealed partial class OrbitIndex : IDisposable
{
    private readonly string _dbPath;
    private SqliteConnection? _db;

    public OrbitIndex(string? dbPath = null)
    {
        _dbPath = dbPath ?? OrbitPaths.DatabaseFile;
    }

    public void Initialize()
    {
        OrbitPaths.EnsureLayout();
        _db = new SqliteConnection($"Data Source={_dbPath}");
        _db.Open();
        using var cmd = _db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS files (
              path TEXT PRIMARY KEY,
              name TEXT NOT NULL,
              kind TEXT NOT NULL,
              updated INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_files_name ON files(name);
            """;
        cmd.ExecuteNonQuery();
    }

    public int Rebuild(IEnumerable<(string path, string name, string kind)> items)
    {
        if (_db is null) Initialize();
        using var tx = _db!.BeginTransaction();
        using (var clear = _db.CreateCommand())
        {
            clear.CommandText = "DELETE FROM files;";
            clear.ExecuteNonQuery();
        }
        var n = 0;
        foreach (var item in items)
        {
            using var ins = _db.CreateCommand();
            ins.CommandText = "INSERT OR REPLACE INTO files(path, name, kind, updated) VALUES ($p, $n, $k, $u);";
            ins.Parameters.AddWithValue("$p", item.path);
            ins.Parameters.AddWithValue("$n", item.name);
            ins.Parameters.AddWithValue("$k", item.kind);
            ins.Parameters.AddWithValue("$u", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            ins.ExecuteNonQuery();
            n++;
        }
        tx.Commit();
        return n;
    }

    public IReadOnlyList<SpotlightHit> Search(string query, int limit = 12)
    {
        if (_db is null) Initialize();
        var q = (query ?? "").Trim();
        if (q.Length == 0) return [];

        using var cmd = _db!.CreateCommand();
        cmd.CommandText = "SELECT path, name, kind FROM files LIMIT 4000;";
        var hits = new List<SpotlightHit>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var path = reader.GetString(0);
            var name = reader.GetString(1);
            var kind = reader.GetString(2);
            var score = Rank(q, name, path);
            if (score <= 0) continue;
            hits.Add(new SpotlightHit { Title = name, Path = path, Kind = kind, Score = score });
        }
        return hits.OrderByDescending(h => h.Score).ThenBy(h => h.Title).Take(limit).ToList();
    }

    public static double Rank(string query, string name, string path)
    {
        var q = query.Trim();
        if (q.Length == 0) return 0;
        if (name.Equals(q, StringComparison.OrdinalIgnoreCase)) return 100;
        if (name.StartsWith(q, StringComparison.OrdinalIgnoreCase)) return 80;
        if (name.Contains(q, StringComparison.OrdinalIgnoreCase)) return 60;
        if (path.Contains(q, StringComparison.OrdinalIgnoreCase)) return 30;
        // fuzzy: all characters in order
        var ni = 0;
        var nl = name.ToLowerInvariant();
        var ql = q.ToLowerInvariant();
        foreach (var c in ql)
        {
            ni = nl.IndexOf(c, ni);
            if (ni < 0) return 0;
            ni++;
        }
        return 12;
    }

    public void Dispose() => _db?.Dispose();
}

public static class IndexIgnore
{
    public static readonly string[] DirectoryNames =
    [
        "Windows", "Program Files", "Program Files (x86)", "AppData",
        ".git", "node_modules", "target", "build", "dist",
        "credentials", "keys"
    ];

    public static bool ShouldSkip(string path)
    {
        var p = path.Replace('/', '\\');
        foreach (var d in DirectoryNames)
        {
            if (p.Contains($"\\{d}\\", StringComparison.OrdinalIgnoreCase)
                || p.EndsWith($"\\{d}", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        var name = Path.GetFileName(path);
        if (name.Contains("password", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.EndsWith(".pem", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.Equals(".env", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
