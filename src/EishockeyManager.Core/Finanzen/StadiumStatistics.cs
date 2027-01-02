namespace EishockeyManager.Core;

public sealed partial class ManagerFinance
{
    /// <summary>Wird beim ersten Heimspiel angelegt (Spielstände bis Schema 6 haben keine Statistik).</summary>
    private StadiumStatistics? _homeStatistics;

    /// <summary>Zuschauerstatistik der laufenden Saison (<see cref="StadiumStatistics"/>).</summary>
    internal StadiumStatistics HomeStatistics => _homeStatistics ??= new StadiumStatistics();
}

public sealed partial class FinanceModule
{
    /// <summary>[ORIGINAL] 0x9698: Mit weniger als neun Aufgestellten gilt eine Mannschaft als nicht spielfähig.</summary>
    public const int MinimumPlayers = 9;

    /// <summary>[ORIGINAL] 0x5447D–0x544B2: Abzug 200.000 DM (DGROUP 0x79D/0x7A1: · 3 / 1 = 600.000 Drittel).</summary>
    public const long ShortHandedPenalty = 200_000;

    /// <summary>[ORIGINAL] Meldung aus DGROUP 0x54E9 (Aufruf 0x54462).</summary>
    public const string ShortHandedMessage = "Weniger als neun Spieler!";

    /// <summary>
    /// Nicht spielfähig: weniger als <see cref="MinimumPlayers"/> Spieler aufgestellt. [ORIGINAL] 0x952C/0x9690: gezählt
    /// werden über 0x149D:0x89 (Datei 0x388F6) die Kaderplätze mit Aufstellungsposition (+0x15) und „eingesetzt“
    /// (+0x0A); bei weniger als neun setzt das Original den Managerwert 0x974B auf 100, sonst auf 20–40.
    /// [ORIGINAL] A189, Verletzte: +0x15 bleibt, +0x0A = 0 (Datei 0x5C50, FILE05 → FILE24 STEFAN 3S, CHAIDAROV 1S);
    /// gezählt wird beides, der Verletzte zählt also nicht – wie hier über <see cref="Player.Available"/>. Auch im Handmodus
    /// und bei Verletzung außerhalb des Spiels belegt (FILE36 MENDE, FILE37 HEISS: +0x0A gelöscht, Reihe bleibt; re-runde-14.md).
    /// [ORIGINAL] Gesperrte: kein Stand mit Sperre über Spiele (FILE34–41: „GESP.“ nur im Spiel); die Auswahl 0x42838 schließt +0x09 &amp; 3 (beide Bits) aus; die Sperre löscht +0x0A (Datei 0x35BFD–0x35C0C, 0x07612–0x0761C), Zählung Datei 0x3896F–0x38986.
    /// </summary>
    public bool IsShortHanded(Club club) => club.Players.Count(club.IsFielded) < MinimumPlayers;

    /// <summary>
    /// Spielwertung bei weniger als neun Spielern, vor den Spielen eines Tages (Aufruf aus <c>ProcessDay</c>):
    /// markiert die Vereine nicht entlassener Manager, die nicht spielfähig sind (<see cref="IsShortHanded"/>).
    /// [ORIGINAL] Spieltagsablauf 0x36DC5–0x36DE9 (Liga) und 0x36F9C ff. (Spiele mit Teilnehmerzahl): Liefert die
    /// Spielabrechnung 0x544C0 1 (Heimmanager) bzw. 2 (Gastmanager), trägt 0x36D2A das Spiel ohne Spielberechnung als
    /// 0:2 bzw. 2:0 ein. Zwischen Markierung und Abrechnung ändert sich die Aufstellung nur durch Verletzungen im Spiel
    /// (0x38B8F, danach <see cref="PlayerInjuries.AfterMatch"/>; [ORIGINAL] während der Spiele ist die Einstellung
    /// „automatisch aufstellen“ aus, der Aufruf 0x426BC aus 0x53C57 wirkt nicht – neu aufgestellt wird erst nach den Spielen,
    /// Taktik-Befund 375h; berichtigt A190);
    /// gespielte Paarungen rechnet die Vorbereitung vor dem Spiel ab (<c>MatchGate.cs</c>, [ORIGINAL] wie 0x544C0), die
    /// Abrechnung danach prüft nur noch gewertete oder nicht vorbereitete Spiele (Stand nach dem Spiel). [ORIGINAL] A695
    /// (docs/archiv/analyse/re-abweichungen.md F08, f08_abrechnung.py): keine Abweichung im Ergebnis – nicht vorbereitet sind nur
    /// Spielwertung und direkte Aufrufe ohne Spiel, und ohne Spiel ändert sich die Aufstellung nicht.
    /// Sind beide Vereine nicht spielfähig, entscheidet <see cref="HomeForfeits"/> (A191).
    /// </summary>
    internal void MarkShortHandedClubs()
    {
        _game.Matches.ClearPreparedGates(); // Vorbereitungen des Vortags verfallen (MatchGate.cs)
        foreach (var club in _game.Clubs)
            club.SetForfeitsMatch(false);
        foreach (var manager in ActiveManagers)
            _game.Clubs[manager.ClubIndex].SetForfeitsMatch(IsShortHanded(_game.Clubs[manager.ClubIndex]));
    }

    private IEnumerable<Manager> ActiveManagers => _game.Seasons.ActiveManagers;

    /// <summary>
    /// Spielwertung: true, wenn der Heimverein das Spiel 0:2 verliert, false bei 2:0 bzw. ohne Wertung. A191: [ORIGINAL] 0x544C0
    /// prüft die Manager in Indexreihenfolge (Schleife [bp−0x1] ab Datei 0x544D1): der erste Manager mit dem Heimverein und
    /// Managerwert 100 (Datei 0x5457D–0x5459C) → Rückgabe 1 (0:2), mit dem Gastverein → Gastzweig ab Datei 0x54767, Rückgabe 2
    /// (2:0). Sind beide Managervereine nicht spielfähig, verliert also der Verein des Managers mit dem kleineren Index – nicht
    /// immer der Heimverein. Die Strafe zahlt nur dieser Manager (<see cref="SettleMatchGate"/> endet ebenso nach der ersten).
    /// </summary>
    internal bool HomeForfeits(Club home, Club away) =>
        home.ForfeitsMatch && (!away.ForfeitsMatch || FirstManagedClub(home, away) != away);

    /// <summary>
    /// Hat die Paarung einen Managerverein, dessen Manager als erster an der Reihe und spielfähig ist? [ORIGINAL] Nur dann setzt 0x544C0 einen
    /// Merker 0xA729 + m (Datei 0x545A6/0x547C7): Mit Managerwert 100 kehrt es vorher zurück (Datei 0x54589/0x547AA), auch vor einem zweiten
    /// Manager der Paarung.
    /// </summary>
    internal bool FirstManagerCanPlay(Club home, Club away) => FirstManagedClub(home, away) is { ForfeitsMatch: false };

    /// <summary>Verein des ersten Managers (Indexreihenfolge), der an der Paarung beteiligt ist, oder null.</summary>
    private Club? FirstManagedClub(Club home, Club away) => ActiveManagers.Select(m => m.ClubIndex)
        .Select(index => index == home.Index ? home : index == away.Index ? away : null).FirstOrDefault(club => club is not null);

    /// <summary>
    /// Spielabrechnung eines Spiels für die Manager beider Vereine (Aufruf aus <see cref="GameState.SettleHomeMatch"/>).
    /// [ORIGINAL] 0x544C0 ff., Schleife über die Manager in Indexreihenfolge:
    /// <list type="bullet">
    /// <item>Manager des Heimvereins nicht spielfähig (<see cref="IsShortHanded"/>): Meldung „Weniger als neun Spieler!“,
    ///   200.000 DM Abzug (0x54420), keine Zuschauer, kein Eintritt, keine Statistik; die Abrechnung endet (0x54595).</item>
    /// <item>sonst Zuschauer und Eintritt (0x5464A); bei Ligaspielen die Zuschauerstatistik (0x54664).</item>
    /// <item>Manager des Gastvereins nicht spielfähig: dieselbe Strafe (0x547B6); die Abrechnung endet.</item>
    /// </list>
    /// [ABWEICHUNG] Die Meldung kommt in den Posteingang statt als Fenster, der Abzug steht im Finanzbuch unter „Strafen“
    /// (das Original zieht ihn ohne Buchungsart vom Konto ab). Die Spielwertung 0:2 bzw. 2:0 des Originals (Datei
    /// 0x36DC5–0x36DE9) setzt <see cref="MarkShortHandedClubs"/> vor den Spielen des Tages.
    /// [APPROX] Entlassene Manager (<see cref="Manager.Dismissed"/>, Entlassung selbst ist [APPROX]) prüft die Abrechnung
    /// nicht mehr: Sie führen keinen Verein, zahlen also keine Strafe; Eintritt wie bisher.
    /// </summary>
    internal void SettleMatchGate(int home, int away, int tableMatchDay, int importance, bool leagueMatch)
    {
        if (_game.Matches.SettlePreparedGate(home, away, tableMatchDay, importance, leagueMatch)) // Zuschauer vor dem Spiel (MatchGate.cs)
            return;
        foreach (var manager in _game.Managers)
        {
            if (manager.ClubIndex == home)
            {
                if (!manager.Dismissed && IsShortHanded(_game.Clubs[home]))
                {
                    PenalizeShortHanded(manager);
                    return;
                }
                var spectators = Spectators(_game.Clubs[home], _game.Clubs[away], _game.Finance(manager).Stadium, tableMatchDay, _game.OriginalRandom, importance, manager.Level);
                _game.Matches.BookGate(manager, spectators, away, leagueMatch);
            }
            if (manager.ClubIndex == away && !manager.Dismissed && IsShortHanded(_game.Clubs[away]))
            {
                PenalizeShortHanded(manager);
                return;
            }
        }
    }

    internal void PenalizeShortHanded(Manager manager)
    {
        NotifyUndated(manager, ShortHandedMessage); // [ORIGINAL] 0x4BCCC zieht nicht (kein Datumswurf)
        _game.Book(manager, FinanceCategory.Strafen, -ShortHandedPenalty);
    }

    /// <summary>Saisonwechsel der Zuschauerstatistik. [ORIGINAL] 0x55A86 (Saisonwechsel, vor der neuen Kostenstufe 0x563C0).</summary>
    internal void StartStadiumStatisticsSeason()
    {
        foreach (var manager in _game.Managers)
            manager.FinanceData?.HomeStatistics.NewSeason();
    }
}

public sealed partial class Club
{
    /// <summary>
    /// Managerverein heute nicht spielfähig (weniger als neun Spieler, <see cref="FinanceModule.MarkShortHandedClubs"/>):
    /// <see cref="MatchEngine.PlayWithEvents"/> (und <see cref="MatchEngine.Play"/>) wertet sein Spiel ohne Berechnung
    /// 0:2 bzw. 2:0. Wird vor den Spielen jedes Tages neu gesetzt und im Spielstand mitgesichert (seit Schema 9; Kommentar
    /// berichtigt).
    /// </summary>
    internal bool ForfeitsMatch { get; private set; }

    internal void SetForfeitsMatch(bool value) => ForfeitsMatch = value;
}
