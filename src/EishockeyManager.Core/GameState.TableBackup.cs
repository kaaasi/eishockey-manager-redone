using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Sicherung der Tabellenfelder nach dem letzten Spieltag, wenn ein Manager hinzugekommen ist.
/// </summary>
/// <remarks>
/// [ORIGINAL] Nach dem letzten Spieltag hält die Sicherung den Stand davor (0x50B45 kehrt ab DGROUP 0x7A9 = 45 zurück,
/// OriginalExport.League.cs). Kommt dann über „Neuer“ ein Manager hinzu, steht die Sicherung aller Sätze der Bundesliga und der
/// 2. Liga danach auf dem aktuellen Stand (FILE84A → FILE84B: Sätze 0–23, Punkte, Bilanz, Tore, Gegentore, Siege, Niederlagen;
/// FILE84 daraus gepatcht); die Sätze der Oberliga (24–35) behalten den Stand vor dem letzten Spieltag. [APPROX] Welcher Aufruf auf dem Weg 0x28165 → Hauptmenü (Datei 0x4574B–0x4576D, 0x44E6D) die
/// Sicherung schreibt, ist nicht gelesen; das Remake setzt sie beim Hinzufügen bis zum Ende der Saison.
/// </remarks>
public sealed partial class CompetitionModule
{
    /// <summary>Saison, in der die Sicherung nach dem letzten Spieltag den aktuellen Stand hält; −1 = keine.</summary>
    private int _tableBackupCurrentSeason = -1;

    /// <summary>Hält die Sicherung der Tabellenfelder den aktuellen Stand?</summary>
    internal bool TableBackupCurrent => _tableBackupCurrentSeason == _game.Season;

    /// <summary>Hinzugekommener Manager nach dem letzten Spieltag: Sicherung = aktueller Stand.</summary>
    internal void MarkTableBackupCurrent()
    {
        if (_game.Schedules.GetValueOrDefault(League.Bundesliga) is { Count: > 0 } plan && _game.PlayedMatchDays >= plan.Count)
            _tableBackupCurrentSeason = _game.Season;
    }

    /// <summary>Import: nach dem letzten Spieltag alle Sätze der Bundesliga und 2. Liga mit Sicherung = aktuellem Stand.</summary>
    internal void KeepTableBackupCurrent(OriginalSaveGame save)
    {
        _tableBackupCurrentSeason = -1;
        if (_game.Schedules.GetValueOrDefault(League.Bundesliga) is not { Count: > 0 } plan || _game.PlayedMatchDays < plan.Count)
            return;
        var table = save.Block("8257");
        // Punkte +0x00/+0x02, Tore +0x16/+0x18, Gegentore +0x1A/+0x1C, je Heim und Auswärts.
        int[] current = [0x00, 0x01, 0x16, 0x17, 0x1A, 0x1B];
        for (var slot = 0; slot < 2 * StartLeaguePlace.LeagueSize; slot++)
            foreach (var field in current)
                if (table[OriginalImport.TableField(0x825A + field, slot)] != table[OriginalImport.TableField(0x825A + field + 2, slot)])
                    return;
        _tableBackupCurrentSeason = _game.Season;
    }
}
