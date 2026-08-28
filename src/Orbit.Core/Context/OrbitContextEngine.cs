namespace Orbit.Core.Context;

public sealed class WindowSnapshot
{
    public string Title { get; init; } = "";
    public string ProcessName { get; init; } = "";
    public int Pid { get; init; }
    public nint Handle { get; init; }
}

public interface IContextSource
{
    WindowSnapshot? GetActiveWindow();
}

public sealed class OrbitContextEngine
{
    private readonly IContextSource _source;
    public ContextScope Scope { get; set; } = ContextScope.Session;

    public OrbitContextEngine(IContextSource source)
    {
        _source = source;
    }

    public WindowSnapshot? ActiveWindow()
    {
        if (Scope == ContextScope.None) return null;
        return _source.GetActiveWindow();
    }
}
