using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;
using Xunit.Abstractions;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Spur debpokal-auslosung (#116, Befund H2-03): die DEB-Pokal-Auslosung im Spielablauf – Spielstart, Saisonwechsel und nach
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

        d.Click(DebCupDrawLiveScreen.NoButton.X + 5, DebCupDrawLiveScreen.NoButton.Y + 3);
        Assert.IsType<MainMenuScreen>(d.Host.Current); // „Kein Gedanke“: keine Übersicht (0x33DB1 → 0x340C7)
    }

    /// <summary>„Aber klar“: Plätze einzeln aufdecken, „TASTE DRÜCKEN“, Übersicht „DEB-Pokalspiele“, Hauptmenü.</summary>
    [GameDataFact]
    public void AnswerYes_RevealsSlotByslot_ThenGamesOverview_WithoutChangingState()
    {
        var d = StartStoppingAtDraw();
        var game = d.Host.Game!;
        var before = StateFingerprint.Of(game);
        var screen = Assert.IsType<DebCupDrawLiveScreen>(d.Host.Current);

        d.Click(DebCupDrawLiveScreen.YesButton.X + 5, DebCupDrawLiveScreen.YesButton.Y + 3);
        Assert.Equal(DebCupDrawLiveScreen.Phase.Reveal, screen.Current);
        for (var i = 0; i < DebCupDrawLiveScreen.RevealFrames; i++)
            d.Frame();
        Assert.Equal(1, screen.Revealed);
        Assert.Single(screen.Slots, s => s is not null);

        d.Advance(); // deckt alle übrigen auf
        Assert.Equal(DebCupDrawLiveScreen.Phase.Done, screen.Current);
        Assert.Equal(game.DebCup!.Draw.Select(c => (int?)c), screen.Slots);

        d.Advance();
        Assert.IsType<DebCupGamesScreen>(d.Host.Current);
        d.Advance();
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Equal(before, StateFingerprint.Of(game));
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
        var game = d.Host.Game!;
        var cup = game.DebCup!;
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
    /// Abnahme (2)/(3): „Kein Gedanke“ überspringt nur die Anzeige – Paarungen und alle Ergebnisse der Saison sind mit und ohne
    /// Live-Auslosung gleich (bis zum Hauptmenü der zweiten Saison samt deren Auslosung).
    /// </summary>
    [GameDataFact]
    public void PairingsAndResults_SameWithAndWithoutDisplay()
    {
        string Play(bool live)
        {
            var d = FlowTests.CreateDriver();
            d.StopAtDebCupDraw = true;
            d.StartNewGame();
            var game = d.Host.Game!;
            for (var guard = 0; game.History.Count < 1 || d.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 20000, "Saisonwechsel nicht erreicht");
                Step(d, live);
            }
            return StateFingerprint.Of(game);
        }

        var withDisplay = Play(live: true);
        var without = Play(live: false);
        Assert.True(withDisplay == without, StateFingerprint.FirstDifference(withDisplay, without));
    }

    /// <summary>Saisonwechsel: die Auslosung der ersten Runde erscheint vor dem Hauptmenü der neuen Saison (0x56609).</summary>
    [GameDataFact]
    public void SeasonChange_ShowsFirstRoundDraw()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.Game!;
        DebCupDrawLiveScreen? atChange = null;
        for (var guard = 0; game.History.Count < 1 || d.Host.Current is not MainMenuScreen; guard++)
        {
            Assert.True(guard < 20000, "Saisonwechsel nicht erreicht");
            if (game.History.Count == 1 && d.Host.Current is DebCupDrawLiveScreen live)
                atChange ??= live;
            d.Advance();
        }
        Assert.NotNull(atChange);
        Assert.Equal(0, atChange!.Round);
        Assert.Equal(1994, game.Season);
        Assert.Equal(game.DebCup!.Draw.Select(c => (int?)c), atChange.Slots);
    }

    /// <summary>
    /// Mehrsaisonprobe (Abnahme 4): vier Saisonwechsel über die Oberfläche, einmal mit Live-Auslosung, einmal ohne. Pokalsieger,
    /// Meister und Abschlusstabellen je Saison sind gleich und gleich den Referenzwerten von <c>main</c> vor dieser Spur
    /// (a09c81e, Auslosung im Spiel noch nicht sichtbar).
    /// Spur heimspiel-statistik (#136): Der Manager hält seinen Kader (<see cref="SquadKeeper"/>), sonst wird er nach
    /// „Weniger als neun Spieler“ (200.000 DM je Spiel) in Saison 1995 entlassen und das Spiel endet. 1993 und 1994 bleiben
    /// gleich; ab 1995 spielt sein Verein mit dem verlängerten statt mit leerem Kader, daher neue Werte für 1995 und 1996.
    /// Spur kader-start (#168, em.exe 0x29DA4): Der Kader des Berliner SC bekommt Kondition/Technik random(29, 33)
    /// (Oberliga, Mittelfeld) statt Teamwert ± 2. Vergleichslauf gegen 15d0733 nach jedem Schritt: Gehälter +200 DM,
    /// Konto ab Tag 7, Spielstärke ab Tag 17 der ersten Saison um einen Punkt verschieden; Haupt-, Pokal- und
    /// Vertragsquelle bleiben bis 1994 Tag 122 gleich, 1993 daher unverändert, ab 1994 neue Meister und Tabellen.
    /// Integration Runde 7: Sollwerte auf dem integrierten Stand neu ermittelt (kader-start, boerse-start, weltkugel-dosbox,
    /// spielberechnung, Freundschaftsspiele über die neue Spielberechnung). Die Änderungen der einzelnen Spuren sind oben
    /// begründet; der Integrationswert ist ihr Zusammenwirken (siehe docs/arbeitspakete.md, „Integration Runde 7“).
    /// </summary>
    [GameDataFact]
    public void MultiSeason_CupResultsUnchanged_WithAndWithoutDisplay()
    {
        string Play(bool live)
        {
            var d = FlowTests.CreateDriver();
            d.StopAtDebCupDraw = true;
            d.StartNewGame();
            var game = d.Host.Game!;
            for (var guard = 0; game.History.Count < 4 || d.Host.Current is not MainMenuScreen; guard++)
            {
                Assert.True(guard < 80000, "Vier Saisonwechsel nicht erreicht");
                SquadKeeper.KeepSquads(game, extendExpired: true); // Spur heimspiel-statistik (#136): sonst ab Saison 3 entlassen (R12K-03)
                Step(d, live);
            }
            return Summary(game);
        }

        var withDisplay = Play(live: true);
        var without = Play(live: false);
        output.WriteLine(withDisplay);
        Assert.Equal(withDisplay, without);
        Assert.Equal(Reference, withDisplay);
    }

    /// <summary>Je Saison: Pokalsieger, Meister und eine Prüfsumme der Abschlusstabellen.</summary>
    internal static string Summary(GameState game) => string.Join(" | ", game.History.Select(r =>
        $"{r.Season}: DEB {r.Titles.GetValueOrDefault(Title.CupWinner, -1)}, DM {r.Titles.GetValueOrDefault(Title.GermanChampion, -1)}, " +
        $"Tab {r.FinalTables.Values.SelectMany(t => t).Select((c, i) => c * (i + 1)).Sum()}"));

    /// <summary>Referenz: <see cref="Summary"/> auf <c>main</c> a09c81e (nur Leertaste, Seed 1993), siehe PR der Spur;
    /// ab 1994 neu mit Spur kader-start (siehe oben). Spur spielstaerke-manager (#204): ab 1993 neu – gestreute Teamwerte
    /// des Laders 0x2EF1B und Tagesform 0x4F527 ändern alle Ergebnisse; mit und ohne Anzeige weiter gleich.
    /// Spur spielstaerke-manager-2: Managerpaarungen mit Spielerwerten, Energie und Reihenwechsel (0x98F8, 0x87F7, 0x8EF2)
    /// – andere Ergebnisse ab dem ersten Spiel des Managers; mit und ohne Anzeige weiter gleich. Integration Runde 8, Welle 3
    /// (R8W3I-01): Spielstand vor den Toren der Minute für 0x80CB/0x939A – neue Werte, mit und ohne Anzeige gleich.
    /// Spur transfer-vertraege-komplett (Teil 1): ab 1995 neu – nach den Prämien kommt die Verhandlung ausgelaufener Verträge
    /// (0x27D05); Enter ist „Mach' ich!“, die Spieler bleiben ein Jahr statt zu gehen. Mit und ohne Anzeige weiter gleich.
    /// Spur transfer-vertraege-komplett (Teil 5): ab 1993 neu – Pool und Listenwechsel 0x494EF (random(0, Managerzahl + 2) je
    /// Ligaspieltag) verbrauchen die Hauptquelle anders als die bisherige Liste aus Computerkadern; die Datenbankspieler des
    /// Pools fehlen den Computerkadern (jeder Name nur einmal), damit andere Ergebnisse;
    /// mit und ohne Anzeige weiter gleich.
    /// Spur spielberechnung-komplett, Teil 1 (#204): Wanderung der Teamwerte 0x9D1B – neue Werte ab 1993, mit und ohne
    /// Anzeige weiter gleich. Spur spielberechnung-komplett, Teil 3 (0x38B8F, 0x386D1): neue Werte ab 1993 (Verletzungen und Schützenwahl in den Spielen des
    /// Managers), mit und ohne Anzeige weiter gleich. Spur spielberechnung-komplett, Teil 5 (0x3901B): 1993 gleich, ab 1994 neuer Meister
    /// (Penaltyschießen des Originals in den Play-offs mit Manager statt NextDouble), mit und ohne Anzeige weiter gleich.
    /// Integration Runde 9 (Leitstelle): Werte auf dem integrierten Stand neu, einschließlich Minutenweg der DEB-Pokalspiele
    /// ohne Manager (Anzeigeschalter an, 0x3702E); mit und ohne Anzeige weiter gleich.
    /// Fix #351 (Leitstelle): neu – Play-offs und Aufstiegsrunde ohne Manager über den schnellen Weg 0x3731F (Meldungsmatrix voreingestellt aus, 0x37058), anderer Zufallsverbrauch und andere Meister.
    /// Spur saisonwechsel, Teil 1: 1993 gleich, ab 1994 neu – andere Oberliga-Nachrücker (random(36, 41) über die Plätze ohne Liga,
    /// Datei 0x56238) und Managerverein unter den letzten zwei bleibt; mit und ohne Anzeige weiter gleich.
    /// Spur kader-transfer, Teil 4 (0x54E71, 0x072DD, 0x059B8): neu – der Markt würfelt täglich statt je Ligaspieltag (anderer
    /// Verbrauch der Hauptquelle ab dem ersten Tag); 1993 Pokalsieger und Meister gleich, mit und ohne Anzeige weiter gleich.
    /// Spur kader-transfer, Teil 4, Rest (0x4907A, 0x4981E): 1993 und 1994 gleich, ab 1995 neu (Tendenz der Markt-Plätze im
    /// Spielerwert, Nationalspieler aus der Ländertabelle; Begründung bei <c>RngTwinProbeTests</c>); mit und ohne Anzeige gleich.
    /// Spur kader-transfer, Teil 5 (0x057E3, 0x07C7E): 1993 gleich, ab 1994 neu (Poolumverteilung beim Saisonwechsel aus der
    /// Hauptquelle; Begründung bei <c>RngTwinProbeTests</c>); mit und ohne Anzeige gleich.
    /// Spur kader-transfer, Teil 7 (0x07169): 1993 und 1994 gleich, ab 1995 neu (Ankündigungen und Ruhestand nach dem Original;
    /// Begründung bei <c>RngTwinProbeTests</c>); mit und ohne Anzeige gleich.
    /// Integration Runde 11 (geld + saisonwechsel + kader-transfer): Abdrücke auf dem integrierten Stand neu ermittelt (alle drei Spuren
    /// ändern den Zufallsverbrauch; kein weiterer Unterschied).
    /// Spur wettbewerbe-spiel, Teil 3: 1993 gleich, ab 1994 neu – andere WM-Ergebnisse 1993 (Nationalteams mit eigenen
    /// Teamwerten, 0x2F0CC) verschieben die Zufallsfolge; mit und ohne Anzeige weiter gleich.
    /// Spur wettbewerbe-spiel, Teil 7 (A185, A186): ab 1993 neu – Kaderplatz +0x19 des Managerkaders beim Spielstart gewürfelt
    /// (random(3, 12) je Halbbyte, Datei 0x299F4) statt 7/7; Über- und Unterzahl der Managerpaarungen ändern Ergebnisse und
    /// Zufallsfolge ab dem ersten Spiel des Managers. Mit und ohne Anzeige weiter gleich.
    /// Spur wettbewerbe-spiel, Teil 8 (A068, A089/A070): ab 1993 neu – automatische Aufstellung des Managervereins
    /// (0x426BC, täglich) und Neuzählung der Feldspieler (0x38A36) ändern dessen Spiele. Mit und ohne Anzeige weiter gleich.
    /// Integration Runde 11 (+ wettbewerbe-spiel): Abdrücke auf dem integrierten Stand neu ermittelt (alle vier Spuren ändern
    /// Spielverlauf bzw. Zufallsverbrauch; dazu die Anschlüsse der Integration: Verletzungsart +0x17, Neuaufstellung je Managerzug, Bezugsbewertung nach der Startaufstellung).
    /// Runde 12, Spur wettbewerbe-spiel Teil 2 (A184): ab 1993 neu – Belastung (+0x13) + 1 in Managerpaarungen (Datei 0x8C82) und
    /// Grenzen nach dem Spiel (0x549A2) ändern die Kaderenergie der Spielvorbereitung und damit die Spiele des Managers. Mit und
    /// ohne Anzeige weiter gleich.
    /// Runde 12, Spur wettbewerbe-spiel Teil 3 (A174): ab 1994 neu – Computervereine spielen ohne Bezug zur Remake-Aufstellung
    /// (0x977F, Vereinsfelder). Mit und ohne Anzeige weiter gleich.
    /// Spur kader-transfer, Runde 12, Teil 1 (U4, U5): ab 1995 neu – Angebote verfallen (0x0767A), Poolplätze enden mit Nachfolger
    /// (0x2787A); anderer Zufallsverbrauch, der Kader des Managers wird mit SquadKeeper auch ohne Angebot verlängert.
    /// Integration Runde 12 (+ kader-transfer): Abdruck auf dem integrierten Stand neu ermittelt. Mit und ohne Anzeige weiter gleich.
    /// Runde 13, kader-start Teil 2 (U15-a, L13): ab 1993 neu – Verein 42 tauscht mit Start-Liga Oberliga in die Oberliga
    /// (Datei 0x29CF2, Teamwerte bleiben am Platz, Oberliga-Kader); mit und ohne Anzeige weiter gleich. Teil 3 (R-K5): erneut neu –
    /// Satzfolge vor der Spielvorbereitung (Datei 0x43A17), Zufallsplatz des Starttauschs als Satzplatz.
    /// Runde 14, nationalteam Teil 4 (#664): ab 1994 neu (1993 unverändert) – ohne Bundestrainer läuft die WM in der WM-Schleife
    /// des Originals (Datei 0x55570–0x55740: keine Wanderung, kein Training, kein Markt außer nach bestimmten WM-Tagen – dort
    /// 224/228, falsch). Gegenprobe: Schleife nur mit Bundestrainer (alter Stand) → alter Wert. Mit und ohne Anzeige weiter gleich.
    /// Review #674 (R14NT4-01/-05, #675): ab 1993 neu – Takttage (Wanderung, Talentsuche) und Heilung des Hauptwegs mit dem
    /// Tageszähler 0x3B7 = Tag + 1 (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …), dazu (c) der WM-Schleife nach den WM-Spielen der
    /// Tage 216, 220, 230 samt Markt-Verfall und ohne Listenwechsel. Mit und ohne Anzeige weiter gleich.
    /// Nachprüfung #681 (R14NT4N-01): ab 1994 neu (1993 unverändert) – der Tageslauf von Tag 216 (Zähler 217) rechnet wie im
    /// Original noch den Takt des Hauptwegs (Wanderung, Talentsuche, Training/Markt/Verträge, Heilung), erst danach die Schleife;
    /// anderer Zufallsverbrauch ab dem 14. April 1994. Gegenprobe: nur die Core-Änderung zurück → alter Wert. Mit und ohne Anzeige
    /// weiter gleich.</summary>
    // Fixlauf #676: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte. 1993: Pokal und Tabelle gleich, nur der Meister (DM) neu; ab 1994 alles neu. Mit und ohne Anzeige weiter gleich.
    // Merge main (#672) in #683: neu ermittelt, beide Ursachen wirken – #672 (Tageszähler 0x3B7, WM-Schleife ohne Bundestrainer) und
    // #676 (Halbfinale nach 0x144). Gegenproben: alte Paarung (Playoffs.cs von e5fe46f) → Wert von main; alter Tagesablauf
    // (src-Änderungen von #672 zurück) → Wert von #683 am Head 84fe66c.
    // Gegenüber main: 1993 Meister und Tabelle gleich, Pokal neu (die Angaben der Zeile #676 galten für Base e5fe46f). Mit und ohne Anzeige gleich.
    // #678/#679 (Tagestakt Hauptweg): ab 1993 neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert). Mit und ohne Anzeige weiter gleich.
    // Merge main (#683) in #688: neu ermittelt, beide Ursachen wirken – #683 (Halbfinale nach 0x144) und #688 (Tagestakt Hauptweg).
    // Gegenproben: #683 zurück (Playoffs.cs, OriginalImport*.cs, SaveGame.cs von ca47ff0) → Wert von #688 am Head ca47ff0;
    // alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs, GameState.Manager.cs von 4e72f01, Training Mi/So) → Wert von main.
    // Review #688 (R688-03/-04/-05, Fixlauf Leitstelle Runde 14): neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel
    // nach dem Halt (SeasonFlow.RunDays ohne OpenDay) → Wert des Merge-Stands 5245767. Ursache allein R688-05 (Saisonwechsel behält die Markt-Plätze, kein Listenwechsel 0x494EF; Gegenprobe nur alter StartSeason
    // → Wert 5245767). Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager, Sommerpause
    // und entlassene Manager einzeln zurück → gleicher Wert.
    // Runde 15, Spur kader (Fixlauf nach Rebase auf tagesablauf #725): 1996 neu, erst im Zusammenwirken – kader allein (bebf704) und
    // tagesablauf allein (main 2f9cc99) lassen den Wert unverändert. Jugend am Saisonende (#698, ab 1995 Junioren), Startkader-Tendenz
    // (A134) und R15-E3 (Vertragslose aus Managervereinen ganz verloren) ändern mit Tag 0 die Zufallsfolge ab 1995.
    // Rückschaltprobe: Quellen (src/) von main → Wert von main.
    // Runde 15, Spur abgleich-fix (#731, R15-E2 = C): ab 1994 neu – beim Tausch Pool ↔ Computerkader am Saisonwechsel bleiben die
    // Werte am Poolplatz, der Kaderspieler bekommt die des bisherigen Poolspielers (andere Kader ab dem ersten Wechsel); 1993
    // unverändert, mit und ohne Anzeige weiter gleich. Rückschaltprobe: Transfer.Pool.cs von 85302f5 → alter Wert.
    // Runde 15, Spur abgleich-fix (#730, R15-E2 = C): ab 1993 neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei
    // 0x4BD56, cbw): ab 128 → 50 statt bis 150; andere Spielenergie und Ergebnisse ab dem ersten Training, mit und ohne Anzeige
    // weiter gleich. Rückschaltprobe: Squad.Training.cs von 18972c0 → alter Wert.
    // Runde 16, Spur abgleich-rest (#772, R15-E2 = C): ab 1993 neu – Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert
    // 60/40 über die Stärke 0x368B1, Angriffsbits aus dem letzten Spiel): andere Ergebnisse ab dem ersten Spieltag, mit und ohne
    // Anzeige weiter gleich. Rückschaltprobe: ohne PrepareMatch → alter Wert.
    // Danach Spur pool (#743, Fixlauf auf main 846e515, R15-E2 = C): neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE),
    // 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs von 846e515
    // → Wert nach #772.
    // Runde 17, Spur pruefung-karte (#784, R15-E2 = C): ab 1993 neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den
    // Gast gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49): andere Ergebnisse ab dem ersten
    // Spieltag, mit und ohne Anzeige weiter gleich. Rückschaltprobe: MatchEngine.Preparation.cs von e1476e6 → alter Wert.
    // Runde 17, Spur wettbewerbe-rest Teil 2 (A004, R15-E2 = C): ab 1994 neu – Auslosung Europapokal mit 0x4D316 (Mittel der
    // sechs Vereinsfelder, Datei 0x34401–0x3440A) statt der Datenbankstärke: andere Gegner und anderer Verbrauch von CupRandom
    // ab der zweiten Auslosung (1993 unverändert). Rückschaltprobe: CupsEurope.cs mit Club.Strength → Wert nach #743.
    // Runde 17, Spur wettbewerbe-rest Teil 3 (A113/A142, R15-E2 = C): neu – Liga-Spielplan über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-
    // Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen ab dem ersten Spieltag. Rückschaltprobe: src/ von 8e49168
    // → Wert von Teil 2.
    // Fixlauf nach Rebase auf main 3cd9169 (#784 und wettbewerbe-rest zusammen, R15-E2 = C): auf dem gemeinsamen Stand neu
    // gezogen. Rückschaltprobe: src/ von 3cd9169 (ohne wettbewerbe-rest) + dieser Test → rot.
    // Runde 17, Spur kader-rest (A130, A066, R15-E2 = C): ab 1993 neu – Startbelastung der Managerkader random(80, 120) (Datei
    // 0x42E4C) und Verletzung senkt die Poolform statt der Form des Kaderplatzes (Datei 0x05B34); mit und ohne Anzeige weiter
    // gleich. Rückschaltprobe: Player.Factory.cs/Squad.Setup.cs/MatchEngine.Injuries.cs von e1476e6 → alter Wert.
    // Fixlauf kader-rest nach Rebase auf main 1d83cc0 (#790 wettbewerbe-rest, #793 re-livespiel-2 und kader-rest zusammen, R15-E2 = C):
    // auf dem gemeinsamen Stand neu gezogen. Rückschaltprobe: src/ von 1d83cc0 (ohne kader-rest) + dieser Test → rot.
    // Runde 18, Spur abgleich-dosbox Teil 2 (#773, R15-E2 = C): neu ab 1993 – 5-Minuten-Strafe mit der Häufigkeit des
    // lrandom-Zyklus (LRandomCycle; Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander); andere Strafen, Tore und
    // Ergebnisse, mit und ohne Anzeige weiter gleich. Rückschaltprobe: MatchEngine.Original.cs von 5367ba8 → alter Wert.
    // Runde 20, Spur pruefung-karte Teil 2 (#872, R15-E2 = C): neu ab 1993 – die Reihen auf dem Eis bleiben aus dem Vorspiel stehen
    // (Vereinsfelder 0x2E/0x30, Datei 0x84EB–0x857D); andere Ergebnisse ab dem zweiten Managerspiel, mit und ohne Anzeige weiter
    // gleich. Rückschaltprobe: MatchEngine.Live.cs ohne die Zuweisung DefenseLine/AttackLine → alter Wert.
    // Runde 21, Spur start-lader (A106/A108, R21-D2 = A): neu – Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle
    // (Datei 0x439BB vor der Spielvorbereitung 0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und
    // Wanderung des Spielstarts (Datei 0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem
    // Spielstart. Rückschaltprobe: src/ von 40f67fc (ohne start-lader) + dieser Test → rot (alte Werte).
    // Runde 21, Spur teamwert-aufstellung (A080, R21-D2 = A): neu – die Spielvorbereitung 0x8365 vergleicht beim Managerverein die
    // Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern
    // auf dem Eis; anderer Einsatz und Angriff der Automatik beider Vereine, andere Ergebnisse und Zufallsverlauf ab dem ersten
    // Managerspiel. Rückschaltprobe: MatchEngine.Live.cs von f3490bd + dieser Test → rot (alte Werte).
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B) und der Tageslauf 0x07169 (Datei 0x07402–0x07AEF) ziehen aus dem gemeinsamen Strom, anderer Zufallsverlauf
    // ab dem Spielstart; mit und ohne Anzeige weiter gleich. Rückschaltprobe: src/ von f3490bd + dieser Test → rot (alte Werte).
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel; mit und ohne Anzeige weiter gleich. Rückschaltprobe: src/ von faa64d2 + dieser Test → rot (alte Werte).
    // Spur national Rebase auf Schema 57 (Runde 22, R21-D2 = A, R15-E2 = C): Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene
    // Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu kaderplatz-werte; neu gegen c58e738e.
    // Rückschaltprobe: src/ von c58e738e + dieser Test → rot (alte Werte).
    // Spur transfer-pool Fixlauf Rebase auf main 4a3a724 (Runde 22, R21-D2 = A, R15-E2 = C): Verletzung außerhalb des Spiels (A864),
    // Alterung verlorener Pool-Spieler (A391) und Gruppe 3 der Poolverteilung (A713) ändern den Zufallsverlauf; neu gegen 4a3a724.
    // Rückschaltprobe: src/ von 4a3a724 + dieser Test → rot.
    // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R21-D2 = A, R15-E2 = C): neu – die Regeln der Spur (Teil 1
    // #925/A873, A838, A105/A836, A071; Teil 2 Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom #897; Teil 3 A101, A677,
    // A553) zusammen mit kader-regeln, transfer-pool und einzelpunkte ändern Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von f7f0410 + dieser Test → rot (alte Werte), src/ von 3ca753a + dieser Test → rot.
    // Runde 25, Spur saison-geld Teil 1 (T03, R21-D2 = A, R15-E2 = C): neu ab 1993 – der Markt-Takt würfelt random(0, 3) je
    // Markt-Platz (A829, Datei 0x07215), Oberliga-Zug und große Wanderung am 29. April (A661, A843/A935); mit und ohne Anzeige
    // weiter gleich. Rückschaltprobe: src/ von 0c1811f → alte Referenz.
    // Runde 25, Spur saison-geld Teil 2 (F06/F08, R21-D2 = A, R15-E2 = C): neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526), Banden je Feld (A888); mit und ohne Anzeige weiter gleich.
    // Rückschaltprobe: src/ von eaf8621 → alte Referenz.
    // Runde 25, Spur saison-geld Teil 3 (K11, R21-D2 = A, R15-E2 = C): neu ab 1994 – Torwürfe der Poolspieler mit dem gewürfelten
    // Rollenwert Pool +0x18 (Datei 0x5B3BB–0x5B49D, 0x5077–0x52CB), zugleich Rebase auf main 90d8394 (aufstellung); mit und ohne Anzeige
    // weiter gleich. Rückschaltprobe: src/ von 395a8f8 → andere Referenz (rot).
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
    private const string Reference =
        "1993: DEB 1, DM 1, Tab 15663 | 1994: DEB 8, DM 1, Tab 15805 | 1995: DEB 9, DM 9, Tab 15560 | 1996: DEB 0, DM 1, Tab 15338";
}
