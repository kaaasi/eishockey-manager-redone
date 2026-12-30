using System.Reflection;
using System.Runtime.Loader;

namespace EishockeyManager.UmbauNachweis;

/// <summary>Liest das Spielstandschema aus der gebauten Assembly eines Stands, in der <c>SaveGame</c> steht (eigener Prozess je Stand).</summary>
internal static class SchemaReader
{
    public static IEnumerable<string> Read(string dll)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(dll))!;
        var context = new AssemblyLoadContext("stand");
        context.Resolving += (c, name) =>
        {
            var path = Path.Combine(folder, name.Name + ".dll");
            return File.Exists(path) ? c.LoadFromAssemblyPath(path) : null;
        };
        var type = context.LoadFromAssemblyPath(Path.GetFullPath(dll)).GetType("EishockeyManager.Core.SaveGame", throwOnError: true)!;
        const BindingFlags all = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var version = type.GetField("SchemaVersion", all)?.GetValue(null) ?? type.GetProperty("SchemaVersion", all)?.GetValue(null)
            ?? throw new InvalidOperationException("SaveGame.SchemaVersion nicht gefunden.");
        var description = type.GetMethod("SchemaDescription", all, [])
            ?? throw new InvalidOperationException("SaveGame.SchemaDescription() nicht gefunden.");
        var lines = ((IEnumerable<string>)description.Invoke(null, null)!).ToList();
        if (lines.Count == 0)
            throw new InvalidOperationException("Schema ist leer.");
        return lines.Prepend($"SchemaVersion {version}");
    }
}
