using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// die DEB-Pokal-Auslosung im Spielablauf – Spielstart, Saisonwechsel und nach
/// dem dritten Termin jeder Runde, mit der Frage „Sind Ihre Nerven stark genug …“.
/// </summary>
public class DebCupDrawFlowTests(ITestOutputHelper output)
{
    internal static ScreenDriver StartStoppingAtDraw(int seed = 1993)
    {
        var d = FlowTests.CreateDriver(seed);
        d.StopAtDebCupDraw = true;
        d.StartNewGame();
        return d;
    }

    /// <summary>Antwort im Fragefenster: Escape = „Kein Gedanke“, sonst weiter (Enter = „Aber klar“; im Hauptmenü Klick aufs Vereinslogo).</summary>
    private static void Step(ScreenDriver d, bool live)
    {
        if (!live && d.Host.Current is DebCupDrawLiveScreen { Current: DebCupDrawLiveScreen.Phase.Ask })
            d.Press(Key.Escape);
        else
            d.Advance();
    }

    /// <summary>[ORIGINAL] Datei 0x43A8C, Video 3:40: nach „Los jetzt!“ erst die Auslosung der ersten Runde mit Frage.</summary>
    [GameDataFact]
    public void GameStart_ShowsFirstRoundDraw_WithQuestionToAll()
    {
        var d = StartStoppingAtDraw();
        var screen = Assert.IsType<DebCupDrawLiveScreen>(d.Host.Current);
        Assert.Equal(0, screen.Round);
        Assert.Equal(DebCupDrawLiveScreen.Phase.Ask, screen.Current);
        Assert.Equal(DebCup.Teams, screen.Slots.Count);
        Assert.All(screen.Slots, s => Assert.Null(s)); // leere Streifen hinter der Frage (Video 3:40–3:46)
        var before = StateFingerprint.Of(d.Host.View.Game);

        d.Click(DebCupDrawLiveScreen.NoButton.X + 5, DebCupDrawLiveScreen.NoButton.Y + 3);
        Assert.IsType<MainMenuScreen>(d.Host.Current); // „Kein Gedanke“: keine Übersicht (0x33DB1 → 0x340C7)
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game)); // ohne „live“ kein Zug (DGROUP 0xE068 = 0)
    }

    /// <summary>
    /// „Aber klar“: Plätze einzeln aufdecken, „TASTE DRÜCKEN“, Übersicht „DEB-Pokalspiele“, Hauptmenü. [ORIGINAL] Die Antwort
    /// zieht die Aufdeckreihenfolge aus dem gemeinsamen rand-Strom (je Platz random(0, 31) bis ein verdeckter Platz kommt,
    /// Datei 0x3452C–0x345A3); sonst ändert sich nichts. Vorher rot: Reihenfolge aus eigener Quelle, Strom unverändert.
    /// </summary>
    [GameDataFact]
    public void AnswerYes_RevealsSlotByslot_ThenGamesOverview_DrawsOnlyRevealOrder()
    {
        var d = StartStoppingAtDraw();
        var game = d.Host.View.Game;
        var start = game.OriginalRandom.Capture();
        var before = StateFingerprint.Of(game);
        var expectedRandom = OriginalRandom.FromState(start);
        var expected = DebCup.RevealOrder(expectedRandom, DebCup.Teams);
        var screen = Assert.IsType<DebCupDrawLiveScreen>(d.Host.Current);
        Assert.Equal(before, StateFingerprint.Of(game)); // Öffnen zieht nicht

        d.Click(DebCupDrawLiveScreen.YesButton.X + 5, DebCupDrawLiveScreen.YesButton.Y + 3);
        Assert.Equal(DebCupDrawLiveScreen.Phase.Reveal, screen.Current);
        Assert.Equal(expected, screen.Order);
        Assert.Equal(expectedRandom.Capture(), game.OriginalRandom.Capture());
        for (var i = 0; i < DebCupDrawLiveScreen.RevealFrames; i++)
            d.Frame();
        Assert.Equal(1, screen.Revealed);
        Assert.Equal(game.Cups.DebCup!.Draw[expected[0]], Assert.Single(screen.Slots, s => s is not null));

        d.Advance(); // deckt alle übrigen auf (je Bild einen, sobald der laufende Platz fertig ist)
        d.Frames(DebCupDrawLiveScreen.RevealFrames - 1 + DebCup.Teams - 2);
        Assert.Equal(DebCupDrawLiveScreen.Phase.Done, screen.Current);
        Assert.Equal(game.Cups.DebCup!.Draw.Select(c => (int?)c), screen.Slots);

        d.Advance();
        Assert.IsType<DebCupGamesScreen>(d.Host.Current);
        d.Advance();
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(expectedRandom.Capture(), game.OriginalRandom.Capture());
        game.OriginalRandom.Restore(start);
        Assert.Equal(before, StateFingerprint.Of(game)); // außer dem Strom unverändert
    }

    /// <summary>
    /// Abnahme (3): nach dem dritten Termin jeder Runde genau eine Auslosung (Runden 2–4 mit Frage); vor dem Endspiel
    /// (zwei Plätze) keine Frage, nur die Übersicht (0x33BC3). Die Anzeige zeigt die Ziehung zum Zeitpunkt der Auslosung.
    /// </summary>
    [GameDataFact]
    public void DrawAppearsOncePerRound_AfterThirdDate()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var cup = game.Cups.DebCup!;
        var seen = new List<(int Round, IReadOnlyList<int?> Slots)>();
        Screen? last = null;
        var finalOverview = false;
        for (var guard = 0; cup.Winner is null || d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 20000, "Pokalsieger nicht erreicht");
            var current = d.Host.Current;
            if (!ReferenceEquals(current, last))
            {
                if (current is DebCupDrawLiveScreen live)
                {
                    Assert.Equal(DebCupDrawLiveScreen.Phase.Ask, live.Current);
                    // Vorrunde entschieden, neue Runde ausgelost
                    Assert.All(cup.Rounds[live.Round - 1], t => Assert.NotNull(t.Winner));
                    Assert.Equal(cup.Rounds[live.Round - 1].Select(t => t.Winner!.Value).Order(),
                        cup.Rounds[live.Round].SelectMany(t => new[] { t.First, t.Second }).Order());
                    seen.Add((live.Round, live.Slots));
                }
                if (current is DebCupGamesScreen && cup.CurrentRound == DebCup.RoundCount - 1 && last is not DebCupDrawLiveScreen)
                    finalOverview = true;
                last = current;
            }
            if (current is DebCupDrawLiveScreen { Current: DebCupDrawLiveScreen.Phase.Done } done)
                Assert.Equal(cup.Rounds[done.Round].SelectMany(t => new[] { t.First, t.Second }).Order(),
                    done.Slots.Select(s => s!.Value).Order());
            d.Advance();
        }

        Assert.Equal([1, 2, 3], seen.Select(s => s.Round));
        Assert.Equal([16, 8, 4], seen.Select(s => s.Slots.Count));
        Assert.True(finalOverview, "Vor dem Endspiel fehlt die Übersicht „DEB-Pokalspiele“");
    }

    /// <summary>
    /// „Kein Gedanke“ überspringt die Anzeige ohne Zug, „Aber klar“ zieht die Aufdeckreihenfolge: Die Paarungen der ersten Runde
    /// sind gleich, der Verlauf danach nicht (bis zum Hauptmenü der zweiten Saison). [ORIGINAL] Mit und ohne Anzeige laufen die
    /// Spiele im Original verschieden (gemeinsamer rand-Strom, Datei 0x3452C). Vorher rot: beide Verläufe gleich.
    /// </summary>
    [GameDataFact]
    public void PairingsSame_CourseDiffers_WithAndWithoutDisplay()
    {
        var first = new Dictionary<bool, string>();
        string Play(bool live)
        {
            var d = FlowTests.CreateDriver();
            d.StopAtDebCupDraw = true;
            d.StartNewGame();
            var game = d.Host.View.Game;
            first[live] = string.Join(",", game.Cups.DebCup!.Draw);
            for (var guard = 0; game.Seasons.History.Count < 1 || d.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 20000, "Saisonwechsel nicht erreicht");
                Step(d, live);
            }
            return StateFingerprint.Of(game);
        }

        var withDisplay = Play(live: true);
        var without = Play(live: false);
        Assert.Equal(first[false], first[true]);
        Assert.NotEqual(without, withDisplay);
    }

    /// <summary>Saisonwechsel: die Auslosung der ersten Runde erscheint vor dem Hauptmenü der neuen Saison (0x56609).</summary>
    [GameDataFact]
    public void SeasonChange_ShowsFirstRoundDraw()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        DebCupDrawLiveScreen? atChange = null;
        for (var guard = 0; game.Seasons.History.Count < 1 || d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 20000, "Saisonwechsel nicht erreicht");
            if (game.Seasons.History.Count == 1 && d.Host.Current is DebCupDrawLiveScreen live)
                atChange ??= live;
            d.Advance();
        }
        Assert.NotNull(atChange);
        Assert.Equal(0, atChange!.Round);
        Assert.Equal(1994, game.Season);
        Assert.Equal(game.Cups.DebCup!.Draw.Select(c => (int?)c), atChange.Slots);
    }

    /// <summary>
    /// Mehrsaisonprobe (Abnahme 4): vier Saisonwechsel über die Oberfläche, einmal mit Live-Auslosung, einmal ohne. Pokalsieger,
    /// Meister und Abschlusstabellen je Saison entsprechen der jeweiligen Referenz (mit Anzeige zieht jedes Aufdecken aus dem
    /// gemeinsamen Strom, die Verläufe unterscheiden sich). Der Manager hält seinen Kader
    /// (<see cref="SquadKeeper"/>), sonst wird er nach „Weniger als neun Spieler“ (200.000 DM je Spiel) in Saison 1995 entlassen
    /// und das Spiel endet. Der Kader des Berliner SC bekommt Kondition/Technik random(29, 33) (Oberliga, Mittelfeld) statt
    /// Teamwert ± 2 (em.exe 0x29DA4).
    /// </summary>
    [GameDataFact]
    public void MultiSeason_CupResults_WithAndWithoutDisplay()
    {
        string Play(bool live)
        {
            var d = FlowTests.CreateDriver();
            d.StopAtDebCupDraw = true;
            d.StartNewGame();
            var game = d.Host.View.Game;
            for (var guard = 0; game.Seasons.History.Count < 4 || d.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 80000, "Vier Saisonwechsel nicht erreicht");
                SquadKeeper.KeepSquads(game, extendExpired: true); // sonst ab Saison 3 entlassen
                Step(d, live);
            }
            return Summary(game);
        }

        var withDisplay = Play(live: true);
        var without = Play(live: false);
        output.WriteLine(withDisplay);
        output.WriteLine(without);
        Assert.Equal(ReferenceWithDisplay, withDisplay);
        Assert.Equal(Reference, without);
    }

    /// <summary>Je Saison: Pokalsieger, Meister und eine Prüfsumme der Abschlusstabellen.</summary>
    internal static string Summary(GameState game) => string.Join(" | ", game.Seasons.History.Select(r =>
        $"{r.Season}: DEB {r.Titles.GetValueOrDefault(Title.CupWinner, -1)}, DM {r.Titles.GetValueOrDefault(Title.GermanChampion, -1)}, " +
        $"Tab {r.FinalTables.Values.SelectMany(t => t).Select((c, i) => c * (i + 1)).Sum()}"));

    /// <summary>
    /// Referenz: <see cref="Summary"/> eines Laufs über vier Saisonwechsel (Seed 1993, Auslosung mit „Kein Gedanke“). Kein
    /// Originalsollwert, nur interner Abdruck: Jede Regel, die Würfe aus der gemeinsamen Hauptquelle verbraucht, verschiebt ihn.
    /// <see cref="ReferenceWithDisplay"/>: derselbe Lauf mit „Aber klar“.
    /// </summary>
    // Regeln, die den Zufallsverbrauch und damit den Abdruck bestimmen (jeweils nach dem Original):
    //
    // Spielstart: Der Lader 0x2EF1B liefert die ersten Züge der Hauptquelle (Datei 0x439BB vor der Spielvorbereitung 0x43A61),
    // die Teamwerte der Managervereine kommen aus der Aufstellung (Datei 0x2A073), die Wanderung des Spielstarts (Datei 0x43A73)
    // läuft in NewGame.Create (A106/A108); Teamwerte sind gestreut, dazu kommt die Tagesform 0x4F527. Verein 42 tauscht mit dem
    // Start-Liga-Verein der Oberliga (Datei 0x29CF2, Teamwerte bleiben am Platz); die Satzfolge steht vor der Spielvorbereitung
    // (Datei 0x43A17), der Zufallsplatz des Starttauschs ist ein Satzplatz. Der Spielstart zieht in der Reihenfolge des Originals
    // aus dem gemeinsamen Strom: Kaderplätze der Manager im Poolaufbau (Datei 0x5B0BB–0x5B2BE), Platzwahl (Datei 0x29C91) nach dem
    // Pool, Startwerte (Datei 0x29DA4), Markt (Datei 0x43A83/0x43A9F) nach der Wanderung, keine Mischung vor dem Spielplan.
    // Die Startbelastung der Managerkader ist random(80, 120) (Datei 0x42E4C, A130), eine Verletzung senkt die Poolform statt der
    // Form des Kaderplatzes (Datei 0x05B34, A066), Kaderplatz +0x19 wird je Halbbyte mit random(3, 12) gewürfelt (Datei 0x299F4,
    // A185, A186). Pool (Datei 0x29896) und Starttendenz (Datei 0x42E6B) ziehen aus dem gemeinsamen Strom.
    //
    // Spielvorbereitung 0x8365: Der Einsatz ist der Grundwert 60/40 über die Stärke 0x368B1, die Angriffsbits kommen aus dem
    // letzten Spiel. Je Paarung wird sie zuerst für den Heimverein gerechnet, dann für den Gast gegen den schon geschriebenen
    // Grundwert des Heimvereins (Datei 0x36D12/0x36D49). Beim Managerverein vergleicht sie die Stärke aus den Vereinsfeldern
    // 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern auf dem Eis (A080);
    // Computervereine spielen ohne Bezug zur Remake-Aufstellung (A174). Länderspiele nutzen die Spielvorbereitung ebenfalls,
    // Satz 5 hat eigene Kaderplätze (A412), dazu kommt die WM-Tagesform.
    //
    // Spielberechnung: Managerpaarungen rechnen mit Spielerwerten, Energie und Reihenwechsel (0x98F8, 0x87F7, 0x8EF2) und mit dem
    // Spielstand vor den Toren der Minute (0x80CB/0x939A). Verletzungen und Schützenwahl (0x38B8F, 0x386D1) sowie das
    // Penaltyschießen der Play-offs mit Manager (0x3901B) folgen dem Original. Die Belastung (+0x13) + 1 in Managerpaarungen
    // (Datei 0x8C82) und die Grenzen nach dem Spiel (0x549A2) bestimmen die Kaderenergie (A184). Der Managerverein wird täglich
    // automatisch aufgestellt (0x426BC), die Feldspieler werden neu gezählt (0x38A36; A068, A089/A070), nach
    // einer Verletzung mit Live-Anzeige noch in derselben Minute (Datei 0x543D8). Die 5-Minuten-Strafe
    // folgt der Häufigkeit des lrandom-Zyklus (lrandom-Strom, Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander),
    // die Reihen auf dem Eis bleiben aus dem Vorspiel stehen (Vereinsfelder 0x2E/0x30, Datei 0x84EB–0x857D). Die Spielabrechnung
    // 0x544C0 würfelt vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe
    // +0x02); bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65; A093). Die Poolspieler
    // der Computervereine bekommen nach dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche
    // Würfe aus dem gemeinsamen Strom vor dem Kader des Remakes), die Torwürfe der Poolspieler nutzen den gewürfelten Rollenwert
    // Pool +0x18 (Datei 0x5B3BB–0x5B49D, 0x5077–0x52CB). Verletzung außerhalb des Spiels (A864), Alterung verlorener
    // Pool-Spieler (A391) und Gruppe 3 der Poolverteilung (A713) verbrauchen ebenfalls Würfe.
    //
    // Spieltage und Wettbewerbe: DEB-Pokalspiele ohne Manager laufen im Minutenweg (Anzeigeschalter an, 0x3702E), Play-offs und
    // Aufstiegsrunde ohne Manager über den schnellen Weg 0x3731F (Meldungsmatrix voreingestellt aus, 0x37058). Die Play-off-Paarung
    // folgt der Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des
    // Originals, auch die Spielreihenfolge im Viertelfinale). Der Liga-Spielplan läuft über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex), die Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-Terminen
    // 0, 2, 5, 7, 10, 12 (Datei 0x31A2C; A113/A142). Die Europapokal-Auslosung nutzt 0x4D316 (Mittel der sechs Vereinsfelder,
    // Datei 0x34401–0x3440A; A004). Der Ligaspieltag rechnet je Minute alle Paarungen aus dem gemeinsamen Zufall (0x37A62,
    // Datei 0x37DB7–0x380CD; docs/analyse/live-spieltag.md) statt Paarung für Paarung; Pokal-, Play-off-, Aufstiegsrunden-,
    // Europapokal- und WM-Termine tun das ebenfalls (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate). Auslosungen
    // (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei
    // 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem
    // gemeinsamen Strom (keine eigenen Quellen CupRandom und FinanceRandom).
    //
    // Nationalteam und WM: Die Nationalteams haben eigene Teamwerte (0x2F0CC). Ohne Bundestrainer läuft die WM in der WM-Schleife
    // des Originals (Datei 0x55570–0x55740: keine Wanderung, kein Training, kein Markt außer nach bestimmten WM-Tagen). Takttage
    // (Wanderung, Talentsuche) und Heilung des Hauptwegs laufen mit dem Tageszähler 0x3B7 = Tag + 1 (Tage 3, 6, 10, 13 … statt
    // 0, 4, 7, 11 …), die WM-Schleife nach den WM-Spielen der Tage 216, 220, 230 samt Markt-Verfall und ohne Listenwechsel. Der
    // Tageslauf von Tag 216 (Zähler 217) rechnet noch den Takt des Hauptwegs (Wanderung, Talentsuche, Training/Markt/Verträge,
    // Heilung), erst danach die Schleife.
    //
    // Tageslauf, Markt und Verträge: 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge; Datei 0x07402–0x07AEF) läuft
    // nur an den Takttagen je Manager, der Listenwechsel nur in den Managerzügen der Tage mit Ereignis, das Training Mi/Sa statt
    // Mi/So; Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager. Pool und Listenwechsel
    // 0x494EF (random(0, Managerzahl + 2) je Ligaspieltag) verbrauchen die Hauptquelle; die Datenbankspieler des Pools fehlen den
    // Computerkadern (jeder Name nur einmal). Der Markt würfelt täglich statt je Ligaspieltag (0x54E71, 0x072DD, 0x059B8), mit
    // Tendenz der Markt-Plätze im Spielerwert und Nationalspielern aus der Ländertabelle (0x4907A, 0x4981E); der Markt-Takt
    // würfelt random(0, 3) je Markt-Platz (A829, Datei 0x07215), dazu Oberliga-Zug und große Wanderung am 29. April (A661,
    // A843/A935). Die Poolumverteilung beim Saisonwechsel läuft aus der Hauptquelle (0x057E3, 0x07C7E), Ankündigungen und
    // Ruhestand folgen dem Original (0x07169). Angebote verfallen (0x0767A), Poolplätze enden mit Nachfolger (0x2787A; U4, U5),
    // der Kader des Managers wird mit SquadKeeper auch ohne Angebot verlängert. Nach den Prämien kommt die Verhandlung
    // ausgelaufener Verträge (0x27D05; Enter ist „Mach' ich!“, die Spieler bleiben ein Jahr). Beim Tausch Pool ↔ Computerkader
    // am Saisonwechsel bleiben die Werte am Poolplatz, der Kaderspieler bekommt die des bisherigen Poolspielers. Das Training
    // begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56, cbw): ab 128 → 50 statt bis 150. Talent (Datei 0x06D7F), Wanderung
    // der Teamwerte in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und
    // Faktor je Managerzug (Datei 0x44E3F) ziehen aus dem gemeinsamen Strom. Oberliga-Nachrücker werden mit random(36, 41) über
    // die Plätze ohne Liga gezogen (Datei 0x56238), ein Managerverein unter den letzten zwei bleibt.
    //
    // Saisonende, Geld und Bau: Die Poolschleife des Saisonendes würfelt random(37, 42) auch für jeden Kaderplatz des Managers am
    // Zug (Datei 0x27897); Laufbahnende bei Vertragsende und Sportinvalide gehen dort mit Neuanlage des Platzes (Datei
    // 0x278AB–0x279D6). Die Jugend am Saisonende (Junioren ab 1995), die Startkader-Tendenz (A134) und der Verlust von
    // Vertragslosen aus Managervereinen beeinflussen den Zufallsverlauf ab 1995. Baufirmen würfeln 11-mal je Manager und Tag
    // (A512, Datei 0x3ED19–0x3ED48), die Sommerpause läuft je Manager verschränkt (A526), Banden je Feld (A888). Die
    // wöchentlichen Stadionschäden 0x3CFA0 (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei 0x3CFC5) und
    // bei 0 je Projekt weiter; Stufen und Plätze können sinken. Weitere Regeln: A873, A838, A105/A836, A071, Jugend nach den
    // Menüs (A384/A670), Ligamischung aus dem Strom (A101, A677, A553).
    // Sollwert neu: übrige Zugstellen ziehen aus dem rand-Strom des Originals, die Computerkader aus eigenen Original-Strömen
    // statt aus System.Random.
    // Nachrichten: Jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), ein Gebot auf einen
    // Marktspieler des Managers legt eine Meldung an (Datei 0x073AB); anderer Zufallsverlauf ab der ersten Nachricht.
    // Auslosung: Das Endspiel deckt seine zwei Plätze ohne Frage auf, „Aber klar“ zieht die Aufdeckreihenfolge (Datei 0x3452C,
    // 0x34A20, 0x349E3); anderer Zufallsverlauf ab der ersten angezeigten Auslosung bzw. dem ersten Endspiel.
    // Bestenliste beim Saisonwechsel: je Manager am Zug Werbebewertung und Spielerwerte aller Manager aus dem rand-Strom (Datei
    // 0x56647 → 0x5D90D → 0x5D04F); anderer Zufallsverlauf ab dem ersten Saisonwechsel (Saison 1993 unverändert).
    // Pokale nach der Sommerpause: Europapokal und DEB-Pokal losen erst nach dem Tagesabschluss der Sommerpause aus (Datei
    // 0x56512 → 0x565FF → 0x56609), vor Bestenliste und Werbung (0x56647); andere Paarungen ab dem ersten Saisonwechsel
    // (Saison 1993 unverändert).
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik,
    // Datenbankkader aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe); anderer Zufallsverlauf ab dem Spielstart.
    // Verlängerung mit erstem Tor entschieden (Datei 0x383DF), Strafbank nach Gegentor (0x35691), Poolstatistik und
    // Torhüterminuten nur an Ligaterminen (Datei 0x385E0, 0x874D); anderer Zufallsverlauf ab dem ersten K.-o.-Termin.
    // Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der WM-Schleife
    // führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April (Saison 1993 unverändert).
    // Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364; auch die Poolverteilung
    // des Spielstarts), Verletzungswurf in Schritt (c) der WM-Schleife, Zusatzwurf der ersten WM-Paarung je K.-o.-Termin;
    // anderer Zufallsverlauf ab dem Spielstart.
    // Saisonende je Manager (0x26F20), neue Namen 0x5ACA0, DEB-Pokal-Auslosung und Poolverteilung über die Vereinssätze, neuer
    // Markt-Platz nach Spielerart (0x42CB1, Datei 0x42D55–0x42E22); anderer Zufallsverlauf ab dem Spielstart.
    // Spielstart: Werbebewertung am Anfang des ersten Tageslaufs (Datei 0x54CC2) und gesperrter Meisterplatz (Datei 0x29CCC).
    // Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81); anderer Zufallsverlauf ab dem ersten Angebot.
    // Play-offs und Aufstiegsrunden in einer Minutenschleife (Datei 0x31A3C) ohne Züge bei der Auslosung der Aufstiegsrunden
    // (0x30427), Torhüterwert mit Gegentoren (0x49DA9), Preis und Gehalt am neuen Markt-Platz (Datei 0x4975C, 0x497A1), Ernennung und
    // Würfe Deutschlands nach den Menüs des 13. April (Datei 0x553A2).
    private const string ReferenceWithDisplay =
        "1993: DEB 2, DM 9, Tab 15562 | 1994: DEB 9, DM 4, Tab 15544 | 1995: DEB 16, DM 8, Tab 15730 | 1996: DEB 10, DM 8, Tab 15677";

    private const string Reference =
        "1993: DEB 5, DM 5, Tab 15544 | 1994: DEB 7, DM 2, Tab 15613 | 1995: DEB 7, DM 5, Tab 15422 | 1996: DEB 0, DM 7, Tab 15319";
}
