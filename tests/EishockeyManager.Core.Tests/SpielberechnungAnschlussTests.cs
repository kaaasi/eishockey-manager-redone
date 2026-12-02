using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur spielberechnung, Teil 3: Anschluss der Rechnung des Originals an die Spieltage (<see cref="MatchEngine.PlayWithEvents"/>),
/// Spielerzähler und Mehrsaisonprobe. Fundstellen: <c>docs/spielberechnung.md</c> §11.
/// </summary>
public class SpielberechnungAnschlussTests(ITestOutputHelper output)
{
    private static GameState Game(int managerClub = 2, int seed = 3)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Test", Head = 0, ClubIndex = managerClub, StartLeague = NewGame.DatabaseLeague(managerClub) ?? League.Oberliga });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static IEnumerable<Player> AllPlayers(GameState game) =>
        game.Clubs.SelectMany(c => c.Players).Concat(game.TransferMarket.FreeAgents);

    /// <summary>Regressionstest (vor Teil 3 rot: die Zähler wurden nie hochgezählt): ein Ligaspieltag füllt die Zähler.</summary>
    [Fact]
    public void LeagueMatchDay_FillsPlayerCounters()
    {
        var game = Game();
        Assert.All(AllPlayers(game), p => Assert.Equal(0, p.Goals + p.Assists + p.Games + p.GoalieMinutes));
        TestSeason.PlayMatchDay(game);
        var players = AllPlayers(game).ToList();
        Assert.True(players.Sum(p => p.Goals) > 0);
        Assert.True(players.Sum(p => p.GoalieMinutes) > 0);
        Assert.True(players.Sum(p => p.Penalties2 + p.Penalties5) > 0, "Managerverein ohne Strafen nach einem Spieltag");
        Assert.True(players.Sum(p => p.Assists) <= players.Sum(p => p.Goals)); // [ORIGINAL] höchstens eine Vorlage je Tor
    }

    /// <summary>
    /// Je Verein: Tore der Spieler ≤ Tore des Vereins (ein Fünftel bleibt ohne Torschützen, 0x5028); Strafen je Spieler
    /// nur beim Managerverein, Torhüterminuten des Managervereins 60 je Spiel; Gegentore der Torhüter = Gegentore.
    /// </summary>
    [Fact]
    public void RegularSeason_PlayerCountersConsistentWithResults()
    {
        // Nur Ligaspieltage, ohne Tagesablauf: keine Pokale und keine Transfers zwischen den Spielen.
        var game = Game();
        while (game.PlayNextMatchDay())
        {
        }
        var own = game.Clubs[2];
        foreach (var club in game.Clubs.Where(c => c.League is not null))
        {
            var results = game.Results.Where(r => r.Involves(club.Index)).Select(r => r.For(club.Index)).ToList();
            var goals = results.Sum(r => r.For);
            var against = results.Sum(r => r.Against);
            Assert.InRange(club.Players.Sum(p => p.Goals), goals * 6 / 10, goals);
            Assert.True(club.Players.Sum(p => p.Assists) <= club.Players.Sum(p => p.Goals));
            // [ORIGINAL] 0x4DB6: Gegentore eines Torhüters zählen nur, solange das Byte nicht über 255 steigt.
            Assert.InRange(club.Players.Sum(p => p.GoalsAgainst), Math.Min(against, 200), against);
            if (club == own)
            {
                Assert.Equal(60 * results.Count, club.Players.Sum(p => p.GoalieMinutes));
                Assert.True(club.Players.Sum(p => p.Penalties2) > 0);
            }
            else
            {
                Assert.Equal(0, club.Players.Sum(p => p.Penalties2 + p.Penalties5)); // [ORIGINAL] nur Vereinsminuten
                Assert.Equal(60 * results.Count, club.Players.Sum(p => p.GoalieMinutes)); // 0x4DB6 verteilt 60 Minuten
            }
        }
    }

    /// <summary>
    /// [ORIGINAL] #165/0x36DC5: Spielwertung 0:2 bzw. 2:0 ohne Berechnung bleibt; der nicht spielfähige Managerverein
    /// zählt nichts (keine Spiele, keine Torhüterminuten).
    /// </summary>
    [Fact]
    public void Forfeit_StaysZeroTwo_WithoutCounters()
    {
        var game = Game();
        var own = game.Clubs[2];
        foreach (var p in own.Lineup.Players.Skip(8).ToList())
            own.Lineup.Remove(p);
        foreach (var p in own.Players.Where(p => !own.Lineup.Contains(p)))
            p.InjuredGames = 50;
        while (game.Results.Count(r => r.Home == own.Index) < 2 || game.Results.Count(r => r.Away == own.Index) < 2)
            TestSeason.PlayMatchDay(game);
        Assert.All(game.Results.Where(r => r.Involves(own.Index)),
            r => Assert.Equal(r.Home == own.Index ? (0, 2) : (2, 0), (r.HomeGoals, r.AwayGoals)));
        Assert.All(own.Players, p => Assert.Equal(0, p.Games + p.GoalsAgainst + p.GoalieMinutes + p.Penalties2));
    }

    /// <summary>K.-o.-Spiele haben immer einen Sieger: Verlängerung, danach Penaltyschießen (Minutenweg und schneller Weg).</summary>
    // Runde 22, Spur kaderplatz-werte Teil 1 (A674, A545, A714; R21-D2 = A): neu – Kauf und Leihe legen einen neuen Kaderplatz an
    // (Datei 0x477E7 → 0x42CB1: Belastung, Tendenz, bei der Leihe Leihgehalt random(90, 115) aus dem gemeinsamen Strom; +0x19 = 0,
    // Zähler aus dem Pool), die Drift 0x054D9 trifft auch die Poolwerte der Kaderspieler, ein Verkauf an einen Computerverein
    // lässt die Poolwerte gelten (0x46F3C–0x46FCF). Anderer Zufallsverlauf ab dem ersten Kauf bzw. Saisonwechsel.
    // Rückschaltprobe: src/ von 191f3ee + dieser Test → rot (alte Werte).
    [Theory]
    [InlineData(2, 3)] // Managerpaarung: Minutenweg mit Verlängerung
    [InlineData(4, 5)] // ohne Manager im Pokal: schneller Weg mit Penaltymarke
    public void Knockout_AlwaysHasWinner_ShootoutKept(int home, int away)
    {
        var game = Game();
        var random = new Random(7);
        int ties = 0, overtimeGoals = 0;
        for (var i = 0; i < 400; i++)
        {
            var m = KnockoutMatch.Play(game, 1, game.Clubs[home], game.Clubs[away], MatchCompetition.DebCup, random);
            Assert.True(m.Winner == home || m.Winner == away);
            if (m.HomeGoals == m.AwayGoals)
            {
                ties++;
                Assert.NotNull(m.PenaltyWinner);
            }
            else
            {
                Assert.Null(m.PenaltyWinner);
            }
            overtimeGoals += m.HomeGoals + m.AwayGoals;
        }
        Assert.True(ties > 0, "Kein Penaltyschießen – Test prüft nichts");
        Assert.True(overtimeGoals > 0);
    }

    /// <summary>Zähler gelten je Saison: der Saisonwechsel setzt sie zurück (Länderspiele bleiben).</summary>
    [Fact]
    public void NewSeason_ResetsCounters()
    {
        var game = Game();
        LifecycleRegressionTests.FinishSeason(game);
        var capped = AllPlayers(game).FirstOrDefault();
        Assert.NotNull(capped);
        capped.Caps = 3;
        Assert.True(AllPlayers(game).Sum(p => p.Goals) > 0);
        game.StartNextSeason();
        Assert.All(AllPlayers(game), p =>
            Assert.Equal(0, p.Games + p.Goals + p.Assists + p.Penalties2 + p.Penalties5 + p.GoalsAgainst + p.GoalieMinutes));
        Assert.Equal(3, capped.Caps);
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiver und aktiver Manager, Modus 4 „Liga + Weltkugel“ mit Originaldaten):
    /// Zähler je Saison gefüllt und konsistent, nach jedem Wechsel 0; Abdruck wie <see cref="RngTwinProbeTests"/>.
    /// Modus 1 („nur Weltkugel“) siehe <see cref="FourSeasonChanges_WorldOnly"/>.
    /// Spur spielstaerke-manager (#204): beide Sollwerte neu (Lader der Teamwerte 0x2EF1B beim ersten Spiel, Tagesform
    /// 0x4F527; Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Sollwerte auf dem Stand dieses Branches (Spur spielberechnung, vor der Integration Runde 7) ermittelt; die Leitstelle
    /// zieht sie in der Integration nach.
    /// Spur statistiken (Runde 8, #135): beide neu, nur durch die Einzelprämien im Kontostand (Gegenprobe ohne
    /// Einzelprämien: alte Werte); Basis <c>10eb6c5</c>.
    /// Integration Runde 8 (Leitstelle): beide neu auf dem integrierten Stand (Lader, Einzelprämien, Werbebewertung).
    /// Spur transfer-vertraege-komplett (Teil 1): aktiv neu durch die Ablöse am Saisonende (0x27DF3); Gegenprobe ohne Ablöse:
    /// alter Wert.
    /// Spur transfer-vertraege-komplett (Rest von Teil 2): aktiv neu durch das Startgehalt Wert(Gehalt) (0x29EE4) und die Laufzeit
    /// 1 Jahr beim Kauf (0x42CB1); Gegenprobe mit altem Startgehalt und alter Laufzeit: alter Wert.
    /// Spur transfer-vertraege-komplett (Teil 5): beide neu durch den Listenwechsel aus dem Spielerpool (0x494EF, anderer Verbrauch
    /// der Hauptquelle; Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur spielberechnung-komplett, Teil 1 (#204): beide neu (Wanderung der Teamwerte 0x9D1B, Begründung bei
    /// <see cref="RngTwinProbeTests"/>).
    /// Spur spielberechnung-komplett, Teil 3 (0x38B8F, 0x386D1): beide neu (Verletzungen und Schützenwahl im Spiel, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur spielberechnung-komplett, Teil 5 (0x3901B): beide neu (Penaltyschießen nach Verlängerung, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Integration Runde 9 (Leitstelle): beide auf dem integrierten Stand neu, einschließlich Minutenweg der Pokalspiele
    /// ohne Manager bei eingeschaltetem Anzeigeschalter (DEB-Pokal an, 0x3702E).
    /// Fix #351 (Leitstelle): neu – Play-offs und Aufstiegsrunde ohne Manager über den schnellen Weg 0x3731F (Meldungsmatrix voreingestellt aus, 0x37058), anderer Zufallsverbrauch und andere Meister.
    /// Spur geld, Teil 2: aktiv neu (Werbebewertung, Angebote, Monatseinnahme; Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur geld, Teil 3: beide neu (Jugendteams je Ligaspieltag ziehen aus FinanceRandom; Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur geld, Teil 6: beide neu (Preis der Talentsuche zieht aus FinanceRandom; Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur saisonwechsel, Teil 1: beide neu (Oberliga-Nachrücker random(36, 41), Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Integration Runde 11 (geld + saisonwechsel): beide auf dem integrierten Stand neu ermittelt (beide Spuren ändern den
    /// Zufallsverbrauch; kein weiterer Unterschied).
    /// Spur kader-transfer, Teil 1 (A170, 0x29A3F): neu – der Managerverein in der Bundesliga hat 25 statt 20 Spieler (Kader nach Start-Liga), andere Kadererzeugung, Gehälter und Spielstärke.
    /// Spur kader-transfer, Teil 3 (0x058DC, 0x063BE): aktiv neu (Käufer gestärkt, Sponsorzuschuss gewürfelt, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur kader-transfer, Teil 4 (0x54E71, 0x072DD, 0x059B8): beide neu (Markt täglich, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur kader-transfer, Teil 4, Rest (0x4907A, 0x4981E): beide neu (Tendenz der Markt-Plätze im Spielerwert, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur kader-transfer, Teil 5 (A226): beide neu (Spiele beim Verein über den Saisonwechsel im Spielerwert, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur kader-transfer, Teil 5 (0x057E3, 0x07C7E): beide neu (Poolumverteilung, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Spur kader-transfer, Teil 7 (0x07169): beide neu (Ankündigungen nach dem Original, Begründung bei <see cref="RngTwinProbeTests"/>).
    /// Integration Runde 11 (geld + saisonwechsel + kader-transfer): Abdrücke auf dem integrierten Stand neu ermittelt (alle drei Spuren
    /// ändern den Zufallsverbrauch; kein weiterer Unterschied).
    /// Spur wettbewerbe-spiel, Teil 3 (A011 ff.): neu – Nationalteams spielen mit ihren eigenen Teamwerten (Kondition/Technik je Teil aus DGROUP 0x4C4E − 2, Form und Tagesform des Vereinsplatzes, Lader 0x2F0CC), das Land des Bundestrainers mit seinem Kader (0x98F8 mit Manager 5); andere WM-Ergebnisse und anderer Zufallsverbrauch nach der ersten WM.
    /// Spur wettbewerbe-spiel, Teil 7 (A185, A186): neu – Kaderplatz +0x19 der Managerkader beim Spielstart, der Talente und der Marktplätze gewürfelt (random(3, 12) je Halbbyte, Datei 0x299F4/0x06F23/0x49803; eigene Quelle, Hauptquelle unverbraucht) statt 7/7; Über- und Unterzahl der Managerpaarungen rechnen damit, andere Ergebnisse und anderer Zufallsverbrauch ab dem ersten Managerspiel. Gegenprobe: ohne Würfe (alle 7/7) alte Werte.
    /// Spur wettbewerbe-spiel, Teil 8 (A068, A089/A070): neu – Managervereine stellen mit der Einstellung „automatisch aufstellen“ (Startwert 1) beim Spielstart und täglich nach 0x426BC/0x42838 neu auf (statt Lücken stehen zu lassen bzw. nach Spielwert zu füllen), und die Feldspieler der Managerpaarung zählt je Minute 0x38A36 aus der Aufstellung; andere Aufstellungen und Ergebnisse ab dem ersten Managerspiel. Begründung bei <see cref="RngTwinProbeTests"/>.
    /// Integration Runde 11 (+ wettbewerbe-spiel): Abdrücke auf dem integrierten Stand neu ermittelt (alle vier Spuren ändern
    /// Spielverlauf bzw. Zufallsverbrauch; dazu die Anschlüsse der Integration: Verletzungsart +0x17, Neuaufstellung je Managerzug, Bezugsbewertung nach der Startaufstellung).
    /// Runde 12, Spur wettbewerbe-spiel Teil 2 (A184): neu – Belastung + 1 in Managerpaarungen und Grenzen nach dem Spiel
    /// (Datei 0x8C82, 0x549A2). Begründung bei <see cref="RngTwinProbeTests"/>.
    /// Runde 12, Spur wettbewerbe-spiel Teil 3 (A174): neu – Computervereine ohne Kaderbezug (Begründung ebenda).
    /// Integration Runde 12 (geld + wettbewerbe-spiel): aktiver Abdruck auf dem integrierten Stand neu ermittelt – die
    /// Zuschauerstärke aus den Vereinsfeldern (geld Teil 2, 0x4D316) ändert Einnahmen und damit Kauf- und Vertragsentscheidungen
    /// des aktiven Managers; der passive Abdruck bleibt.
    /// R12I-01 (Review #514): neue Kaderplätze (Pool, Talente) mit Belastung random(80, 120) statt 51 … 70 (Datei 0x42E4C) –
    /// Spieler vom Markt sind belasteter, beide Abdrücke (Originaldatenbank) neu; die synthetischen Abdrücke (Seed 3/11) bleiben.
    /// Integration Runde 12 (+ kader-transfer): Abdrücke auf dem integrierten Stand neu – U4 Angebotsverfall, U5 Laufbahnende, U9 fester Spielplan und U15 Europapokal-Filter ändern Spielverlauf und Zufallsverbrauch; synthetische und Originaldatenbank-Abdrücke betroffen.
    /// Runde 13, Spur saison Teil 3 (S-K6-a/c): passiv neu – Fair-Play-Prämie über die neue Liga und Satzfolge vom 29. April
    /// (Begründung bei <see cref="RngTwinProbeTests"/>; ursächlich S-K6-c, S-K6-a allein ändert keinen Abdruck). Die frühere
    /// Angabe „aktiv unverändert“ hielt die Gegenprobe des Reviews #616 nicht (R13GN-04, #621).
    /// kader-start Teil 2 (U15-a, L13): Originaldatenbank-Abdrücke neu – der feste Verein 2 tauscht beim Spielstart innerhalb der
    /// Bundesliga (Datei 0x29CF2, Teamwerte bleiben am Platz). kader-start Teil 3 (R-K5): erneut neu – Satzfolge vor der
    /// Spielvorbereitung aus dem Spielstart-Seed (Datei 0x43A17), Zufallsplatz des Starttauschs als Satzplatz.
    /// kader-start Teil 4 (A091/A166): beide neu – Kaderplatzfolge statt Rolle/Nummer in Spiel und Auto-Aufstellung.
    /// Fix R13GN-01 (#622): aktiv neu – gekaufte Torhüter/Verteidiger nach Spielerart einsortiert (Datei 0x42D55) statt hinten an;
    /// passiv unverändert (Gegenprobe wie in <see cref="RngTwinProbeTests"/>).
    /// Runde 14, nationalteam Teil 4 (#664): neu ab dem 14. April der ersten Saison – ohne Bundestrainer läuft die WM in der WM-Schleife des Originals (Datei 0x55570–0x55740): keine Wanderung, kein Training, kein Markt außer nach den WM-Spielen bestimmter Tage (dort 224/228, falsch, siehe unten). Gegenprobe: Schleife nur mit Bundestrainer (alter Stand) → alter Wert.
    /// Review #674 (R14NT4-01/-05, #675): neu – (c) der WM-Schleife nach den WM-Spielen der Tage 216, 220 und 230 (Zähler 0x3B7 = Tag + 1) samt Markt-Verfall 0x071BB und ohne Listenwechsel, Takttage (Wanderung, Talentsuche) und Heilung des Hauptwegs mit dem Zähler (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …). Gegenprobe: nur der Hauptweg zurück auf den Remake-Tag → weder alter noch neuer Wert, beide Teile wirken.
    /// Nachprüfung #681 (R14NT4N-01): neu – der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler 217) rechnet wie im Original den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche, Training/Markt/Verträge nach den Remake-Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die Schleife; anderer Zufallsverbrauch ab dem 14. April jeder Saison. Gegenprobe: nur Core-Änderung zurück (Testdateien neu) → alter Wert.
    /// kader-start Runde 14 Teil 2b (Herkunft berichtigt, Review R14KS-04): neu durch die neuen Spielerfelder im Abdruck (Zähler und
    /// Überträge je Wettbewerb, StoredTableRank), den Spielerwert je Wettbewerb (A135) und das Tabellenfeld der Zuschauerformel
    /// (A046, aktive Läufe). Taktik 375h ändert keinen Abdruck (Rückmutation im Review).
    /// Merge #669 (kader-start) in #672: neu ermittelt, beide Änderungen wirken (jeweils allein → deren Wert).</summary>
    // Fixlauf #676: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte.
    // Merge main (#672) in #683: neu ermittelt, beide Ursachen wirken – #672 (Tageszähler 0x3B7, WM-Schleife ohne Bundestrainer) und
    // #676 (Halbfinale nach 0x144). Gegenproben: alte Paarung (Playoffs.cs von e5fe46f) → Wert von main; alter Tagesablauf
    // (src-Änderungen von #672 zurück) → Wert von #683 am Head 84fe66c.
    // #678/#679 (Tagestakt Hauptweg): neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert).
    // Merge main (#683) in #688: neu ermittelt, beide Ursachen wirken – #683 (Halbfinale nach 0x144) und #688 (Tagestakt Hauptweg).
    // Gegenproben: #683 zurück (Playoffs.cs, OriginalImport*.cs, SaveGame.cs von ca47ff0) → Wert von #688 am Head ca47ff0;
    // alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs, GameState.Manager.cs von 4e72f01, Training Mi/So) → Wert von main.
    // Review #688 (R688-03/-04/-05, Fixlauf Leitstelle Runde 14): neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel
    // nach dem Halt (SeasonFlow.RunDays ohne OpenDay) → Wert des Merge-Stands 5245767. Passiv: Ursache allein R688-05 (Saisonwechsel behält die Markt-Plätze, kein Listenwechsel 0x494EF; Gegenprobe nur alter
    // StartSeason → Wert 5245767). Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager,
    // Sommerpause und entlassene Manager einzeln zurück → gleicher Wert. Aktiv: Ursache R688-05 (Liste über den Saisonwechsel),
    // dazu R688-04 nur zusammen mit ihr (einzeln zurück: R688-05 → anderer Wert, R688-04 → gleicher Wert). Tendenz,
    // Aufstellung, Heilung, Sommerpause, entlassene Manager → gleicher Wert.
    // Nutzer 09.11.2026 („Sommerpause wie im Original“): neu – Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf
    // Monatsabschlüsse, Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    // Saisonbeginns danach (0x56650). Gegenprobe: ohne Tagesabschluss der Sommerpause → Wert von f98f22f.
    // Nachprüfung #691 (R688S-01/-03, Leitstelle Runde 14): neu – (1) R688S-01: Die Sommerpause beginnt mit Zähler 234 = 1. Mai (Datei
    // 0x26F55 setzt 233, 0x564BC zählt weiter); der Tagesabschluss des 30. April (Werbeangebote am Monatsletzten 0x3EE6B, April-Abschluss
    // 0x3F02C, Börse) entfällt, ein Sommer-Monatsabschluss weniger und anderer Zufallsverbrauch ab dem 1. Mai jeder Saison.
    // (2) R688S-03: Der Abdruck enthält Manager.DebtDays nicht mehr (Feld entfernt, Schema 46); die Regel selbst wirkt hier nicht
    // (Konto gehalten). Gegenprobe: Start 233 und Feld DebtDays zurück → beide alten Werte; nur Start 233 → andere Werte (Feld).
    // Runde 15, Spur tagesablauf (#699 Punkt 2, Entscheidung Nutzer R15-E1 = A): neu – Tag 0 jeder Saison wird vor dem ersten Menü
    // geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204): Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den
    // 10. September (Zinskonto, Werbeangebote, Bewertung, Börse), Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0
    // weiter nach dem Menü. Anderer Zufallsverbrauch ab dem ersten Tag. Rückschaltprobe: Teil-1-Quellen von 4194e9d → alle alten Werte.
    // Runde 15, Spur kader (#698, A134, R204, R15-E3 = C; Fixlauf nach Rebase auf tagesablauf #725): neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: Quellen (src/) von main 2f9cc99 → Wert von main.
    [GameDataTheory]
    // Runde 15, Spur kader (#698, A134, R204, R15-E3 = C; Fixlauf nach Rebase auf tagesablauf #725): neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: Quellen (src/) von main 2f9cc99 → Wert von main.
    // Runde 15, Spur abgleich-fix (#731, R15-E2 = C): neu – beim Tausch Pool ↔ Computerkader (Umbenennen am Saisonwechsel) bleiben
    // die Werte am Poolplatz (Original: nur der Name wechselt, FILE44 → FILE46); der Kaderspieler bekommt die des bisherigen
    // Poolspielers. Andere Kaderwerte ab dem ersten Saisonwechsel. Rückschaltprobe: Transfer.Pool.cs von 85302f5 → alte Werte
    // (tools/pruefen.sh --schnell auf 85302f5 grün).
    // Runde 15, Spur abgleich-fix (#730, R15-E2 = C): neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56,
    // cbw): ab 128 → 50 statt bis 150; andere Belastung, Spielenergie und Ergebnisse ab dem ersten Training. Rückschaltprobe:
    // Squad.Training.cs von 18972c0 → alte Werte.
    // Runde 15, Spur abgleich-fix (#736, R15-E2 = C): neu – Managerkader nach Datenbankplätzen (Datei 0x5B0CC–0x5B2BE: Platz läuft
    // über die Arten weiter), ergänzte Plätze mit Datenbanknamen anderer Vereine statt „SPIELER n“ (0x5AAA0), die dem
    // Computerverein fehlen; andere Kader ab Spielbeginn. Rückschaltprobe: Squad.Setup.cs von bd4206b → Werte davor.
    // Runde 15, Spur abgleich-fix (#748, R15-E2 = C): neu – 0x952C schreibt die Felder 0x18–0x1D der Managervereine an Tagen mit
    // Ereignis aus der Aufstellung (Datei 0x54DAA/0x54FBF): andere Zuschauer, Konten und Zufallsverlauf. Rückschaltprobe:
    // GameState.DailyRun.cs und CupsNational.AutoLineup.cs von 8711348 → alte Werte.
    // Runde 16, Spur abgleich-rest (#772, R15-E2 = C): neu – Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert
    // 60/40 über die Stärke 0x368B1, Angriffsbits aus dem letzten Spiel). Rückschaltprobe: ohne PrepareMatch → alte Werte.
    // Danach Spur pool (#743, Fixlauf auf main 846e515, R15-E2 = C): neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE),
    // 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs von 846e515
    // → Wert nach #772.
    // Runde 17, Spur pruefung-karte (#784, R15-E2 = C): neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast
    // gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49); andere Gast-Einsätze, Ergebnisse und
    // Zufallsverbrauch. Rückschaltprobe: MatchEngine.Preparation.cs von e1476e6 → alte Werte.
    // Runde 17, Spur wettbewerbe-rest Teil 2 (A004, R15-E2 = C): neu – Auslosung Europapokal vergleicht 0x4D316 (Mittel der
    // sechs Vereinsfelder, Datei 0x34401–0x3440A) statt der Datenbankstärke; andere Gegner und anderer Verbrauch von CupRandom
    // ab der ersten Auslosung. Rückschaltprobe: CupsEurope.cs mit Club.Strength → Wert nach #743.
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
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Kaderplatzfelder des Markts und Starttendenz (Datei 0x42E6B), Laufbahnende freier Poolplätze (Datei 0x27897) ziehen aus dem gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel. Rückschaltprobe: src/ von faa64d2 + dieser Test → rot (alte Werte).
    // Runde 22, Spur kaderplatz-werte Fixlauf (Review #927 R923-01; R21-D2 = A, R15-E2 = C): neu (nur aktiv) – das Training schreibt
    // nur den Kaderplatz, der Poolwert (+0x15/+0x16) folgt ihm nicht mehr (Player.SetSlotStrengths); Drift am Saisonwechsel und
    // Abgabe an Computervereine (Join → AdoptPoolValues) starten von anderen Werten. Rückschaltprobe: src/ von c3ea6c2 → alte Werte.
    // Spur national Rebase auf Schema 57 (Runde 22, R21-D2 = A, R15-E2 = C): Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene
    // Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu kaderplatz-werte; neu gegen c58e738e.
    // Rückschaltprobe: src/ von c58e738e + dieser Test → rot (alte Werte).
    // Spur transfer-pool Fixlauf Rebase auf main 4a3a724 (Runde 22, R21-D2 = A, R15-E2 = C): Verletzung außerhalb des Spiels je Kaderplatz
    // im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung
    // (A713, Datei 0x07C7E) ändern den Zufallsverlauf; neu gegen 4a3a724. Rückschaltprobe: src/ von 4a3a724 + dieser Test → rot.
    // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R21-D2 = A, R15-E2 = C): neu – die Regeln der Spur (Teil 1
    // #925/A873, A838, A105/A836, A071; Teil 2 Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom #897; Teil 3 A101, A677,
    // A553) zusammen mit kader-regeln, transfer-pool und einzelpunkte ändern Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von f7f0410 + dieser Test → rot (alte Werte), src/ von 3ca753a + dieser Test → rot.
    // Spur aufstellung (Runde 25, K07/S07, R21-D2 = A, R15-E2 = C): neu – Manager.AutoLineupEnabled (A936) und Player.LastLine (A939): ein Verletzter spielt seine alte
    // Reihe ein (+0x02 aus +0x15, Datei 0x548A8–0x548E7), das ändert bei Level 4/5 die Technik im Spiel (Datei 0x09A65–0x09A8A) und damit den Verlauf. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von
    // 4433148 + dieser Test → rot (alte Werte).
    // Spur saison-geld Teil 1 (Runde 25, T03, R21-D2 = A, R15-E2 = C): neu – Markt-Takt random(0, 3) je Markt-Platz (A829, Datei
    // 0x07215), Oberliga-Zug am 29. April (A661, Datei 0x56275), große Wanderung vor der Mischung (A843/A935, Datei 0x56448); anderer
    // Zufallsverlauf ab dem ersten Takttag. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 0c1811f → alte Werte.
    // Spur saison-geld Teil 2 (Runde 25, F06/F08, R21-D2 = A, R15-E2 = C): neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer
    // Zufallsverlauf ab dem ersten Tagesabschluss. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von eaf8621 → alte Werte.
    // Spur saison-geld Teil 3 (Runde 25, K11, R21-D2 = A, R15-E2 = C): neu – Rollenwert Pool +0x18 als Feld (Player.RoleValue, Datei
    // 0x5B3BB–0x5B49D), Torwürfe der Poolspieler mit dem gewürfelten Wert (Datei 0x5077–0x52CB); zugleich Rebase auf main 90d8394
    // (aufstellung). Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 395a8f8 (Teil 2 auf main) → andere Werte.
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
    // Aufräumen #936 (Konzept K3/K17, R15-E2 = C): nur der Abdruck – die berechneten Eigenschaften Club.MatchStrength und
    // Player.RoleName (toter Ergebnisweg bzw. ohne Verweis) sind entfallen und stehen nicht mehr im Abdruck. Spielverlauf gleich:
    // main f9c4846 mit beiden Namen in Excluded liefert genau diese Werte.
    // Spur re-d-reste Fortsetzung 1 (Runde 28, A945/#1102, R28-E2 = A, R15-E2 = C): neu – die Neuanlage bei Alter > random(37, 42)
    // würfelt im Zug jedes Managers (Datei 0x2769E–0x279EA in der Managerschleife 0x279ED–0x279FA) und auch für die Plätze nach
    // Vertragsende verlorener Spieler (kein Kaderplatz, Datei 0x2770C–0x27717); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 73facb0 (main) + dieser Test → rot (alte Werte).
    // Spur saisonende Teil 2 (Runde 29, #1134, R21-D2 = A, R15-E2 = C): neu – ohne Oberfläche fällt „Abbruch“ beim Vertragsablauf erst
    // nach der Poolschleife (0x26F20: Poolplätze Datei 0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64), Leave würfelt
    // später; anderer Zufallsverlauf ab dem ersten Saisonwechsel mit ablaufendem Vertrag. Kein Originalsollwert, nur interner
    // Abdruck. Rückschaltprobe: src/ von 59a454c + dieser Test → rot (alte Werte); #1146 (Angebot mit Betrag 0) ändert sie nicht.
    // Spur saisonende Teil 3 (Runde 29, #1100 E1 = C, R21-D2 = A, R15-E2 = C): neu – die Poolspieler der Computervereine bekommen nach
    // dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem
    // Kader des Remakes); anderer Zufallsverlauf ab dem ersten Spieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 44d83de + dieser Test → rot (alte Werte).
    // Spur abgleich-dosbox-22c Teil 2 (Runde 29, N1, R29-E3 = C, R15-E2 = C): neu – 0x5ACA0 setzt beim Umbenennen das Talent des
    // Poolplatzes auf 0 (Datei 0x5AED6–0x5AEFC); die umbenannten Spieler entwickeln sich anders ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von d55158c + dieser Test → rot (alte Werte).
    // Spur a1050-kaderlauf (Runde 29, R29-E4 = B, R21-D2 = A, R15-E2 = C): neu – die Poolschleife des Saisonendes würfelt
    // random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide
    // gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von a94c3b4 + dieser Test → rot (alte Werte).
    [InlineData(false, "E46B2567E0AAFD8C")]
    [InlineData(true, "85E13232F80A7A5C")]
    public void FourSeasonChanges_OriginalDatabase_CountersPerSeason(bool active, string expected)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 5);
        var season = game.Season;
        var seasons = new List<string>();
        var print = RngTwinProbeTests.Run(game, active,
            afterStep: g =>
            {
                if (g.Season == season)
                    return;
                season = g.Season;
                Assert.All(AllPlayers(g), p => Assert.Equal(0, p.Games + p.Goals + p.Assists + p.Penalties2 + p.GoalsAgainst));
            },
            beforeChange: g =>
            {
                var players = AllPlayers(g).ToList();
                var goals = players.Sum(p => p.Goals);
                var league = g.Results.Sum(r => r.HomeGoals + r.AwayGoals);
                Assert.True(goals > league / 2, $"{goals} Spielertore bei {league} Ligatoren");
                Assert.True(players.Sum(p => p.Assists) <= goals);
                Assert.True(players.Sum(p => p.GoalieMinutes) > 0);
                seasons.Add($"{g.Season}: Ligaspiele {g.Results.Count}, Tore/Spiel {league / (double)g.Results.Count:F2}, Spielertore {goals}");
            });
        foreach (var line in seasons)
            output.WriteLine(line);
        Assert.Equal(4, seasons.Count);
        output.WriteLine(print);
        Assert.Equal(expected, print);
    }

    /// <summary>Mehrsaisonprobe Modus 1 („nur Weltkugel“): WM-Spiele mit der neuen Berechnung, vier Saisonwechsel.</summary>
    [Fact]
    public void FourSeasonChanges_WorldOnly()
    {
        var game = GameModeTests.Create(11, false, true, 2);
        var print = GameModeTests.Fingerprint(game, 5);
        output.WriteLine(print);
        Assert.Equal(WorldOnlyReference, print);
    }

    // Spur transfer-vertraege-komplett (Teil 5): Titel und Konten gleich, nur die Hauptquelle (R…) verschoben – Pool und
    // Listenwechsel (0x494EF) beim Saisonwechsel ziehen andere Zahlen als die bisherige Startliste.
    // Spur spielstaerke-manager: Titel und Konten gleich, nur die Hauptquelle (R…) verschoben – der Lader der Teamwerte zieht
    // beim ersten (WM-)Spiel 1650 Zahlen; die WM-Nationalteams spielen ohne Streuung (RatedNation, Form aus dem Lader).
    // spielstaerke-manager-2: Spiele des Bundestrainers sind Managerpaarungen (Energie, Reihenwechsel, Seitentausch je
    // Minute, 0x87F7/0x8EF2/0x80CB) – andere WM-Ergebnisse und Pokalquelle (C…), Hauptquelle und Konten gleich.
    // Integration Runde 8, Welle 3 (R8W3I-01): Managerpaarungen des Bundestrainers mit dem Spielstand vor den Toren der
    // Minute – andere WM-Ergebnisse ab Saison 5 und Pokalquelle (C…); Hauptquelle und Konten gleich.
    // spielberechnung-komplett, Teil 1 (#204): Titel, Konten und Pokalquelle gleich, nur die Hauptquelle (R…) verschoben – die
    // Wanderung des Spielstarts 0x9D1B zieht beim ersten (WM-)Spiel weitere Zahlen (im Modus „nur Weltkugel“ keine weitere).
    // spielberechnung-komplett, Teil 2 (R8W3I-06): Hauptquelle und Konten gleich; das Nationalteam des Bundestrainers zieht
    // jetzt den Strafspieler 0x378C5 aus seinem Kader – andere WM-Ergebnisse ab Saison 3 und Pokalquelle (C…).
    // kader-transfer, Teil 1 (A170, 0x29A3F): Titel, Konten und Pokalquelle gleich, nur die Hauptquelle (R…) verschoben – der
    // Managerverein (Bundesliga) bekommt beim Spielstart 25 statt 20 Kaderplätze; die Kadererzeugung zieht dafür mehr Zahlen.
    // kader-transfer, Teil 5 (0x07C7E): unverändert – die Poolumverteilung des Saisonwechsels gehört zum Tageslauf 0x54C9F, den es
    // im Modus „nur Weltkugel“ nicht gibt; die des Spielstarts zieht aus der Quelle des Kaderaufbaus.
    // wettbewerbe-spiel, Teil 3 (A011 ff.): Hauptquelle und Konten gleich; Weltmeister und Pokalquelle (C…) neu – die Länder
    // spielen mit Kondition/Technik je Teil (DGROUP 0x4C4E − 2) und Form/Tagesform ihres Vereinsplatzes statt eines
    // Mittelwerts mit Form 50 (vorher 4 von 5 Titeln für Russland 52, jetzt 52, 54, 63, 55, 63).
    // Integration Runde 11 (+ wettbewerbe-spiel): Abdrücke auf dem integrierten Stand neu ermittelt (alle vier Spuren ändern
    // Spielverlauf bzw. Zufallsverbrauch; dazu die Anschlüsse der Integration: Verletzungsart +0x17, Neuaufstellung je Managerzug, Bezugsbewertung nach der Startaufstellung).
    // Runde 13, Spur saison Teil 4 (A058, A163): Konten gleich; Weltmeister ab Saison 2, Haupt- und Pokalquelle neu – die große
    // Wanderung 0x9D1B (Datei 0x56448) läuft auch im Modus „nur Weltkugel“ und würfelt die Form aller Plätze neu, dazu zieht der
    // Oberliga-Austausch (Datei 0x56238) zwei Nachrücker aus der Hauptquelle.
    // kader-start Teil 2 (U15-a, L13): neu – der fest gewählte Verein tauscht beim Spielstart in die Start-Liga (Datei 0x29CF2, auch innerhalb der Bundesliga); Zufallsverbrauch und Teamwerte ab Spielstart anders.
    // kader-start Teil 3 (R-K5, L13): neu – Satzfolge vor der Spielvorbereitung aus dem Spielstart-Seed (Datei 0x43A17), Zufallsplatz des Starttauschs als Satzplatz.
    // Review #688 (R688-05, Fixlauf Leitstelle Runde 14): Konten gleich; Weltmeister ab Saison 3 und Haupt-/Pokalquelle neu – der
    // Saisonwechsel behält die Markt-Plätze (kein Listenwechsel 0x494EF) und zieht dafür keine Zahlen. Gegenprobe: alter
    // TransferMarket.StartSeason → alter Wert; Takt vor dem Halt (R688-04) und Sommerpause (R688-03) einzeln zurück → gleicher Wert.
    // abgleich-rest Teil 3 (#732, R16-D2 = A): Titel und Zufallsquellen gleich, nur das Konto von Satz 0 – der Tagesabschluss läuft
    // im Modus 1 in Sommerpause und WM-Schleife wie im Original (Datei 0x56512, 0x5569A). Gegenprobe: RunSummerBreak und
    // OpenWorldOnlyLoopDay ohne Tagesabschluss → alter Wert.
    // Runde 18, Spur abgleich-dosbox Teil 2 (#773, R15-E2 = C): neu – 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus
    // (LRandomCycle; Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere
    // Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel. Rückschaltprobe: MatchEngine.Original.cs von 5367ba8 → alte Werte.
    // Runde 21, Spur start-lader (A106/A108, R21-D2 = A): neu – Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle
    // (Datei 0x439BB vor der Spielvorbereitung 0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und
    // Wanderung des Spielstarts (Datei 0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem
    // Spielstart. Rückschaltprobe: src/ von 40f67fc (ohne start-lader) + dieser Test → rot (alte Werte).
    // Runde 21, Spur zusehen Teil 2 (A541, R21-D2 = A, Rebase auf start-lader): Konten und Hauptquelle gleich; Weltmeister und
    // Pokalquelle (C…) neu – die Ernennung schaltet „WM-Spiele“ ein (Datei 0x54D38 → 0x553FF, 0x5545F), die WM-Gruppenspiele der
    // anderen Länder laufen durch die Minutenschleife (Datei 0x3702E). Rückschaltprobe: ohne „Options.ShowWorldCup = true“ in
    // GameState.ShowWorldCupForNationalCoach → alter Wert (…C908745551).
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Kaderplatzfelder des Markts und Starttendenz (Datei 0x42E6B), Laufbahnende freier Poolplätze (Datei 0x27897) ziehen aus dem gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Spur national Runde 22 Teil 1 (A109, A424, A494, A551): neu – Länderspiele mit Spielvorbereitung 0x8365 und stehendem Einsatz 0x26, Tagesform nach WM-Gruppenterminen, Verletzungen und Belastung im Satz 5; anderer Zufallsverbrauch ab der ersten WM. Rückschaltprobe: Core-Änderung zurück → alter Wert.
    // Runde 22, Spur national Teil 2 (A498, A825; R21-D2 = A): neu – die Länder mischt 0x35EDD am 29. April aus dem gemeinsamen Strom (Datei 0x5644E, auch ohne WM 40 Würfe), Schritt (c) der WM-Schleife entfällt nach der letzten Strafe beim Land des Bundestrainers (Datei 0x35AB8 → 0xA70E = 5); anderer Zufallsverbrauch ab dem ersten 29. April bzw. der ersten WM. Rückschaltprobe: SeasonFlow.cs/CupsWorld.cs/CupsNational.WorldCupLoop.cs von fbdc326 → alte Werte.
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
    // Spur live-verschraenkt Teil 2b (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – Pokal-, Play-off-, Aufstiegsrunden-, Europapokal-
    // und WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    // MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von f8bb0ad + dieser Test → rot (alte Werte).
    // Fixlauf live-verschraenkt, Rebase auf main 9d9ae39 (Runde 26, R21-D2 = A, R15-E2 = C): neu – verschränkte Liga- und
    // Pokaltermine (0x37A62, #1032) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330, #1034) zusammen ergeben einen anderen
    // Zufallsverlauf als jede Änderung allein. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 9d9ae39
    // (main) bzw. 5d491e5 (alter Head) → deren Werte, hier rot.
    // Spur weltkugel-satz0 Teil 1 (Runde 28, A411 #1085, R21-D2 = A, R15-E2 = C): neu – der Spielstart legt auch im Modus 1 den
    // Kader von Satz 0 im Poolaufbau an (Datei 0x5B0BB–0x5B2BE aus dem gemeinsamen Strom, Poolplätze 2–3, 22–31, 98–110 nie auf
    // dem Markt); anderer Zufallsverlauf ab dem Spielstart, andere Gehälter und Konten. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von df0a38f (main) + dieser Test → rot (alte Werte).
    // Spur weltkugel-satz0 Teil 2 (A408 #1084, R21-D2 = A, R15-E2 = C): neu – Schritt (c) der WM-Schleife rechnet auch im Modus 1
    // Verträge, Heilung, Training, Tendenz und Aufstellung von Satz 0 (0x07169 ohne Modusabfrage, Datei 0x073E3–0x07C07) und zieht
    // dafür aus dem gemeinsamen Strom; andere WM-Ergebnisse und Konten. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von Teil 1 (7d2d88a) + dieser Test → rot (Werte von Teil 1).
    // Spur pruefung-karte (#1106, R15-E2 = C): neu – der Spielstart zieht die Startwerte von Satz 0 auch im Modus 1 aus dem gemeinsamen
    // Strom (Managerschleife Datei 0x29B57–0x2A0A3 ohne Modusabfrage), vorher aus einer eigenen Quelle; anderer Zufallsverlauf ab dem
    // Spielstart, gleiche Verteilung. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von d77b520 (main) + dieser Test → rot (Werte von weltkugel-satz0 Teil 3).
    private const string WorldOnlyReference =
        "WorldChampion=52|500000|WorldChampion=52|-1498793|WorldChampion=52|-4474043|WorldChampion=54|-9083220|WorldChampion=52|-16227356|R1895433647";

    /// <summary>
    /// Größenordnung gegen das Video „MEISTER werden in 75 Minuten“ (Reihe karriere, Bild 01019: Oberliga nach dem
    /// 36. Spieltag 1732 Tore in 216 Spielen = 8,0 je Spiel, 17 Unentschieden = 7,9 %). Originaldaten, eine Hauptrunde.
    /// </summary>
    [GameDataFact]
    public void OriginalDatabase_GoalsPerGame_InVideoRange()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 30, StartLeague = League.Oberliga });
        // wettbewerbe-spiel, Teil 7 (+0x19 gewürfelt): Seed 8 statt 7 – der Startwurf verschiebt die Zufallsfolge der
        // Managerpaarungen; Seed 7 hatte danach in der 2. Liga 3 von 216 Unentschieden (1,4 %). Mittel über Seeds 1–16 vorher
        // und nachher gleich (Bundesliga 11,4/11,2 %, 2. Liga 8,5/8,5 %, Oberliga 9,2/9,4 %; Tore 6,50/6,33, 7,79/7,84, 8,04/8,09).
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 8);
        while (game.PlayedMatchDays < 36)
            TestSeason.PlayMatchDay(game);
        foreach (var league in Enum.GetValues<League>())
        {
            var results = game.Results.Where(r => r.League == league).ToList();
            var perGame = results.Average(r => r.HomeGoals + r.AwayGoals);
            var draws = results.Count(r => r.HomeGoals == r.AwayGoals) / (double)results.Count;
            output.WriteLine($"{league}: {results.Count} Spiele, {perGame:F2} Tore je Spiel, Heim {results.Average(r => r.HomeGoals):F2}, Unentschieden {draws:P1}");
            // Integration Runde 8, Welle 3: Der Videobeleg gilt nur für die Oberliga (8,0). Die Bundesliga (ohne
            // Managerpaarung) streut über den gemeinsamen Zufallsstrom zwischen 5,97 und 6,69 (Seeds 1–12, R8W3I-14) – in
            // der Oberliga 6–10 wie belegt, in den übrigen Ligen nur eine Plausibilitätsspanne 5–11.
            if (league == League.Oberliga)
                Assert.InRange(perGame, 6.0, 10.0);
            else
                Assert.InRange(perGame, 5.0, 11.0);
            // Spur spielberechnung-komplett (#204): Mit der Wanderung der Teamwerte liegen die Bundesligavereine enger
            // zusammen (69 … 94); Seed 7 hatte dort 15,3 % Unentschieden. Mittel über 12 Seeds × 4 Saisons 10,7 %, Video
            // (Reihe folgen, Bild folge21_01558: Bundesliga nach dem 44. Spieltag) 30 von 264 = 11,4 %.
            Assert.InRange(draws, 0.03, league == League.Oberliga ? 0.15 : 0.17);
        }
    }
}
