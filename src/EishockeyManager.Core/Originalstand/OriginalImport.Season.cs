using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class SeasonModule
{
    /// <summary>
    /// (FILE72 München 69 69 55 / 70 70 48 statt 68 69 55 / 70 69 48): Nach dem Laden eines Stands mit
    /// 0x375 ≠ 0x376 an einem Tag mit Ereignis folgt auf die Neuaufstellung 0x426BC (nur mit „automatisch aufstellen“) im selben
    /// Schleifendurchlauf <c>0x952C(m, 0)</c> (Datei 0x54DAA): die Vereinsfelder stehen danach auf den Werten der neuen
    /// Aufstellung (<see cref="SeasonModule.WriteLineupTeamValues"/>). [APPROX] Nur für den Manager am Zug mit 0x375 ≠ 0x376 (dessen Neuaufstellung
    /// läuft beim Beginn des Zugs; die der übrigen Sätze bildet der Import nicht nach, FILE06 <c>OriginalExportRoundTripTests</c>);
    /// übrige Sätze behalten die gesicherten Felder, auch wenn die Wanderung 0x9D1B sie seit dem letzten Ereignistag bewegt hat.
    /// </summary>
    internal void ApplyLoadLineupValues(OriginalSaveGame save)
    {
        if (_game.National.WorldOnly || !_game.IsListChangeDay(_game.CurrentDay))
            return;
        for (var m = 0; m < _game.Managers.Count; m++)
        {
            if (m != _game.CurrentManager || save.Block("0375")[2 * m] == save.Block("0375")[2 * m + 1])
                continue;
            WriteLineupTeamValues(_game.Clubs[_game.Managers[m].ClubIndex]);
        }
    }

    // ---- (2) Nachspielen bis zum Tag des HOK -------------------------------------------------------------------

    /// <summary>
    /// Zeitleiste von Tag 0 bis vor den Tag des HOK, dazu dessen Tageswechsel (Zähler 0x3B7 = Tag + 1): Das HOK ist im Hauptmenü
    /// des Tages gesichert, nach dem Tagesabschluss, dem Takt 0x07169 und den Würfen des Listenwechsels, vor den Spielen
    /// (Datei 0x55204–0x552D3 und 0x54E71 liegen vor dem Menü 0x44E22). Ligaspieltage tragen danach die Ergebnisse des Originals, damit Tabelle,
    /// Play-off-Setzliste und Aufstiegsrunden dem HOK folgen. [APPROX] Pokale, Markt, Training und Finanzen laufen nach den
    /// Regeln des Remakes; was belegt ist, überschreibt <see cref="GameState.ApplyOriginal"/>.
    /// </summary>
    internal void ReplayTo(OriginalSaveGame save)
    {
        var target = OriginalImport.Day(save);
        if (target is < 0 or >= SeasonCalendar.Length)
            throw new InvalidDataException($"Tageszähler {target + 1} (DGROUP 0x3B7) außerhalb der Saison.");
        var steps = new List<SeasonStep>();
        if (target > 0 && _game.National.SkipToWorldCup() && _game.CurrentDay > target)
            throw new InvalidDataException($"„Nur Weltkugel“ vor der WM (Tag {target}) wird nicht unterstützt.");
        while (_game.CurrentDay < target)
        {
            var played = _game.Cups.PlayedMatchDays;
            ProcessDay(_game.CurrentDay, steps);
            if (_game.Cups.PlayedMatchDays != played)
                _game.Cups.SubstituteLeagueResults(save, _game.Cups.PlayedMatchDays);
            if (Phase is SeasonPhase.SeasonOver or SeasonPhase.GameOver)
                throw new InvalidDataException($"Saison endet beim Nachspielen vor Tag {target}.");
            _game.CurrentDay++;
        }

        foreach (var league in Enum.GetValues<League>())
            if (_game.Cups.Schedules[league].Count > 0 && OriginalImport.NextMatchDay(save, league) - 1 != Math.Min(_game.Cups.PlayedMatchDays, _game.Cups.Schedules[league].Count)
                && !_game.National.WorldOnly && !_game.RegularSeasonOver)
                throw new InvalidDataException(
                    $"Spieltag {OriginalImport.NextMatchDay(save, league)} (DGROUP 0x7A9) passt nicht zu Tag {target} ({_game.Cups.PlayedMatchDays} gespielt).");
        OpenDay(_game.CurrentDay); // Tageswechsel zum gesicherten Tag, vor dem Überschreiben mit den Werten des HOK
        _game.StartTurns();
    }
}
