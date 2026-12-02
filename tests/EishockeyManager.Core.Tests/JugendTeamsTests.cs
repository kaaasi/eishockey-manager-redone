using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Jugendteams nach em.exe (Spur geld Teil 3, G2): Startwerte (Datei 0x29B76–0x29BC1, #327), Ligaspieltag (Datei 0x39DEC)
/// und Saisonwechsel (Datei 0x3A13B). Inventur A049, F085, F086.
/// </summary>
public class JugendTeamsTests
{
    private const int LastLeagueDay = 147;

    private static GameState Create(League startLeague, int club = 2, int seed = 3)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Test", ClubIndex = club, StartLeague = startLeague });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>Regression #327: das Ligabyte der Jugend ist die Start-Liga (DGROUP 0x11A), nicht die Liga des Vereins.</summary>
    [Fact]
    public void Start_YouthLeagueIsTheSetupStartLeague()
    {
        var game = Create(League.ZweiteLiga, club: 42); // Verein ohne Liga → Oberliga
        Assert.All(game.Finance(game.ActiveManager).Youth, t => Assert.Equal((2, 6), (t.League, t.Rank)));
    }

    [Theory]
    [InlineData(League.Bundesliga, 80)]
    [InlineData(League.ZweiteLiga, 66)]
    [InlineData(League.Oberliga, 52)]
    public void Start_StrengthFollowsTheStartLeague(League startLeague, int expected)
    {
        var game = Create(startLeague);
        Assert.All(game.Finance(game.ActiveManager).Youth, t => Assert.Equal(expected, t.Strength));
    }

    /// <summary>
    /// Regression A049/F086: im Saisonwechsel steigen Platz 1–2 auf (Start als 11./12.), Platz 12 ab (Start als 2.), sonst
    /// Neustart auf Platz 6; in der 1. Liga bzw. 3. Liga bleibt die Liga. Gesetzt nach dem letzten Ligaspieltag: danach
    /// bewegt sich im Original nichts mehr bis zum Saisonwechsel.
    /// </summary>
    [Fact]
    public void SeasonChange_PromotesTopTwo_RelegatesTwelfth_RestartsOthersSixth()
    {
        var game = TestGames.Create(5);
        var me = game.Managers[0];
        for (var guard = 0; game.FinanceDay <= LastLeagueDay; guard++)
        {
            Assert.True(guard < 1000);
            me.Money = Math.Max(me.Money, 1_000_000);
            game.Continue();
        }
        var youth = game.Finance(me).Youth;
        youth[0].MoveTo(1 * YouthTeam.TeamsPerLeague + 1); // 2. Platz 2. Liga
        youth[1].MoveTo(1 * YouthTeam.TeamsPerLeague + 11); // 12. Platz 2. Liga
        youth[2].MoveTo(0 * YouthTeam.TeamsPerLeague + 3); // 4. Platz 1. Liga
        for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 1000);
            me.Money = Math.Max(me.Money, 1_000_000);
            game.Continue();
        }
        // Spur kader-rest Teil 3 (R15-E2 = C): [ORIGINAL] Der Jugendwechsel 0x3A13B läuft am 29. April (Datei 0x55889, Saisonwechsel
        // Schritt 3) vor dem Fenster „Saisonende“ (Datei 0x5645D), das die Junioren-Stärke für die Jugend am Saisonende liest – auf dem
        // Bildschirm „Saisonende“ also schon gewechselt, beim Saisonwechsel nicht noch einmal. Vorher hier „vor dem Saisonwechsel
        // unverändert“ (2/2) und Wechsel erst in StartNextSeason. Rückschaltprobe: Quellen von 1b63121 + dieser Test → rot (2, 2).
        Assert.Equal((1, 12), (youth[0].League, youth[0].Rank));
        Assert.Equal((3, 2), (youth[1].League, youth[1].Rank));
        Assert.Equal((1, 6), (youth[2].League, youth[2].Rank));
        game.StartNextSeason();
        Assert.Equal((1, 12), (youth[0].League, youth[0].Rank));
        Assert.Equal((3, 2), (youth[1].League, youth[1].Rank));
        Assert.Equal((1, 6), (youth[2].League, youth[2].Rank));
    }

    [Theory]
    [InlineData(2, 1, 1, 11)]
    [InlineData(3, 2, 2, 12)]
    [InlineData(1, 1, 1, 6)] // 1. Liga: kein Aufstieg
    [InlineData(1, 12, 2, 2)]
    [InlineData(3, 12, 3, 6)] // 3. Liga: kein Abstieg
    [InlineData(2, 3, 2, 6)]
    [InlineData(2, 11, 2, 6)]
    public void SeasonChange_Table(int league, int rank, int expectedLeague, int expectedRank)
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        var team = game.Finance(me).Youth[0];
        (team.League, team.Rank) = (league, rank);
        game.YouthSeasonChange(me);
        Assert.Equal((expectedLeague, expectedRank), (team.League, team.Rank));
    }

    /// <summary>[ORIGINAL] 0x3A1A3–0x3A207: für t = 2, 1 Stärke[t] = (2 · Stärke[t] + Stärke[t − 1]) / 3, Schüler unverändert.</summary>
    [Fact]
    public void SeasonChange_YoungerTeamMovesUp()
    {
        var game = TestGames.Create();
        var me = game.ActiveManager;
        var youth = game.Finance(me).Youth;
        (youth[0].Strength, youth[1].Strength, youth[2].Strength) = (30, 61, 85);
        game.YouthSeasonChange(me);
        Assert.Equal((30, 50, 77), (youth[0].Strength, youth[1].Strength, youth[2].Strength));
    }

    /// <summary>
    /// Je Ligaspieltag ändert sich die Stärke um höchstens 1 (Klemme 10–85) und der Platz um höchstens T ≤ 4 (Datei 0x3A0CF);
    /// an Tagen ohne Ligaspiel bewegt sich nichts (Kalenderbit 0–2, Datei 0x55008).
    /// </summary>
    [Fact]
    public void MatchDay_StepsAreBounded_AndOnlyOnLeagueDays()
    {
        var game = TestGames.Create(5);
        var me = game.Managers[0];
        var youth = game.Finance(me).Youth;
        game.SetYouthFunding(me, YouthTeamKind.Junioren, YouthTeam.MaxFunding(YouthTeamKind.Junioren));
        var moved = 0;
        var leagueDays = SeasonCalendar.DaysOf(DayEvents.League).ToHashSet();
        for (var guard = 0; game.FinanceDay <= LastLeagueDay + 20; guard++)
        {
            Assert.True(guard < 1000);
            me.Money = Math.Max(me.Money, 1_000_000);
            var before = youth.Select(t => (t.Strength, t.Position)).ToArray();
            var from = game.CurrentDay;
            game.Continue();
            // Runde 22, Spur wettbewerbe-regeln Teil 2 (A384/A670, R15-E2 = C): Die Jugend eines Tages läuft nach dessen Menüs
            // (Datei 0x55003–0x5502C), ein Fortsetzen rechnet also die Ligaspieltage vom Halt (einschließlich) bis zum nächsten
            // Halt (ausschließlich); vorher die Tage nach dem Halt bis einschließlich des nächsten (Finanztag), dazu Tag 0 im ersten
            // Schritt. Rückschaltprobe: alter Code + dieser Test → rot (Stärke ändert sich an einem Halt ohne gezählten Tag).
            var days = Enumerable.Range(from, game.CurrentDay - from).Count(leagueDays.Contains);
            for (var t = 0; t < youth.Length; t++)
            {
                Assert.InRange(youth[t].Strength, YouthTeam.MinStrength, YouthTeam.MaxStrength);
                Assert.InRange(Math.Abs(youth[t].Strength - before[t].Strength), 0, days);
                // Platz bleibt in der Liga (Klemme 0–11), höchstens 4 Plätze je Ligaspieltag
                Assert.Equal(youth[t].League, before[t].Position / YouthTeam.TeamsPerLeague + 1);
                Assert.InRange(Math.Abs(youth[t].Position - before[t].Position), 0, 4 * days);
                if (youth[t].Position != before[t].Position)
                    moved++;
            }
        }
        Assert.True(moved > 0, "kein Platz bewegt");
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel): ohne Förderung sinkt die Stärke Richtung 40, mit voller Förderung steigt sie
    /// Richtung 90 (Deckel 85); Plätze und Ligen bleiben gültig, zwei gleiche Läufe ergeben dieselben Stände.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_StrengthFollowsFunding(bool active)
    {
        string Run()
        {
            var game = Create(active ? League.Oberliga : League.Bundesliga, seed: 5);
            var me = game.Managers[0];
            var youth = game.Finance(me).Youth;
            var start = youth[2].Strength;
            if (active)
                foreach (var kind in Enum.GetValues<YouthTeamKind>())
                    game.SetYouthFunding(me, kind, YouthTeam.MaxFunding(kind));
            var log = new List<string>();
            for (var change = 0; change < 4; change++)
            {
                for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
                {
                    Assert.True(guard < 1000, "Saisonende nicht erreicht");
                    me.Money = Math.Max(me.Money, 1_000_000);
                    if (active)
                        TestSeason.KeepSquad(game, me, extendExpired: true); // R12K-03: Abdruck mit gehaltenem Kader
                    game.Continue();
                }
                game.StartNextSeason();
                foreach (var team in youth)
                {
                    Assert.InRange(team.League, 1, YouthTeam.Leagues);
                    Assert.InRange(team.Rank, 1, YouthTeam.TeamsPerLeague);
                    log.Add($"{change}:{team.Kind}:{team.League}/{team.Rank}/{team.Strength}");
                }
            }
            foreach (var team in youth)
                if (active)
                    Assert.True(team.Strength >= start + 15, $"{team.Kind}: {start} → {team.Strength}");
                else
                    Assert.True(team.Strength <= start - 15, $"{team.Kind}: {start} → {team.Strength}");
            return string.Join(";", log);
        }

        var run = Run();
        Assert.Equal(run, Run());
        // R11G-03: Sollwert des Protokolls (Seed 5, 4 Saisonwechsel) – Abdruck der Spur geld Teil 3 für Platz- und Stärkeverlauf.
        // Integration Runde 12: neu ermittelt, weil wettbewerbe-spiel (A184 Belastung, A174 Computervereine) die Ligaergebnisse und
        // damit den Zufallsverbrauch vor der Jugendrechnung ändert; Richtung (aktiv ≥ +15, passiv ≤ −15) unverändert geprüft.
        // Integration Runde 12 (+ kader-transfer): erneut neu, U4/U5/U9 ändern Ligaergebnisse und Zufallsverbrauch.
        // Runde 22, Spur einzelpunkte (A421): neu – andere Werbeangebote verschieben Konten und Ligaverlauf (Bisect: 7b428f4); Richtung unverändert geprüft.
        Assert.Equal(active ? ExpectedActive : ExpectedPassive, run);
    }

    // kader-start Teil 2 (U15-a, L13): neu – der fest gewählte Verein tauscht beim Spielstart in die Start-Liga (Datei 0x29CF2, auch innerhalb der Bundesliga); Zufallsverbrauch und Teamwerte ab Spielstart anders.
    // kader-start Teil 3 (R-K5, L13): neu – Satzfolge vor der Spielvorbereitung aus dem Spielstart-Seed (Datei 0x43A17), Zufallsplatz des Starttauschs als Satzplatz.
    // Runde 14, nationalteam Teil 4 (#664): neu ab Saison 1 – der aktive Manager wird nicht Bundestrainer, die WM läuft trotzdem
    // in der WM-Schleife (Datei 0x55570–0x55740: kein Training, kein Markt außer nach bestimmten WM-Tagen (dort 224/228, falsch),
    // keine Wanderung); Saison 0 unverändert. Gegenprobe: Schleife nur mit Bundestrainer (alter Stand) → alter Wert.
    // Review #674 (R14NT4-01/-05, #675): neu ab Saison 0 – (c) der WM-Schleife nach den WM-Spielen der Tage 216, 220 und 230
    // (Zähler 0x3B7 = Tag + 1) samt Markt-Verfall 0x071BB und ohne Listenwechsel; Takttage (Wanderung, Talentsuche) und Heilung
    // des Hauptwegs mit dem Zähler (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …). Gegenprobe: nur der Hauptweg zurück → weder alter
    // noch neuer Wert, beide Teile wirken.
    // Nachprüfung #681 (R14NT4N-01): neu – der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler 217) rechnet wie im Original den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche, Training/Markt/Verträge nach den Remake-Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die Schleife; anderer Zufallsverbrauch ab dem 14. April jeder Saison. Gegenprobe: nur Core-Änderung zurück (Testdateien neu) → alter Wert. Saison 0 unverändert, Richtung (≥ +15) weiter geprüft.
    // kader-start Runde 14 Teil 2b (Herkunft berichtigt, Review R14KS-04): neu durch die neuen Spielerfelder im Abdruck (Zähler und
    // Überträge je Wettbewerb, StoredTableRank), den Spielerwert je Wettbewerb (A135) und das Tabellenfeld der Zuschauerformel
    // (A046, aktive Läufe). Taktik 375h ändert keinen Abdruck (Rückmutation im Review).
    // Merge #669 (kader-start) in #672: neu ermittelt, beide Änderungen wirken (jeweils allein → deren Wert).
    // Fixlauf #676: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte. Saison 0 unverändert, Richtung weiter geprüft.
    // Merge main (#672) in #683: neu ermittelt, beide Ursachen wirken – #672 (Tageszähler 0x3B7, WM-Schleife ohne Bundestrainer) und
    // #676 (Halbfinale nach 0x144). Gegenproben: alte Paarung (Playoffs.cs von e5fe46f) → Wert von main; alter Tagesablauf
    // (src-Änderungen von #672 zurück) → Wert von #683 am Head 84fe66c.
    // #678/#679 (Tagestakt Hauptweg): neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert). Richtung (≥ +15) weiter geprüft.
    // Merge main (#683) in #688: neu ermittelt, beide Ursachen wirken – #683 (Halbfinale nach 0x144) und #688 (Tagestakt Hauptweg).
    // Gegenproben: #683 zurück (Playoffs.cs, OriginalImport*.cs, SaveGame.cs von ca47ff0) → Wert von #688 am Head ca47ff0;
    // alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs, GameState.Manager.cs von 4e72f01, Training Mi/So) → Wert von main.
    // Review #688 (R688-03/-04/-05, Fixlauf Leitstelle Runde 14): neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel
    // nach dem Halt (SeasonFlow.RunDays ohne OpenDay) → Wert des Merge-Stands 5245767. Ursache allein R688-05 (Saisonwechsel behält die Markt-Plätze, kein Listenwechsel 0x494EF; Gegenprobe nur alter StartSeason
    // → Wert 5245767). Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager, Sommerpause
    // und entlassene Manager einzeln zurück → gleicher Wert.
    // Nutzer 09.11.2026 („Sommerpause wie im Original“): neu – Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf
    // Monatsabschlüsse, Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    // Saisonbeginns danach (0x56650). Gegenprobe: ohne Tagesabschluss der Sommerpause → Wert von f98f22f.
    // Nachprüfung #691 (R688S-01, Leitstelle Runde 14): neu – Sommerpause ab Zähler 234 = 1. Mai (Datei 0x26F55 setzt 233, 0x564BC zählt
    // weiter), kein Tagesabschluss des 30. April (Werbeangebote am Monatsletzten, April-Abschluss, Börse): anderer Zufallsverbrauch ab
    // dem 1. Mai; Saison 0 unverändert, Richtung weiter geprüft. Gegenprobe: Start 233 zurück → alter Wert.
    // Runde 15, Spur tagesablauf (#699 Punkt 2, Entscheidung Nutzer R15-E1 = A): neu – Tag 0 jeder Saison wird vor dem ersten Menü
    // geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204): Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den
    // 10. September (Zinskonto, Werbeangebote, Bewertung, Börse), Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0
    // weiter nach dem Menü. Anderer Zufallsverbrauch ab dem ersten Tag. Rückschaltprobe: Teil-1-Quellen von 4194e9d → alle alten Werte.
    // Runde 15, Spur kader (#698, A134, R204, R15-E3 = C; Fixlauf nach Rebase auf tagesablauf #725): neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: Quellen (src/) von main 2f9cc99 → Wert von main.
    // Ursache (Review #741 P3-2): allein Teil 1 – nur JoinSeasonEndYouth zurück → Wert von main, passiv und aktiv; Teil 2, Teil 3
    // und R15-E3 wirken nur zusammen mit den Junioren.
    // Runde 15, Spur abgleich-fix (#730, R15-E2 = C): neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56,
    // cbw): ab 128 → 50 statt bis 150; andere Belastung, Spielenergie und Ergebnisse ab dem ersten Training. Rückschaltprobe:
    // Squad.Training.cs von 18972c0 → alte Werte.
    // #772 (Spur abgleich-rest, Runde 16): neu – Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert 60/40 über die Stärke 0x368B1, Angriffsbits aus dem letzten Spiel); andere Ergebnisse ab dem ersten Spieltag. Gegenprobe: ohne PrepareMatch → alter Wert.
    // Danach Spur pool (#743, Fixlauf auf main 846e515, R15-E2 = C): neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE),
    // 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs von 846e515
    // → Wert nach #772.
    // Runde 17, Spur pruefung-karte (#784, R15-E2 = C): neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast
    // gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49); andere Gast-Einsätze, Ergebnisse und
    // Zufallsverbrauch. Rückschaltprobe: MatchEngine.Preparation.cs von e1476e6 → alte Werte.
    // Runde 17, Spur wettbewerbe-rest Teil 3 (A113/A142, R15-E2 = C): neu – Liga-Spielplan über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-
    // Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen ab dem ersten Spieltag. Rückschaltprobe: src/ von 8e49168
    // → Wert von Teil 2.
    // Fixlauf nach Rebase auf main 3cd9169 (#784 und wettbewerbe-rest zusammen, R15-E2 = C): auf dem gemeinsamen Stand neu
    // gezogen. Rückschaltprobe: src/ von 3cd9169 (ohne wettbewerbe-rest) + dieser Test → rot.
    // Runde 17, Spur kader-rest (A130, A066, R15-E2 = C): neu – Startbelastung der Managerkader random(80, 120) wie jeder neue
    // Kaderplatz (Datei 0x42E4C–0x42E5E) statt Energie 50–80, und die Verletzung senkt die Poolform statt der Form des Kaderplatzes
    // (Datei 0x05B34); andere Spielstärke, Ergebnisse und Zufallsverlauf ab dem ersten Spiel bzw. der ersten Verletzung.
    // Rückschaltprobe: Player.Factory.cs/Squad.Setup.cs/MatchEngine.Injuries.cs von e1476e6 → Werte davor.
    // Fixlauf kader-rest nach Rebase auf main 1d83cc0 (#790 wettbewerbe-rest, #793 re-livespiel-2 und kader-rest zusammen, R15-E2 = C):
    // auf dem gemeinsamen Stand neu gezogen. Rückschaltprobe: src/ von 1d83cc0 (ohne kader-rest) + dieser Test → rot.
    // Runde 18, Spur abgleich-dosbox Teil 2 (#773, R15-E2 = C): neu – 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus
    // (LRandomCycle; Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere
    // Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel. Rückschaltprobe: MatchEngine.Original.cs von 5367ba8 → alte Werte.
    // Runde 20, Spur pruefung-karte Teil 2 (#872, R15-E2 = C): neu – die Reihen auf dem Eis bleiben aus dem Vorspiel stehen
    // (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken,
    // Ergebnisse und Zufallsverlauf ab dem zweiten Managerspiel. Rückschaltprobe: MatchEngine.Live.cs ohne die Zuweisung
    // DefenseLine/AttackLine → alte Werte.
    // Runde 21, Spur start-lader (A106/A108, R21-D2 = A): neu – Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle
    // (Datei 0x439BB vor der Spielvorbereitung 0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und
    // Wanderung des Spielstarts (Datei 0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem
    // Spielstart. Rückschaltprobe: src/ von 40f67fc (ohne start-lader) + dieser Test → rot (alte Werte).
    // Runde 21, Spur teamwert-aufstellung (A080, R21-D2 = A): neu – die Spielvorbereitung 0x8365 vergleicht beim Managerverein die
    // Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern
    // auf dem Eis; anderer Einsatz und Angriff der Automatik beider Vereine, andere Ergebnisse und Zufallsverlauf ab dem ersten
    // Managerspiel. Rückschaltprobe: MatchEngine.Live.cs von f3490bd + dieser Test → rot (alte Werte).
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Tageslauf 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel. Rückschaltprobe: src/ von faa64d2 + dieser Test → rot (alte Werte).
    // Spur national Rebase auf Schema 57 (Runde 22, R21-D2 = A, R15-E2 = C): Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu kaderplatz-werte; neu gegen c58e738e. Rückschaltprobe: src/ von c58e738e + dieser Test → rot (alte Werte).
    // Spur transfer-pool Fixlauf Rebase auf main 4a3a724 (Runde 22, R21-D2 = A, R15-E2 = C): Verletzung außerhalb des Spiels je Kaderplatz
    // im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung
    // (A713, Datei 0x07C7E) ändern den Zufallsverlauf; neu gegen 4a3a724. Rückschaltprobe: src/ von 4a3a724 + dieser Test → rot.
    // Spur einzelpunkte Fixlauf Rebase auf main 21f341a (Runde 22, R21-D2 = A, R15-E2 = C): neu – A672 (Feldspieler im Tor, Datei 0x42718–0x42777),
    // A665 (Platztausch bei Zwangsabstieg), A582 (Kündbar der Werbeverträge) und A104 ändern Spielrechnung bzw. Zufallsverbrauch; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von 21f341a + dieser Test → rot (alte Werte).
    // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R21-D2 = A, R15-E2 = C): neu – die Regeln der Spur (Teil 1
    // #925/A873, A838, A105/A836, A071; Teil 2 Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom #897; Teil 3 A101, A677,
    // A553) zusammen mit kader-regeln, transfer-pool und einzelpunkte ändern Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von f7f0410 + dieser Test → rot (alte Werte), src/ von 3ca753a + dieser Test → rot.
    // Spur saison-geld Teil 1 (Runde 25, T03, R21-D2 = A, R15-E2 = C): neu – der Markt-Takt würfelt random(0, 3) je Markt-Platz
    // (A829, Datei 0x07215), der Oberliga-Zug fällt am 29. April (A661, Datei 0x56275) und die große Wanderung vor der Mischung
    // (A843/A935, Datei 0x56448); anderer Zufallsverlauf ab dem ersten Takttag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 0c1811f + dieser Test → rot (alte Werte).
    // Spur saison-geld Teil 2 (Runde 25, F06/F08, R21-D2 = A, R15-E2 = C): neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer
    // Zufallsverlauf ab dem ersten Tagesabschluss. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von eaf8621 → alte Werte.
    // Spur tagesabschluss Teil 2 (Runde 26, R26-E1 = B, R21-D2 = A, R15-E2 = C): neu – die wöchentlichen Stadionschäden 0x3CFA0
    // (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei 0x3CFC5) und bei 0 je Projekt weiter; anderer
    // Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 36323e2 → alte Werte.
    // Spur live-verschraenkt Teil 2 (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – der Ligaspieltag rechnet je Minute alle
    // Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD; docs/analyse/live-spieltag.md) statt Paarung für
    // Paarung; anderer Zufallsverlauf ab dem ersten Ligaspieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von b322f69 + dieser Test → rot (alte Werte).
    // Spur live-verschraenkt Teil 2b (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – Pokal-, Play-off-, Aufstiegsrunden-, Europapokal-
    // und WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    // MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von f8bb0ad + dieser Test → rot (alte Werte).
    // Fixlauf live-verschraenkt, Rebase auf main 9d9ae39 (Runde 26, R21-D2 = A, R15-E2 = C): neu – verschränkte Liga- und
    // Pokaltermine (0x37A62, #1032) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330, #1034) zusammen ergeben einen anderen
    // Zufallsverlauf als jede Änderung allein. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 9d9ae39
    // (main) bzw. 5d491e5 (alter Head) → deren Werte, hier rot.
    // Spur saisonende Teil 3 (Runde 29, #1100 E1 = C, R21-D2 = A, R15-E2 = C): neu – die Poolspieler der Computervereine bekommen nach
    // dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem
    // Kader des Remakes); anderer Zufallsverlauf ab dem ersten Spieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 44d83de + dieser Test → rot (alte Werte).
    // Spur a1050-kaderlauf (Runde 29, R29-E4 = B, R21-D2 = A, R15-E2 = C): neu – die Poolschleife des Saisonendes würfelt
    // random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide
    // gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von a94c3b4 + dieser Test → rot (alte Werte).
    private const string ExpectedActive =
        "0:Schueler:2/11/63;0:Jugend:2/11/63;0:Junioren:2/11/63;1:Schueler:1/11/73;1:Jugend:1/11/72;1:Junioren:1/11/72;2:Schueler:1/6/80;2:Jugend:1/6/77;2:Junioren:1/6/78;3:Schueler:1/6/82;3:Jugend:1/6/80;3:Junioren:1/6/83";
    // kader-start Teil 2 (U15-a, L13): neu, siehe oben.
    // kader-start Teil 3 (R-K5, L13): neu – Satzfolge vor der Spielvorbereitung aus dem Spielstart-Seed (Datei 0x43A17), Zufallsplatz des Starttauschs als Satzplatz.
    // Review #662 (R14NT-01, Leitstelle Runde 14): neu – der passive Bundesligist wird Bundestrainer; nach der Ernennung läuft die
    // WM ohne kleine Wanderung (WM-Schleife Datei 0x55570–0x55740), damit ändert sich der Zufallsverbrauch ab dem 14. April.
    // Saison 0 unverändert, Richtung (≤ −15) weiter geprüft.
    // Runde 14, nationalteam Teil 4 (#664): neu ab Saison 1 – mit Bundestrainer trainiert in der WM-Schleife nur noch Manager 0
    // nach bestimmten WM-Tagen (Datei 0x5565C, DGROUP 0xA70E = 0; dort 224/228, falsch), Markt ebenso (statt Training an jedem
    // Trainingstag und täglichem Markt). Die Gegenprobe „Schleife nur mit Bundestrainer“ ändert diesen Wert nicht (er hängt allein
    // am Weg mit Bundestrainer); Saison 0 unverändert, Richtung (≤ −15) weiter geprüft.
    // Review #674 (R14NT4-01/-05, #675): neu ab Saison 0 – (c) der WM-Schleife nach den WM-Spielen der Tage 216, 220 und 230
    // (Zähler 0x3B7 = Tag + 1) samt Markt-Verfall 0x071BB und ohne Listenwechsel; Takttage (Wanderung, Talentsuche) und Heilung
    // des Hauptwegs mit dem Zähler (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …). Gegenprobe: nur der Hauptweg zurück → weder alter
    // noch neuer Wert, beide Teile wirken. Richtung weiter geprüft.
    // Nachprüfung #681 (R14NT4N-01): neu – der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler 217) rechnet wie im Original den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche, Training/Markt/Verträge nach den Remake-Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die Schleife; anderer Zufallsverbrauch ab dem 14. April jeder Saison. Gegenprobe: nur Core-Änderung zurück (Testdateien neu) → alter Wert. Saison 0 unverändert, Richtung (≤ −15) weiter geprüft.
    // Fixlauf #676: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte. Saison 0 unverändert.
    // Merge main (#672) in #683: neu ermittelt, beide Ursachen wirken – #672 (Tageszähler 0x3B7, WM-Schleife ohne Bundestrainer) und
    // #676 (Halbfinale nach 0x144). Gegenproben: alte Paarung (Playoffs.cs von e5fe46f) → Wert von main; alter Tagesablauf
    // (src-Änderungen von #672 zurück) → Wert von #683 am Head 84fe66c.
    // #678/#679 (Tagestakt Hauptweg): neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert). Richtung (≤ −15) weiter geprüft.
    // Merge main (#683) in #688: neu ermittelt, beide Ursachen wirken – #683 (Halbfinale nach 0x144) und #688 (Tagestakt Hauptweg).
    // Gegenproben: #683 zurück (Playoffs.cs, OriginalImport*.cs, SaveGame.cs von ca47ff0) → Wert von #688 am Head ca47ff0;
    // alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs, GameState.Manager.cs von 4e72f01, Training Mi/So) → Wert von main.
    // Review #688 (R688-03/-04/-05, Fixlauf Leitstelle Runde 14): neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel
    // nach dem Halt (SeasonFlow.RunDays ohne OpenDay) → Wert des Merge-Stands 5245767. Ursache allein R688-05 (Saisonwechsel behält die Markt-Plätze, kein Listenwechsel 0x494EF; Gegenprobe nur alter StartSeason
    // → Wert 5245767). Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager, Sommerpause
    // und entlassene Manager einzeln zurück → gleicher Wert.
    // Nutzer 09.11.2026 („Sommerpause wie im Original“): neu – Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf
    // Monatsabschlüsse, Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    // Saisonbeginns danach (0x56650). Gegenprobe: ohne Tagesabschluss der Sommerpause → Wert von f98f22f.
    // Nachprüfung #691 (R688S-01, Leitstelle Runde 14): neu – Sommerpause ab Zähler 234 = 1. Mai (Datei 0x26F55 setzt 233, 0x564BC zählt
    // weiter), kein Tagesabschluss des 30. April (Werbeangebote am Monatsletzten, April-Abschluss, Börse): anderer Zufallsverbrauch ab
    // dem 1. Mai; Saison 0 unverändert, Richtung weiter geprüft. Gegenprobe: Start 233 zurück → alter Wert.
    // Runde 15, Spur tagesablauf (#699 Punkt 2, Entscheidung Nutzer R15-E1 = A): neu – Tag 0 jeder Saison wird vor dem ersten Menü
    // geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204): Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den
    // 10. September (Zinskonto, Werbeangebote, Bewertung, Börse), Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0
    // weiter nach dem Menü. Anderer Zufallsverbrauch ab dem ersten Tag. Rückschaltprobe: Teil-1-Quellen von 4194e9d → alle alten Werte.
    // Runde 15, Spur kader (#698, A134, R204, R15-E3 = C; Fixlauf nach Rebase auf tagesablauf #725): neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: Quellen (src/) von main 2f9cc99 → Wert von main.
    // Ursache (Review #741 P3-2): allein Teil 1 – nur JoinSeasonEndYouth zurück → Wert von main, passiv und aktiv; Teil 2, Teil 3
    // und R15-E3 wirken nur zusammen mit den Junioren.
    // Runde 15, Spur abgleich-fix (#730, R15-E2 = C): neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56,
    // cbw): ab 128 → 50 statt bis 150; andere Belastung, Spielenergie und Ergebnisse ab dem ersten Training. Rückschaltprobe:
    // Squad.Training.cs von 18972c0 → alte Werte.
    // #772 (Spur abgleich-rest, Runde 16): neu – Spielvorbereitung 0x8365 wie im Original; danach Spur pool (#743, Fixlauf auf main
    // 846e515, R15-E2 = C): neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE), 25 Plätze weniger für Benennen, Umverteilung
    // und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs von 846e515 → Wert nach #772.
    // Runde 17, Spur pruefung-karte (#784, R15-E2 = C): neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast
    // gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49); andere Gast-Einsätze, Ergebnisse und
    // Zufallsverbrauch. Rückschaltprobe: MatchEngine.Preparation.cs von e1476e6 → alte Werte.
    // Runde 17, Spur wettbewerbe-rest Teil 3 (A113/A142, R15-E2 = C): neu – Liga-Spielplan über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-
    // Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen ab dem ersten Spieltag. Rückschaltprobe: src/ von 8e49168
    // → Wert von Teil 2.
    // Fixlauf nach Rebase auf main 3cd9169 (#784 und wettbewerbe-rest zusammen, R15-E2 = C): auf dem gemeinsamen Stand neu
    // gezogen. Rückschaltprobe: src/ von 3cd9169 (ohne wettbewerbe-rest) + dieser Test → rot.
    // Runde 17, Spur kader-rest (A130, A066, R15-E2 = C): neu – Startbelastung der Managerkader random(80, 120) wie jeder neue
    // Kaderplatz (Datei 0x42E4C–0x42E5E) statt Energie 50–80, und die Verletzung senkt die Poolform statt der Form des Kaderplatzes
    // (Datei 0x05B34); andere Spielstärke, Ergebnisse und Zufallsverlauf ab dem ersten Spiel bzw. der ersten Verletzung.
    // Rückschaltprobe: Player.Factory.cs/Squad.Setup.cs/MatchEngine.Injuries.cs von e1476e6 → Werte davor.
    // Fixlauf kader-rest nach Rebase auf main 1d83cc0 (#790 wettbewerbe-rest, #793 re-livespiel-2 und kader-rest zusammen, R15-E2 = C):
    // auf dem gemeinsamen Stand neu gezogen. Rückschaltprobe: src/ von 1d83cc0 (ohne kader-rest) + dieser Test → rot.
    // Runde 18, Spur abgleich-dosbox Teil 2 (#773, R15-E2 = C): neu – 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus
    // (LRandomCycle; Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere
    // Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel. Rückschaltprobe: MatchEngine.Original.cs von 5367ba8 → alte Werte.
    // Runde 20, Spur pruefung-karte Teil 2 (#872, R15-E2 = C): neu – die Reihen auf dem Eis bleiben aus dem Vorspiel stehen
    // (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken,
    // Ergebnisse und Zufallsverlauf ab dem zweiten Managerspiel. Rückschaltprobe: MatchEngine.Live.cs ohne die Zuweisung
    // DefenseLine/AttackLine → alte Werte.
    // Runde 21, Spur start-lader (A106/A108, R21-D2 = A): neu – Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle
    // (Datei 0x439BB vor der Spielvorbereitung 0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und
    // Wanderung des Spielstarts (Datei 0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem
    // Spielstart. Rückschaltprobe: src/ von 40f67fc (ohne start-lader) + dieser Test → rot (alte Werte).
    // Runde 21, Spur teamwert-aufstellung (A080, R21-D2 = A): neu – die Spielvorbereitung 0x8365 vergleicht beim Managerverein die
    // Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern
    // auf dem Eis; anderer Einsatz und Angriff der Automatik beider Vereine, andere Ergebnisse und Zufallsverlauf ab dem ersten
    // Managerspiel. Rückschaltprobe: MatchEngine.Live.cs von f3490bd + dieser Test → rot (alte Werte).
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Tageslauf 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel. Rückschaltprobe: src/ von faa64d2 + dieser Test → rot (alte Werte).
    // Spur national Rebase auf Schema 57 (Runde 22, R21-D2 = A, R15-E2 = C): Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu kaderplatz-werte; neu gegen c58e738e. Rückschaltprobe: src/ von c58e738e + dieser Test → rot (alte Werte).
    // Spur transfer-pool Fixlauf Rebase auf main 4a3a724 (Runde 22, R21-D2 = A, R15-E2 = C): Verletzung außerhalb des Spiels je Kaderplatz
    // im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung
    // (A713, Datei 0x07C7E) ändern den Zufallsverlauf; neu gegen 4a3a724. Rückschaltprobe: src/ von 4a3a724 + dieser Test → rot.
    // Spur einzelpunkte Fixlauf Rebase auf main 21f341a (Runde 22, R21-D2 = A, R15-E2 = C): neu – A672 (Feldspieler im Tor, Datei 0x42718–0x42777),
    // A665 (Platztausch bei Zwangsabstieg), A582 (Kündbar der Werbeverträge) und A104 ändern Spielrechnung bzw. Zufallsverbrauch; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von 21f341a + dieser Test → rot (alte Werte).
    // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R21-D2 = A, R15-E2 = C): neu – die Regeln der Spur (Teil 1
    // #925/A873, A838, A105/A836, A071; Teil 2 Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom #897; Teil 3 A101, A677,
    // A553) zusammen mit kader-regeln, transfer-pool und einzelpunkte ändern Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von f7f0410 + dieser Test → rot (alte Werte), src/ von 3ca753a + dieser Test → rot.
    // Spur saison-geld Teil 1 (Runde 25, T03, R21-D2 = A, R15-E2 = C): neu – der Markt-Takt würfelt random(0, 3) je Markt-Platz
    // (A829, Datei 0x07215), der Oberliga-Zug fällt am 29. April (A661, Datei 0x56275) und die große Wanderung vor der Mischung
    // (A843/A935, Datei 0x56448); anderer Zufallsverlauf ab dem ersten Takttag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 0c1811f + dieser Test → rot (alte Werte).
    // Spur saison-geld Teil 2 (Runde 25, F06/F08, R21-D2 = A, R15-E2 = C): neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer
    // Zufallsverlauf ab dem ersten Tagesabschluss. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von eaf8621 → alte Werte.
    // Spur tagesabschluss Teil 2 (Runde 26, R26-E1 = B, R21-D2 = A, R15-E2 = C): neu – die wöchentlichen Stadionschäden 0x3CFA0
    // (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei 0x3CFC5) und bei 0 je Projekt weiter; anderer
    // Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 36323e2 → alte Werte.
    // Spur live-verschraenkt Teil 2 (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – der Ligaspieltag rechnet je Minute alle
    // Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD; docs/analyse/live-spieltag.md) statt Paarung für
    // Paarung; anderer Zufallsverlauf ab dem ersten Ligaspieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von b322f69 + dieser Test → rot (alte Werte).
    // Spur live-verschraenkt Teil 2b (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – Pokal-, Play-off-, Aufstiegsrunden-, Europapokal-
    // und WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    // MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von f8bb0ad + dieser Test → rot (alte Werte).
    // Fixlauf live-verschraenkt, Rebase auf main 9d9ae39 (Runde 26, R21-D2 = A, R15-E2 = C): neu – verschränkte Liga- und
    // Pokaltermine (0x37A62, #1032) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330, #1034) zusammen ergeben einen anderen
    // Zufallsverlauf als jede Änderung allein. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 9d9ae39
    // (main) bzw. 5d491e5 (alter Head) → deren Werte, hier rot.
    // Spur re-d-reste Fortsetzung 1 (Runde 28, A945/#1102, R28-E2 = A, R15-E2 = C): ab Wechsel 2 neu – die Neuanlage bei Alter
    // > random(37, 42) würfelt auch für die Plätze nach Vertragsende verlorener Spieler (kein Kaderplatz, Datei 0x2770C–0x27717),
    // die der passive Manager hier hat; anderer Zufallsverlauf ab dem zweiten Saisonwechsel, Richtung (≤ −15) unverändert geprüft.
    // Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 73facb0 (main) + dieser Test → rot (alte Werte).
    // Spur saisonende Teil 2 (Runde 29, #1134, R21-D2 = A, R15-E2 = C): neu – ohne Oberfläche fällt „Abbruch“ beim Vertragsablauf erst
    // nach der Poolschleife (0x26F20: Poolplätze Datei 0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64), Leave würfelt
    // später; anderer Zufallsverlauf ab dem ersten Saisonwechsel mit ablaufendem Vertrag. Kein Originalsollwert, nur interner
    // Abdruck. Rückschaltprobe: src/ von 59a454c + dieser Test → rot (alte Werte); #1146 (Angebot mit Betrag 0) ändert sie nicht.
    // Spur saisonende Teil 3 (Runde 29, #1100 E1 = C, R21-D2 = A, R15-E2 = C): neu – die Poolspieler der Computervereine bekommen nach
    // dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem
    // Kader des Remakes); anderer Zufallsverlauf ab dem ersten Spieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 44d83de + dieser Test → rot (alte Werte).
    // Spur a1050-kaderlauf (Runde 29, R29-E4 = B, R21-D2 = A, R15-E2 = C): neu – die Poolschleife des Saisonendes würfelt
    // random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide
    // gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von a94c3b4 + dieser Test → rot (alte Werte).
    private const string ExpectedPassive =
        "0:Schueler:2/2/73;0:Jugend:2/2/69;0:Junioren:2/2/67;1:Schueler:2/6/66;1:Jugend:2/6/59;1:Junioren:3/2/55;2:Schueler:2/6/57;2:Jugend:3/2/52;2:Junioren:3/6/50;3:Schueler:3/2/48;3:Jugend:3/6/46;3:Junioren:3/6/45";
}
