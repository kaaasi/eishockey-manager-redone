using EishockeyManager.Core;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Zugriffe der Module des Kerns aufeinander: Für jedes Modulpaar gilt eine Obergrenze, die Zahl darf nur sinken. Wer sie senkt, trägt den
/// neuen Wert ein; wer mehr braucht, gibt dem anderen Modul eine Methode, die mehrere Zugriffe zusammenfasst.
/// </summary>
public sealed class ModulzugriffeTests(ITestOutputHelper output)
{
    private static readonly string[] Modules =
    [
        "Ablauf", "Saison", "Spiel", "Kader", "Transfer", "Finanzen", "Wettbewerbe", "Nationalmannschaft", "Statistik", "Originalstand", "Spielstand", "Zufall",
    ];

    /// <summary>
    /// Obergrenze je Modulpaar: Zugriffe insgesamt (Aufrufe, Lese- und Schreibstellen auf Zustand) / davon Schreibstellen. Eine Schreibstelle,
    /// die zur Methode des Besitzers wird, bleibt ein Zugriff und ist keine Schreibstelle mehr.
    /// </summary>
    private const string Limits = """
        von / nach             Abl     Sai     Spi     Kad     Tra     Fin     Wet     Nat     Sta     Ori     Sps     Zuf
        Ablauf                   -    30/0    20/0    27/2    42/2    62/5    39/2    37/0     5/0    13/0     9/0    22/0
        Saison              252/23       -    17/6    33/3    36/4    17/0    61/3    26/0     7/0     7/0     5/0    40/1
        Spiel                235/5    11/0       -  199/29    12/0    25/3    29/0    65/0     4/0    11/0     7/0    25/0
        Kader               211/17    10/0     8/0       -   114/0     2/0     8/0    25/0       -     5/4    20/0    11/0
        Transfer             330/7    36/0    25/4  322/78       -    29/0    10/0    16/0     1/0    16/1    14/0    49/0
        Finanzen             214/2    10/0     8/0    55/4    36/2       -    29/0       -     3/0     5/0    15/0    26/0
        Wettbewerbe           85/0    45/3    11/0       -       -     2/0       -     8/0       -    16/0     1/0    18/0
        Nationalmannschaft   107/6     9/0    35/4  123/36    38/1     2/1    51/1       -     1/0     9/1    13/0    15/0
        Statistik             60/0    12/0     4/0    26/0    19/0     9/0    27/0     4/0       -     4/0       -       -
        Originalstand       477/31   81/17    17/0 311/105  130/27  228/62  297/29  203/36   72/21       -       -    22/1
        Spielstand            31/3     2/0     7/0    10/0     1/0     2/0     1/0     6/0       -       -       -       -
        Zufall                   -       -       -       -     2/1       -       -       -       -       -       -       -
        """;

    private static readonly Lazy<ModuleAccesses> Accesses = new(() =>
        new(typeof(GameState).Assembly, CoreState.Types, Path.Combine(RepositoryRoot(), "src", "EishockeyManager.Core")));

    /// <summary>
    /// Felder von <see cref="Club"/> und <see cref="Manager"/> schreibt nur der <c>partial</c>-Teil im Ordner ihres Moduls. Inhalt von
    /// Sammlungen zählt hier nicht (Kader, Serien); er steht in den Obergrenzen.
    /// </summary>
    [Fact]
    public void VereinUndManager_SchreibtNurDerBesitzer() =>
        Assert.Empty(Accesses.Value.ForeignStores.Where(s => s.Field.DeclaringType == typeof(Club) || s.Field.DeclaringType == typeof(Manager))
            .Select(s => $"{s.Method.DeclaringType!.Name}.{s.Method.Name} schreibt {s.Field.DeclaringType!.Name}.{s.Field.Name}"));

    [Fact]
    public void ZugriffeJeModulpaar_HoechstensObergrenze()
    {
        var accesses = Accesses.Value;
        foreach (var from in Modules)
            output.WriteLine($"{from}|" + string.Join("|", Modules.Select(to => accesses.Counts.TryGetValue((from, to), out var c) ? $"{c.Calls}/{c.Reads}/{c.Writes}" : "·")));
        Assert.Empty(accesses.Counts.Keys.SelectMany(k => new[] { k.From, k.To }).Except(Modules));
        var rows = Limits.Split('\n').Skip(1).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
        Assert.Equal(Modules, rows.Select(r => r[0]));
        var over = new List<string>();
        foreach (var row in rows)
            foreach (var (to, limit) in Modules.Zip(row.Skip(1)))
            {
                var parts = limit == "-" ? [0, 0] : limit.Split('/').Select(int.Parse).ToArray();
                var count = accesses.Counts.GetValueOrDefault((row[0], to));
                if (count.Total > parts[0] || count.Writes > parts[1])
                    over.Add($"{row[0]} → {to}: {count.Total}/{count.Writes}, erlaubt {parts[0]}/{parts[1]}");
            }
        Assert.True(over.Count == 0, string.Join("\n", over));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory.FullName;
    }
}
