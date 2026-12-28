namespace EishockeyManager.Core;

/// <summary>
/// Energie +0x1B aller Kaderplätze der Manager (Sätze 0–3) und des Bundestrainers (Satz 5) an einem Spieltag.
/// </summary>
/// <remarks>
/// [ORIGINAL] Der Spieltagsablauf 0x36B5D ruft 0x84D7(0) vor den Spielen (Datei 0x36C4F), 0x37A62 ruft 0x84D7(1) vor jedem weiteren
/// Abschnitt der Minutenschleife (Datei 0x37A7D–0x37A86). Beide laufen über alle Kaderplätze (Datei 0x0865D–0x08744), auch wenn der Verein
/// an dem Termin nicht spielt, etwa an den WM-Tagen nach der Vereinssaison (FILE84 → TAG01: Manager 1 auf jedem Platz 0x56–0x5A). Die Werte der
/// spielenden Vereine schreibt danach das Spielende (<see cref="Player.RecordMatchSlot"/>).
/// [APPROX] Ein Freundschaftsspiel des Bundestrainers (0x30365) läuft im Original ebenfalls durch 0x36B5D; das Remake lässt die
/// Kaderplätze der Vereine dort stehen.
/// </remarks>
public sealed partial class SquadModule
{
    /// <summary>
    /// 0x84D7(0): Reihen aller Vereinsplätze auf 90 (<see cref="Club.PrepareLineEnergy()"/>), Kaderplätze aus der Belastung
    /// (Datei 0x086B2–0x086EE, <paramref name="prepared"/> = <see cref="MatchEngine.PreparedPlayerEnergy"/>).
    /// </summary>
    internal void PrepareMatchDayEnergy(Func<Player, int> prepared)
    {
        foreach (var club in _game.Clubs)
            club.PrepareLineEnergy();
        foreach (var player in EnergySlots())
            player.SetMatchEnergy(prepared(player));
    }

    /// <summary>
    /// 0x84D7(1): Erholung der Kaderplätze in der Drittelpause (Datei 0x086D6–0x086EE, <paramref name="recovered"/> =
    /// <see cref="MatchEngine.RecoveredEnergy"/>).
    /// </summary>
    internal void RecoverSlotEnergy(Func<int, int> recovered)
    {
        foreach (var player in EnergySlots())
            player.SetMatchEnergy(recovered(player.MatchEnergy));
    }

    private IEnumerable<Player> EnergySlots() =>
        _game.Clubs.Where(c => c.LineupOwner is not null).SelectMany(c => c.Players).Concat(_game.National.CoachSlots);
}
