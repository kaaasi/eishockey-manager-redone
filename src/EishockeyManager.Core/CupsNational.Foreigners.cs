using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Spielstand – Ausländerkennung der Poolplätze (<see cref="Player.IsForeigner"/>, Pool +0x13) beim Spielstart und am Saisonwechsel.
/// <list type="bullet">
/// <item>[ORIGINAL] Spielstart 0x5AF50: Nur ein Spieler von einem Datenbankplatz des Managervereins kommt mit dem ganzen Datenbanksatz
///   (0x14 Byte, Datei 0x5B137) samt Ausländer-Byte in den Pool. Gezogene Namen eines leeren Kaderplatzes (Datei 0x5B1AB) und der
///   freien Plätze (Datei 0x5B347) kopiert es nur als Text, +0x13 bleibt 0: FILE01 trägt 2 Ausländer, beide im Managerkader, 12
///   weitere Plätze mit Ausländernamen stehen auf 0.</item>
/// <item>[ORIGINAL] Saisonwechsel 0x5ACA0: Jeder freie Platz bekommt den ganzen Satz (Datei 0x5AED6), also das Byte seines neuen Namens;
///   Markt- und Managerplätze behalten ihres (FILE77 → FILE78, FILE84 → FILE85: JOORIS auf dem Markt weiter 0), ebenso freie Plätze,
///   deren Verein (+0x1D) ein Manager führt (Datei 0x5AD3C–0x5AD6E).</item>
/// </list>
/// </summary>
public sealed partial class GameState
{
    /// <summary>[REMAKE] Namen der Ausländer der Datenbank (Byte hinter Name[19]); das Original liest die Datenbank am Saisonwechsel neu.</summary>
    private readonly List<string> _foreignNames = [];

    /// <summary>Datenbanknamen der Ausländer merken (neues Spiel und Import).</summary>
    internal void KeepForeignNames(ClubDatabase database)
    {
        _foreignNames.Clear();
        _foreignNames.AddRange(database.Clubs.SelectMany(c => c.Players).Where(p => p.IsForeigner).Select(p => p.Name).Distinct());
    }

    /// <summary>Kennung beim Spielstart, nach dem Aufbau von Pool und Managerkadern (siehe Klasse).</summary>
    internal void SetStartForeigners(ClubDatabase database)
    {
        KeepForeignNames(database);
        foreach (var slot in TransferMarket.Pool)
        {
            var own = slot.Owner == PoolOwner.Taken && Clubs.FirstOrDefault(c => c.Players.Contains(slot.Player)) is { } club
                ? database[ClubIdentity.Of(database, club)].Players
                : [];
            slot.Player.IsForeigner = own.Any(p => p.IsForeigner && p.Name == slot.Player.Name && p.Role == slot.Player.Role);
        }
    }

    /// <summary>Kennung am Saisonwechsel: die Plätze, die 0x5ACA0 neu benennt, nach dem Umbenennen (siehe Klasse).</summary>
    internal void RenewForeigners(IEnumerable<PoolSlot> renamed)
    {
        var names = _foreignNames.ToHashSet(StringComparer.Ordinal);
        foreach (var slot in renamed)
            slot.Player.IsForeigner = names.Contains(slot.Player.Name);
    }
}
