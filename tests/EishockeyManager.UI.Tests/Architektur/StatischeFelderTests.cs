using System.Reflection;
using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.UI.Tests.Architektur;

/// <summary>
/// Veränderlicher Zustand des Kerns in statischen Feldern: Er steht nicht im Spielstand und gilt für alle Spiele zugleich. Neue Felder
/// dieser Art gibt es nicht; was geblieben ist, steht hier einzeln mit Grund (Soll = Ist). Ersatz: Parameter oder ein eigenes
/// Laufzeitobjekt; ein Instanzfeld im Rahmen, in einem Modul oder in <see cref="Club"/>, <see cref="Manager"/>, <see cref="Player"/>
/// gehört dagegen zum Spielstand.
/// </summary>
public sealed class StatischeFelderTests
{
    private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>
    /// Beschreibbare statische Felder. Alle gelten je Thread; bis auf die Testhaken haben sie außerhalb des Aufrufs, der sie setzt, ihren
    /// Ruhewert.
    /// </summary>
    private static readonly Dictionary<string, string> Writable = new()
    {
        ["SeasonModule.ManagerDayFlag"] = "Merker des Tages; als Parameter ginge er durch jeden Wettbewerb bis zur einzelnen Paarung",
        ["SeasonModule.MatchDaysAtMenu"] = "Spieltagszähler am letzten Halt der Zeitleiste für die Paarungszeile des Exports; gilt nur während eines Laufs",
        ["FinanceModule.s_messageDaysBack"] = "Datum der Meldungen im Tageslauf der WM-Schleife; Meldungen entstehen an vielen Stellen tief in diesem Lauf",
        ["MatchModule.runningSteps"] = "Schritte des laufenden Tages; am Halt des Live-Spiels liest sie die Sitzung (Spielstand/GameSession.Live.cs)",
        ["MatchEngine.liveDriver"] = "Treiber des Live-Spiels für die Dauer von Continue; als Parameter ginge er durch jeden Wettbewerb",
        ["OriginalMinutes.Display"] = "Anzeige der laufenden Paarung; die Züge der Torszene lesen sie in jeder Minute",
        ["SeasonModule.SeasonEndObserver"] = "Testhaken: Halt zwischen den Schritten des Saisonendes",
        ["MatchEngine.LastRules"] = "Testhaken: Regeln der letzten Paarung",
        ["OriginalMinutes.FastCupCalls"] = "Testhaken: Zähler der Aufrufe",
        ["OriginalMinutes.MinuteLoopCalls"] = "Testhaken: Zähler der Aufrufe",
    };

    /// <summary>Unveränderliche statische Felder, deren Objekt selbst Zustand hält.</summary>
    private static readonly Dictionary<string, string> Holders = new()
    {
        // Laufzeitwerte je Objekt (ConditionalWeakTable): enden mit ihrem Schlüssel, stehen nicht im Spielstand.
        ["GameState.s_seasonChangeHighscore"] = "je Spiel: Bestenliste vor dem Saisonwechsel",
        ["Club.s_lineupOwners"] = "je Verein: Manager mit „automatisch aufstellen“",
        ["SquadSetup.DatabaseSlotTable"] = "je Spieler: Datenbankplatz während des Aufbaus",
        ["TransferModule.s_salaryBeforeRenewal"] = "je Spieler: Gehalt vor der Verhandlung am Saisonende",
        ["MatchModule.PreparedGates"] = "je Spiel: vorbereitete Zuschauerzahlen des Spieltags",
        ["MatchModule.GateCounters"] = "je Spiel: Zähler der Spielabrechnung",
        ["MatchEngine.LiveCredits"] = "je Verein: Gutschriften des laufenden Spiels",
        ["MatchEngine.CountedSquads"] = "je Spielkader: Spiele schon gezählt",
        ["MatchEngine.PenaltyBoxTeams"] = "je Verein: Strafbank des laufenden Spiels",
        ["MatchEngine.Scoreboards"] = "je Spiel: Reihen der Live-Anzeige",
        ["MatchEngine.TurnManagerDays"] = "je Spiel: Manager am Zug im Spieltag",
        ["MatchEngine.MinuteCounterStore"] = "je Mannschaft: Minutenzähler in Über- und Unterzahl",
        ["OriginalMinutes.Shots"] = "je Spielbericht: Schüsse des Penaltyschießens",
        // Schalter für den Vergleich mit dem Original und Protokoll der Züge (AsyncLocal): im Spiel aus.
        ["StatisticsModule.s_originalEternalTable"] = "Vergleichsschalter",
        ["TransferMarket.s_originalPoolNames"] = "Vergleichsschalter",
        ["TransferMarket.s_originalSlotCounters"] = "Vergleichsschalter",
        ["PenaltyBoxRecord.s_originalPairOverwrite"] = "Vergleichsschalter",
        ["TransferMarket.s_originalListRounds"] = "Vergleichsschalter",
        ["FinanceModule.s_stockDayPerManager"] = "Vergleichsschalter",
        ["FinanceModule.s_championshipRemnant"] = "Vergleichsschalter",
        ["Draws.Active"] = "Protokoll der Züge",
        ["SaveGame.PolymorphicTypes"] = "Verzeichnis der Zustandsklassen: einmal angelegt, danach nur gelesen",
    };

    /// <summary>Statische Sammlungen, die nach dem Anlegen noch wachsen.</summary>
    private static readonly Dictionary<string, string> Growing = new()
    {
        ["SaveGame.FieldCache"] = "Zwischenspeicher der Feldlisten je Typ",
        ["SaveGame.FieldNames"] = "Zwischenspeicher der Feldnamen",
    };

    private static readonly IReadOnlyList<Type> CoreTypes = OwnTypes(CoreAssemblies.Types);

    [Fact]
    public void BeschreibbareFelder_NurDieGenannten()
    {
        AssertExact(Writable, CoreTypes.SelectMany(WritableFields).Select(Name));
        Assert.All(CoreTypes.SelectMany(WritableFields), f => Assert.True(f.IsDefined(typeof(ThreadStaticAttribute), false), $"{Name(f)} gilt nicht je Thread."));
    }

    [Fact]
    public void ObjekteMitZustand_NurDieGenannten() => AssertExact(Holders, CoreTypes.SelectMany(HolderFields).Select(Name));

    /// <summary>Tabellen in statischen Feldern (Arrays, Listen) ändert nur der statische Konstruktor.</summary>
    [Fact]
    public void Tabellen_AendertNurDerStatischeKonstruktor() => AssertExact(Growing, ChangedTables(CoreAssemblies.All, CoreTypes));

    /// <summary>Gegenprobe: Jede der drei Suchen findet ihre Art von Feld, und nur sie.</summary>
    [Fact]
    public void Suche_FindetJedeArt()
    {
        Assert.Equal(["Sample.Property", "Sample.Written"], WritableFields(typeof(Sample)).Select(Name).Order(StringComparer.Ordinal));
        Assert.Equal(["Sample.BoxList", "Sample.Boxes", "Sample.Cell", "Sample.Late", "Sample.Pair", "Sample.Table"], HolderFields(typeof(Sample)).Select(Name).Order(StringComparer.Ordinal));
        Assert.Equal(["Sample.Filled", "Sample.Numbers", "Sample.Trimmed"],
            ChangedTables([typeof(Sample).Assembly], [typeof(Sample)]).Order(StringComparer.Ordinal));
    }

    private static void AssertExact(Dictionary<string, string> expected, IEnumerable<string> found)
    {
        var actual = found.ToHashSet(StringComparer.Ordinal);
        var added = actual.Except(expected.Keys).Order(StringComparer.Ordinal).ToList();
        var gone = expected.Keys.Except(actual).Order(StringComparer.Ordinal).ToList();
        Assert.True(added.Count == 0 && gone.Count == 0, $"neu: {string.Join(", ", added)}; entfallen: {string.Join(", ", gone)}");
    }

    /// <summary>Typen im eigenen Namensraum ohne die vom Compiler erzeugten (Zwischenspeicher für Lambdas).</summary>
    private static IReadOnlyList<Type> OwnTypes(IEnumerable<Type> types) =>
        [.. types.Where(t => t.FullName!.StartsWith("EishockeyManager.", StringComparison.Ordinal) && !t.FullName.Contains('<'))];

    private static IEnumerable<FieldInfo> WritableFields(Type type) => type.GetFields(Statics).Where(f => f is { IsLiteral: false, IsInitOnly: false });

    private static IEnumerable<FieldInfo> HolderFields(Type type) => type.GetFields(Statics).Where(f => f.IsInitOnly && HoldsState(f.FieldType));

    /// <summary>
    /// Kann sich das Objekt eines <c>readonly</c>-Felds ändern? Im Zweifel ja: Ausgenommen sind einfache Werte, Delegaten, eigene Klassen ohne
    /// beschreibbares Feld, die genannten Typen und Sammlungen, deren Elemente keinen Zustand halten: Ihre Änderungen findet
    /// <see cref="Tabellen_AendertNurDerStatischeKonstruktor"/>. In <c>Lazy</c>, Tupeln und eigenen Strukturen (<paramref name="nested"/>) verfolgt
    /// diese Suche keine Sammlung; dort zählt eine veränderbare selbst als Zustand. Grenze beider Suchen: eine Tabelle, die eine Methode als
    /// Parameter bekommt oder über einen Ausschnitt (<c>Span</c>) ändert, und eine Sammlung in einem <c>readonly</c>-Feld eines eigenen Objekts.
    /// </summary>
    private static bool HoldsState(Type type, bool nested = false, HashSet<Type>? seen = null)
    {
        seen ??= [];
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || typeof(Delegate).IsAssignableFrom(type) || type.Namespace == "System.Reflection"
            || type == typeof(Type) || type == typeof(System.Text.RegularExpressions.Regex) || type == typeof(System.Globalization.NumberFormatInfo))
            return false;
        if (type.IsArray)
            return nested || HoldsState(type.GetElementType()!, seen: seen);
        if (type.Namespace == "System.Collections.Generic")
            return nested && type.IsClass || type.GetGenericArguments().Any(t => HoldsState(t, seen: seen));
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Lazy<>))
            return HoldsState(type.GetGenericArguments()[0], nested: true, seen);
        if (!seen.Add(type))
            return false; // schon in Arbeit: Der Typ verweist auf sich selbst.
        var own = type.FullName?.StartsWith("EishockeyManager.", StringComparison.Ordinal) == true;
        // Ein readonly-Feld hält seinen Wert fest; veränderlich ist höchstens, worauf er verweist.
        if (type.IsValueType)
            return (own || type.FullName!.StartsWith("System.ValueTuple`", StringComparison.Ordinal)) && Fields().Any(f => HoldsState(f.FieldType, nested: true, seen));
        return !own || Fields().Any(f => !f.IsInitOnly || HoldsState(f.FieldType, seen: seen));

        IEnumerable<FieldInfo> Fields() => type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }

    /// <summary>Geänderte Tabellen; beschreibbare Felder und Objekte mit Zustand stehen schon in den anderen Listen.</summary>
    private static IEnumerable<string> ChangedTables(IReadOnlyCollection<Assembly> assemblies, IEnumerable<Type> types) =>
        new StaticMutations(assemblies, types).Fields.Where(f => f.IsInitOnly && !HoldsState(f.FieldType)).Select(Name);

    private static string Name(FieldInfo field) =>
        $"{field.DeclaringType!.Name}.{(field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name)}";

    /// <summary>Statische Sammlungen, die eine Methode außerhalb des statischen Konstruktors ändert.</summary>
    private sealed class StaticMutations : IlFlow
    {
        public HashSet<FieldInfo> Fields { get; } = [];

        public StaticMutations(IReadOnlyCollection<Assembly> assemblies, IEnumerable<Type> types) : base(assemblies)
        {
            var walked = types.ToHashSet();
            foreach (var method in Types.Where(t => walked.Contains(t) || IsGenerated(t) && t.DeclaringType is { } outer && walked.Contains(outer))
                         .SelectMany(Methods).Where(m => m is not ConstructorInfo { IsStatic: true }))
                Walk(method);
        }

        protected override void OnMutate(Value container, int offset)
        {
            if (container.Field is { IsStatic: true } field)
                Fields.Add(field);
        }
    }

    private static class Sample
    {
        public static int Written = 1;
        public static readonly System.Runtime.CompilerServices.StrongBox<int> Cell = new();
        public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> Table = [];
        public static readonly List<int> Filled = [1];
        public static readonly int[] Numbers = [1, 2];
        public static readonly int[] Constant = [1, 2];
        public static readonly string Text = "";
        public static readonly HashSet<int> Trimmed = [1];
        public static readonly List<Box> BoxList = [new()];
        public static readonly Box[] Boxes = [new()];
        public static readonly Lazy<List<int>> Late = new(() => []);
        public static readonly (int Number, List<int> Items) Pair = (1, []);
        public static readonly List<Fixed> Harmless = [new(1)];

        public static int Property { get; set; }

        public static void Change()
        {
            Table.Add(Text, Text);
            Filled.Add(2);
            Numbers[0] = 3;
            Trimmed.RemoveWhere(n => n > 0);
            BoxList[0].Value = 1;
            Boxes[0].Value = 1;
            Late.Value.Add(1);
            Pair.Items.Add(1);
            _ = Harmless.Count;
            _ = Constant[0];
        }

        public sealed class Box
        {
            public int Value;
        }

        public sealed record Fixed(int Value);
    }
}
