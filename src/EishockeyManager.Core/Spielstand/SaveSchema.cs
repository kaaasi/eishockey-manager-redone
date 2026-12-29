using System.Text.RegularExpressions;

namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Feldliste einer Stufe des Spielstandformats, zerlegt aus den Zeilen von <see cref="SaveGame.SchemaDescription()"/>:
/// Felder je Typ, Aufzählungen, Klassen je Schnittstelle und Strukturen (wie eine Klasse namens „struct“). Frühere Stufen entstehen daraus, indem die Umstellungsschritte rückwärts
/// angewendet werden (<see cref="SaveStep.Undo"/>); die Klassen des Programms kennen nur die aktuelle Stufe.
/// </summary>
internal sealed class SaveSchema
{
    private const string FieldSeparator = ": ", EnumSeparator = " = ", ImplementationSeparator = " : ";

    private readonly Dictionary<string, Dictionary<string, string>> _fields = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _enums = new(StringComparer.Ordinal);
    private readonly HashSet<(string Interface, string Type)> _implementations = [];

    public SaveSchema(IEnumerable<string> lines) => Add(lines);

    public SaveSchema(SaveSchema other) : this(other.AllLines()) { }

    /// <summary>Ergänzt Zeilen; steht eine schon anders da, ist das ein Fehler im Umstellungsschritt.</summary>
    public void Add(IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            if (Split(line, ImplementationSeparator) is var (declared, type))
                _implementations.Add((declared, type));
            else if (Split(line, EnumSeparator) is var (name, values))
                Put(_enums, name, values, line);
            else if (Split(line, FieldSeparator) is var (path, fieldType) && path.IndexOf('.') is > 0 and var dot)
                Put(FieldsForWriting(path[..dot]), path[(dot + 1)..], fieldType, line);
            else
                throw new NotSupportedException($"Keine Zeile einer Feldliste: {line}");
        }

        static void Put(Dictionary<string, string> target, string key, string value, string line)
        {
            if (!target.TryAdd(key, value) && target[key] != value)
                throw new NotSupportedException($"{line}: steht in dieser Stufe schon als {target[key]}.");
        }
    }

    private static (string, string)? Split(string line, string separator) =>
        line.IndexOf(separator, StringComparison.Ordinal) is > 0 and var at ? (line[..at], line[(at + separator.Length)..]) : null;

    private Dictionary<string, string> FieldsForWriting(string type) =>
        _fields.TryGetValue(type, out var fields) ? fields : _fields[type] = new(StringComparer.Ordinal);

    /// <summary>Felder eines Typs mit Feldtyp; leer für Zahlen, Texte und Aufzählungen.</summary>
    public IReadOnlyDictionary<string, string> Fields(string type) =>
        _fields.TryGetValue(type, out var fields) ? fields : Empty;

    private static readonly Dictionary<string, string> Empty = [];

    public string FieldType(string type, string field) =>
        Fields(type).TryGetValue(field, out var fieldType) ? fieldType : throw new NotSupportedException($"Feld {type}.{field} gibt es in dieser Stufe nicht.");

    public bool IsEnum(string type) => _enums.ContainsKey(type);

    public void AddField(string type, string field, string fieldType)
    {
        if (!FieldsForWriting(type).TryAdd(field, fieldType))
            throw new NotSupportedException($"Feld {type}.{field} gibt es in dieser Stufe schon.");
    }

    public string RemoveField(string type, string field)
    {
        var fieldType = FieldType(type, field);
        _fields[type].Remove(field);
        return fieldType;
    }

    /// <summary>Ersetzt die Namen einer Aufzählung und liefert die bisherigen.</summary>
    public string[] ReplaceEnum(string type, IReadOnlyCollection<string> names)
    {
        if (!_enums.TryGetValue(type, out var current))
            throw new NotSupportedException($"Aufzählung {type} gibt es in dieser Stufe nicht.");
        _enums[type] = string.Join(',', names);
        return current.Split(',');
    }

    public void RemoveImplementation(string declared, string type)
    {
        if (!_implementations.Remove((declared, type)))
            throw new NotSupportedException($"{type} steht in dieser Stufe nicht unter {declared}.");
    }

    /// <summary>Benennt einen Typ überall um, wo er als Typ steht, nicht in Feldnamen.</summary>
    public void RenameType(string from, string to)
    {
        var word = new Regex($@"(?<![\w+]){Regex.Escape(from)}(?![\w+])", RegexOptions.CultureInvariant);
        if (!AllLines().Any(l => word.IsMatch(l)))
            throw new NotSupportedException($"Typ {from} gibt es in dieser Stufe nicht.");
        string Rename(string text) => word.Replace(text, to);
        var fields = _fields.SelectMany(t => t.Value.Select(f => $"{Rename(t.Key)}.{f.Key}{FieldSeparator}{Rename(f.Value)}")).ToList();
        var enums = _enums.Select(e => Rename(e.Key) + EnumSeparator + e.Value).ToList();
        var implementations = _implementations.Select(i => Rename(i.Interface) + ImplementationSeparator + Rename(i.Type)).ToList();
        _fields.Clear();
        _enums.Clear();
        _implementations.Clear();
        Add([.. fields, .. enums, .. implementations]);
    }

    private IEnumerable<string> AllLines() => Lines(_ => true);

    private IEnumerable<string> Lines(Func<string, bool> include) =>
    [
        .. _fields.Where(t => include(t.Key)).SelectMany(t => t.Value.Select(f => $"{t.Key}.{f.Key}{FieldSeparator}{f.Value}")),
        .. _enums.Where(e => include(e.Key)).Select(e => e.Key + EnumSeparator + e.Value),
        .. _implementations.Where(i => include(i.Interface)).Select(i => i.Interface + ImplementationSeparator + i.Type),
    ];

    /// <summary>
    /// Zeilen wie <see cref="SaveGame.SchemaDescription()"/>, sortiert: nur was vom Spielstand aus erreichbar ist, dazu die Aufzählungen,
    /// die als Zahl gespeichert sind. Typen, die erst mit einem späteren Feld dazukamen, fallen so von selbst weg.
    /// </summary>
    public IReadOnlyList<string> Describe()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>([nameof(GameState), .. SaveGame.IndexedEnums.Select(SaveGame.TypeName)]);
        while (queue.TryDequeue(out var declared))
        {
            var type = Plain(declared);
            if (!seen.Add(type))
                continue;
            foreach (var argument in Arguments(type))
                queue.Enqueue(argument);
            foreach (var fieldType in Fields(type).Values)
                queue.Enqueue(fieldType);
            foreach (var (_, implementation) in _implementations.Where(i => i.Interface == type))
                queue.Enqueue(implementation);
        }
        return [.. Lines(seen.Contains).Order(StringComparer.Ordinal)];
    }

    /// <summary>Feldtyp ohne das „?“ eines Verweises, der leer sein darf („List&lt;Player?&gt;?“ → „List&lt;Player?&gt;“).</summary>
    public static string Plain(string type) => type.TrimEnd('?');

    /// <summary>Elementtyp eines Feldes bzw. Typargumente („Dictionary&lt;Int32,List&lt;Club&gt;&gt;“ → „Int32“, „List&lt;Club&gt;“).</summary>
    public static IReadOnlyList<string> Arguments(string type)
    {
        type = Plain(type);
        if (type.EndsWith(']'))
            return [type[..type.LastIndexOf('[')]];
        var open = type.IndexOf('<');
        if (open < 0)
            return [];
        var result = new List<string>();
        var depth = 0;
        var start = open + 1;
        for (var i = start; i < type.Length; i++)
        {
            if (depth == 0 && (type[i] is ',' or '>'))
            {
                result.Add(type[start..i]);
                start = i + 1;
            }
            depth += type[i] switch { '<' or '[' => 1, '>' or ']' => -1, _ => 0 };
        }
        return result;
    }
}
