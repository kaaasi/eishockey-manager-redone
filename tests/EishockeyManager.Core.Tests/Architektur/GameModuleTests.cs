using System.Reflection;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests.Architektur;

/// <summary>
/// Module des Spielkerns (<see cref="GameModule"/>) und ihr Platz im Spielstand: Er kennt keine Module, ihre Felder stehen flach neben
/// denen des Rahmens.
/// </summary>
public class GameModuleTests
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly FieldInfo[] ModuleFields =
        typeof(GameState).GetFields(Declared).Where(f => typeof(GameModule).IsAssignableFrom(f.FieldType)).ToArray();

    /// <summary>Ein weiteres Feld der Basisklasse ginge beim Speichern still verloren.</summary>
    [Fact]
    public void GameModule_CarriesOnlyTheBackReference()
    {
        var field = Assert.Single(typeof(GameModule).GetFields(Declared));
        Assert.Equal(("_game", typeof(GameState)), (field.Name, field.FieldType));
    }

    /// <summary>Gleicher Feldname in Rahmen und Modul: Der Spielstand hätte zwei Felder eines Namens, die Feldliste bricht ab.</summary>
    [Fact]
    public void Fields_NameInFrameAndModule_Throws()
    {
        var error = Assert.Throws<NotSupportedException>(() => SaveGame.Fields(typeof(FrameWithDuplicate)));
        Assert.Contains("Doppelt", error.Message);
    }

    /// <summary>Gleicher Feldname in zwei Modulen, eines davon als Rückfeld einer Eigenschaft.</summary>
    [Fact]
    public void Fields_NameInTwoModules_Throws()
    {
        var error = Assert.Throws<NotSupportedException>(() => SaveGame.Fields(typeof(TwoModulesWithDuplicate)));
        Assert.Contains("Doppelt", error.Message);
    }

    /// <summary>Eindeutige Namen: Die Felder des Moduls stehen nach Namen sortiert zwischen denen des Rahmens, das Modul selbst nicht.</summary>
    [Fact]
    public void Fields_ModuleIsFlat()
    {
        Assert.Equal(["Anfang", "Doppelt", "Ende"], SaveGame.Fields(typeof(FrameWithModule)).Select(SaveGame.FieldName));
    }

    /// <summary>Jedes Zustandsfeld jedes Moduls steht im Schema unter <c>GameState</c>, kein Modul und kein Rückverweis.</summary>
    [Fact]
    public void Schema_ListsModuleFieldsAsFrameFields()
    {
        var expected = typeof(GameState).GetFields(Declared).Except(ModuleFields)
            .Concat(ModuleFields.SelectMany(f => f.FieldType.GetFields(Declared))).ToHashSet();
        Assert.True(expected.SetEquals(SaveGame.Fields(typeof(GameState))));
        Assert.DoesNotContain(SaveGame.SchemaDescription(), l => l.Contains("Module", StringComparison.Ordinal) || l.Contains("._game:", StringComparison.Ordinal));
    }

    /// <summary>Der HOK-Abgleich liest dieselbe Feldliste: gleiche Schlüssel wie im Schema, kein Modul im Pfad.</summary>
    [Fact]
    public void HokCompareSnapshot_ReadsModulesFlat()
    {
        var schema = SaveGame.Fields(typeof(GameState)).Select(f => $"GameState.{SaveGame.FieldName(f)}").ToHashSet();
        var top = HokCompareSnapshot.Of(Create()).Where(e => !e.Path.Contains('.') && e.Field.StartsWith("GameState.", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(top);
        Assert.All(top, e => Assert.Contains(e.Field, schema));
    }

    /// <summary>Nach dem Laden hängt jedes Modul am geladenen Spielstand, nicht am gesicherten.</summary>
    [Fact]
    public void Load_ModulesPointToLoadedGame()
    {
        var game = Create();
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        var back = typeof(GameModule).GetField("_game", Declared)!;
        foreach (var field in ModuleFields)
        {
            Assert.Same(game, back.GetValue(field.GetValue(game)));
            Assert.NotSame(field.GetValue(game), field.GetValue(loaded.Game));
            Assert.Same(loaded.Game, back.GetValue(field.GetValue(loaded.Game)));
        }
    }

    /// <summary>Felder der Inventur, die es nicht mehr gibt: Reste des Imports, deren Bytes jetzt am <see cref="Manager"/> stehen.</summary>
    private static readonly string[] Replaced =
        ["_debCupReachedResidue", "_debCupRoundAtImport", "_debCupReachedSeason", "_seasonEndFlagsResidue", "_seasonEndFlagsSeason"];

    /// <summary>
    /// Zu jedem herausgelösten Modul: Kein <c>GameState</c>-Teil steht mehr in seinem Ordner, und jedes Zustandsfeld, das die Inventur dem
    /// Modul zuordnet, trägt das Modul und nicht der Rahmen.
    /// </summary>
    [Fact]
    public void GameState_HasNoStateOfExtractedModules()
    {
        var root = RepositoryRoot();
        var frame = typeof(GameState).GetFields(Declared).Select(Name).ToHashSet();
        var inventory = File.ReadLines(Path.Combine(root, "docs", "analyse", "p5-module.csv")).Skip(1).Select(l => l.Split(';'))
            .Where(c => c[2] == "GameState" && c[4] == "Zustandsfeld")
            .ToLookup(c => c[^1].Length > 0 ? c[^1] : c[0], c => c[3]);
        Assert.Equal(Extracted.Values.Append(nameof(PlayerValueRule)).Order(StringComparer.Ordinal),
            ModuleFields.Select(f => f.FieldType.Name).Order(StringComparer.Ordinal));
        foreach (var (folder, module) in Extracted)
        {
            Assert.DoesNotContain(CoreAssemblies.ModuleFiles(folder),
                f => File.ReadAllText(f).Contains("partial class GameState", StringComparison.Ordinal));
            var own = ModuleFields.Single(f => f.FieldType.Name == module).FieldType.GetFields(Declared).Select(Name).ToHashSet();
            Assert.Empty(own.Intersect(frame));
            foreach (var field in inventory[folder].Except(Replaced))
                Assert.Contains(field, own);
            Assert.Empty(own.Intersect(Replaced));
        }
    }

    /// <summary>
    /// <see cref="PlayerValueRule"/> hängt wie ein Modul am Rahmen, ist aber nur eine Regel: Mit einem Feld stünde sie im Spielstand, oder das Feld einer
    /// abgeleiteten Klasse ginge beim Speichern still verloren.
    /// </summary>
    [Fact]
    public void PlayerValueRule_HasNoState() =>
        Assert.All(CoreAssemblies.Types.Where(typeof(PlayerValueRule).IsAssignableFrom), t => Assert.Empty(t.GetFields(Declared)));

    /// <summary>
    /// Der Rahmen hält außer den Modulen nur die acht Felder von Einrichtung, Kalender, Zug und Zufall und zwei des Originalstands, die zu
    /// keinem Modul gehören (Ladeversatz des Tageszählers, Schlüssel der Bestenliste). Sieht auch ein neues Feld, das in keiner Inventur steht.
    /// </summary>
    [Fact]
    public void GameState_HoldsOnlyFrameFields()
    {
        string[] frame = ["Setup", "Clubs", "Managers", "Season", "CurrentDay", "CurrentManager", "_readyManagers", "OriginalRandom",
            "LoadCounterOffset", "_importedHighscoreKey"];
        Assert.Equal(frame.Order(StringComparer.Ordinal),
            typeof(GameState).GetFields(Declared).Except(ModuleFields).Select(Name).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// In <c>Originalstand</c> gehört jede Datei zu höchstens einem Modul oder zum Rahmen: Import, Export und Restfelder stehen in der Klasse,
    /// deren Zustand sie schreiben.
    /// </summary>
    [Fact]
    public void OriginalStateFiles_BelongToOneModule()
    {
        var classes = Extracted.Values.Append("GameState").ToList();
        var mixed = CoreAssemblies.ModuleFiles("Originalstand")
            .Select(f => (File: Path.GetFileName(f), Text: File.ReadAllText(f)))
            .Select(f => (f.File, Owners: classes.Where(c => f.Text.Contains($"partial class {c}\n", StringComparison.Ordinal)).ToList()))
            .ToList();
        Assert.Equal(classes.Order(StringComparer.Ordinal), mixed.SelectMany(f => f.Owners).Distinct().Order(StringComparer.Ordinal));
        Assert.Empty(mixed.Where(f => f.Owners.Count > 1).Select(f => $"{f.File}: {string.Join(", ", f.Owners)}"));
    }

    /// <summary>Ordner und Klasse der herausgelösten Module.</summary>
    private static readonly Dictionary<string, string> Extracted = new()
    {
        ["Statistik"] = "StatisticsModule",
        ["Spiel"] = "MatchModule",
        ["Kader"] = "SquadModule",
        ["Transfer"] = "TransferModule",
        ["Finanzen"] = "FinanceModule",
        ["Wettbewerbe"] = "CompetitionModule",
        ["Nationalmannschaft"] = "NationalModule",
        ["Saison"] = "SeasonModule",
    };

    private static GameState Create()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M", Head = 0, ClubIndex = 9 });
        return NewGame.Create(TestGames.CreateDatabase(), setup, 1);
    }

    private static string Name(FieldInfo field) => field.GetCustomAttribute<StateNameAttribute>()?.Name
        ?? (field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name);

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EishockeyManager.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory.FullName;
    }

#pragma warning disable CS0649 // Felder werden nur über Reflexion gelesen.
    private struct FrameWithModule
    {
        public int Ende;
        public FieldModule Module;
        public int Anfang;
    }

    private struct FrameWithDuplicate
    {
        public int Doppelt;
        public FieldModule Module;
    }

    private struct TwoModulesWithDuplicate
    {
        public FieldModule First;
        public PropertyModule Second;
    }

    private sealed class FieldModule(GameState game) : GameModule(game)
    {
        public int Doppelt;
    }

    private sealed class PropertyModule(GameState game) : GameModule(game)
    {
        public int Doppelt { get; set; }
    }
#pragma warning restore CS0649
}
