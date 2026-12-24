namespace EishockeyManager.UmbauModul;

/// <summary>
/// Zielmodul je <c>GameState</c>-Mitglied des Ordners <c>Originalstand</c>: Spalte <c>Ziel</c> der Inventur, darüber die Nachträge in
/// <c>zuordnung.csv</c> (Mitglieder, die erst nach der Inventur entstanden, und begründete Abweichungen).
/// </summary>
internal sealed class Assignment
{
    public const string Folder = "Originalstand";

    private const string Inventory = "docs/analyse/p5-module.csv";
    private const string Additions = "tools/umbau-modul/zuordnung.csv";

    private readonly Dictionary<string, string> _targets = new(StringComparer.Ordinal);

    /// <summary>Zielmodul oder „Rahmen“; null, wenn das Mitglied nirgends steht.</summary>
    public string? TargetOf(string member) => _targets.GetValueOrDefault(member);

    public static Assignment Load(string root, IReadOnlyCollection<string> modules)
    {
        var result = new Assignment();
        var inventory = Rows(root, Inventory, required: true).Where(c => c[0] == Folder && c[2] == "GameState" && !c[3].StartsWith('('));
        foreach (var group in inventory.GroupBy(c => c[3], c => FirstOf(c[^1])))
            result._targets[group.Key] = group.Distinct().Count() == 1 ? group.First()
                : throw new AbortException($"{Inventory}: {group.Key} hat mehrere Ziele.");
        foreach (var row in Rows(root, Additions, required: false))
            result._targets[row[0]] = row.Length == 3 && row[2].Length > 0 ? row[1]
                : throw new AbortException($"{Additions}: „{string.Join(';', row)}“ braucht Mitglied, Ziel und Grund.");
        if (result._targets.FirstOrDefault(t => t.Value != "Rahmen" && !modules.Contains(t.Value)) is { Key: { } unknown } entry)
            throw new AbortException($"Zuordnung von {unknown}: Modul „{entry.Value}“ gibt es nicht.");
        return result;
    }

    /// <summary>„A+B“: Der Hauptteil geht nach A, der Teil nach B ist vorher abgetrennt.</summary>
    private static string FirstOf(string target) => target.Split('+')[0];

    private static IEnumerable<string[]> Rows(string root, string file, bool required)
    {
        var path = Path.Combine(root, file);
        return File.Exists(path) ? File.ReadLines(path).Skip(1).Where(l => l.Length > 0).Select(l => l.Split(';'))
            : required ? throw new AbortException($"{file} fehlt.") : [];
    }
}
