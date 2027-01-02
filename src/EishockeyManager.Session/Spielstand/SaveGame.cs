using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EishockeyManager.Core;

/// <summary>Ergebnis von <see cref="SaveGame.Load(byte[])"/>: der geladene Spielstand oder eine Meldung.</summary>
public sealed record SaveLoadResult(GameState? Game, string? Error)
{
    public bool Success => Game is not null;

    /// <summary>
    /// Kennung stimmt, die Version aber nicht (Schema fehlt, ist neuer als <see cref="SaveGame.SchemaVersion"/> oder älter als jede ladbare Stufe). [ORIGINAL] Gegenstück zu em.exe
    /// Datei 0x5C3E3: „KRON_0.99“ stimmt, die folgenden 4 Byte sind nicht „EH0“ → Kurzmeldung 0x5C559 statt Meldungsfenster
    /// (UM-4).
    /// </summary>
    public bool WrongVersion { get; init; }
}

/// <summary>
/// Ergebnis der Feldprobe eines Zustandstyps (<see cref="SaveGame.CoverageProbe"/>): die Felder, die der Writer
/// tatsächlich schreibt, und die Meldung des Readers beim Zurücklesen (<c>null</c> = ohne Meldung gelesen).
/// </summary>
public sealed record FieldProbe(IReadOnlyList<string> WrittenFields, string? ReaderError);

/// <summary>
/// Eigenes Spielstandformat (Beschreibung in <c>docs/formate/spielstand.md</c>).
/// <para>
/// Gesichert wird der <b>gesamte</b> Zustand: jedes Instanzfeld von <see cref="GameState"/>, seiner Module und aller daran hängenden
/// Zustandsklassen aus Core und Formats. Spieler werden über ihre ID (<see cref="Player.Id"/>), Vereine und Manager
/// über ihren Index in <see cref="GameState.Clubs"/> bzw. <see cref="GameState.Managers"/> verwiesen; alle übrigen
/// Objekte über eine Objektnummer in der Datei, damit gemeinsam genutzte Objekte gemeinsam bleiben.
/// </para>
/// <para>
/// Laden ist streng: Kennung, Schemaversion und Prüfsumme werden vor allem anderen geprüft, jedes Feld muss vorhanden und bekannt
/// sein, sonst wird mit Meldung abgebrochen. Ältere Stände bringt vorher <see cref="SaveStages"/> auf die aktuelle Stufe. Laden erzeugt einen neuen Spielstand; der laufende bleibt unberührt.
/// </para>
/// </summary>
public static partial class SaveGame
{
    /// <summary>Kennung am Dateianfang.</summary>
    public const string Identifier = "EISHOCKEY-MANAGER-REDONE-SPIELSTAND";

    /// <summary>
    /// Aktuelle Schemaversion (Stufe). Ändern sich die Zustandsfelder, steigt sie, und <see cref="Stages"/> bekommt die Schritte dorthin.
    /// </summary>
    public const int SchemaVersion = 83;

    /// <summary>
    /// Stufenfolge ab der ältesten ladbaren Stufe 81. Schritte einer veröffentlichten Stufe werden nie mehr geändert.
    /// Anleitung: <c>docs/formate/spielstand.md</c>, „Format ändern“.
    /// </summary>
    internal static readonly SaveStages Stages = new(SchemaVersion, SchemaDescription,
        new SaveStage(81,
            new AddField("Tactics", "_tabLoaded", false),
            new AddField("ScorerRegister", "AssistSlot", 0),
            new ConvertField("GameState", "_tacticsBlock", "Int32[]", FirstTabIfEmpty)),
        new SaveStage(82,
            new RemoveField("GameOptions", "ManagerDayMinuteLoop", "Boolean")));

    /// <summary>
    /// Aufzählungen, deren Zahlenwert im Spielstand steckt (als Index eines Feldes oder in einer Zahl), die aber in keinem Feldtyp
    /// vorkommen. Sie stehen mit in der Feldliste, weil eine andere Reihenfolge alte Stände falsch lesen würde.
    /// </summary>
    internal static readonly Type[] IndexedEnums =
    [
        typeof(CompetitionSlot), // GameState._squadResidue
        typeof(FinanceCategory), // FinanceBook._current, _previous
        typeof(PowerPlayCounter), // Manager.PowerPlayCounts, NationalCoach.PowerPlayCounts
        typeof(ReportKind), // GameOptions.Reports
        typeof(ScoreSituation), // Tactics._effort, _attack, _shownAutoEffort, _shownAutoAttack
        typeof(SeriesColumn), typeof(SeriesKind), // Club.SeriesCurrent, Manager.SeriesRecords
        typeof(StadiumFeature), // Stadium._levels, _targets, _weeksLeft, _offended
        typeof(TeamRecordKind), // GameState._teamRecords, _teamRecordOpponents
    ];

    /// <summary>Dateiendung der eigenen Spielstände.</summary>
    public const string FileExtension = ".ems";

    /// <summary>Assemblies, deren Typen Zustand sein können. Fehlt eine, bricht das Sichern ab.</summary>
    private static readonly Assembly[] StateAssemblies = [typeof(GameState).Assembly, typeof(OriginalRandom).Assembly, typeof(Formats.PlayerRole).Assembly];

    private static bool IsStateAssembly(Assembly assembly) => StateAssemblies.Contains(assembly);

    /// <summary>Art eines Feldtyps im Format.</summary>
    internal enum Kind
    {
        String, Bool, Integer, Floating, Enum, Nullable,
        Player, Club, Manager, Game,
        Array, Array2, List, Dictionary, HashSet,
        ReadOnlySequence, ReadOnlyMap,
        Object, Struct, Polymorphic,
    }

    internal static Kind Classify(Type type)
    {
        if (type == typeof(string)) return Kind.String;
        if (type == typeof(bool)) return Kind.Bool;
        if (type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
            || type == typeof(sbyte) || type == typeof(ushort) || type == typeof(uint) || type == typeof(ulong)
            || type == typeof(char))
            return Kind.Integer;
        if (type == typeof(double) || type == typeof(float) || type == typeof(decimal)) return Kind.Floating;
        if (type.IsEnum) return Kind.Enum;
        if (Nullable.GetUnderlyingType(type) is not null) return Kind.Nullable;
        if (type == typeof(Player)) return Kind.Player;
        if (type == typeof(Club)) return Kind.Club;
        if (type == typeof(Manager)) return Kind.Manager;
        if (type == typeof(GameState)) return Kind.Game;
        if (type.IsArray) return type.GetArrayRank() switch
        {
            1 => Kind.Array,
            2 => Kind.Array2,
            _ => throw Unsupported(type),
        };
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            if (definition == typeof(List<>)) return Kind.List;
            if (definition == typeof(Dictionary<,>)) return Kind.Dictionary;
            if (definition == typeof(HashSet<>)) return Kind.HashSet;
            if (definition == typeof(IReadOnlyList<>) || definition == typeof(IReadOnlyCollection<>)
                || definition == typeof(IEnumerable<>) || definition == typeof(IList<>) || definition == typeof(ICollection<>))
                return Kind.ReadOnlySequence;
            if (definition == typeof(IReadOnlyDictionary<,>) || definition == typeof(IDictionary<,>)) return Kind.ReadOnlyMap;
            if (type.IsValueType && definition.FullName!.StartsWith("System.ValueTuple`", StringComparison.Ordinal))
                return Kind.Struct;
        }
        if (IsStateAssembly(type.Assembly))
        {
            if (type.IsValueType) return Kind.Struct;
            if (type.IsInterface || type.IsAbstract) return Kind.Polymorphic;
            if (typeof(Delegate).IsAssignableFrom(type)) throw Unsupported(type);
            return Kind.Object;
        }
        throw Unsupported(type);
    }

    private static NotSupportedException Unsupported(Type type) =>
        new($"Der Typ {TypeName(type)} kann nicht im Spielstand gesichert werden.");

    private static readonly Dictionary<Type, FieldInfo[]> FieldCache = [];
    private static readonly Dictionary<FieldInfo, string> FieldNames = [];

    /// <summary>
    /// Alle Instanzfelder eines Zustandstyps (auch geerbte aus Core/Formats), nach Name sortiert.
    /// Rückfelder automatischer Eigenschaften heißen in der Datei wie die Eigenschaft, Felder mit <see cref="StateNameAttribute"/> wie
    /// dort angegeben. Statt eines Moduls (<see cref="GameModule"/>)
    /// stehen dessen Felder da; Namen müssen deshalb über alle Module eindeutig sein. Wert und Ziel eines Feldes: <see cref="GetValue"/>,
    /// <see cref="GameModule.Holder"/>.
    /// </summary>
    internal static FieldInfo[] Fields(Type type)
    {
        lock (FieldCache)
        {
            if (FieldCache.TryGetValue(type, out var cached))
                return cached;
            var fields = new List<FieldInfo>();
            for (var t = type; t is not null && t != typeof(object) && t != typeof(ValueType)
                 && (IsStateAssembly(t.Assembly) || t.IsValueType); t = t.BaseType)
                fields.AddRange(DeclaredFields(t));
            foreach (var module in fields.Where(f => typeof(GameModule).IsAssignableFrom(f.FieldType)).ToArray())
            {
                fields.Remove(module);
                for (var t = module.FieldType; t != typeof(GameModule); t = t.BaseType!)
                    fields.AddRange(DeclaredFields(t));
            }
            foreach (var field in fields)
                FieldNames[field] = JsonFieldName(field, type);
            var result = fields.OrderBy(f => FieldNames[f], StringComparer.Ordinal).ToArray();
            var duplicate = result.GroupBy(f => FieldNames[f]).FirstOrDefault(g => g.Count() > 1);
            if (duplicate is not null)
                throw new NotSupportedException($"Feldname {duplicate.Key} in {TypeName(type)} ist nicht eindeutig.");
            FieldCache[type] = result;
            return result;
        }
    }

    private static FieldInfo[] DeclaredFields(Type type) =>
        type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

    /// <summary>Wert eines Feldes aus <see cref="Fields"/>, auch wenn es in einem Modul von <paramref name="owner"/> liegt.</summary>
    internal static object? GetValue(object owner, FieldInfo field) => field.GetValue(GameModule.Holder(owner, field));

    internal static string FieldName(FieldInfo field)
    {
        lock (FieldCache)
            return FieldNames[field];
    }

    private static readonly Regex BackingField = new("^<(?<name>[^>]+)>k__BackingField$", RegexOptions.CultureInvariant);

    private static string JsonFieldName(FieldInfo field, Type owner)
    {
        var name = field.GetCustomAttribute<StateNameAttribute>()?.Name
            ?? (BackingField.Match(field.Name) is { Success: true } m ? m.Groups["name"].Value : field.Name);
        return field.DeclaringType == owner || owner.IsValueType || typeof(GameModule).IsAssignableFrom(field.DeclaringType) ? name : $"{TypeName(field.DeclaringType!)}.{name}";
    }

    /// <summary>Lesbarer Typname (ohne Namensraum) für Meldungen und das Feld „$type“.</summary>
    internal static string TypeName(Type type)
    {
        if (type.IsArray)
            return TypeName(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        if (type.IsGenericType)
        {
            var name = type.Name[..type.Name.IndexOf('`')];
            return $"{name}<{string.Join(",", type.GetGenericArguments().Select(TypeName))}>";
        }
        var full = type.FullName ?? type.Name;
        var ns = type.Namespace is { Length: > 0 } n ? n + "." : "";
        return full.StartsWith(ns, StringComparison.Ordinal) ? full[ns.Length..] : full;
    }

    private static readonly Lazy<Dictionary<string, Type>> PolymorphicTypes = new(() =>
        StateAssemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && !typeof(Delegate).IsAssignableFrom(t)
                        && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false))
            .GroupBy(TypeName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal));

    /// <summary>Konkrete Zustandsklasse zu einem Namen aus „$type“ (nur aus <see cref="StateAssemblies"/>, nie fremde Typen).</summary>
    private static Type? ResolveType(string name) => PolymorphicTypes.Value.GetValueOrDefault(name);

    /// <summary>Elementtyp einer Sequenz bzw. Schlüssel- und Werttyp einer Zuordnung.</summary>
    private static Type[] Arguments(Type type) => type.IsArray ? [type.GetElementType()!] : type.GetGenericArguments();

    /// <summary>
    /// Abnahme 5 (Vollständigkeit): Prüft über die Typen – nicht über einen Beispielspielstand –, dass jedes Feld
    /// von <see cref="GameState"/> und jeder erreichbaren Zustandsklasse gesichert werden kann. Ausgenommen ist nichts. Dazu schreibt und liest eine Probe
    /// jedes Typs tatsächlich alle Feldnamen (#81, <see cref="CoverageProbe"/>). Leere Liste = vollständig.
    /// </summary>
    public static IReadOnlyList<string> CheckSchemaCoverage()
    {
        var problems = new List<string>();
        var seen = new HashSet<Type>();
        var queue = new Queue<(Type Type, string Path)>();
        queue.Enqueue((typeof(GameState), "GameState"));
        while (queue.Count > 0)
        {
            var (type, path) = queue.Dequeue();
            if (!seen.Add(type))
                continue;
            Kind kind;
            try
            {
                kind = Classify(type);
            }
            catch (NotSupportedException e)
            {
                problems.Add($"{path}: {e.Message}");
                continue;
            }
            switch (kind)
            {
                case Kind.Nullable:
                    queue.Enqueue((Nullable.GetUnderlyingType(type)!, path));
                    break;
                case Kind.Array or Kind.Array2 or Kind.List or Kind.HashSet or Kind.ReadOnlySequence or Kind.Dictionary or Kind.ReadOnlyMap:
                    foreach (var argument in Arguments(type))
                        queue.Enqueue((argument, $"{path}[]"));
                    break;
                case Kind.Polymorphic:
                    var implementations = PolymorphicTypes.Value.Values.Where(type.IsAssignableFrom).ToList();
                    if (implementations.Count == 0)
                        problems.Add($"{path}: keine konkrete Klasse für {TypeName(type)}.");
                    foreach (var implementation in implementations)
                        queue.Enqueue((implementation, $"{path}<{TypeName(implementation)}>"));
                    break;
                case Kind.Object or Kind.Struct or Kind.Player or Kind.Club or Kind.Manager or Kind.Game:
                    FieldInfo[] fields;
                    try
                    {
                        fields = Fields(type);
                    }
                    catch (NotSupportedException e)
                    {
                        problems.Add($"{path}: {e.Message}");
                        break;
                    }
                    foreach (var field in fields)
                        queue.Enqueue((field.FieldType, $"{TypeName(type)}.{FieldName(field)}"));
                    problems.AddRange(ProbeProblems(type, fields));
                    break;
            }
        }
        return problems;
    }

    /// <summary>
    /// #81: Gleicht für einen Typ ab, was Writer und Reader tatsächlich tun, mit dem Schema (<see cref="Fields"/>).
    /// Unabhängig davon, ob der Typ in einem Beispielspielstand belegt ist.
    /// </summary>
    private static IEnumerable<string> ProbeProblems(Type type, FieldInfo[] fields)
    {
        FieldProbe probe;
        try
        {
            probe = Probe(type);
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            return [$"{TypeName(type)}: Writer-Probe scheitert: {e.Message}"];
        }
        var schema = fields.Select(FieldName).ToHashSet(StringComparer.Ordinal);
        var problems = schema.Except(probe.WrittenFields, StringComparer.Ordinal)
            .Select(name => $"{TypeName(type)}: Feld {name} wird nicht geschrieben.")
            .Concat(probe.WrittenFields.Except(schema, StringComparer.Ordinal)
                .Select(name => $"{TypeName(type)}: Feld {name} wird geschrieben, steht aber nicht im Schema."))
            .ToList();
        if (probe.ReaderError is not null)
            problems.Add($"{TypeName(type)}: Reader lehnt die Probe ab: {probe.ReaderError}");
        return problems;
    }

    /// <summary>
    /// #81 (Abnahme 5, Nachweis über Writer und Reader): Für jeden erreichbaren Zustandstyp wird ein leeres Objekt
    /// (alle Felder auf Standardwert) geschrieben und zurückgelesen – auch für Typen, die in keinem Beispielspielstand
    /// vorkommen. Schlüssel ist der Typname wie in <see cref="SchemaDescription"/>.
    /// </summary>
    public static IReadOnlyDictionary<string, FieldProbe> CoverageProbe()
    {
        var result = new SortedDictionary<string, FieldProbe>(StringComparer.Ordinal);
        foreach (var type in StateTypes())
            if (Classify(type) is Kind.Object or Kind.Struct or Kind.Player or Kind.Club or Kind.Manager or Kind.Game)
                result.Add(TypeName(type), Probe(type));
        return result;
    }

    /// <summary>Objekt ohne Konstruktorlauf, ein Spielstand mit leeren Modulen.</summary>
    private static object Shell(Type type)
    {
        var shell = RuntimeHelpers.GetUninitializedObject(type);
        if (shell is GameState game)
            GameModule.CreateShells(game);
        return shell;
    }

    private static FieldProbe Probe(Type type)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            new Writer(null!, json).WriteProbe(Shell(type), type);
        using var document = JsonDocument.Parse(buffer.ToArray());
        var written = document.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        string? error = null;
        try
        {
            // Ohne Nullbarkeitsprüfung: Die Probe ist absichtlich leer, Pflichtverweise prüft der Ladetest (#79).
            new Reader(document.RootElement, checkNullability: false)
                .ReadProbe(Shell(type), type);
        }
        catch (Exception e) when (e is FormatException or JsonException or InvalidOperationException or InvalidCastException
                                       or ArgumentException or KeyNotFoundException or OverflowException)
        {
            error = e.Message;
        }
        return new FieldProbe(written, error);
    }

    /// <summary>Alle von <see cref="GameState"/> aus erreichbaren Typen (Feldtypen, Elementtypen, Implementierungen).</summary>
    /// <summary>Alle Typen, die der Spielstand von <see cref="GameState"/> aus erreicht (Module selbst stehen nicht darin).</summary>
    internal static IEnumerable<Type> StateTypes()
    {
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>([typeof(GameState)]);
        while (queue.Count > 0)
        {
            var type = queue.Dequeue();
            if (!seen.Add(type))
                continue;
            yield return type;
            if (type.IsEnum)
                continue;
            switch (Classify(type))
            {
                case Kind.Nullable:
                    queue.Enqueue(Nullable.GetUnderlyingType(type)!);
                    break;
                case Kind.Array or Kind.Array2 or Kind.List or Kind.HashSet or Kind.ReadOnlySequence or Kind.Dictionary or Kind.ReadOnlyMap:
                    foreach (var argument in Arguments(type))
                        queue.Enqueue(argument);
                    break;
                case Kind.Polymorphic:
                    foreach (var implementation in PolymorphicTypes.Value.Values.Where(type.IsAssignableFrom))
                        queue.Enqueue(implementation);
                    break;
                case Kind.Object or Kind.Struct or Kind.Player or Kind.Club or Kind.Manager or Kind.Game:
                    foreach (var field in Fields(type))
                        queue.Enqueue(field.FieldType);
                    break;
            }
        }
    }

    /// <summary>
    /// Abdruck des Schemas: alle erreichbaren Zustandstypen mit Feldname und Feldtyp. Ändert er sich, muss
    /// <see cref="SchemaVersion"/> steigen und <see cref="Stages"/> die Schritte bekommen, damit alte Spielstände weiter laden.
    /// </summary>
    public static string SchemaFingerprint() =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(string.Join("\n", SchemaDescription()))))[..16];

    /// <summary>
    /// Schema als Text, sortiert: eine Zeile je Feld („Typ.Feld: Feldtyp“, mit „?“ an jedem Verweis, der leer sein darf), je Aufzählung
    /// („Typ = Namen“, abweichende Zahlenwerte als „Name#Wert“), je Klasse einer Schnittstelle („Schnittstelle : Klasse“) und je Struktur
    /// („Typ : struct“; sie steht anders als eine Klasse ohne Objektnummer in der Datei).
    /// </summary>
    public static IReadOnlyList<string> SchemaDescription()
    {
        var lines = new SortedSet<string>(IndexedEnums.Select(EnumLine), StringComparer.Ordinal);
        var nullability = new NullabilityInfoContext();
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>([typeof(GameState)]);
        while (queue.Count > 0)
        {
            var type = queue.Dequeue();
            if (!seen.Add(type))
                continue;
            if (type.IsEnum)
            {
                lines.Add(EnumLine(type));
                continue;
            }
            var kind = Classify(type);
            if (kind == Kind.Struct)
                lines.Add($"{TypeName(type)} : struct");
            switch (kind)
            {
                case Kind.Nullable:
                    queue.Enqueue(Nullable.GetUnderlyingType(type)!);
                    break;
                case Kind.Array or Kind.Array2 or Kind.List or Kind.HashSet or Kind.ReadOnlySequence or Kind.Dictionary or Kind.ReadOnlyMap:
                    foreach (var argument in Arguments(type))
                        queue.Enqueue(argument);
                    break;
                case Kind.Polymorphic:
                    foreach (var implementation in PolymorphicTypes.Value.Values.Where(type.IsAssignableFrom))
                    {
                        lines.Add($"{TypeName(type)} : {TypeName(implementation)}");
                        queue.Enqueue(implementation);
                    }
                    break;
                case Kind.Object or Kind.Struct or Kind.Player or Kind.Club or Kind.Manager or Kind.Game:
                    foreach (var field in Fields(type))
                    {
                        lines.Add($"{TypeName(type)}.{FieldName(field)}: {FieldTypeName(field.FieldType, nullability.Create(field))}");
                        queue.Enqueue(field.FieldType);
                    }
                    break;
            }
        }
        return [.. lines];
    }

    /// <summary>
    /// Feldtyp in der Feldliste: <see cref="TypeName"/>, dazu „?“ an jedem Verweis, den der Leser leer annimmt, auch an Einträgen von
    /// Sammlungen („List&lt;Player?&gt;“).
    /// </summary>
    private static string FieldTypeName(Type type, NullabilityInfo? nullability)
    {
        var name = TypeName(type);
        if (type.IsArray)
            name = FieldTypeName(type.GetElementType()!, Argument(nullability, type, 0)) + name[name.LastIndexOf('[')..];
        else if (Classify(type) is Kind.List or Kind.HashSet or Kind.ReadOnlySequence)
            name = $"{name[..name.IndexOf('<')]}<{FieldTypeName(Arguments(type)[0], Argument(nullability, type, 0))}>";
        else if (Classify(type) is Kind.Dictionary or Kind.ReadOnlyMap) // ein Schlüssel ist nie leer
            name = $"{name[..name.IndexOf('<')]}<{TypeName(Arguments(type)[0])},{FieldTypeName(Arguments(type)[1], Argument(nullability, type, 1))}>";
        return !type.IsValueType && MayBeEmpty(nullability) ? name + "?" : name;
    }

    /// <summary>Ob der Leser einen leeren Verweis annimmt: überall, wo die Nullable-Annotation ihn nicht ausschließt.</summary>
    private static bool MayBeEmpty(NullabilityInfo? nullability) => nullability?.ReadState != NullabilityState.NotNull;

    /// <summary>Nullbarkeit eines Elements (Index 0) bzw. von Schlüssel (0) und Wert (1) einer Sammlung.</summary>
    private static NullabilityInfo? Argument(NullabilityInfo? info, Type declared, int index) =>
        info is null ? null
        : declared.IsArray ? info.ElementType
        : index < info.GenericTypeArguments.Length ? info.GenericTypeArguments[index]
        : null;

    private static string EnumLine(Type type)
    {
        var values = Enum.GetValuesAsUnderlyingType(type).Cast<object>().Select(v => Convert.ToInt64(v, CultureInfo.InvariantCulture));
        return $"{TypeName(type)} = {string.Join(",", Enum.GetNames(type).Zip(values, (name, value) => (name, value)).Select((e, i) => e.value == i ? e.name : $"{e.name}#{e.value}"))}";
    }

    private static string Invariant(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static IEnumerable<object?> Items(object collection) => ((IEnumerable)collection).Cast<object?>();
}
