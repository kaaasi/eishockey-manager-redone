using System.Text.Json.Nodes;

namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Ein Umstellungsschritt von einer Stufe des Spielstandformats zur nächsten. Er wirkt zweimal: rückwärts auf die Feldliste
/// (so ergibt sich aus der aktuellen Stufe jede frühere) und vorwärts auf den Dateiinhalt. Anleitung: <c>docs/formate/spielstand.md</c>.
/// </summary>
internal abstract class SaveStep
{
    /// <summary>Macht den Schritt in der Feldliste rückgängig.</summary>
    /// <exception cref="NotSupportedException">Der Schritt passt nicht zur Feldliste.</exception>
    public abstract void Undo(SaveSchema schema);

    /// <summary>Stellt den Dateiinhalt um; <paramref name="tree"/> kennt die Feldliste vor dem Schritt.</summary>
    /// <exception cref="FormatException">Der Inhalt passt nicht zur Feldliste.</exception>
    public abstract void Apply(SaveTree tree);

    protected static JsonNode? Take(JsonObject owner, string type, string field, out int index)
    {
        index = owner.IndexOf(field);
        if (index < 0)
            throw new FormatException($"Feld {field} in {type} fehlt.");
        var value = owner[field];
        owner.RemoveAt(index);
        return value;
    }
}

/// <summary>
/// Neues Feld. Der Anfangswert steht immer im Schritt, auch wenn er 0 oder leer ist; er darf vom Objekt abhängen
/// (<paramref name="value"/> bekommt es mit den Feldern der alten Stufe).
/// </summary>
internal sealed class AddField(string type, string field, Func<JsonObject, SaveTree, JsonNode?> value) : SaveStep
{
    public AddField(string type, string field, JsonNode? value) : this(type, field, (_, _) => value?.DeepClone()) { }

    public override void Undo(SaveSchema schema) => schema.RemoveField(type, field);

    public override void Apply(SaveTree tree)
    {
        foreach (var owner in tree.Objects(type))
            if (!owner.TryAdd(field, value(owner, tree)))
                throw new FormatException($"Unbekanntes Feld {field} in {type}.");
    }
}

/// <summary>
/// Entfallenes Feld. <paramref name="removedLines"/> nennt die Zeilen der alten Feldliste für Typen, die mit dem Feld ganz entfallen.
/// Objekte aus dem Feld, auf die andere Stellen verweisen, bleiben erhalten (<see cref="SaveTree.Renumber"/>).
/// </summary>
internal sealed class RemoveField(string type, string field, string fieldType, params string[] removedLines) : SaveStep
{
    public override void Undo(SaveSchema schema)
    {
        schema.AddField(type, field, fieldType);
        schema.Add(removedLines);
    }

    public override void Apply(SaveTree tree)
    {
        foreach (var owner in tree.Objects(type))
            tree.KeepTypes(Take(owner, type, field, out _), fieldType);
    }
}

/// <summary>Umbenanntes Feld, Wert und Typ bleiben.</summary>
internal sealed class RenameField(string type, string from, string to) : SaveStep
{
    public override void Undo(SaveSchema schema) => schema.AddField(type, from, schema.RemoveField(type, to));

    public override void Apply(SaveTree tree)
    {
        foreach (var owner in tree.Objects(type))
        {
            var value = Take(owner, type, from, out var index);
            owner.Insert(index, to, value);
        }
    }
}

/// <summary>
/// Feld mit anderem Typ oder anderer Bedeutung: <paramref name="convert"/> rechnet den alten Wert um. Bleibt der Typ gleich (etwa bei
/// umgeordneter Aufzählung als Index), ist <paramref name="oldType"/> der heutige.
/// </summary>
internal sealed class ConvertField(string type, string field, string oldType, Func<JsonNode?, SaveTree, JsonNode?> convert, params string[] removedLines) : SaveStep
{
    public override void Undo(SaveSchema schema)
    {
        schema.RemoveField(type, field);
        schema.AddField(type, field, oldType);
        schema.Add(removedLines);
    }

    public override void Apply(SaveTree tree)
    {
        foreach (var owner in tree.Objects(type))
        {
            var value = Take(owner, type, field, out var index);
            tree.KeepTypes(value, oldType);
            owner.Insert(index, field, convert(value, tree));
        }
    }
}

/// <summary>
/// Geänderte Aufzählung: <paramref name="oldNames"/> sind alle Namen der alten Stufe in ihrer Reihenfolge, <paramref name="renamed"/> die
/// neuen Namen der umbenannten oder entfallenen. Ist die Aufzählung als Zahl gespeichert (<see cref="SaveGame.IndexedEnums"/>), braucht
/// jedes betroffene Feld zusätzlich ein <see cref="ConvertField"/>.
/// </summary>
internal sealed class ChangeEnum(string type, string[] oldNames, params (string From, string To)[] renamed) : SaveStep
{
    private string NewName(string name) => renamed.FirstOrDefault(r => r.From == name).To ?? name;

    public override void Undo(SaveSchema schema)
    {
        var names = schema.ReplaceEnum(type, oldNames);
        if (oldNames.FirstOrDefault(n => !names.Contains(NewName(n))) is { } lost)
            throw new NotSupportedException($"Aufzählung {type}: Der alte Name {lost} hat keinen neuen.");
    }

    public override void Apply(SaveTree tree) => tree.ReplaceEnumValues(type, NewName);
}

/// <summary>Umbenannte Klasse, Struktur oder Aufzählung.</summary>
internal sealed class RenameType(string from, string to) : SaveStep
{
    public override void Undo(SaveSchema schema) => schema.RenameType(to, from);

    public override void Apply(SaveTree tree)
    {
        foreach (var node in tree.Objects(from))
            if (node.ContainsKey("$type"))
                node["$type"] = to;
    }
}

/// <summary>Neue Klasse zu einer Schnittstelle oder abstrakten Klasse; alte Stände enthalten sie nicht.</summary>
internal sealed class AddImplementation(string declared, string type) : SaveStep
{
    public override void Undo(SaveSchema schema) => schema.RemoveImplementation(declared, type);

    public override void Apply(SaveTree tree) { }
}
