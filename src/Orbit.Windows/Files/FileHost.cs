using System.Text;
using Orbit.Core;
using Orbit.Core.Index;

namespace Orbit.Windows.Files;

public static class FileHost
{
    public static readonly string[] DefaultAllowRoots =
    [
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
        OrbitPaths.TestRoot
    ];

    public static FileOpResult Write(string path, string content)
    {
        try
        {
            var full = Path.GetFullPath(path);
            if (!IsAllowed(full))
                return FileOpResult.Fail("That location is not in the approved index.");
            if (IndexIgnore.ShouldSkip(full) && !full.StartsWith(OrbitPaths.TestRoot, StringComparison.OrdinalIgnoreCase))
                return FileOpResult.Fail("That path is blocked.");

            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content ?? "", Encoding.UTF8);
            if (!File.Exists(full))
                return FileOpResult.Fail("Write completed but the file was not found.");
            return new FileOpResult(true, $"Saved {Path.GetFileName(full)}.", full);
        }
        catch (Exception ex)
        {
            return FileOpResult.Fail(ex.Message);
        }
    }

    public static FileOpResult Open(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full) && !Directory.Exists(full))
            return FileOpResult.Fail("File not found.");
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(full) { UseShellExecute = true });
        return new FileOpResult(true, $"Opened {Path.GetFileName(full)}.", full);
    }

    public static bool IsAllowed(string fullPath)
    {
        foreach (var root in DefaultAllowRoots)
        {
            if (string.IsNullOrWhiteSpace(root)) continue;
            var r = Path.GetFullPath(root).TrimEnd('\\') + "\\";
            var p = fullPath.EndsWith("\\") ? fullPath : fullPath;
            if (p.StartsWith(r, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetDirectoryName(p), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}

public readonly record struct FileOpResult(bool Ok, string Message, string Path)
{
    public static FileOpResult Fail(string message) => new(false, message, "");
}
