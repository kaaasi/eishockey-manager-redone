using System.Text.Json.Nodes;

namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Inhalt eines älteren Spielstands beim Umstellen, zusammen mit der Feldliste seiner Stufe. Die Datei nennt die Typen ihrer
/// Objekte nicht; erst die Feldliste sagt, welche Objekte z. B. Vereine oder Werbeverträge sind (<see cref="Objects"/>).
/// </summary>
internal sealed class SaveTree
{
    private static readonly (string Section, string Type)[] Sections = [("vereine", nameof(Club)), ("manager", nameof(Manager)), ("spieler", nameof(Player))];

    private readonly JsonObject _root;
    private readonly SaveSchema _schema;
    private readonly Dictionary<int, JsonObject> _definitions = [];
    private int _lastId;

    public SaveTree(JsonObject root, SaveSchema schema)
    {
        _root = root;
        _schema = schema;
        CollectDefinitions(root);
    }

    // ---------- Neue Inhalte ----------

    /// <summary>Neue Objektnummer; die endgültige vergibt <see cref="Renumber"/>.</summary>
    public int NewId() => ++_lastId;

    /// <summary>Neue Liste, Menge oder neues Feld mit diesen Einträgen.</summary>
    public JsonObject NewItems(params IEnumerable<JsonNode?> items) => new() { ["$id"] = NewId(), ["items"] = new JsonArray([.. items]) };

    /// <summary>Neues Wörterbuch ohne Einträge.</summary>
    public JsonObject NewEntries() => new() { ["$id"] = NewId(), ["entries"] = new JsonArray() };

    // ---------- Suchen nach Typ ----------

    /// <summary>Alle Objekte eines Typs, jedes einmal. Die Liste steht fest, die Objekte dürfen danach geändert werden.</summary>
    public IReadOnlyList<JsonObject> Objects(string type)
    {
        var result = new List<JsonObject>();
        Walk((node, nodeType) =>
        {
            if (nodeType == type)
                result.Add(node);
        }, null);
        return result;
    }

    /// <summary>Ersetzt alle Werte einer Aufzählung, auch in Sammlungen und als Schlüssel.</summary>
    public void ReplaceEnumValues(string type, Func<string, string> replace) =>
        Walk(null, (nodeType, text) => nodeType == type ? string.Join(", ", text.Split(", ").Select(replace)) : text);

    /// <summary>
    /// Schreibt in einem Wert, der gleich entfällt, den Typ jedes Objekts dazu. Verweist später noch jemand darauf, zieht das Objekt dorthin
    /// um, und sein Typ ist am neuen Ort auch dann bekannt, wenn das Feld dort eine Schnittstelle ist.
    /// </summary>
    public void KeepTypes(JsonNode? value, string type) =>
        Walk(value, type, (node, nodeType) =>
        {
            if (node.ContainsKey("$id"))
                node["$type"] = nodeType;
        }, null);

    private void Walk(Action<JsonObject, string>? onObject, Func<string, string, string>? onEnum)
    {
        Walk(Section(_root, "spiel"), nameof(GameState), onObject, onEnum);
        foreach (var (section, type) in Sections)
            foreach (var entry in Section(_root, section).AsArray())
                Walk(entry, type, onObject, onEnum);
    }

    private static JsonNode Section(JsonObject owner, string name) => owner[name] ?? throw new FormatException($"„{name}“ fehlt.");

    private static bool IsReference(JsonObject node) => node.Count == 1 && node.GetAt(0).Key is "$ref" or "$spieler" or "$verein" or "$manager" or "$spiel";

    /// <summary>Besucht einen Wert dieses Typs; liefert den Wert, der danach an seiner Stelle steht.</summary>
    private JsonNode? Walk(JsonNode? value, string type, Action<JsonObject, string>? onObject, Func<string, string, string>? onEnum)
    {
        if (value is null)
            return null;
        type = SaveSchema.Plain(type);
        if (type.StartsWith("Nullable<", StringComparison.Ordinal))
            return Walk(value, SaveSchema.Arguments(type)[0], onObject, onEnum);
        if (_schema.IsEnum(type))
        {
            var text = value.GetValue<string>();
            return onEnum?.Invoke(type, text) is { } changed && changed != text ? JsonValue.Create(changed) : value;
        }
        if (value is not JsonObject node || IsReference(node))
            return value;
        if (node["items"] is JsonArray items && SaveSchema.Arguments(type) is [var element])
            WalkItems(items, _ => element);
        else if (node["entries"] is JsonArray entries && SaveSchema.Arguments(type) is [var key, var entryValue])
            foreach (var entry in entries)
                WalkItems(entry?.AsArray() ?? throw new FormatException("Eintrag fehlt."), i => i == 0 ? key : entryValue);
        else
        {
            var actual = node["$type"]?.GetValue<string>() ?? type;
            foreach (var (name, fieldType) in _schema.Fields(actual))
                if (node.TryGetPropertyValue(name, out var child) && Walk(child, fieldType, onObject, onEnum) is var changed && !ReferenceEquals(changed, child))
                    node[name] = changed;
            onObject?.Invoke(node, actual);
        }
        return node;

        void WalkItems(JsonArray array, Func<int, string> typeOf)
        {
            for (var i = 0; i < array.Count; i++)
                if (Walk(array[i], typeOf(i), onObject, onEnum) is var changed && !ReferenceEquals(changed, array[i]))
                    array[i] = changed;
        }
    }

    // ---------- Objektnummern ----------

    private static int Id(JsonNode? number) => number?.GetValue<int>() ?? throw new FormatException("Objektnummer fehlt.");

    private void CollectDefinitions(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            if (obj.TryGetPropertyValue("$id", out var number))
            {
                var id = Id(number);
                if (_definitions.TryGetValue(id, out var known) && !ReferenceEquals(known, obj))
                    throw new FormatException($"Objektnummer {id} doppelt.");
                _definitions[id] = obj;
                _lastId = Math.Max(_lastId, id);
            }
            foreach (var (_, child) in obj)
                CollectDefinitions(child);
        }
        else if (node is JsonArray array)
            foreach (var child in array)
                CollectDefinitions(child);
    }

    /// <summary>
    /// Vergibt die Objektnummern neu, fortlaufend in Lesereihenfolge. Entfiel ein Feld, dessen Objekt später noch gebraucht wird, steht das
    /// Objekt danach ausgeschrieben an der ersten Stelle, die darauf verweist; alle weiteren Stellen verweisen auf diese.
    /// </summary>
    public void Renumber()
    {
        CollectDefinitions(_root); // neue Objekte
        var numbers = new Dictionary<int, int>();
        var depth = 0;
        foreach (var section in Sections.Select(s => s.Section).Prepend("spiel"))
            Visit(Section(_root, section));

        void Visit(JsonNode node)
        {
            if (++depth > SaveGame.MaxDepth)
                throw new FormatException("Objekte zu tief verschachtelt.");
            if (node is JsonObject obj)
                for (var i = 0; i < obj.Count; i++)
                {
                    var (name, child) = obj.GetAt(i);
                    if (child is JsonObject or JsonArray && Place(child) is var placed && !ReferenceEquals(placed, child))
                        obj[name] = placed;
                }
            else if (node is JsonArray array)
                for (var i = 0; i < array.Count; i++)
                    if (array[i] is JsonObject or JsonArray && Place(array[i]!) is var placed && !ReferenceEquals(placed, array[i]))
                        array[i] = placed;
            depth--;
        }

        JsonNode Place(JsonNode node)
        {
            var result = node;
            if (node is JsonObject obj)
            {
                if (obj.TryGetPropertyValue("$ref", out var reference))
                {
                    var id = Id(reference);
                    if (numbers.TryGetValue(id, out var number))
                    {
                        obj["$ref"] = number;
                        return obj;
                    }
                    if (!_definitions.TryGetValue(id, out var definition))
                        throw new FormatException($"Verweis {id} ins Leere.");
                    result = definition.DeepClone();
                    Number(result.AsObject(), id);
                }
                else if (obj.TryGetPropertyValue("$id", out var own))
                {
                    var id = Id(own);
                    if (numbers.TryGetValue(id, out var number))
                        return new JsonObject { ["$ref"] = number };
                    Number(obj, id);
                }
            }
            Visit(result);
            return result;
        }

        void Number(JsonObject obj, int id)
        {
            obj["$id"] = numbers[id] = numbers.Count;
        }
    }
}
