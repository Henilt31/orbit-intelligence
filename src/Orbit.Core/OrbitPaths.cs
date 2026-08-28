namespace Orbit.Core;

public static class OrbitPaths
{
    public const string ProductName = "Orbit Intelligence";
    public const string MutexName = @"Local\OrbitIntelligence.Singleton";
    public const string IpcPipeName = "OrbitIntelligence.Ipc";

    public static string Root
    {
        get
        {
            var overrideRoot = Environment.GetEnvironmentVariable("ORBIT_HOME");
            if (!string.IsNullOrWhiteSpace(overrideRoot))
                return overrideRoot;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "OrbitIntelligence");
        }
    }

    public static string ConfigFile => Path.Combine(Root, "config.json");
    public static string DatabaseFile => Path.Combine(Root, "orbit.db");
    public static string LogsDir => Path.Combine(Root, "logs");
    public static string MemoryDir => Path.Combine(Root, "memory");
    public static string CaptureDir => Path.Combine(Root, "captures");
    public static string AuditLog => Path.Combine(LogsDir, "audit.jsonl");
    public static string ObservabilityLog => Path.Combine(LogsDir, "requests.jsonl");

    public static string TestRoot =>
        Path.Combine(Path.GetTempPath(), "OrbitIntelligenceTest");

    public static void EnsureLayout()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(LogsDir);
        Directory.CreateDirectory(MemoryDir);
        Directory.CreateDirectory(CaptureDir);
        Directory.CreateDirectory(TestRoot);
    }
}
