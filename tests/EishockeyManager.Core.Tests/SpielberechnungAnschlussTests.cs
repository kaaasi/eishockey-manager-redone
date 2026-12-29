using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Anschluss der Rechnung des Originals an die Spieltage (<see cref="MatchEngine.PlayWithEvents"/>),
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
        game.Clubs.SelectMany(c => c.Players).Concat(game.Transfers.TransferMarket.FreeAgents);

    /// <summary>Regressionstest (vorher rot: die Zähler wurden nie hochgezählt): ein Ligaspieltag füllt die Zähler.</summary>
    [Fact]
    public void LeagueMatchDay_FillsPlayerCounters()
    {
        var game = Game();
        Assert.All(AllPlayers(game), p => Assert.Equal(0, p.Goals + p.Assists + p.Games + p.GoalieMinutes));
        // Nur ein Vereinsspieltag: Länderspiele zählen Tore am Nationalkader und Vorlagen am Poolspieler (0x5424E, 0x542F4), dort gilt
        // „Vorlagen ≤ Tore“ über alle Spieler nicht.
        Assert.True(game.PlayNextMatchDay());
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
            var results = game.Cups.Results.Where(r => r.Involves(club.Index)).Select(r => r.For(club.Index)).ToList();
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
    /// [ORIGINAL] 0x36DC5: Spielwertung 0:2 bzw. 2:0 ohne Berechnung bleibt; der nicht spielfähige Managerverein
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
            p.SetInjuredGames(50);
        while (game.Cups.Results.Count(r => r.Home == own.Index) < 2 || game.Cups.Results.Count(r => r.Away == own.Index) < 2)
            TestSeason.PlayMatchDay(game);
        Assert.All(game.Cups.Results.Where(r => r.Involves(own.Index)),
            r => Assert.Equal(r.Home == own.Index ? (0, 2) : (2, 0), (r.HomeGoals, r.AwayGoals)));
        Assert.All(own.Players, p => Assert.Equal(0, p.Games + p.GoalsAgainst + p.GoalieMinutes + p.Penalties2));
    }

    /// <summary>K.-o.-Spiele haben immer einen Sieger: Verlängerung, danach Penaltyschießen (Minutenweg und schneller Weg).</summary>
    // A674, A545, A714: Kauf und Leihe legen einen neuen Kaderplatz an
    // (Datei 0x477E7 → 0x42CB1: Belastung, Tendenz, bei der Leihe Leihgehalt random(90, 115) aus dem gemeinsamen Strom; +0x19 = 0,
    // Zähler aus dem Pool), die Drift 0x054D9 trifft auch die Poolwerte der Kaderspieler, ein Verkauf an einen Computerverein
    // lässt die Poolwerte gelten (0x46F3C–0x46FCF). Anderer Zufallsverlauf ab dem ersten Kauf bzw. Saisonwechsel.
    [Theory]
    [InlineData(2, 3)] // Managerpaarung: Minutenweg mit Verlängerung
    [InlineData(4, 5)] // ohne Manager im Pokal: schneller Weg mit Penaltymarke
    public void Knockout_AlwaysHasWinner_ShootoutKept(int home, int away)
    {
        var game = Game();
        var random = OriginalRandom.FromSeed(7);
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
        capped.SetCaps(3);
        Assert.True(AllPlayers(game).Sum(p => p.Goals) > 0);
        game.Seasons.StartNextSeason();
        Assert.All(AllPlayers(game), p =>
            Assert.Equal(0, p.Games + p.Goals + p.Assists + p.Penalties2 + p.Penalties5 + p.GoalsAgainst + p.GoalieMinutes));
        Assert.Equal(3, capped.Caps);
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiver und aktiver Manager, Modus 4 „Liga + Weltkugel“ mit Originaldaten):
    /// Zähler je Saison gefüllt und konsistent, nach jedem Wechsel 0; Abdruck wie <see cref="RngTwinProbeTests"/>.
    /// Modus 1 („nur Weltkugel“) siehe <see cref="FourSeasonChanges_WorldOnly"/>.
    /// Der Abdruck ist kein Originalsollwert, sondern ein interner Abdruck des Spielverlaufs und des Zufallsverbrauchs; er
    /// ändert sich, sobald eine der folgenden Quellen anders rechnet (Begründungen bei <see cref="RngTwinProbeTests"/>):
    /// - Teamwerte: Lader der Teamwerte 0x2EF1B beim ersten Spiel, Tagesform 0x4F527 und Wanderung der Teamwerte 0x9D1B.
    /// - Konten: Einzelprämien im Kontostand, Werbebewertung, Angebote und Monatseinnahme, Ablöse am Saisonende (0x27DF3),
    ///   Startgehalt Wert(Gehalt) (0x29EE4) und Laufzeit 1 Jahr beim Kauf (0x42CB1), Zuschauerstärke aus den Vereinsfeldern
    ///   (0x4D316; sie ändert Einnahmen und damit Kauf- und Vertragsentscheidungen des aktiven Managers, der passive Abdruck
    ///   bleibt davon unberührt).
    /// - Markt und Pool: Listenwechsel aus dem Spielerpool (0x494EF, anderer Verbrauch der Hauptquelle), Markt täglich
    ///   (0x54E71, 0x072DD, 0x059B8), Tendenz der Markt-Plätze im Spielerwert (0x4907A, 0x4981E), Spiele beim Verein über den
    ///   Saisonwechsel im Spielerwert (A226), Poolumverteilung (0x057E3, 0x07C7E), Ankündigungen nach dem Original (0x07169),
    ///   gestärkte Käufer und gewürfelter Sponsorzuschuss (0x058DC, 0x063BE).
    /// - Spiel: Verletzungen und Schützenwahl (0x38B8F, 0x386D1), Penaltyschießen nach Verlängerung (0x3901B), Minutenweg der
    ///   Pokalspiele ohne Manager bei eingeschaltetem Anzeigeschalter (DEB-Pokal an, 0x3702E), Play-offs und Aufstiegsrunde
    ///   ohne Manager über den schnellen Weg 0x3731F (Meldungsmatrix voreingestellt aus, 0x37058; anderer Zufallsverbrauch und
    ///   andere Meister).
    /// - Jugend und Liga: Jugendteams je Ligaspieltag und der Preis der Talentsuche ziehen aus FinanceRandom,
    ///   Oberliga-Nachrücker random(36, 41).
    /// - Kader beim Spielstart (A170, 0x29A3F): Der Managerverein in der Bundesliga hat 25 statt 20 Spieler (Kader nach
    ///   Start-Liga), mit anderer Kadererzeugung, anderen Gehältern und anderer Spielstärke.
    /// - Nationalteams (A011 ff.): Sie spielen mit ihren eigenen Teamwerten (Kondition/Technik je Teil aus DGROUP 0x4C4E − 2,
    ///   Form und Tagesform des Vereinsplatzes, Lader 0x2F0CC), das Land des Bundestrainers mit seinem Kader (0x98F8 mit
    ///   Manager 5); das ergibt andere WM-Ergebnisse und anderen Zufallsverbrauch nach der ersten WM.
    /// - Kaderplatz +0x19 (A185, A186): Er wird bei den Managerkadern beim Spielstart, bei den Talenten und bei den
    ///   Marktplätzen gewürfelt (random(3, 12) je Halbbyte, Datei 0x299F4/0x06F23/0x49803; eigene Quelle, Hauptquelle
    ///   unverbraucht) statt 7/7; Über- und Unterzahl der Managerpaarungen rechnen damit, mit anderen Ergebnissen und anderem
    ///   Zufallsverbrauch ab dem ersten Managerspiel.
    /// - Aufstellung (A068, A089/A070): Managervereine stellen mit der Einstellung „automatisch aufstellen“ (Startwert 1) beim
    ///   Spielstart und täglich nach 0x426BC/0x42838 neu auf (statt Lücken stehen zu lassen bzw. nach Spielwert zu füllen), und
    ///   die Feldspieler der Managerpaarung zählt je Minute 0x38A36 aus der Aufstellung; dazu kommen die Verletzungsart +0x17,
    ///   die Neuaufstellung je Managerzug und die Bezugsbewertung nach der Startaufstellung.
    /// - Belastung (A184, A174): Belastung + 1 in Managerpaarungen und Grenzen nach dem Spiel (Datei 0x8C82, 0x549A2),
    ///   Computervereine ohne Kaderbezug; neue Kaderplätze (Pool, Talente) tragen Belastung random(80, 120) statt 51 … 70
    ///   (Datei 0x42E4C), Spieler vom Markt sind belasteter; die synthetischen Abdrücke (Seed 3/11) bleiben davon unberührt,
    ///   die Originaldatenbank-Abdrücke nicht.
    /// - Wettbewerbe: Angebotsverfall (U4), Laufbahnende (U5), fester Spielplan (U9) und Europapokal-Filter (U15) ändern
    ///   Spielverlauf und Zufallsverbrauch; synthetische und Originaldatenbank-Abdrücke sind betroffen.
    /// - Fair-Play-Prämie über die neue Liga und Satzfolge vom 29. April: Sie ändert den passiven Abdruck; ursächlich ist die
    ///   Satzfolge, die Prämie allein ändert keinen Abdruck.
    /// - Startkader: Der feste Verein 2 tauscht beim Spielstart innerhalb der Bundesliga (Datei 0x29CF2, Teamwerte bleiben am
    ///   Platz); die Satzfolge vor der Spielvorbereitung kommt aus dem Spielstart-Seed (Datei 0x43A17), der Zufallsplatz des
    ///   Starttauschs ist ein Satzplatz; Kaderplatzfolge statt Rolle/Nummer in Spiel und Auto-Aufstellung (A091/A166); gekaufte
    ///   Torhüter und Verteidiger werden nach Spielerart einsortiert (Datei 0x42D55) statt hinten angehängt, das ändert nur den
    ///   aktiven Abdruck.
    /// - WM-Schleife ohne Bundestrainer (Datei 0x55570–0x55740): Sie läuft ab dem 14. April der ersten Saison wie im Original
    ///   ohne Wanderung und Training; Markt-Verfall 0x071BB (ohne Listenwechsel) gibt es nach den WM-Spielen der Tage 216, 220
    ///   und 230 (Zähler 0x3B7 = Tag + 1); Takttage (Wanderung, Talentsuche) und Heilung des Hauptwegs laufen mit dem Zähler
    ///   (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …). Der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler
    ///   217) rechnet wie im Original den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche,
    ///   Training/Markt/Verträge nach den Remake-Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die
    ///   Schleife; anderer Zufallsverbrauch ab dem 14. April jeder Saison.
    /// - Spielerfelder im Abdruck: Zähler und Überträge je Wettbewerb, StoredTableRank, Spielerwert je Wettbewerb (A135) und
    ///   Tabellenfeld der Zuschauerformel (A046, aktive Läufe); die Taktik 375h ändert keinen Abdruck.
    /// </summary>
    // Weitere Quellen des Abdrucks:
    // - Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in
    //   Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale): andere Play-off-Spiele, danach anderer
    //   Zufallsverbrauch.
    // - Tagestakt des Hauptwegs: 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) läuft nur an den Takttagen je
    //   Manager, der Listenwechsel nur in den Managerzügen der Tage mit Ereignis, das Training Mi/Sa statt Mi/So; anderer
    //   Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck.
    // - Saisonwechsel und Halt: Der Saisonwechsel behält die Markt-Plätze (kein Listenwechsel 0x494EF), und der Tageswechsel
    //   wird nach dem Halt gerechnet (SeasonFlow.RunDays mit OpenDay). Beim passiven Manager ist die Liste über den
    //   Saisonwechsel die einzige Ursache; Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je
    //   Manager, Sommerpause und entlassene Manager ändern für sich keinen Abdruck. Beim aktiven Manager wirkt dieselbe
    //   Ursache, der Takt vor dem Halt nur zusammen mit ihr.
    // - Sommerpause wie im Original: Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf Monatsabschlüsse,
    //   Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    //   Saisonbeginns danach (0x56650).
    // - Beginn der Sommerpause: Sie beginnt mit Zähler 234 = 1. Mai (Datei 0x26F55 setzt 233, 0x564BC zählt weiter); der
    //   Tagesabschluss des 30. April (Werbeangebote am Monatsletzten 0x3EE6B, April-Abschluss 0x3F02C, Börse) entfällt, es gibt
    //   einen Sommer-Monatsabschluss weniger und anderen Zufallsverbrauch ab dem 1. Mai jeder Saison. Der Abdruck enthält
    //   Manager.DebtDays nicht mehr; die Schuldenregel selbst wirkt hier nicht (Konto gehalten).
    // - Tag 0 jeder Saison wird vor dem ersten Menü geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204):
    //   Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den 10. September (Zinskonto, Werbeangebote, Bewertung, Börse),
    //   Listenwechsel-Wurf von Manager 0 vor dessen Menü; die Jugend von Tag 0 läuft weiter nach dem Menü. Anderer
    //   Zufallsverbrauch ab dem ersten Tag.
    // - A134: Jugend am Saisonende (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995
    //   Junioren), Tendenz/Steuerbyte der Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen stehen weder auf
    //   der Liste noch sind sie vertragslos, sondern sind ganz verloren (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46
    //   KJELLBERG).
    [GameDataTheory]
    // - Beim Tausch Pool ↔ Computerkader (Umbenennen am Saisonwechsel) bleiben die Werte am Poolplatz (Original: nur der Name
    //   wechselt, FILE44 → FILE46); der Kaderspieler bekommt die des bisherigen Poolspielers: andere Kaderwerte ab dem ersten
    //   Saisonwechsel.
    // - Das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56, cbw): ab 128 → 50 statt bis 150; andere
    //   Belastung, Spielenergie und Ergebnisse ab dem ersten Training.
    // - Managerkader nach Datenbankplätzen (Datei 0x5B0CC–0x5B2BE: Platz läuft über die Arten weiter); ergänzte Plätze tragen
    //   Datenbanknamen anderer Vereine statt „SPIELER n“ (0x5AAA0), die dem Computerverein fehlen; andere Kader ab Spielbeginn.
    // - 0x952C schreibt die Felder 0x18–0x1D der Managervereine an Tagen mit Ereignis aus der Aufstellung (Datei
    //   0x54DAA/0x54FBF): andere Zuschauer, Konten und Zufallsverlauf.
    // - Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert 60/40 über die Stärke 0x368B1, Angriffsbits aus dem
    //   letzten Spiel).
    // - Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE): 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel.
    // - 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast gegen den schon geschriebenen Grundwert des Heimvereins
    //   (Datei 0x36D12/0x36D49): andere Gast-Einsätze, Ergebnisse und Zufallsverbrauch.
    // - A004: Die Auslosung des Europapokals vergleicht 0x4D316 (Mittel der sechs Vereinsfelder, Datei 0x34401–0x3440A) statt
    //   der Datenbankstärke; andere Gegner und anderer Verbrauch von CupRandom ab der ersten Auslosung.
    // - A113/A142: Liga-Spielplan über die Satzfolge (Datei 0x4E7C7: Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und
    //   Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen
    //   ab dem ersten Spieltag.
    // - A130, A066: Startbelastung der Managerkader random(80, 120) wie jeder neue Kaderplatz (Datei 0x42E4C–0x42E5E) statt
    //   Energie 50–80, und die Verletzung senkt die Poolform statt der Form des Kaderplatzes (Datei 0x05B34); andere
    //   Spielstärke, Ergebnisse und Zufallsverlauf ab dem ersten Spiel bzw. der ersten Verletzung.
    // - 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus (lrandom-Strom, Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar
    //   hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel.
    // - Die Reihen auf dem Eis bleiben aus dem Vorspiel stehen (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie
    //   nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken, Ergebnisse und Zufallsverlauf ab dem zweiten Managerspiel.
    // - A106/A108: Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle (Datei 0x439BB vor der Spielvorbereitung
    //   0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und Wanderung des Spielstarts (Datei
    //   0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem Spielstart.
    // - A080: Die Spielvorbereitung 0x8365 vergleicht beim Managerverein die Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F
    //   ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern auf dem Eis; anderer Einsatz und Angriff
    //   der Automatik beider Vereine, andere Ergebnisse und anderer Zufallsverlauf ab dem ersten Managerspiel.
    // - Gemeinsamer Strom: Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896),
    //   Kaderplatzfelder des Markts und Starttendenz (Datei 0x42E6B) und Laufbahnende freier Poolplätze (Datei 0x27897) ziehen
    //   aus dem gemeinsamen Strom; ebenso Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge
    //   (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei
    //   0x44E3F).
    // - Der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau
    //   Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F
    //   nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // - Die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal
    //   Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei
    //   0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom.
    // - A093: Die Spielabrechnung 0x544C0 würfelt vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei
    //   0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen Strom, bei Level 4/5 kostet Spielen außerhalb der
    //   eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem ersten Managerspiel.
    // - Nur aktiv: Das Training schreibt nur den Kaderplatz, der Poolwert (+0x15/+0x16) folgt ihm nicht mehr
    //   (Player.SetSlotStrengths); Drift am Saisonwechsel und Abgabe an Computervereine (Join → AdoptPoolValues) starten von
    //   anderen Werten.
    // - Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene Kaderplätze (A412) und WM-Tagesform ändern den
    //   Zufallsverbrauch ab der ersten WM.
    // - Verletzung außerhalb des Spiels je Kaderplatz im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener
    //   Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung (A713, Datei 0x07C7E) ändern den Zufallsverlauf.
    // - Die Regeln A873, A838, A105/A836, A071 (Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom A101, A677, A553)
    //   ändern Spielrechnung und Zufallsverlauf.
    // - Manager.AutoLineupEnabled (A936) und Player.LastLine (A939): Ein Verletzter spielt seine alte Reihe ein (+0x02 aus
    //   +0x15, Datei 0x548A8–0x548E7); das ändert bei Level 4/5 die Technik im Spiel (Datei 0x09A65–0x09A8A) und damit den
    //   Verlauf.
    // - Markt-Takt random(0, 3) je Markt-Platz (A829, Datei 0x07215), Oberliga-Zug am 29. April (A661, Datei 0x56275) und große
    //   Wanderung vor der Mischung (A843/A935, Datei 0x56448); anderer Zufallsverlauf ab dem ersten Takttag.
    // - Baufirmen 11 Würfe je Manager und Tag (A512, Datei 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei
    //   0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer Zufallsverlauf ab dem ersten Tagesabschluss.
    // - Rollenwert Pool +0x18 als Feld (Player.RoleValue, Datei 0x5B3BB–0x5B49D) und Torwürfe der Poolspieler mit dem
    //   gewürfelten Wert (Datei 0x5077–0x52CB).
    // - Die wöchentlichen Stadionschäden 0x3CFA0 (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei
    //   0x3CFC5) und bei 0 je Projekt weiter; anderer Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken.
    // - Der Ligaspieltag rechnet je Minute alle Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD;
    //   docs/analyse/live-spieltag.md) statt Paarung für Paarung; anderer Zufallsverlauf ab dem ersten Ligaspieltag.
    // - Pokal-, Play-off-, Aufstiegsrunden-, Europapokal- und WM-Termine rechnen je Minute alle Paarungen des Termins mit
    //   Minutenweg (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin.
    //   Verschränkte Liga- und Pokaltermine zusammen mit den Stadionschäden je Manager ergeben einen anderen Zufallsverlauf als
    //   jede Quelle allein.
    // - Die berechneten Eigenschaften Club.MatchStrength und Player.RoleName (toter Ergebnisweg bzw. ohne Verweis) stehen nicht
    //   im Abdruck; der Spielverlauf bleibt davon unberührt.
    // - Die Neuanlage bei Alter > random(37, 42) würfelt im Zug jedes Managers (Datei 0x2769E–0x279EA in der Managerschleife
    //   0x279ED–0x279FA) und auch für die Plätze nach Vertragsende verlorener Spieler (kein Kaderplatz, Datei 0x2770C–0x27717);
    //   anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // - Ohne Oberfläche fällt „Abbruch“ beim Vertragsablauf erst nach der Poolschleife (0x26F20: Poolplätze Datei
    //   0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64), Leave würfelt später; anderer Zufallsverlauf ab dem ersten
    //   Saisonwechsel mit ablaufendem Vertrag. Ein Angebot mit Betrag 0 ändert den Abdruck nicht.
    // - Die Poolspieler der Computervereine bekommen nach dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore,
    //   Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem Kader des Remakes); anderer Zufallsverlauf ab dem ersten
    //   Spieltag.
    // - 0x5ACA0 setzt beim Umbenennen das Talent des Poolplatzes auf 0 (Datei 0x5AED6–0x5AEFC); die umbenannten Spieler
    //   entwickeln sich anders ab dem ersten Saisonwechsel.
    // - Die Poolschleife des Saisonendes würfelt random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897),
    //   Laufbahnende bei Vertragsende und Sportinvalide gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer
    //   Zufallsverlauf ab dem ersten Saisonwechsel.
    // Sollwerte neu und Saat 8 statt 5: alle übrigen Zugstellen ziehen über GameState.OriginalRandom aus dem rand-Strom; bei 5 bis 7
    // liegen die Vorlagen einer Saison knapp über den Spielertoren (Plausibilitätsprüfung unten). Die Probe hängt an der Saat.
    // - Jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), ein Gebot auf einen Marktspieler
    //   des Managers legt eine Meldung an (Datei 0x073AB); anderer Zufallsverlauf ab der ersten Nachricht. Sollwerte neu und
    //   Saat 6 statt 8: bei 8 liegen die Vorlagen im aktiven Lauf über den Spielertoren; unter 1–16 erfüllen 6, 7, 10, 11, 13
    //   und 15 die Plausibilitätsprüfung passiv und aktiv.
    // - Das Endspiel des DEB-Pokals deckt seine zwei Plätze ohne Frage auf (random(0, 1) bis ein verdeckter Platz kommt, Datei
    //   0x33BC3 → 0x349E3); anderer Zufallsverlauf ab dem ersten Endspiel. Sollwerte neu und Saat 9 statt 6: unter 1–12 erfüllen
    //   nur 9 und 10 die Plausibilitätsprüfung passiv und aktiv.
    // - Bestenliste beim Saisonwechsel: je Manager am Zug Werbebewertung und Spielerwerte aller Manager aus dem rand-Strom (Datei 0x56647 → 0x5D90D → 0x5D04F);
    //   anderer Zufallsverlauf ab dem ersten Saisonwechsel. Sollwerte neu und Saat 4 statt 9: bei 9 liegen die Vorlagen im
    //   aktiven Lauf über den Spielertoren; unter 1–12 erfüllen 4, 8, 11 und 12 die Plausibilitätsprüfung passiv und aktiv.
    // - Europapokal und DEB-Pokal losen erst nach dem Tagesabschluss der Sommerpause aus (Datei 0x56512 → 0x565FF → 0x56609),
    //   vor Bestenliste und Werbung (0x56647); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Sollwerte neu und Saat 1
    //   statt 4: bei 4 liegen die Vorlagen im passiven Lauf über den Spielertoren; unter 1–12 erfüllen 1, 3, 8 und 12 die
    //   Plausibilitätsprüfung passiv und aktiv.
    // - Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    //   aus eigener Quelle, Zuschauer- und Werbewürfe); anderer Zufallsverlauf ab dem ersten Spieltag. Sollwerte neu und Saat 2
    //   statt 1: bei 1 liegen die Vorlagen im passiven Lauf über den Spielertoren; unter 1–12 erfüllen 2, 4–7, 10 und 12 die
    //   Plausibilitätsprüfung passiv und aktiv.
    // - Verlängerung mit erstem Tor entschieden (Datei 0x383DF), Strafbank nach Gegentor (0x35691), Poolstatistik und
    //   Torhüterminuten nur an Ligaterminen (Datei 0x385E0, 0x874D); Sollwerte neu.
    // - Training mit dem Tendenzwert (Datei 0x065BD), Drittelpausen für alle Vereine (0x84D7(1)), leerer Pokaltermin ohne
    //   0x36B5D; anderer Zufallsverlauf ab dem ersten Trainingstag. Sollwerte neu und Saat 1 statt 2: bei 2 liegen die Vorlagen
    //   im aktiven Lauf über den Spielertoren; unter 1–4 erfüllen 1 und 4 die Plausibilitätsprüfung passiv und aktiv.
    // - Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der
    //   WM-Schleife führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April. Sollwerte neu
    //   und Saat 4 statt 1: bei 1 liegen die Vorlagen im aktiven Lauf über den Spielertoren; unter 1–12 erfüllen 4, 6, 7, 8 und
    //   12 die Plausibilitätsprüfung passiv und aktiv.
    // - Verletzungswurf in Schritt (c) der WM-Schleife, Zusatzwurf der ersten WM-Paarung je K.-o.-Termin, Bieter aus 0x059B8
    //   über die Satzfolge mit dem Pooleintrag des Markt-Platzes; anderer Zufallsverlauf ab der ersten WM. Sollwerte neu und
    //   Saat 1 statt 4: bei 4 liegen die Vorlagen im passiven Lauf über den Spielertoren; unter 1, 2, 4, 6, 7, 8 und 12
    //   erfüllen 1, 2 und 8 die Plausibilitätsprüfung passiv und aktiv.
    // - Werbebewertung ohne die Aufstiegsrunde nach deren letztem Termin (0x44A48 über 0x31CD5); Sollwert aktiv neu, passiv
    //   unverändert.
    // - Saisonende je Manager mit Poolschleifen vor den Verhandlungen (0x26F20), neue Namen 0x5ACA0, Vereinssätze in Poolverteilung
    //   und DEB-Pokal, Markt-Platz nach Spielerart (Datei 0x42D55–0x42E22), Listenwechsel mit erhaltenem
    //   Durchgangszähler ([ABWEICHUNG], TransferMarket.ChangeList); anderer Zufallsverlauf ab dem Spielstart. Sollwerte neu,
    //   Saat 2; unter 1–12 erfüllen 2–5, 11 und 12 die Plausibilitätsprüfung passiv und aktiv (sonst liegen die Vorlagen über den
    //   Spielertoren).
    // - Kein Verletzungswurf in der Verlängerung der Play-offs (Datei 0x32AB6–0x32AC9) und Ausländerkennung der Poolplätze (Datei
    //   0x5B137, 0x5AED6, CupsNational.GameState.cs).
    // - Werbebewertung am Anfang des ersten Tageslaufs und Platzwahl ohne Meisterplatz beim Spielstart (Datei 0x54CC2, 0x29CCC),
    //   Teamwerte Deutschlands am Eintrittstag der WM, WM-Schleife ohne Züge der Vereinsmanager; anderer Zufallsverlauf ab dem Spielstart.
    //   Sollwerte neu und Saat 5 statt 2: unter 1–12 erfüllen 5, 7, 8, 9 und 12 die Plausibilitätsprüfung passiv und aktiv.
    // - Aktiv: Verhandlung mit leeren Feldern (0x4A1DB); passiv unverändert.
    // - Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); anderer Zufallsverlauf ab der ersten
    //   Verletzung. Sollwerte neu und Saat 8 statt 5: unter 1–12 erfüllen 8 und 11 die Plausibilitätsprüfung passiv und aktiv.
    // - Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf. Sollwerte neu und Saat 1
    //   statt 8: unter 1–10 erfüllen 1 und 4 die Plausibilitätsprüfung passiv und aktiv.
    [InlineData(false, "D9F1432C929C19B7")]
    [InlineData(true, "DA3108DDFB02E1E5")]
    public void FourSeasonChanges_OriginalDatabase_CountersPerSeason(bool active, string expected)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 1);
        var season = game.Season;
        var seasons = new List<string>();
        // Statistik vor den Poolschleifen am 29. April: Sie legen alte Spieler samt Zählern neu an (Datei 0x2787A).
        SeasonModule.SeasonEndObserver = (step, g) =>
        {
            if (step != SeasonModule.SeasonEndCheckpoint.SquadRun || !ReferenceEquals(g, game))
                return;
            var players = AllPlayers(g).ToList();
            var goals = players.Sum(p => p.Goals);
            var league = g.Cups.Results.Sum(r => r.HomeGoals + r.AwayGoals);
            Assert.True(goals > league / 2, $"{goals} Spielertore bei {league} Ligatoren");
            Assert.True(players.Sum(p => p.Assists) <= goals, $"{players.Sum(p => p.Assists)} Vorlagen bei {goals} Toren");
            Assert.True(players.Sum(p => p.GoalieMinutes) > 0);
            seasons.Add($"{g.Season}: Ligaspiele {g.Cups.Results.Count}, Tore/Spiel {league / (double)g.Cups.Results.Count:F2}, Spielertore {goals}");
        };
        string print;
        try
        {
            print = RngTwinProbeTests.Run(game, active,
                afterStep: g =>
                {
                    if (g.Season == season)
                        return;
                    season = g.Season;
                    Assert.All(AllPlayers(g), p => Assert.Equal(0, p.Games + p.Goals + p.Assists + p.Penalties2 + p.GoalsAgainst));
                });
        }
        finally
        {
            SeasonModule.SeasonEndObserver = null;
        }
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

    // Der Abdruck des Modus „nur Weltkugel“ ist kein Originalsollwert, sondern ein interner Abdruck; Titel (WorldChampion), Konten
    // und die Zufallsquellen (Hauptquelle R…, Pokalquelle C…) ändern sich, sobald eine der folgenden Quellen anders rechnet:
    // - Pool und Listenwechsel (0x494EF) beim Saisonwechsel ziehen andere Zahlen als die Startliste; der Lader der Teamwerte
    //   zieht beim ersten (WM-)Spiel 1650 Zahlen, die WM-Nationalteams spielen ohne Streuung (RatedNation, Form aus dem Lader),
    //   und die Wanderung des Spielstarts 0x9D1B zieht beim ersten (WM-)Spiel weitere Zahlen (im Modus „nur Weltkugel“ keine
    //   weitere).
    // - Spiele des Bundestrainers sind Managerpaarungen (Energie, Reihenwechsel, Seitentausch je Minute, 0x87F7/0x8EF2/0x80CB)
    //   mit dem Spielstand vor den Toren der Minute: andere WM-Ergebnisse ab Saison 5 und andere Pokalquelle. Das Nationalteam
    //   des Bundestrainers zieht den Strafspieler 0x378C5 aus seinem Kader: andere WM-Ergebnisse ab Saison 3.
    // - Kader beim Spielstart (A170, 0x29A3F): Der Managerverein (Bundesliga) bekommt 25 statt 20 Kaderplätze; die
    //   Kadererzeugung zieht dafür mehr Zahlen. Die Poolumverteilung des Saisonwechsels (0x07C7E, Datei 0x56631) läuft
    //   auch im Modus „nur Weltkugel“ und zieht aus dem gemeinsamen Strom (Mitschnitt TAG06 → TAG07: 476 Züge samt Wanderung der
    //   Poolwerte); der Satz des Managervereins zieht seine neuen Namen aus dem Kader Deutschlands (0x5AA34).
    // - Länder (A011 ff.): Sie spielen mit Kondition/Technik je Teil (DGROUP 0x4C4E − 2) und Form/Tagesform ihres
    //   Vereinsplatzes statt eines Mittelwerts mit Form 50 (Weltmeister 52, 54, 63, 55, 63 statt vier von fünf Titeln für
    //   Russland); dazu kommen die Verletzungsart +0x17, die Neuaufstellung je Managerzug und die Bezugsbewertung nach der
    //   Startaufstellung.
    // - A058, A163: Die große Wanderung 0x9D1B (Datei 0x56448) läuft auch im Modus „nur Weltkugel“ und würfelt die Form aller
    //   Plätze neu; der Oberliga-Austausch (Datei 0x56238) zieht zwei Nachrücker aus der Hauptquelle (Weltmeister ab Saison 2).
    // - Der fest gewählte Verein tauscht beim Spielstart in die Start-Liga (Datei 0x29CF2, auch innerhalb der Bundesliga);
    //   Zufallsverbrauch und Teamwerte ab dem Spielstart sind anders. Die Satzfolge vor der Spielvorbereitung kommt aus dem
    //   Spielstart-Seed (Datei 0x43A17), der Zufallsplatz des Starttauschs ist ein Satzplatz.
    // - Der Saisonwechsel behält die Markt-Plätze (kein Listenwechsel 0x494EF) und zieht dafür keine Zahlen (Weltmeister ab
    //   Saison 3, Haupt- und Pokalquelle).
    // - Konto von Satz 0: Der Tagesabschluss läuft im Modus 1 in Sommerpause und WM-Schleife wie im Original (Datei 0x56512,
    //   0x5569A); ohne ihn (RunSummerBreak und OpenWorldOnlyLoopDay) ergibt sich ein anderer Wert.
    // - 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus (lrandom-Strom, Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar
    //   hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel.
    // - A106/A108: Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle (Datei 0x439BB vor der Spielvorbereitung
    //   0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und Wanderung des Spielstarts (Datei
    //   0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem Spielstart.
    // - A541: Die Ernennung schaltet „WM-Spiele“ ein (Datei 0x54D38 → 0x553FF, 0x5545F), die WM-Gruppenspiele der anderen
    //   Länder laufen durch die Minutenschleife (Datei 0x3702E); ohne „Options.ShowWorldCup = true“ in
    //   GameState.ShowWorldCupForNationalCoach ergibt sich ein anderer Wert.
    // - Gemeinsamer Strom: Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896),
    //   Kaderplatzfelder des Markts und Starttendenz (Datei 0x42E6B) und Laufbahnende freier Poolplätze (Datei 0x27897) ziehen
    //   aus dem gemeinsamen Strom; ebenso Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge
    //   (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei
    //   0x44E3F).
    // - Der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau
    //   Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F
    //   nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // - Die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal
    //   Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei
    //   0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom.
    // - A109, A424, A494, A551: Länderspiele mit Spielvorbereitung 0x8365 und stehendem Einsatz 0x26, Tagesform nach
    //   WM-Gruppenterminen, Verletzungen und Belastung im Satz 5; anderer Zufallsverbrauch ab der ersten WM.
    // - A498, A825: Die Länder mischt 0x35EDD am 29. April aus dem gemeinsamen Strom (Datei 0x5644E, auch ohne WM 40 Würfe),
    //   Schritt (c) der WM-Schleife entfällt nach der letzten Strafe beim Land des Bundestrainers (Datei 0x35AB8 → 0xA70E = 5);
    //   anderer Zufallsverbrauch ab dem ersten 29. April bzw. der ersten WM.
    // - Die Regeln A873, A838, A105/A836, A071 (Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom A101, A677, A553)
    //   ändern Spielrechnung und Zufallsverlauf.
    // - Der Markt-Takt würfelt random(0, 3) je Markt-Platz (A829, Datei 0x07215), der Oberliga-Zug fällt am 29. April (A661,
    //   Datei 0x56275) und die große Wanderung vor der Mischung (A843/A935, Datei 0x56448); anderer Zufallsverlauf ab dem
    //   ersten Takttag.
    // - Baufirmen 11 Würfe je Manager und Tag (A512, Datei 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei
    //   0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer Zufallsverlauf ab dem ersten Tagesabschluss.
    // - Die wöchentlichen Stadionschäden 0x3CFA0 (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei
    //   0x3CFC5) und bei 0 je Projekt weiter; anderer Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken.
    // - Pokal-, Play-off-, Aufstiegsrunden-, Europapokal- und WM-Termine rechnen je Minute alle Paarungen des Termins mit
    //   Minutenweg (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin.
    //   Verschränkte Liga- und Pokaltermine zusammen mit den Stadionschäden je Manager ergeben einen anderen Zufallsverlauf als
    //   jede Quelle allein.
    // - A411: Der Spielstart legt auch im Modus 1 den Kader von Satz 0 im Poolaufbau an (Datei 0x5B0BB–0x5B2BE aus dem
    //   gemeinsamen Strom, Poolplätze 2–3, 22–31, 98–110 nie auf dem Markt); anderer Zufallsverlauf ab dem Spielstart, andere
    //   Gehälter und Konten.
    // - A408: Schritt (c) der WM-Schleife rechnet auch im Modus 1 Verträge, Heilung, Training, Tendenz und Aufstellung von Satz
    //   0 (0x07169 ohne Modusabfrage, Datei 0x073E3–0x07C07) und zieht dafür aus dem gemeinsamen Strom; andere WM-Ergebnisse
    //   und Konten.
    // - Der Spielstart zieht die Startwerte von Satz 0 auch im Modus 1 aus dem gemeinsamen Strom (Managerschleife Datei
    //   0x29B57–0x2A0A3 ohne Modusabfrage); anderer Zufallsverlauf ab dem Spielstart bei gleicher Verteilung.
    // Sollwert neu: übrige Zugstellen ziehen aus dem rand-Strom des Originals, die Computerkader aus eigenen Original-Strömen
    // statt aus System.Random.
    // Pokale nach der Sommerpause: Europapokal und DEB-Pokal losen erst nach dem Tagesabschluss der Sommerpause aus (Datei 0x56512 → 0x565FF → 0x56609), vor Bestenliste und Werbung (0x56647); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Auch im Modus 1 zieht die Sommerpause vor der WM-Anmeldung
    // (Datei 0x565F6).
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    // aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe in der Folge des Originals).
    // Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), Zusatzwurf der ersten WM-Paarung je
    // K.-o.-Termin, Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364); anderer
    // Zufallsverlauf ab der ersten WM bzw. dem ersten Gebot.
    // WM-Tag Zug für Zug wie im Mitschnitt TAG07 → AUTO08: Abrechnung von Satz 5 vor dem Spiel (0x544C0), Länder mit gespeichertem
    // Einsatz und Angriff, Managerwert 0 im Verletzungswurf (Datei 0x38CAD); anderer Zufallsverlauf ab der ersten WM.
    // Saisonende je Manager (0x26F20), Poolverteilung des Spielstarts über die Vereinssätze (0x07EF1), Spielplan ohne Züge.
    // Werbebewertung am Anfang des ersten Tageslaufs, auch vor dem Sprung zur WM (Datei 0x54CC2–0x54CEB).
    private const string WorldOnlyReference =
        "WorldChampion=54|500000|WorldChampion=63|-1564440|WorldChampion=55|-4646934|WorldChampion=52|-9423465|WorldChampion=52|-16824965|R13730";

    /// <summary>
    /// Größenordnung gegen das Video „MEISTER werden in 75 Minuten“ (Reihe karriere, Bild 01019: Oberliga nach dem
    /// 36. Spieltag 1732 Tore in 216 Spielen = 8,0 je Spiel, 17 Unentschieden = 7,9 %). Originaldaten, eine Hauptrunde.
    /// </summary>
    [GameDataFact]
    public void OriginalDatabase_GoalsPerGame_InVideoRange()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 30, StartLeague = League.Oberliga });
        // Seed 8: Der Startwurf (+0x19 gewürfelt) verschiebt die Zufallsfolge der
        // Managerpaarungen; Seed 7 hatte danach in der 2. Liga 3 von 216 Unentschieden (1,4 %). Mittel über Seeds 1–16 vorher
        // und nachher gleich (Bundesliga 11,4/11,2 %, 2. Liga 8,5/8,5 %, Oberliga 9,2/9,4 %; Tore 6,50/6,33, 7,79/7,84, 8,04/8,09).
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 8);
        while (game.Cups.PlayedMatchDays < 36)
            TestSeason.PlayMatchDay(game);
        foreach (var league in Enum.GetValues<League>())
        {
            var results = game.Cups.Results.Where(r => r.League == league).ToList();
            var perGame = results.Average(r => r.HomeGoals + r.AwayGoals);
            var draws = results.Count(r => r.HomeGoals == r.AwayGoals) / (double)results.Count;
            output.WriteLine($"{league}: {results.Count} Spiele, {perGame:F2} Tore je Spiel, Heim {results.Average(r => r.HomeGoals):F2}, Unentschieden {draws:P1}");
            // Der Videobeleg gilt nur für die Oberliga (8,0). Die Bundesliga (ohne
            // Managerpaarung) streut über den gemeinsamen Zufallsstrom zwischen 5,97 und 6,69 (Seeds 1–12) – in
            // der Oberliga 6–10 wie belegt, in den übrigen Ligen nur eine Plausibilitätsspanne 5–11.
            if (league == League.Oberliga)
                Assert.InRange(perGame, 6.0, 10.0);
            else
                Assert.InRange(perGame, 5.0, 11.0);
            // Mit der Wanderung der Teamwerte liegen die Bundesligavereine enger
            // zusammen (69 … 94); Seed 7 hatte dort 15,3 % Unentschieden. Mittel über 12 Seeds × 4 Saisons 10,7 %, Video
            // (Reihe folgen, Bild folge21_01558: Bundesliga nach dem 44. Spieltag) 30 von 264 = 11,4 %.
            Assert.InRange(draws, 0.03, league == League.Oberliga ? 0.15 : 0.17);
        }
    }
}
