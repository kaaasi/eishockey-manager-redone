using System.Security.Cryptography;
using System.Text;

namespace EishockeyManager.UmbauNachweis;

/// <summary>Vergleicht zwei Abbilder und gibt jeden Unterschied aus; Konstruktoren je Feld-Anfangswert einzeln.</summary>
internal static class Comparison
{
    private const int DetailLimit = 200;

    /// <param name="basePaths">Eine Assembly oder, beim Spielkern, alle seine Assemblies; sie gelten als eine.</param>
    public static int Run(string name, IReadOnlyList<string> basePaths, IReadOnlyList<string> headPaths, IReadOnlySet<string> core, string? reasonsPath)
    {
        var a = new GroupImage(basePaths, core);
        var b = new GroupImage(headPaths, core);
        var reasons = ReadReasons(reasonsPath);
        var differences = new List<string>();
        var accepted = new List<string>();

        foreach (var key in a.Members.Keys.Union(b.Members.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            if (!b.Members.TryGetValue(key, out var head))
                differences.Add($"FEHLT IM HEAD  {key}");
            else if (!a.Members.TryGetValue(key, out var old))
                differences.Add($"NEU IM HEAD    {key}");
            else
            {
                if (old.Text != head.Text)
                    differences.Add($"ANDERS         {key}\n{FirstDifference(old.Text, head.Text)}");
                Initializers(key, old.Initializers ?? [], head.Initializers ?? [], reasons, differences, accepted);
            }
        }
        foreach (var key in reasons.Where(r => !r.Value.Used).Select(r => r.Key))
            differences.Add($"BEGRÜNDUNG OHNE ANLASS  {key} (kein reiner Reihenfolgeunterschied mit diesem Abdruck in dieser Assembly)");

        Console.WriteLine($"{name}: Typen {a.TypeCount}/{b.TypeCount}, Methoden {a.MethodCount}/{b.MethodCount}, Felder {a.FieldCount}/{b.FieldCount}, " +
                          $"IL-Rümpfe {a.BodyCount}/{b.BodyCount}, Vergleichseinträge {a.Members.Count}/{b.Members.Count}");
        foreach (var line in accepted)
            Console.WriteLine(line);
        foreach (var line in differences.Take(DetailLimit))
            Console.WriteLine(line);
        if (differences.Count > DetailLimit)
            Console.WriteLine($"… und {differences.Count - DetailLimit} weitere");
        Console.WriteLine($"{name}: {differences.Count} Unterschiede{(accepted.Count > 0 ? $", {accepted.Count} Reihenfolgen begründet hingenommen" : "")}");
        return differences.Count == 0 ? 0 : 1;
    }

    /// <summary>
    /// Anfangswerte eines Konstruktors: fehlende, neue und geänderte je Feld; bei gleichen Werten in anderer Reihenfolge die umgestellten
    /// Felder samt gemeinsam berührter statischer Felder. Nur diese reine Reihenfolge lässt sich begründet hinnehmen.
    /// </summary>
    private static void Initializers(string key, IReadOnlyList<Initializer> a, IReadOnlyList<Initializer> b, Dictionary<string, Reason> reasons,
        List<string> differences, List<string> accepted)
    {
        if (a.Count == b.Count && a.Zip(b).All(p => p.First.Field == p.Second.Field && p.First.Text == p.Second.Text))
            return;
        var before = a.GroupBy(i => i.Field).ToDictionary(g => g.Key, g => string.Join("\n", g.Select(i => i.Text)));
        var after = b.GroupBy(i => i.Field).ToDictionary(g => g.Key, g => string.Join("\n", g.Select(i => i.Text)));
        var values = 0;
        foreach (var field in before.Keys.Union(after.Keys).Order(StringComparer.Ordinal))
        {
            var text = !after.TryGetValue(field, out var y) ? "fehlt im Head" : !before.TryGetValue(field, out var x) ? "neu im Head"
                : x != y ? $"anders\n{FirstDifference(x, y)}" : null;
            if (text is null)
                continue;
            values++;
            differences.Add($"ANFANGSWERT    {key}, Feld {field}: {text}");
        }
        if (values > 0)
            return;

        // Gleiche Anfangswerte, andere Reihenfolge: jedes vertauschte Paar prüfen.
        var position = b.Select((x, i) => (x.Field, i)).GroupBy(x => x.Field).ToDictionary(g => g.Key, g => g.First().i);
        var owner = key["Methode ".Length..key.IndexOf("::", StringComparison.Ordinal)];
        var moved = new SortedSet<string>(StringComparer.Ordinal);
        var linked = new SortedSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < a.Count; i++)
        {
            for (var j = i + 1; j < a.Count; j++)
            {
                if (position[a[i].Field] < position[a[j].Field])
                    continue;
                moved.Add(a[i].Field);
                moved.Add(a[j].Field);
                string first = $"{owner}::{a[i].Field}", second = $"{owner}::{a[j].Field}";
                if (a[j].Reads.Contains(first))
                    linked.Add($"{a[j].Field} benutzt {a[i].Field}");
                if (a[i].Reads.Contains(second))
                    linked.Add($"{a[i].Field} benutzt {a[j].Field}");
                foreach (var shared in a[i].Reads.Intersect(a[j].Reads))
                    linked.Add($"{a[i].Field} und {a[j].Field} benutzen {shared}");
            }
        }
        var detail = $"{moved.Count} Felder umgestellt: {string.Join(", ", moved)}\n    " + (linked.Count == 0
            ? "keine gemeinsamen statischen Felder gefunden (Anhaltspunkt; statische Konstruktoren anderer Typen sind mitverfolgt, virtuelle Aufrufe und Wirkungen außerhalb der Assembly nicht verfolgt)"
            : "VERBUNDEN: " + string.Join("; ", linked.Take(20)) + (linked.Count > 20 ? $"; … {linked.Count - 20} weitere" : ""));
        key += $" #{Fingerprint(a, b)}";
        if (reasons.TryGetValue(key, out var reason))
        {
            reason.Used = true;
            accepted.Add($"REIHENFOLGE begründet  {key}\t{detail}\n    Begründung: {reason.Text}");
        }
        else
            differences.Add($"REIHENFOLGE    {key}\t{detail}");
    }

    /// <summary>
    /// Abdruck beider Folgen mit Inhalt und benutzten statischen Feldern. Er gehört zum Schlüssel: Eine Begründung gilt nur für genau die
    /// Umstellung, für die sie geschrieben ist.
    /// </summary>
    private static string Fingerprint(IReadOnlyList<Initializer> a, IReadOnlyList<Initializer> b)
    {
        static string Describe(IReadOnlyList<Initializer> list) =>
            string.Join("\0", list.Select(i => $"{i.Field}\n{i.Text}\n{string.Join(",", i.Reads.Order(StringComparer.Ordinal))}"));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(Describe(a) + "\0\0" + Describe(b)));
        return Convert.ToHexString(hash.AsSpan(0, 8)).ToLowerInvariant();
    }

    private sealed class Reason(string text)
    {
        public string Text { get; } = text;
        public bool Used { get; set; }
    }

    /// <summary>Zeilen „Schlüssel⇥Begründung“ (Schlüssel wie ausgegeben, von <c>Methode</c> samt Abdruck bis vor dem Tabulator); # = Kommentar.</summary>
    private static Dictionary<string, Reason> ReadReasons(string? path)
    {
        var result = new Dictionary<string, Reason>(StringComparer.Ordinal);
        foreach (var line in path is null ? [] : File.ReadAllLines(path))
        {
            if (line.Length == 0 || line[0] == '#')
                continue;
            var parts = line.Split('\t', 2);
            if (parts.Length < 2 || parts[1].Trim().Length == 0)
                throw new FormatException($"Begründung fehlt: {line}");
            result.Add(parts[0].Trim(), new Reason(parts[1].Trim()));
        }
        return result;
    }

    private static string FirstDifference(string a, string b)
    {
        string[] x = a.Split('\n'), y = b.Split('\n');
        var i = 0;
        while (i < x.Length && i < y.Length && x[i] == y[i])
            i++;
        return $"    Base: {(i < x.Length ? x[i] : "(Ende)")}\n    Head: {(i < y.Length ? y[i] : "(Ende)")}";
    }
}
