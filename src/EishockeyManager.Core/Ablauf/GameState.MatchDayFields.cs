namespace EishockeyManager.Core;

/// <summary>
/// Felder, die der Spieltagsablauf 0x36B5D zu Beginn zurücksetzt und die bis zum nächsten Spieltag im Spielstand stehen bleiben.
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x36B5D (Datei 0x36B8E–0x36BBD) setzt je Anzeigereihe p = 0 … 3 DGROUP 0x233 + 2p = 0xFF und 0xA88D + p = 0xFF
/// (<see cref="CompetitionModule.ResetShownRows"/>); danach (Datei 0x36C4F) 0x84D7(0) für alle Vereinsplätze (Schleife bis 0x96) und alle
/// Kaderplätze (<see cref="SquadModule.PrepareMatchDayEnergy"/>, <see cref="SquadModule.PrepareMatchDayRecords"/>).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>[ORIGINAL] Beginn des Spieltagsablaufs 0x36B5D (siehe Klasse).</summary>
    /// <param name="preparedEnergy">Energie eines Kaderplatzes vor dem Spiel (<see cref="MatchEngine.PreparedPlayerEnergy"/>).</param>
    internal void BeginMatchDayFields(Func<Player, int> preparedEnergy)
    {
        Cups.ResetShownRows();
        Squads.PrepareMatchDayEnergy(preparedEnergy);
        Squads.PrepareMatchDayRecords();
    }
}

/// <summary>
/// Gewählter Block im Taktikbildschirm des Zugs (DGROUP 0xCAE3 + Zug, 6 Byte: Manager 0–4, Bundestrainer 5); die Bytes hält
/// <see cref="SquadModule.TacticsBlockOfTurn"/>.
/// </summary>
/// <remarks>
/// [ORIGINAL] Der Taktikbildschirm 0x47F2B liest beim Aufbau den Block des Zugs DGROUP 0xA70E (Datei 0x48324–0x4832E) und schreibt
/// ihn beim Klick auf einen Reiter zurück (Datei 0x48560–0x48570); sonst schreibt ihn niemand, er steht im Spielstand (FILE33–FILE39:
/// Manager 0 Block 1). Spielstart: 0. Beim Eingriff im Spiel ist 0xA70E der Manager des angeklickten Vereins bzw. 5 (Datei 0x54358–0x5435B).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Zugindex des Bundestrainers in DGROUP 0xA70E.</summary>
    internal const int NationalCoachTurn = 5;

    /// <summary>Block, den der Taktikbildschirm des Managers am Zug bzw. des Bundestrainers zeigt (0–3).</summary>
    public int TacticsBlock(bool national) => Squads.TacticsBlockOfTurn(national ? NationalCoachTurn : CurrentManager);

    /// <summary>Klick auf einen Reiter des Taktikbildschirms (siehe Klasse).</summary>
    internal void SetTacticsBlock(bool national, int block) => Squads.SetTacticsBlockOfTurn(national ? NationalCoachTurn : CurrentManager, block);
}
