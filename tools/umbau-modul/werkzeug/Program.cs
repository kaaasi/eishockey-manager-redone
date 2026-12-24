using EishockeyManager.UmbauModul;

// Löst die GameState-Teile eines Modulordners als eigene Klasse heraus oder zieht Teile von Originalstand in eine bestehende um. Beschreibung: tools/umbau-modul/README.md
var modules = new Dictionary<string, ModuleSpec>(StringComparer.Ordinal)
{
    ["Statistik"] = new("Statistik", "StatisticsModule", "Statistics", "Ewige Tabelle, Bilanzen, Verlauf, Serien, Fair-Play"),
    ["Spiel"] = new("Spiel", "MatchModule", "Matches", "Spielberechnung, Live-Spiel, Anzeigetafel, Zuschauer"),
    ["Kader"] = new("Kader", "SquadModule", "Squads", "Aufstellung, Taktik, Training, Verträge"),
    ["Transfer"] = new("Transfer", "TransferModule", "Transfers", "Transfermarkt, Pool, Angebote, Vertragsverhandlung"),
    ["Finanzen"] = new("Finanzen", "FinanceModule", "Finances", "Konten, Verträge mit Partnern, Bank, Börse, Stadion"),
    ["Wettbewerbe"] = new("Wettbewerbe", "CompetitionModule", "Cups", "Ligatabellen, Pokale, Playoffs, Spielplan"),
    ["Nationalmannschaft"] = new("Nationalmannschaft", "NationalModule", "National", "Bundestrainer, Nationalkader, Weltmeisterschaft"),
    ["Saison"] = new("Saison", "SeasonModule", "Seasons", "Kalender, Saisonwechsel, Auf- und Abstieg"),
};

if (args is ["--schliessbar", .. var place] && place.Length < 2)
{
    try
    {
        var closable = Visibility.Closable(Workspace.Load(Path.GetFullPath(place.FirstOrDefault() ?? ".")), modules.Values.Select(m => m.Class).Prepend("GameState"));
        foreach (var line in closable)
            Console.WriteLine(line);
        Console.WriteLine($"{closable.Count} Mitglieder sind internal, aber nur in der eigenen Klasse benutzt.");
        return 0;
    }
    catch (AbortException e)
    {
        Console.Error.WriteLine($"ABBRUCH: {e.Message}");
        return 2;
    }
}

var write = args.Contains("--schreiben");
var move = args.Contains("--umzug");
var rest = args.Where(a => a is not ("--schreiben" or "--umzug")).ToArray();
if (rest.Length is < 1 or > 2 || !modules.TryGetValue(rest[0], out var module))
{
    Console.Error.WriteLine($"Aufruf: umbau-modul <Modul> [<Repo>] [--umzug] [--schreiben]\n        umbau-modul --schliessbar [<Repo>]\nModule: {string.Join(", ", modules.Keys)}");
    return 2;
}
try
{
    var repo = Path.GetFullPath(rest.Length > 1 ? rest[1] : ".");
    var workspace = Workspace.Load(repo);
    var result = new Extraction(workspace, module, move ? Assignment.Load(repo, modules.Keys) : null).Run();
    Console.WriteLine(result.Summary);
    foreach (var line in result.Reports)
        Console.WriteLine(line);
    if (!write)
    {
        Console.WriteLine("Nichts geschrieben (ohne --schreiben).");
        return result.ErrorsAfter.Count == 0 ? 0 : 3;
    }
    foreach (var (path, text) in result.NewTexts)
        File.WriteAllText(path, text.ToString(), text.Encoding!);
    Console.WriteLine($"{result.NewTexts.Count} Dateien geschrieben.");
    return result.ErrorsAfter.Count == 0 ? 0 : 3;
}
catch (AbortException e)
{
    Console.Error.WriteLine($"ABBRUCH, nichts geschrieben: {e.Message}");
    return 2;
}

namespace EishockeyManager.UmbauModul
{
    /// <summary>Ein Modul: Ordner in Core, Klasse, Eigenschaft in <c>GameState</c> und Inhalt für den Kommentar.</summary>
    internal sealed record ModuleSpec(string Folder, string Class, string Property, string Content);

    /// <summary>Der Lauf endet, bevor eine Datei geschrieben ist.</summary>
    internal sealed class AbortException(string message) : Exception(message);
}
