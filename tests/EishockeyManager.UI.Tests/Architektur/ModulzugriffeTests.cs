using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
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
        Ablauf                   -    28/0    19/0    28/1    42/2    62/4    38/2    34/0     5/0    13/0     9/0    22/0
        Saison              247/23       -     8/0    33/0    36/4    16/0    63/3    25/0     7/0     8/0     5/0    38/1
        Spiel                232/5    12/0       -   173/0     9/0    25/3    29/0    57/0     4/0    14/0     8/0    25/0
        Kader               220/15    11/0     9/0       -   103/0       -     8/0    26/0       -     4/0    19/0    11/0
        Transfer             317/3    37/0    25/4   267/0       -    23/0    10/0    18/0     1/0    11/1    14/0    49/0
        Finanzen             209/2    10/0     8/0    54/0    36/2       -    30/0     1/0     3/0     7/0    15/0    26/0
        Wettbewerbe           81/0    44/3    11/0       -       -     2/0       -     8/0       -    17/0     1/0    17/0
        Nationalmannschaft   112/6     9/0    31/4   101/1    38/1     3/1    50/1       -     1/0     8/0    13/0    15/0
        Statistik             60/0    12/0     4/0    25/0    19/0     9/0    25/0     2/0       -     4/0       -       -
        Originalstand       496/27   88/17    18/0   286/6  132/27  229/62  308/30  201/36   73/21       -       -    22/1
        Spielstand            30/3     2/0     6/0    10/0     1/0     2/0     1/0     6/0       -       -       -       -
        Zufall                   -       -       -       -     2/1       -       -       -       -       -       -       -
        """;

    private static readonly Lazy<ModuleAccesses> Accesses = new(() =>
        new(CoreAssemblies.All, CoreState.Types, CoreAssemblies.SourceRoots));

    /// <summary>
    /// Felder von <see cref="Club"/>, <see cref="Manager"/> und <see cref="Player"/> schreibt nur der <c>partial</c>-Teil im Ordner ihres
    /// Moduls. Inhalt von Sammlungen zählt hier nicht (Kader, Serien); er steht in den Obergrenzen.
    /// </summary>
    [Fact]
    public void VereinManagerUndSpieler_SchreibtNurDerBesitzer() =>
        Assert.Empty(Accesses.Value.ForeignStores.Where(s => new[] { typeof(Club), typeof(Manager), typeof(Player) }.Contains(s.Field.DeclaringType))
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
}
