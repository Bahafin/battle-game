using System;
using System.IO;
using BattleGame.Core.Rules;

/// <summary>
/// --manual [path]: writes the manual's rule tables (RulesReference.ToJson) to docs/design/manual-tables.json,
/// or to the given path. Run it after changing a rule; RulesReferenceTests fail while the file is stale.
/// </summary>
static class ManualTables
{
    public static int Write(string path)
    {
        if (path == null || path.StartsWith("--", StringComparison.Ordinal)) path = DefaultPath();
        File.WriteAllText(path, RulesReference.ToJson());
        Console.WriteLine("Wrote " + path);
        return 0;
    }

    static string DefaultPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Assets")) && Directory.Exists(Path.Combine(dir.FullName, "docs", "design")))
                return Path.Combine(dir.FullName, "docs", "design", "manual-tables.json");
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not find docs/design; pass --manual <path>");
    }
}
