using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Jugendteams nach em.exe: Startwerte (Datei 0x29B76–0x29BC1), Ligaspieltag (Datei 0x39DEC)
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

    /// <summary>Regression das Ligabyte der Jugend ist die Start-Liga (DGROUP 0x11A), nicht die Liga des Vereins.</summary>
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
        // [ORIGINAL] Der Jugendwechsel 0x3A13B läuft am 29. April (Datei 0x55889, Saisonwechsel
        // Schritt 3) vor dem Fenster „Saisonende“ (Datei 0x5645D), das die Junioren-Stärke für die Jugend am Saisonende liest – auf dem
        // Bildschirm „Saisonende“ also schon gewechselt, beim Saisonwechsel nicht noch einmal.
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
            // A384/A670: Die Jugend eines Tages läuft nach dessen Menüs (Datei 0x55003–0x5502C), ein Fortsetzen rechnet also die
            // Ligaspieltage vom Halt (einschließlich) bis zum nächsten Halt (ausschließlich), dazu Tag 0 im ersten Schritt.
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
                        TestSeason.KeepSquad(game, me, extendExpired: true); // Abdruck mit gehaltenem Kader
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
        // Sollwert des Protokolls (Seed 5, 4 Saisonwechsel): Abdruck des Platz- und Stärkeverlaufs aller Jugendteams.
        // Er ist kein Originalsollwert und ändert sich mit Ligaergebnissen und Zufallsverbrauch vor der Jugendrechnung
        // (Ursachen siehe bei den Sollwerten); die Richtung (aktiv ≥ +15, passiv ≤ −15) wird oben getrennt geprüft.
        Assert.Equal(active ? ExpectedActive : ExpectedPassive, run);
    }

    // Der Sollwert ist ein interner Abdruck des Zufallsverlaufs, kein Originalsollwert. Er ändert sich mit jeder Regel, die
    // Spielrechnung oder Zufallsverbrauch vor der Jugendrechnung berührt; die Richtung (aktiv ≥ +15) wird getrennt geprüft.
    // Der Wert hängt an folgenden Ursachen:
    // - Spielstart: Der fest gewählte Verein tauscht beim Spielstart in die Start-Liga (Datei 0x29CF2, auch innerhalb der
    //   Bundesliga). Die Satzfolge vor der Spielvorbereitung stammt aus dem Spielstart-Seed (Datei 0x43A17), der Zufallsplatz
    //   des Starttauschs ist ein Satzplatz. Der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom
    //   (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte
    //   Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan).
    // - Nationalteam: Der aktive Manager wird nicht Bundestrainer, die WM läuft trotzdem in der WM-Schleife (Datei
    //   0x55570–0x55740: kein Training, kein Markt außer nach bestimmten WM-Tagen (dort 224/228, falsch), keine Wanderung).
    //   Die Schleife läuft nach den WM-Spielen der Tage 216, 220 und 230 (Zähler 0x3B7 = Tag + 1) mit Markt-Verfall 0x071BB und
    //   ohne Listenwechsel; Takttage (Wanderung, Talentsuche) und Heilung des Hauptwegs zählen mit dem Zähler (Tage 3, 6, 10,
    //   13 … statt 0, 4, 7, 11 …). Der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler 217) rechnet wie
    //   im Original zuerst den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche, Training/Markt/Verträge
    //   nach den Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die Schleife; das ändert den Zufallsverbrauch
    //   ab dem 14. April jeder Saison.
    // - Play-offs: Die Paarung folgt der Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien
    //   in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale).
    // - Tagestakt des Hauptwegs: 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) läuft nur an den Takttagen je
    //   Manager, der Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So. Der Saisonwechsel
    //   behält die Markt-Plätze (kein Listenwechsel 0x494EF). Stadionbau am Zähler ≡ 0 allein ändert den Abdruck nicht, ebenso
    //   wenig Tendenz je Takt (A134), Aufstellung am Takt, Heilung je Manager, Sommerpause und entlassene Manager einzeln.
    // - Sommerpause wie im Original: Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf Monatsabschlüsse,
    //   Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    //   Saisonbeginns danach (0x56650). Die Sommerpause beginnt ab Zähler 234 = 1. Mai (Datei 0x26F55 setzt 233, 0x564BC zählt
    //   weiter), es gibt keinen Tagesabschluss des 30. April (Werbeangebote am Monatsletzten, April-Abschluss, Börse).
    // - Tag 0 jeder Saison wird vor dem ersten Menü geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204):
    //   Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den 10. September (Zinskonto, Werbeangebote, Bewertung, Börse),
    //   Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0 weiter nach dem Menü.
    // - A134: Jugend am Saisonende (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995
    //   Junioren), Tendenz/Steuerbyte der Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der
    //   Liste noch vertragslos, sondern ganz verloren (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG).
    // - Training: Es begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56, cbw): ab 128 → 50 statt bis 150; andere
    //   Belastung, Spielenergie und Ergebnisse ab dem ersten Training.
    // - Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert 60/40 über die Stärke 0x368B1, Angriffsbits aus dem
    //   letzten Spiel), je Paarung zuerst für den Heimverein, dann für den Gast gegen den schon geschriebenen Grundwert des
    //   Heimvereins (Datei 0x36D12/0x36D49). Beim Managerverein vergleicht sie (A080) die Stärke aus den Vereinsfeldern
    //   0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern auf dem Eis.
    // - Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE): 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel.
    // - A113/A142: Liga-Spielplan über die Satzfolge (Datei 0x4E7C7: Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und
    //   Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C).
    // - A130, A066: Startbelastung der Managerkader random(80, 120) wie jeder neue Kaderplatz (Datei 0x42E4C–0x42E5E) statt
    //   Energie 50–80; die Verletzung senkt die Poolform statt der Form des Kaderplatzes (Datei 0x05B34).
    // - 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus (lrandom-Strom, Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar
    //   hintereinander: 12,55 % statt 1/16 bei Einsatz 40).
    // - Die Reihen auf dem Eis bleiben aus dem Vorspiel stehen (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie
    //   nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken ab dem zweiten Managerspiel.
    // - A106/A108: Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle (Datei 0x439BB vor der Spielvorbereitung
    //   0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und Wanderung des Spielstarts (Datei
    //   0x43A73) in NewGame.Create statt beim ersten Spiel.
    // - Tageslauf 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B), Talent (Datei
    //   0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei
    //   0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) ziehen aus dem gemeinsamen
    //   Strom.
    // - Die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal
    //   Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei
    //   0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom.
    // - A093: Die Spielabrechnung 0x544C0 würfelt vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei
    //   0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen Strom; bei Level 4/5 kostet Spielen außerhalb der
    //   eingespielten Reihe 10 Technik (Datei 0x09A65).
    // - Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene Kaderplätze (A412) und WM-Tagesform ändern den
    //   Zufallsverbrauch ab der ersten WM.
    // - Verletzung außerhalb des Spiels je Kaderplatz im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener
    //   Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung (A713, Datei 0x07C7E).
    // - A672 (Feldspieler im Tor, Datei 0x42718–0x42777), A665 (Platztausch bei Zwangsabstieg), A582 (Kündbar der
    //   Werbeverträge) und A104 ändern Spielrechnung bzw. Zufallsverbrauch.
    // - Die Regeln A873, A838, A105/A836 und A071, die Jugend nach den Menüs (A384/A670), die Ligamischung aus dem Strom
    //   sowie A101, A677 und A553 ändern Spielrechnung und Zufallsverlauf.
    // - Der Markt-Takt würfelt random(0, 3) je Markt-Platz (A829, Datei 0x07215), der Oberliga-Zug fällt am 29. April (A661,
    //   Datei 0x56275), die große Wanderung liegt vor der Mischung (A843/A935, Datei 0x56448).
    // - Baufirmen würfeln 11 Mal je Manager und Tag (A512, Datei 0x3ED19–0x3ED48), die Sommerpause läuft je Manager
    //   verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657).
    // - Die wöchentlichen Stadionschäden 0x3CFA0 (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei
    //   0x3CFC5) und bei 0 je Projekt weiter; Stufen und Plätze können sinken.
    // - Der Ligaspieltag rechnet je Minute alle Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD;
    //   docs/analyse/live-spieltag.md) statt Paarung für Paarung. Pokal-, Play-off-, Aufstiegsrunden-, Europapokal- und
    //   WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    //   MatchEngine.PlayDate). Verschränkte Liga- und Pokaltermine (0x37A62) und Stadionschäden je Manager (0x3CFA0, Datei
    //   0x3D330) zusammen ergeben einen anderen Zufallsverlauf als jede Änderung allein.
    // - Die Poolspieler der Computervereine bekommen nach dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore,
    //   Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem Kader des Remakes).
    // - Die Poolschleife des Saisonendes würfelt random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897);
    //   Laufbahnende bei Vertragsende und Sportinvalide gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6).
    // - Jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), ein Gebot auf einen
    //   Marktspieler des Managers legt eine Meldung an (Datei 0x073AB).
    // Sollwert neu: übrige Zugstellen ziehen aus dem rand-Strom des Originals, die Computerkader aus eigenen Original-Strömen
    // statt aus System.Random.
    // Bestenliste beim Saisonwechsel: je Manager am Zug Werbebewertung und Spielerwerte aller Manager aus dem rand-Strom (Datei
    // 0x56647 → 0x5D90D → 0x5D04F); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Pokale nach der Sommerpause: Europapokal und DEB-Pokal losen erst nach dem Tagesabschluss der Sommerpause aus (Datei 0x56512 → 0x565FF → 0x56609), vor Bestenliste und Werbung (0x56647); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    // aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe in der Folge des Originals).
    // Verlängerung, Strafbank, Poolstatistik: das erste Tor der Verlängerung entscheidet (Datei 0x383DF), nach einem Gegentor mit
    // zwei Strafen kommt der Spieler von Platz 0 zurück (0x35691), Poolstatistik und Torhüterminuten nur an Ligaterminen (Datei
    // 0x385E0, 0x874D); anderer Zufallsverlauf ab dem ersten K.-o.-Termin.
    // Neu mit dem Trainingsbonus aus dem Tendenzwert (Datei 0x065BD) und den Drittelpausen für alle Vereine (0x84D7(1)).
    // Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der
    // WM-Schleife führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April.
    // Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), Zusatzwurf der ersten WM-Paarung je
    // K.-o.-Termin, Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364); anderer
    // Zufallsverlauf ab der ersten WM bzw. dem ersten Gebot.
    // Neuer Markt-Platz nach Spielerart statt am Listenende (0x42CB1, Datei 0x42D55–0x42E22); anderer Zufallsverlauf ab dem ersten
    // Listenwechsel, der eine Liste vorfindet. Den Verlauf der letzten Saison bestimmt außerdem, dass der Listenwechsel den
    // Ersatzverein eines Managervereins über den Vereinssatz der heutigen Liga zieht (Datei 0x49683–0x496EB).
    private const string ExpectedActive =
        "0:Schueler:2/11/59;0:Jugend:2/11/65;0:Junioren:2/11/66;1:Schueler:2/6/63;1:Jugend:1/11/71;1:Junioren:1/11/73;2:Schueler:1/11/75;2:Jugend:1/6/79;2:Junioren:1/6/80;3:Schueler:1/6/83;3:Jugend:1/6/83;3:Junioren:1/6/84";
    // Für den passiven Manager gelten dieselben Ursachen wie beim aktiven Sollwert (siehe dort), die Richtung (≤ −15) wird
    // getrennt geprüft. Zusätzlich wirken:
    // - Der passive Bundesligist wird Bundestrainer; nach der Ernennung läuft die WM ohne kleine Wanderung (WM-Schleife Datei
    //   0x55570–0x55740), damit ändert sich der Zufallsverbrauch ab dem 14. April. Mit Bundestrainer trainiert in der
    //   WM-Schleife nur noch Manager 0 nach bestimmten WM-Tagen (Datei 0x5565C, DGROUP 0xA70E = 0; dort 224/228, falsch), der
    //   Markt ebenso (statt Training an jedem Trainingstag und täglichem Markt). Der Wert hängt allein am Weg mit
    //   Bundestrainer.
    // - Ohne Oberfläche fällt „Abbruch“ beim Vertragsablauf erst nach der Poolschleife (0x26F20: Poolplätze Datei
    //   0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64), Leave würfelt später; anderer Zufallsverlauf ab dem ersten
    //   Saisonwechsel mit ablaufendem Vertrag. Ein Angebot mit Betrag 0 ändert den Wert nicht.
    // - A945: Ab Wechsel 2 würfelt die Neuanlage bei Alter > random(37, 42) auch für die Plätze nach Vertragsende verlorener
    //   Spieler (kein Kaderplatz, Datei 0x2770C–0x27717), die der passive Manager hier hat.
    // - Jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), ein Gebot auf einen
    //   Marktspieler des Managers legt eine Meldung an (Datei 0x073AB).
    // Sollwert neu: übrige Zugstellen ziehen aus dem rand-Strom des Originals, die Computerkader aus eigenen Original-Strömen
    // statt aus System.Random.
    // Bestenliste beim Saisonwechsel: je Manager am Zug Werbebewertung und Spielerwerte aller Manager aus dem rand-Strom (Datei
    // 0x56647 → 0x5D90D → 0x5D04F); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Pokale nach der Sommerpause: Europapokal und DEB-Pokal losen erst nach dem Tagesabschluss der Sommerpause aus (Datei 0x56512 → 0x565FF → 0x56609), vor Bestenliste und Werbung (0x56647); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    // aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe in der Folge des Originals).
    // Verlängerung, Strafbank, Poolstatistik: das erste Tor der Verlängerung entscheidet (Datei 0x383DF), nach einem Gegentor mit
    // zwei Strafen kommt der Spieler von Platz 0 zurück (0x35691), Poolstatistik und Torhüterminuten nur an Ligaterminen (Datei
    // 0x385E0, 0x874D); anderer Zufallsverlauf ab dem ersten K.-o.-Termin.
    // Neu mit dem Trainingsbonus aus dem Tendenzwert (Datei 0x065BD) und den Drittelpausen für alle Vereine (0x84D7(1)).
    // WM-Schleife: das Menü des Bundestrainers zieht je WM-Tag den Faktor der Gehaltsforderung random(85, 115) (Datei 0x555A3 →
    // 0x44E22, 0x44E3F); anderer Zufallsverlauf ab der ersten WM, hier nur der passive Lauf. Rückschaltprobe: ohne den Wurf alter
    // Wert.
    // Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der
    // WM-Schleife führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April.
    // Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), Zusatzwurf der ersten WM-Paarung je
    // K.-o.-Termin, Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364); anderer
    // Zufallsverlauf ab der ersten WM bzw. dem ersten Gebot.
    // Neuer Markt-Platz nach Spielerart statt am Listenende (0x42CB1, Datei 0x42D55–0x42E22); anderer Zufallsverlauf ab dem ersten
    // Listenwechsel, der eine Liste vorfindet.
    // WM-Tag mit Abrechnung von Satz 5 vor dem Spiel (0x544C0) und Ländern mit gespeichertem Einsatz und Angriff; anderer
    // Zufallsverlauf ab der ersten WM mit Bundestrainer, hier nur der passive Lauf.
    private const string ExpectedPassive =
        "0:Schueler:2/2/73;0:Jugend:2/2/68;0:Junioren:1/6/66;1:Schueler:2/6/62;1:Jugend:3/2/57;1:Junioren:2/2/52;2:Schueler:3/2/50;2:Jugend:3/6/48;2:Junioren:3/2/45;3:Schueler:3/6/44;3:Jugend:3/6/42;3:Junioren:3/6/42";
}
