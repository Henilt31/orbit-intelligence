using Orbit.Core;
using Orbit.Core.Index;

namespace Orbit.Windows.Spotlight;

public static class SpotlightCatalog
{
    public static IEnumerable<(string path, string name, string kind)> Collect()
    {
        foreach (var start in StartMenuRoots())
        {
            if (!Directory.Exists(start)) continue;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(start, "*.lnk", SearchOption.AllDirectories); }
            catch { continue; }
            foreach (var file in files)
            {
                if (IndexIgnore.ShouldSkip(file)) continue;
                yield return (file, Path.GetFileNameWithoutExtension(file), "app");
            }
        }

        foreach (var root in Files.FileHost.DefaultAllowRoots)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) continue;
            foreach (var dir in SafeDirs(root))
            {
                if (IndexIgnore.ShouldSkip(dir)) continue;
                yield return (dir, Path.GetFileName(dir), "folder");
            }
            foreach (var file in SafeFiles(root))
            {
                if (IndexIgnore.ShouldSkip(file)) continue;
                yield return (file, Path.GetFileName(file), "file");
            }
        }

        foreach (var name in AppCatalog.Names)
            yield return (name, name, "launcher");
    }

    private static IEnumerable<string> StartMenuRoots()
    {
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs");
    }

    private static IEnumerable<string> SafeDirs(string root)
    {
        try { return Directory.EnumerateDirectories(root); }
        catch { return []; }
    }

    private static IEnumerable<string> SafeFiles(string root)
    {
        try { return Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly); }
        catch { return []; }
    }
}
