namespace EishockeyManager.Core;

/// <summary>
/// Vereinssatz eines Landes und Managersatz 5 (Bundestrainer) rund um ein Länderspiel. [ORIGINAL] Der Spieltagsablauf 0x36B5D nimmt Länder
/// nirgends aus: Einsatz, Angriff, Reihen, Feldspieler und Strafbank bleiben wie bei den Vereinen im Satz des Landes stehen
/// (0x26–0x33), das nächste Länderspiel beginnt damit; die Spielabrechnung 0x544C0 rechnet auch Satz 5 ab. Beleg: Mitschnitt des WM-Tags TAG07 → AUTO08
/// (<c>verlauf/file80-weltkugel/zweite-saison/mitschnitt-auto08</c>), alle 1.848 rand- und 11.260 lrandom-Züge gleich.
/// </summary>
public static partial class MatchEngine
{
    /// <summary>Vereinssatz mit den Feldern vom letzten Spiel: Länder in <see cref="NationalModule.NationFieldTactics"/>, sonst der Verein.</summary>
    internal static Tactics FieldTactics(GameState game, Club club) =>
        TransferMarket.IsNationalTeam(club) ? game.National.NationFieldTactics(club.Index) : club.Tactics;
}

public sealed partial class MatchModule
{
    /// <summary>
    /// Spielabrechnung 0x544C0 für Satz 5, vor den Minuten. [ORIGINAL] Dieselbe Managerrunde wie bei den Vereinen (Datei
    /// 0x544D8–0x54BDE, nach den Managern): im Heimspiel des Landes die Zuschauerformel 0x3F185 (Datei 0x5464A), dann random(0, 4) je
    /// Kaderplatz für die eingespielte Reihe +0x02 (Datei 0x548D3) und im Heimspiel random(0, 135) (Datei 0x54B81). Satz 5 hat kein
    /// Stadion (Managersatz +0x116–0x13A, Eintritt +0xE4 an allen Ständen 0): Die Formel zieht zwölf Zahlen, das Ergebnis endet an der
    /// Kapazität 0 – keine Zuschauer, keine Einnahme (Konto TAG07 → AUTO08 unverändert). Mitschnitt Nr 807–848: random(641, 825),
    /// (183, 275), (110, 183) …, (1400, 1800), (150, 200), (200, 300).
    /// </summary>
    private void PrepareNationalGate(Club home, Club away, MatchCompetition competition)
    {
        if (_game.National.NationalCoach is not { } coach || (home.Index != coach.Nation && away.Index != coach.Nation))
            return;
        var atHome = home.Index == coach.Nation;
        if (atHome)
            _ = _game.Finances.Spectators(_game.Clubs[home.Index], _game.Clubs[away.Index], NoStadium(), _game.Cups.PlayedMatchDays + 1, _game.OriginalRandom,
                GateImportance(competition), _game.Managers[coach.Manager].Level);
        foreach (var member in coach.Squad)
            if (TransferRules.Random16(_game.OriginalRandom, 0, 4) == 0)
                member.Player.PlayedLine = coach.Formation.FindSlot(member.Player) is { } slot
                    ? slot.Role == Formats.PlayerRole.Goalkeeper ? 1 : slot.Block + 1
                    : 0;
        if (atHome)
            SquadSetup.Between(_game.OriginalRandom, 0, 4 * 30 + 15); // Sitz- und Stehplätze 0: kein Abzug von 30
    }

    /// <summary>Kein Stadion: Stufen, Plätze und Eintritt 0 wie im Managersatz 5.</summary>
    private static Stadium NoStadium()
    {
        var none = new Stadium { Seats = 0, Standing = 0, TicketPrice = 0 };
        none.SetLevel(StadiumFeature.Zustand, 0);
        return none;
    }

    /// <summary>
    /// Import: Felder vom letzten Länderspiel in den Vereinssätzen der Länder (Sätze 52–63), gelesen wie bei den Vereinen
    /// (<c>ApplyTeamValues</c>). Nach <c>ApplyNationalSquad</c>, weil die Taktik Deutschlands beim Bundestrainer liegt.
    /// </summary>
    internal void ApplyNationFields(Formats.OriginalSaveGame save, int[] clubOf)
    {
        var records = save.Block("far:9657");
        for (var slot = NationalTeams.First; slot <= NationalTeams.Last; slot++)
            _game.National.NationFieldTactics(clubOf[slot]).ImportMatchFields(
                records.AsSpan(slot * Formats.OriginalSaveGame.ClubRecordLength, Formats.OriginalSaveGame.ClubRecordLength));
    }
}
