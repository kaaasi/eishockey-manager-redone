using System.Globalization;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests.Spielstand;

/// <summary>
/// Ein Wert des Spielstands: Ort (<c>vereine[3].Tactics._minutes[1]</c>), Feld der Feldliste (<c>Tactics._minutes</c>) und Text. Ein
/// Objekt steht mit seinem Typnamen da, ein schon gesehenes mit „= Ort des ersten Auftretens“.
/// </summary>
internal sealed record Wert(string Ort, string Feld, string Text);

/// <summary>
/// Abdruck aller Werte eines Spielstands aus dem Speicher, ohne Umweg über die Datei: Er sagt, was nach dem Laden dastehen muss, und hängt
/// nicht davon ab, was Schreiber, Leser und Umstellungsschritte daraus machen.
/// </summary>
internal static class WertAbdruck
{
    public static List<Wert> Von(GameState game)
    {
        var abdruck = new Lauf();
        abdruck.Objekt(game, "spiel", "");
        for (var i = 0; i < game.Clubs.Count; i++)
            abdruck.Objekt(game.Clubs[i], $"vereine[{i}]", "");
        for (var i = 0; i < game.Managers.Count; i++)
            abdruck.Objekt(game.Managers[i], $"manager[{i}]", "");
        foreach (var (id, player) in abdruck.Spieler.ToArray())
            abdruck.Objekt(player, $"spieler[{id}]", "");
        return abdruck.Werte;
    }

    private sealed class Lauf
    {
        private readonly Dictionary<object, string> _gesehen = new(ReferenceEqualityComparer.Instance);

        public List<Wert> Werte { get; } = [];
        public SortedDictionary<int, Player> Spieler { get; } = [];

        private void Neu(string ort, string feld, string text) => Werte.Add(new Wert(ort, feld, text));

        public void Objekt(object value, string ort, string feld)
        {
            var type = value.GetType();
            var name = SaveGame.TypeName(type);
            Neu(ort, feld, name);
            foreach (var field in SaveGame.Fields(type))
                Eintrag(SaveGame.GetValue(value, field), $"{ort}.{SaveGame.FieldName(field)}", $"{name}.{SaveGame.FieldName(field)}");
        }

        private void Eintrag(object? value, string ort, string feld)
        {
            switch (value)
            {
                case null: Neu(ort, feld, "null"); return;
                case string s: Neu(ort, feld, $"„{s.Replace("\n", "\\n", StringComparison.Ordinal)}“"); return;
                case double d: Neu(ort, feld, d.ToString("R", CultureInfo.InvariantCulture)); return;
                case float f: Neu(ort, feld, f.ToString("R", CultureInfo.InvariantCulture)); return;
                case Enum e: Neu(ort, feld, e.ToString()); return;
                case Player p: Spieler[p.Id] = p; Neu(ort, feld, $"Spieler {p.Id}"); return;
                case Club c: Neu(ort, feld, $"Verein {c.Index}"); return;
                case Manager m: Neu(ort, feld, $"Manager {m.Name}"); return;
                case GameState: Neu(ort, feld, "Spielstand"); return;
                case IConvertible zahl: Neu(ort, feld, zahl.ToString(CultureInfo.InvariantCulture)); return;
            }
            if (!value.GetType().IsValueType && !_gesehen.TryAdd(value, ort))
            {
                Neu(ort, feld, "= " + _gesehen[value]);
                return;
            }
            if (value is not System.Collections.IEnumerable sammlung)
            {
                Objekt(value, ort, feld);
                return;
            }
            var einträge = sammlung.Cast<object?>().ToList();
            Neu(ort, feld, value is Array { Rank: 2 } a ? $"Feld {a.GetLength(0)} × {a.GetLength(1)}" : $"{einträge.Count} Einträge");
            for (var i = 0; i < einträge.Count; i++)
                if (value is System.Collections.IDictionary)
                {
                    var paar = einträge[i]!;
                    Eintrag(paar.GetType().GetProperty("Key")!.GetValue(paar), $"{ort}[{i}].Key", feld);
                    Eintrag(paar.GetType().GetProperty("Value")!.GetValue(paar), $"{ort}[{i}].Value", feld);
                }
                else
                    Eintrag(einträge[i], $"{ort}[{i}]", feld);
        }
    }

    // ---------- Bekannte Abweichungen durch Umstellungsschritte ----------

    private static bool Darin(string ort, string oberhalb) =>
        ort.StartsWith(oberhalb, StringComparison.Ordinal) && (ort.Length == oberhalb.Length || ort[oberhalb.Length] is '.' or '[');

    /// <summary>Neues Feld „Typ.Feld“ mit diesem Wert in jedem Objekt des Typs.</summary>
    public static Action<List<Wert>> NeuesFeld(string feld, string wert) => werte =>
    {
        var (typ, name) = (feld[..feld.IndexOf('.')], feld[(feld.IndexOf('.') + 1)..]);
        for (var i = werte.Count - 1; i >= 0; i--)
            if (werte[i].Text == typ)
                werte.Insert(i + 1, new Wert($"{werte[i].Ort}.{name}", feld, wert));
    };

    /// <summary>
    /// Entfallenes Feld mit allem darin. Ein Objekt daraus, auf das eine spätere Stelle verweist, steht danach an der ersten dieser Stellen.
    /// </summary>
    public static Action<List<Wert>> EntfallenesFeld(string feld) => werte =>
    {
        var entfallen = new List<Wert>();
        for (var i = 0; i < werte.Count; i++)
            if (werte[i].Feld == feld)
            {
                var ort = werte[i].Ort;
                var länge = werte.Skip(i).TakeWhile(w => Darin(w.Ort, ort)).Count();
                entfallen.AddRange(werte.GetRange(i, länge));
                werte.RemoveRange(i--, länge);
            }
        var umgezogen = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < werte.Count; i++)
        {
            if (!werte[i].Text.StartsWith("= ", StringComparison.Ordinal))
                continue;
            var alt = werte[i].Text[2..];
            if (umgezogen.TryGetValue(alt, out var neu))
                werte[i] = werte[i] with { Text = "= " + neu };
            else if (entfallen.FindIndex(w => w.Ort == alt) is >= 0 and var ab)
            {
                var ziel = werte[i];
                var objekt = entfallen.Skip(ab).TakeWhile(w => Darin(w.Ort, alt))
                    .Select((w, n) => new Wert(ziel.Ort + w.Ort[alt.Length..], n == 0 || w.Feld == entfallen[ab].Feld ? ziel.Feld : w.Feld, w.Text)).ToList();
                foreach (var w in entfallen.Skip(ab).TakeWhile(w => Darin(w.Ort, alt)).Where(w => !w.Text.StartsWith("= ", StringComparison.Ordinal)))
                    umgezogen.TryAdd(w.Ort, ziel.Ort + w.Ort[alt.Length..]);
                werte.RemoveAt(i);
                werte.InsertRange(i, objekt);
            }
        }
    };

    /// <summary>Umbenanntes Feld „Typ.alt“ → „Typ.neu“.</summary>
    public static Action<List<Wert>> UmbenanntesFeld(string alt, string neu) => werte =>
    {
        foreach (var ort in werte.Where(w => w.Feld == alt).Select(w => w.Ort).Where(o => o.EndsWith(alt[alt.IndexOf('.')..], StringComparison.Ordinal)).ToList())
        {
            var ziel = ort[..^(alt.Length - alt.IndexOf('.'))] + neu[neu.IndexOf('.')..];
            for (var i = 0; i < werte.Count; i++)
            {
                if (Darin(werte[i].Ort, ort))
                    werte[i] = werte[i] with { Ort = ziel + werte[i].Ort[ort.Length..], Feld = werte[i].Feld == alt ? neu : werte[i].Feld };
                if (werte[i].Text.StartsWith("= ", StringComparison.Ordinal) && Darin(werte[i].Text[2..], ort))
                    werte[i] = werte[i] with { Text = "= " + ziel + werte[i].Text[(2 + ort.Length)..] };
            }
        }
    };

    /// <summary>Umgerechnete Werte eines Feldes.</summary>
    public static Action<List<Wert>> UmgerechnetesFeld(string feld, Func<string, string> neu) => werte =>
    {
        for (var i = 0; i < werte.Count; i++)
            if (werte[i].Feld == feld)
                werte[i] = werte[i] with { Text = neu(werte[i].Text) };
    };

    /// <summary>Unterschiede je Feld mit dem ersten Ort; leer = alle Werte gleich.</summary>
    public static List<string> Unterschiede(IReadOnlyCollection<Wert> soll, IReadOnlyCollection<Wert> ist)
    {
        var fehlt = soll.ToDictionary(w => w.Ort, StringComparer.Ordinal);
        var unterschiede = new List<(string Feld, string Text)>();
        foreach (var wert in ist)
            if (!fehlt.Remove(wert.Ort, out var erwartet))
                unterschiede.Add((wert.Feld, $"{wert.Ort} = {wert.Text}, soll es nicht geben"));
            else if (erwartet != wert)
                unterschiede.Add((wert.Feld, $"{wert.Ort} = {wert.Text}, Soll {erwartet.Text}"));
        unterschiede.AddRange(fehlt.Values.Select(w => (w.Feld, $"{w.Ort} fehlt, Soll {w.Text}")));
        return [.. unterschiede.GroupBy(u => u.Feld, StringComparer.Ordinal).Select(g => $"{g.Key} ({g.Count()}): {g.First().Text}")];
    }
}
