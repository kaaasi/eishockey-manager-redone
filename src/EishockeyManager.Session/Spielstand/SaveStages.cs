using System.Text.Json.Nodes;

namespace EishockeyManager.Core;

/// <summary>Schritte von der Stufe <paramref name="From"/> zur Stufe <paramref name="From"/> + 1, in dieser Reihenfolge.</summary>
internal sealed record SaveStage(int From, params SaveStep[] Steps);

/// <summary>
/// [REMAKE] Stufenfolge des Spielstandformats: von der ältesten ladbaren Stufe lückenlos bis zur aktuellen. Ein älterer Stand
/// durchläuft vor dem Lesen alle Schritte ab seiner Stufe; danach gilt für ihn dieselbe strenge Prüfung wie für einen neuen.
/// </summary>
internal sealed class SaveStages
{
    private readonly SaveStage[] _stages;
    private readonly Lazy<SaveSchema> _current;

    /// <param name="current">Nummer der Stufe, zu der <paramref name="description"/> gehört.</param>
    /// <param name="description">Feldliste der aktuellen Stufe.</param>
    /// <param name="stages">Alle Stufen vor der aktuellen, aufsteigend.</param>
    public SaveStages(int current, Func<IEnumerable<string>> description, params SaveStage[] stages)
    {
        Oldest = current - stages.Length;
        Current = current;
        for (var i = 0; i < stages.Length; i++)
            if (stages[i].From != Oldest + i)
                throw new NotSupportedException($"Stufenfolge: Schritt von Stufe {Oldest + i} fehlt.");
        _stages = stages;
        _current = new(() => new SaveSchema(description()));
    }

    /// <summary>Älteste ladbare Stufe.</summary>
    public int Oldest { get; }

    public int Current { get; }

    /// <summary>Feldliste einer Stufe, aus der aktuellen rückwärts gerechnet.</summary>
    public IReadOnlyList<string> Describe(int schema) =>
        schema == Current ? _current.Value.Describe() : Before(schema)[0].Schema.Describe();

    /// <summary>Alle Schritte ab einer Stufe mit der Feldliste, die unmittelbar vor dem Schritt gilt.</summary>
    private List<(SaveStep? Step, SaveSchema Schema)> Before(int schema)
    {
        var result = new List<(SaveStep? Step, SaveSchema Schema)>();
        var known = new SaveSchema(_current.Value);
        foreach (var stage in _stages.Skip(schema - Oldest).Reverse())
        {
            foreach (var step in stage.Steps.Reverse())
            {
                known = new SaveSchema(known);
                try
                {
                    step.Undo(known);
                }
                catch (NotSupportedException e)
                {
                    throw new NotSupportedException($"Stufe {stage.From} → {stage.From + 1}: {e.Message}", e);
                }
                result.Insert(0, (step, known));
            }
        }
        if (result.Count == 0) // nur Stufen ohne Schritte: das Format ist gleich
            result.Add((null, known));
        return result;
    }

    /// <summary>Bringt den Inhalt eines Spielstands dieser Stufe auf die aktuelle.</summary>
    public void Upgrade(JsonObject root, int schema)
    {
        foreach (var (step, known) in Before(schema))
        {
            if (step is null)
                continue;
            var tree = new SaveTree(root, known);
            try
            {
                step.Apply(tree);
                tree.Renumber();
            }
            catch (NullReferenceException e)
            {
                // Umrechnungen verlassen sich auf die Feldliste ihrer Stufe; fehlt in der Datei etwas, ist sie beschädigt.
                throw new FormatException("Der Inhalt passt nicht zu seiner Version.", e);
            }
        }
        root["schema"] = Current;
    }
}
