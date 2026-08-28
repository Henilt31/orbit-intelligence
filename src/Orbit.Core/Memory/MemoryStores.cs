namespace Orbit.Core.Memory;

public sealed class WorkingMemory
{
    public string? LastOpenedApp { get; set; }
    public int? LastOpenedPid { get; set; }
    public string? LastWindowTitle { get; set; }
    public string? LastTypedText { get; set; }
    public string? LastDocumentText { get; set; }
    public string? LastSavedPath { get; set; }
    public string? LastSearchQuery { get; set; }
    public string? ActiveProjectHint { get; set; }

    public string? ResolveThis()
        => LastDocumentText ?? LastTypedText;

    public void Clear()
    {
        LastOpenedApp = null;
        LastOpenedPid = null;
        LastWindowTitle = null;
        LastTypedText = null;
        LastDocumentText = null;
        LastSavedPath = null;
        LastSearchQuery = null;
        ActiveProjectHint = null;
    }
}

public sealed class ConversationTurn
{
    public required string Role { get; init; }
    public required string Text { get; init; }
    public DateTimeOffset At { get; init; } = DateTimeOffset.Now;
    public string? Intent { get; init; }
}

public sealed class ConversationMemory
{
    private readonly List<ConversationTurn> _turns = [];
    private const int MaxTurns = 40;

    public IReadOnlyList<ConversationTurn> Turns => _turns;

    public void Add(string role, string text, string? intent = null)
    {
        _turns.Add(new ConversationTurn { Role = role, Text = text, Intent = intent });
        if (_turns.Count > MaxTurns)
            _turns.RemoveRange(0, _turns.Count - MaxTurns);
    }

    public IEnumerable<ConversationTurn> Recent(int n = 8)
        => _turns.Count <= n ? _turns : _turns.Skip(_turns.Count - n);
}

public sealed class LongTermMemory
{
    private readonly string _file;
    private readonly List<string> _facts = [];
    public bool Enabled { get; set; } = true;

    public LongTermMemory(string? file = null)
    {
        _file = file ?? Path.Combine(OrbitPaths.MemoryDir, "long-term.txt");
        Load();
    }

    public IReadOnlyList<string> Facts => _facts;

    public void Add(string fact)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(fact)) return;
        _facts.Add(fact.Trim());
        Persist();
    }

    public void RemoveAt(int index)
    {
        if (index < 0 || index >= _facts.Count) return;
        _facts.RemoveAt(index);
        Persist();
    }

    public void Clear()
    {
        _facts.Clear();
        Persist();
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_file))
                _facts.AddRange(File.ReadAllLines(_file).Where(l => !string.IsNullOrWhiteSpace(l)));
        }
        catch { /* never fail the shell */ }
    }

    private void Persist()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllLines(_file, _facts);
        }
        catch { }
    }
}
