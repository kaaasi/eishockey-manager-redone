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
    /// die zur Methode des Besitzers wird, bleibt ein Zugriff und ist keine Schreibstelle mehr. Spielstand → Ablauf enthält das Ereignis
    /// „Hauptmenü“ der Session (<see cref="GameSession.OnMainMenu"/>).
    /// </summary>
    private const string Limits = """
        von / nach             Abl     Sai     Spi     Kad     Tra     Fin     Wet     Nat     Sta     Ori     Sps     Zuf
        Ablauf                   -    30/0    21/0    33/5    42/2    69/9    54/7    47/5     5/0    14/0     8/0    23/0
        Saison              260/35       -   23/11    35/4    36/4    18/2    61/3    26/0    10/2     7/0     5/0    40/1
        Spiel                236/5    11/0       -  199/29    12/0    25/3    28/0    65/0     4/0    11/0     7/0    25/0
        Kader               211/17    10/0     8/0       -   114/0     2/0     8/0    25/0       -     5/4    20/0    11/0
        Transfer             330/7    36/0    25/5  322/78       -    29/0    10/0    16/0     1/0    16/1    14/0    49/0
        Finanzen             225/9    10/0     8/0    55/4    36/2       -    28/0       -     3/0     4/0    15/0    25/0
        Wettbewerbe           85/0    45/3    10/0       -       -     2/0       -     8/0       -    16/0     1/0    18/0
        Nationalmannschaft   108/7     9/0    35/6  123/36    38/1     2/1    51/1       -     1/0     9/1    13/0    15/0
        Statistik             60/0    12/0     4/0    26/0    19/0     9/0    27/0     4/0       -     4/0       -       -
        Originalstand       491/37   81/17    17/2 309/106  130/27  223/64  291/28  200/35   72/22       -       -    22/1
        Spielstand            31/3     2/0     7/0    10/0     1/0     1/0     1/0     6/0       -       -       -       -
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
