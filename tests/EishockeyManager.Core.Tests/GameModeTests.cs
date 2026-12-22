using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielmodus der Spielvorbereitung (DGROUP 0xD0B9) und der Modus „nur Weltkugel“.
/// Befund vorher: Das Remake deutete den linken Knopf als „DEB-Pokal an/aus“; ohne Fahne lief die Liga weiter,
/// einen Bundestrainer gab es nur über einen Testaufruf.
/// </summary>
public class GameModeTests
{
    internal static GameState Create(int seed, bool flag, bool globe, params int[] clubs)
    {
        var setup = new GameSetup();
        foreach (var (club, i) in clubs.Select((c, i) => (c, i)))
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = club, StartLeague = NewGame.DatabaseLeague(club) ?? League.Oberliga });
        if (setup.ClubCompetitions != flag)
            Assert.True(setup.ToggleClubCompetitions());
        if (setup.EuropeAndWorldCup != globe)
            Assert.True(setup.ToggleEuropeAndWorldCup());
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>
    /// Fingerabdruck einer Partie über mehrere Saisons: Titel, Kontostände, Zustand der Zufallsquellen.
    /// Dient als Referenzwert für den Modus 4.
    /// </summary>
    internal static string Fingerprint(GameState game, int seasons, Action<GameState>? eachDay = null)
    {
        var parts = new List<string>();
        for (var s = 0; s < seasons; s++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                eachDay?.Invoke(game);
                game.Seasons.Continue();
            }
            var record = game.Seasons.History[^1];
            parts.Add(string.Join(",", record.Titles.OrderBy(t => t.Key).Select(t => $"{t.Key}={t.Value}")));
            parts.Add(string.Join(",", game.Managers.Select(m => m.Money)));
            if (game.Seasons.Phase == SeasonPhase.GameOver)
                break;
            game.Seasons.StartNextSeason();
        }
        parts.Add($"R{game.OriginalRandom.Next()}"); // CupRandom entfällt
        return string.Join("|", parts);
    }

    // ---- (1) Spielmodus aus der Spielvorbereitung ------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Datei 0x29838 ff.: Bits der Knöpfe (Bit 0 Fahne, Bit 1 Weltkugel) → DGROUP 0xD0B9:
    /// 1 → 2, 3 → 4, 2 → 1; 0 → 0 (ohne Modus nimmt „Los jetzt!“ keinen Klick an, Datei 0x295DF).
    /// </summary>
    [Theory]
    [InlineData(true, true, 3, GameMode.Full)]
    [InlineData(true, false, 1, GameMode.ClubOnly)]
    [InlineData(false, true, 2, GameMode.WorldOnly)]
    public void Mode_FromButtons_LikeOriginal(bool flag, bool globe, int bits, GameMode mode)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0 });
        if (!flag) Assert.True(setup.ToggleClubCompetitions());
        if (!globe) Assert.True(setup.ToggleEuropeAndWorldCup());
        Assert.Equal(bits, setup.ModeBits);
        Assert.Equal(mode, setup.Mode);
        Assert.Equal((byte)(bits switch { 1 => 2, 2 => 1, _ => 4 }), (byte)setup.Mode!.Value);
        Assert.True(setup.CanStart);
    }

    [Fact]
    public void Mode_Defaults_BothButtons_Mode4()
    {
        var setup = new GameSetup();
        Assert.Equal(3, setup.ModeBits); // [ORIGINAL] Datei 0x28191: Vorgabe 3
        Assert.Equal(GameMode.Full, setup.Mode);
    }

    [Fact]
    public void Mode_NoButton_CannotStart()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0 });
        setup.ToggleClubCompetitions();
        setup.ToggleEuropeAndWorldCup();
        Assert.Equal(0, setup.ModeBits);
        Assert.Null(setup.Mode);
        Assert.False(setup.CanStart);
    }

    /// <summary>[ORIGINAL] Datei 0x28717 ff.: Die Fahne lässt sich nur mit höchstens einem Manager umschalten.</summary>
    [Fact]
    public void Flag_LockedWithSeveralManagers()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1 });
        Assert.False(setup.ToggleClubCompetitions());
        Assert.True(setup.ClubCompetitions);
        Assert.True(setup.ToggleEuropeAndWorldCup());
        Assert.False(setup.EuropeAndWorldCup);
    }

    [Theory]
    [InlineData(true, true, true, true, true)]
    [InlineData(true, false, true, false, false)]
    [InlineData(false, true, false, false, true)]
    public void Competitions_FollowMode(bool flag, bool globe, bool deb, bool europe, bool world)
    {
        var game = Create(3, flag, globe, 2);
        Assert.Equal(deb, game.Cups.DebCup is not null);
        Assert.Equal(europe, game.Cups.EuropeanCup is not null);
        Assert.Equal(world, game.Cups.WorldCup is not null);
    }

    // ---- (2) Modus „nur Weltkugel“: Saison über Continue() ohne Liga und Vereinsbuchungen ------------------

    /// <summary>
    /// Regressionstest (vor dem Fix rot): [ORIGINAL] Datei 0x54CEE ff. – im Modus 1 springt der Tageszähler ohne
    /// Tagesverarbeitung bis zum ersten Termin mit Ereignis 0x10 (WM), Manager 0 wird Bundestrainer
    /// (DGROUP 0xD0BA, Etat 0x554A6). Keine Liga, keine Buchungen des Vereins; die WM läuft vollständig.
    /// </summary>
    [Fact]
    public void WorldOnly_SeasonRunsThroughWorldCup_WithoutLeagueOrClubBookings()
    {
        var game = Create(7, false, true, 2);
        var manager = game.Managers[0];
        var money = manager.Money;
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        Assert.Null(game.National.NationalCoach);
        Assert.Equal(0, game.Seasons.CurrentDay);

        // Erstes „und tschüß“: Sprung zum ersten WM-Termin, Ernennung, Halt vor dem ersten Spiel.
        var first = game.Seasons.Continue();
        var firstWorldCupDay = SeasonCalendar.DaysOf(DayEvents.WorldCup)[0];
        Assert.Equal(firstWorldCupDay, game.Seasons.CurrentDay);
        Assert.DoesNotContain(first, s => s is MatchesStep);
        var coach = Assert.IsType<NationalCoach>(game.National.NationalCoach);
        Assert.Equal(0, coach.Manager);
        Assert.Equal(NationalTeams.Germany, coach.Nation);
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
        Assert.Empty(game.Cups.WorldCup!.Matches);

        // Kader wählen und die WM durchspielen: Halt an jedem Spieltag Deutschlands.
        game.National.AutoNominate();
        var steps = new List<SeasonStep>();
        for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
        {
            Assert.True(guard < 50, "Saisonende nicht erreicht");
            steps.AddRange(game.Seasons.Continue());
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        var wmDays = steps.OfType<MatchesStep>().Where(s => s.Competition == Competition.WorldCup).Select(s => s.Day).ToList();
        Assert.Equal(SeasonCalendar.DaysOf(DayEvents.WorldCup), wmDays);
        Assert.True(steps.OfType<MatchesStep>().Where(s => s.Competition == Competition.WorldCup)
            .Take(WorldCup.GroupDates).All(s => s.ManagerInvolved), "Deutschland spielt in jeder Gruppenrunde");
        Assert.DoesNotContain(steps, s => s is MatchesStep { Competition: not Competition.WorldCup });
        Assert.Equal(12, game.Cups.WorldCup.Ranking.Count);

        // Keine Liga, keine Vereinsbuchungen, kein Ligarückblick.
        Assert.Equal(0, game.PlayedMatchDays);
        Assert.Empty(game.Results);
        Assert.Equal(money, manager.Money);
        Assert.Equal(0, game.Finance(manager).Book.CurrentTotal);
        var record = game.Seasons.History[^1];
        Assert.Empty(record.Managers);
        // A163: Der Oberliga-Austausch läuft auch im Modus 1 (Datei 0x56238), sonst kein Auf- und Abstieg.
        Assert.Equal(2, record.LeftOberliga.Count);
        Assert.Empty(record.PromotedInto[League.Bundesliga]);
        Assert.Empty(record.PromotedInto[League.ZweiteLiga]);
        Assert.True(record.Titles.ContainsKey(Title.WorldChampion));
        Assert.False(record.Titles.ContainsKey(Title.GermanChampion));
    }

    /// <summary>
    /// Mehrsaisonprobe Modus 1, 4 Saisonwechsel, passiver und aktiver Bundestrainer: Ernennung in jeder Saison,
    /// Nationalkonto = Summe seiner Buchungen, Vereinskonto nur über das Finanzbuch (Tagesabschluss von Satz 0 wie im Original,
    /// <see cref="ClubAccountProbe"/>), Etat aus dem WM-Platz der Vorsaison.
    /// </summary>
    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 7)]
    [InlineData(true, 19)]
    public void WorldOnly_MultiSeason_AppointedEachSeason_NationalAccountIsSumOfBookings(bool active, int seed)
    {
        var game = Create(seed, false, true, 5);
        var account = new ClubAccountProbe(game, game.Managers[0]);
        var expectedBudget = NationalCoach.FirstBudget;
        for (var change = 0; change <= 4; change++)
        {
            Assert.Null(game.National.NationalCoach);
            game.Seasons.Continue();
            Assert.NotNull(game.National.NationalCoach);
            Assert.Equal(change + 1, game.National.NationalBookings.Count(b => b.Kind == NationalBookingKind.Budget));
            Assert.Equal(expectedBudget, game.National.NationalBookings.Last(b => b.Kind == NationalBookingKind.Budget).Amount);
            if (active)
            {
                game.National.AutoNominate();
                for (var opponent = NationalTeams.First; opponent <= NationalTeams.Last; opponent++)
                    if (opponent != NationalTeams.Germany)
                        game.National.PlayFriendly(opponent, home: opponent % 2 == 0);
                Assert.NotEmpty(game.National.NationalCoach!.Friendlies);
            }
            while (game.Seasons.Phase == SeasonPhase.Running)
                game.Seasons.Continue();
            Assert.Equal(game.National.NationalAccount, game.National.NationalBookings.Sum(b => b.Amount));
            account.SeasonEnd();
            Assert.Equal(0, game.PlayedMatchDays);
            expectedBudget = NationalCoach.BudgetFor(game.Cups.WorldCup!.Ranking.ToList().IndexOf(NationalTeams.Germany) + 1);
            if (change < 4)
            {
                game.Seasons.StartNextSeason();
                account.SeasonStart();
            }
        }
        Assert.Equal(5, game.Seasons.History.Count);
        if (active)
            Assert.Contains(game.National.NationalBookings, b => b.Kind == NationalBookingKind.Friendly);
        else
            Assert.Equal(game.National.NationalAccount, game.National.NationalBookings.Where(b => b.Kind == NationalBookingKind.Budget).Sum(b => b.Amount));
    }

    // ---- (3) Referenzwerte im Modus 4 unverändert ----------------------------------------------------------

    /// <summary>
    /// Referenzwerte im Modus 4, Titel, Kontostände und
    /// Zufallsquellen nach 4 Saisonwechseln, passiver Manager (Verein 2) und aktiver Manager (Verein 30, nimmt Angebote an).
    /// Verein 2 steht jede Saison unter den ersten fünf, sein
    /// Manager wird am 13. April Bundestrainer (Datei 0x553A6); Deutschland spielt die WM dann mit dessen (leerem) Kader
    /// statt mit ausgewürfelten Werten. Damit ändern sich WM-Ergebnisse und die Pokal-Zufallsquelle (Auslosungen der
    /// Folgesaison, dadurch Pokaltitel und Kontostände ab Saison 2); die Hauptzufallsquelle (R…) bleibt gleich.
    /// Gegenprobe ohne Ernennung ergab die alten Werte unverändert.
    /// Finanzformeln: Titel und Zufallsquellen unverändert. Manager 0 hat ab Saison 1 100.000 DM
    /// weniger (Verein 2 ist Europapokalsieger; das Original zahlt dafür nichts, em.exe 0x55D86); Manager 1 hat in Saison 5
    /// 5.800 DM weniger (Zuschauerformel 0x3F63C, je Commit getrennt geprüft).
    /// Werbung: Titel, Hauptzufallsquelle (R…) und Pokal-Zufallsquelle (C…) unverändert; nur
    /// die Kontostände beider Manager verschieben sich (Werbebewertung, Werbeangebote und Monatsabschluss am
    /// Monatsletzten; die tägliche Neuberechnung der Bewertung zieht aus FinanceRandom).
    /// Heimspielstatistik („Weniger als neun Spieler“, em.exe 0x54420): Ohne Eingriff laufen die Startverträge
    /// von Manager 0 nach 1994 aus; mit leerem Kader zahlt er ab 1995 je Spiel 200.000 DM und wird im Frühjahr 1995
    /// entlassen, die Probe verlöre den Manager (und damit die Ernennung zum Bundestrainer). Manager 0 hält deshalb seinen
    /// Kader (<see cref="TestSeason.KeepSquad"/>: angebotene Verlängerungen zur Forderung, eigener Generator), greift sonst
    /// nicht ein. Ursache je Stelle (Vergleichslauf mit Zustand und allen vier Zufallsquellen nach jedem Schritt): 1993
    /// gleich; 1994 nur das Konto von Manager 0 (+6.500 DM: Gehalt der Verlängerung zur Forderung + 100 statt bisherigem
    /// Gehalt); ab Saisonwechsel 1995 hat Verein 2 19 statt 0 Spieler, zuerst ändert sich die Vertragsquelle (Entscheidungen
    /// zum Saisonwechsel), danach FinanceRandom (Tag 3), Hauptquelle (Tag 7) und Pokalquelle (Tag 21) – ab 1995 neue Titel,
    /// Kontostände und Zufallsstände. Gegenprobe ohne Kaderhalten: 1993/1994 gleich, Manager 0 ab 1995 entlassen.
    /// Kaderstart (em.exe 0x29DA4): Startwerte der Manager-Kader aus Tabelle DGROUP 0x4B42 (Verein 2: Basis 81
    /// statt 65, Verein 30: 31 statt 55). Vergleichslauf nach jedem Tag: nach dem Start nur beide
    /// Manager-Kader verschieden (Computervereine, Pool, Zufallsquellen gleich); zuerst das Konto von Manager 1 an Tag 3
    /// (Zuschauer aus den Teamwerten, 0x4D316), ab Tag 40 die Spielstärke von Verein 2 (±1), ab Tag 45 die Pokalquelle,
    /// ab Tag 91 die Hauptquelle – neue Titel ab 1993 (Pokalsieger, Weltmeister) und neue Kontostände.
    /// Börse (Kursmodell nach em.exe 0x5784A, anderer Verbrauch von FinanceRandom): Titel, Haupt- (R…) und
    /// Pokalquelle (C…) unverändert; nur die Kontostände beider Manager in allen fünf Saisons (Zuschauer und Werbung ziehen
    /// aus FinanceRandom). Mit der Börse nach dem Tagesabschluss aller Manager erneut nur die Kontostände.
    /// Spielberechnung: alle Werte neu – Liga, Pokale und WM rechnen mit der Berechnung des Originals
    /// (<c>MatchEngine.PlayWithEvents</c>): andere Ergebnisse ab dem ersten Spieltag, damit Titel, Kontostände und beide
    /// Zufallsquellen.
    /// Spielerwert: Werbebewertung mit dem Spielerwert nach 0x49D36 – ab der dritten Saison andere Kontostände
    /// beider Manager; Titel, Haupt- und Pokalquelle unverändert. Gegenprobe wie in <c>RngTwinProbeTests</c>.
    /// Einzelprämien (0x27184): Titel, Haupt- (R…) und Pokalquelle (C…) unverändert; nur
    /// Kontostände – Manager 0 bekommt 1993 und 1994 je eine Einzelprämie (+100.000 DM, kumuliert +100.000/+200.000 DM ab
    /// Saison 1/2), Manager 1 eine in Saison 5 (+100.000 DM). Gegenprobe mit abgeschalteten Einzelprämien: alte Werte.
    /// Spielstärke der Manager (Lader der Teamwerte 0x2EF1B und Tagesform 0x4F527): alle Werte neu – gestreute
    /// Teamwerte der Computervereine und Züge aus der Hauptquelle ab dem ersten Spiel ändern Ergebnisse, Titel, Konten und
    /// beide Zufallsquellen.
    /// Zusammenspiel der Änderungen: Titel, Haupt- und Pokalquelle gleich; nur die Kontostände weichen ab, durch
    /// Einzelprämien und Werbebewertung, die beide keinen Spielverlauf ändern.
    /// Managerpaarungen rechnen mit den Spielern der Managervereine (0x98F8),
    /// Energie und Reihenwechsel je Minute (0x87F7, 0x8EF2, 0x80CB), Seitentausch random(0, 1) und Strafspieler 0x378C5 –
    /// andere Ergebnisse und Zufallszüge ab dem ersten Spiel der Manager, daher neue Titel, Konten und Zufallsquellen.
    /// Alle Werte neu (Ergebnisse der Managerpaarungen). Der Kader
    /// von Manager 0 schrumpft in beiden Ständen gleich (20, 20, 19, 16, dann 13 bzw. 12 Spieler); mit 12 Spielern ist der
    /// Verein 1997 nicht spielfähig (Strafen 9,2 Mio. DM) – daher das negative Konto in Saison 5, kein neuer Geldfehler.
    /// Konten ab Saison 2 neu (Manager 0 −4.056 DM in 1994, Manager 1 ab 1996). Ursache: Die
    /// Startordnung der Folgesaison (Platzliste der Vorsaison, 0x5CCB) ändert bei Gleichstand nach dem 1. Spieltag den
    /// Tabellenplatz, der die Zuschauer bestimmt (FinanceStadium); Titel und Zufallsquellen unverändert.
    /// Mehrsaisonproben robust: Manager 0 hält seinen Verein mit
    /// <see cref="TestSquadKeeper.KeepPlayable"/> spielfähig (Verlängerungen, vertragslose Spieler unter 18 Spielern,
    /// Lücken der Aufstellung füllen) und die Probe prüft das jeden Tag. Vorher stand die Saison 1997 mit acht Aufgestellten
    /// (Strafen 9,2 Mio. DM, Entlassung) in der Referenz – eine Folge des Zufalls, keine Geldprüfung. Neu ab Saison 3 (1995):
    /// die gefüllte Lücke der Aufstellung ändert die Ergebnisse von Verein 2, damit Titel, Konten und Zufallsquellen.
    /// Konten ab Saison 3 neu – Spieler, deren Vertrag am Saisonende ohne Verhandlung
    /// endet, bringen die Ablöse Wert(Preis) / 2 (0x27DF3); Gegenprobe ohne Ablöse: alte Werte.
    /// Konten ab Saison 1 neu – Startgehalt der Managerkader = Wert(Gehalt)
    /// (0x29EE4, ohne Zufall). Titel der Saisons 1–4 unverändert; ab Saison 5 andere Kader nach den Verlängerungen (Forderung
    /// mindestens bisheriges Gehalt) und damit andere Ergebnisse und Zufallsstand. Gegenprobe mit altem Startgehalt: alte Werte.
    /// Alle Werte neu – der Listenwechsel 0x494EF zieht aus dem Spielerpool mit anderem
    /// Verbrauch der Hauptquelle (random(0, Managerzahl + 2) je Ligaspieltag statt 30 %/50 %), damit andere Ergebnisse ab Saison 1;
    /// Markt-Angebote schreiben Angebot − Angebot / 7 · Restlaufzeit gut (0x49332). Die Datenbankspieler des Pools fehlen den
    /// Computerkadern, beim Saisonwechsel tauschen Pool und Computerkader (jeder Name nur einmal).
    /// Alle Werte neu – Wanderung der Teamwerte 0x9D1B (Spielstart,
    /// zweimal je Woche, Saisonwechsel) ändert die Ergebnisse der Computervereine ab dem ersten Spieltag.
    /// Konten: Manager 0 in Saison 5 jetzt positiv, Manager 1 in Saison 4 und 5 leicht negativ (Ursache nicht untersucht;
    /// kein Geldpfad geändert).
    /// Nationalteam des Bundestrainers: Titel und die ersten vier Saisons gleich; ab Saison 5 andere
    /// Konten und beide Zufallsquellen – das Nationalteam des Bundestrainers zieht den Strafspieler 0x378C5 (statt eines
    /// Zufallsspielers bei der Gutschrift), 0x378C5 zieht höchstens 150-mal, Strafen ohne Spieler erzeugen kein Ereignis.
    /// Spielverletzungen (0x38B8F, 0x386D1): alle Werte neu – Verletzungen im Spiel (Zug je Minute und Managerverein, verletzte Spieler fehlen
    /// wochenlang) und die Schützenwahl je Abschluss der Managerpaarung ändern Ergebnisse und beide Zufallsquellen ab dem
    /// ersten Spiel. Konto Manager 1 in Saison 5 −919.525 (vorher −83.211; Ursache nicht untersucht, kein Geldpfad geändert).
    /// Penaltyschießen (0x3901B): alle Werte neu ab dem ersten K.-o.-Unentschieden nach Verlängerung (Penaltyschießen des
    /// Originals statt NextDouble, anderer Zufallsverbrauch); Konto Manager 1 in Saison 5 jetzt +8.102. Der Zähler zieht
    /// keinen Zufall und ändert nichts.
    /// Die Ursachen oben wirken zusammen. Dazu der Minutenweg der DEB-Pokalspiele ohne Manager
    /// (Anzeigeschalter an, 0x3702E).
    /// Play-offs und Aufstiegsrunde ohne Manager über den schnellen Weg 0x3731F (Meldungsmatrix voreingestellt aus, 0x37058), anderer Zufallsverbrauch und andere Meister.
    /// Nur die Kontostände beider Manager neu (Monatseinnahme aus den Vereinsfeldern 0x3E657, Bewertung
    /// und Angebote 0x3F915/0x3FB47); Titel und Zufallsprüfsummen R/C unverändert.
    /// Nur die Kontostände beider Manager neu (Jugendteams je Ligaspieltag 0x39DEC ziehen aus FinanceRandom,
    /// die monatlichen Züge des alten Näherungswegs entfallen; Börse und Werbebewertung ziehen danach andere Zahlen);
    /// Titel und Zufallsprüfsummen R/C unverändert.
    /// Nur die Kontostände beider Manager neu (Preis der Talentsuche an den Angebotstagen 0x3EEAB zieht
    /// aus FinanceRandom; Gegenprobe ohne diesen Zug: alter Wert); Titel und Zufallsprüfsummen R/C unverändert.
    /// Oberliga-Austausch (S-K1/S-K2, Datei 0x562C6–0x5636D): neu ab der ersten Saison – Manager 1 (Verein 30) endet jede
    /// Saison unter den letzten zwei der Oberliga, bleibt dort und hat am 29. April 400.000 DM (gesetzt, Datei 0x562D8); vorher stieg der
    /// nächstschlechtere Verein ab und das Konto lief weiter. Dazu andere Nachrücker (random(36, 41)) und damit anderer Zufallsverbrauch.
    /// Geld- und Saisonwechselregeln ändern zusammen den Zufallsverbrauch; kein weiterer Unterschied.
    /// Mit den Kadertransfers: alle Werte neu (alle drei Änderungen ändern den Zufallsverbrauch). Manager 1 (Verein
    /// 30, Oberliga) endet jede Saison unten und hat am Saisonende 400.000 DM (S-K1) plus Prämien (Saison 1: 500.000); die
    /// Die Entlassung aus dem Kommentar zu den Angeboten „von 1 auf n“ unten tritt nicht mehr auf.
    /// A011 ff.: neu – Nationalteams spielen mit ihren eigenen Teamwerten (Kondition/Technik je Teil aus DGROUP 0x4C4E − 2, Form und Tagesform des Vereinsplatzes, Lader 0x2F0CC), das Land des Bundestrainers mit seinem Kader (0x98F8 mit Manager 5); andere WM-Ergebnisse und anderer Zufallsverbrauch nach der ersten WM. Saison 1 bis zur WM gleich (Konten 609.157/348.890), Weltmeister 52 statt 53.
    /// A185, A186: neu – Kaderplatz +0x19 der Managerkader beim Spielstart, der Talente und der Marktplätze gewürfelt (random(3, 12) je Halbbyte, Datei 0x299F4/0x06F23/0x49803; eigene Quelle, Hauptquelle unverbraucht) statt 7/7; Über- und Unterzahl der Managerpaarungen rechnen damit, andere Ergebnisse und anderer Zufallsverbrauch ab dem ersten Managerspiel. Gegenprobe: ohne Würfe (alle 7/7) alte Werte. Saison 1 schon anders (Konten 881.540/348.513 statt 609.157/348.890, Weltmeister 63).
    /// A068, A089/A070: neu – Managervereine stellen mit der Einstellung „automatisch aufstellen“ (Startwert 1) beim Spielstart und täglich nach 0x426BC/0x42838 neu auf (statt Lücken stehen zu lassen bzw. nach Spielwert zu füllen), und die Feldspieler der Managerpaarung zählt je Minute 0x38A36 aus der Aufstellung; andere Aufstellungen und Ergebnisse ab dem ersten Managerspiel. Saison 1: Konten 776.819/398.946 statt 881.540/348.513, Pokalsieger 1, Meister 1; Weltmeister 63 unverändert.
    /// Zusammen mit den Wettbewerbsregeln ändern die Änderungen Spielverlauf bzw. Zufallsverbrauch; dazu kommen Verletzungsart +0x17,
    /// Neuaufstellung je Managerzug und Bezugsbewertung nach der Startaufstellung.
    /// A184: neu – Belastung (+0x13) als eigenes Feld; Managerpaarungen ziehen bei
    /// lrandom(0, 4 + …) = 0 Belastung + 1 (Datei 0x8C82, Zug unverändert), nach dem Spiel 50 … 150 (0x549A2). Die
    /// Spielvorbereitung (101 − Belastung/8) gibt damit andere Kaderenergien, andere Ergebnisse ab dem ersten Managerspiel.
    /// Saison 1: Konten 309.266/500.000, Weltmeister 53, Meister 1.
    /// A174: ab Saison 3 neu – Computervereine spielen ohne Bezug zur Remake-Aufstellung
    /// (0x977F, Vereinsfelder); Saisons 1–2 unverändert.
    /// A631: nur der Zufallszustand am Ende neu – der Nachfolger eines Ruheständlers im Pool
    /// behält Name, Talent und Form (Datei 0x27947–0x279D6), Namenswurf, Form- und Talentwurf im gemeinsamen Strom entfallen;
    /// Titel und Konten aller fünf Saisons unverändert.
    /// A913: ab Saison 4 neu – Verein 2 (Manager 0) und Verein 30 (Manager 1) spielen dann in
    /// derselben Liga; in den Spielwertungen 2–30 (Manager 1 nicht spielfähig) zieht Manager 0 jetzt vor dem Eintrag Zuschauer und
    /// eingespielte Reihen (0x544C0 bis Datei 0x547AA) statt der Zuschauer erst in der Abrechnung. Saisons 1–3 unverändert;
    /// Gegenprobe ohne <c>PrepareForfeitGate</c>: alter Abdruck.
    /// Alle Werte neu – Tagesabschluss 0x3ED01 und Werbebewertung 0x3F833 je Manager
    /// verschränkt (Datei 0x55217–0x55251; Baufirmen, Angebote und Bewertung von Manager 0, dann von Manager 1), Talentsuche danach
    /// (Datei 0x5528A); anderer Zufallsverbrauch ab dem ersten Tag. Gegenprobe ohne die Verschränkung: alter Abdruck.
    /// A945: ab Saison 2 neu – die Neuanlage bei Alter
    /// &gt; random(37, 42) würfelt im Zug jedes Managers (Datei 0x2769E–0x279EA in der Managerschleife 0x279ED–0x279FA), hier
    /// zweimal je Poolplatz, und auch für verlorene Plätze; Saison 1 unverändert. Ohne die Neuanlage
    /// ergibt sich der alte Abdruck.
    /// Ab Saison 4 neu – ohne Oberfläche fällt „Abbruch“ beim
    /// Vertragsablauf erst nach der Poolschleife (0x26F20: Poolplätze Datei 0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64);
    /// Saisons 1–3 unverändert. Ohne die Änderung ergibt sich der alte Abdruck.
    /// </summary>
    [Fact]
    public void Mode4_ReferenceValues_Unchanged()
    {
        var game = Create(11, true, true, 2, 30);
        var print = Fingerprint(game, 5, g =>
        {
            TestSquadKeeper.KeepPlayable(g, g.Managers[0]); // siehe Kommentar oben
            // Sommerpause wie im Original: Mit den Monatsabschlüssen der Sommerpause rutscht der passive
            // Manager 0 (Bundesliga, ohne Werbung) sonst tief ins Minus (sonst Entlassung in Saison 2); die Probe hält sein Konto
            // bei mindestens 1 Mio. DM (ohne Buchung), der Abdruck enthält es weiter.
            g.Managers[0].Money = Math.Max(g.Managers[0].Money, 1_000_000);
            ActiveSecondManager(g);
            // Vorbedingung der Probe ausdrücklich: Manager 0 bleibt im Amt und spielfähig (sonst taugt sie nicht als Geldprobe).
            Assert.False(g.Managers[0].Dismissed, $"Manager 0 entlassen ({g.Season}, Tag {g.Seasons.CurrentDay})");
            Assert.False(g.Finances.IsShortHanded(g.Clubs[g.Managers[0].ClubIndex]), $"Manager 0 nicht spielfähig ({g.Season}, Tag {g.Seasons.CurrentDay})");
        });
        Assert.Equal(Mode4Reference, print);
    }

    // A170, 0x29A3F: alle Werte neu – Managervereine in der Bundesliga haben 25 statt 20
    // Kaderplätze (Kader nach Start-Liga): andere Kadererzeugung, Gehälter, Spielstärke und damit Titel, Konten und beide
    // Zufallsquellen. Konto Manager 1 bleibt in allen Saisons positiv (vorher Saison 4 −28.570).
    // Käufe und Verkäufe (0x058DC, 0x063BE): neu ab Saison 5 – Verkäufe stärken den Käufer, Käufe vom Computermarkt
    // würfeln den Sponsorzuschuss (anderer Zufallsverbrauch); Konto Manager 1 in Saison 5 jetzt 47.271.
    // Markt (0x54E71, 0x072DD, 0x059B8): alle Werte neu – der Markt würfelt täglich statt je Ligaspieltag
    // aus der Hauptquelle (anderer Zufallsverbrauch ab dem ersten Tag); Konto Manager 1 in allen Saisons positiv (Saison 5 51.083).
    // A226, 0x27A0C: nur Konten neu ab Saison 3 – Spiele beim Verein (+0x1C) gehen über den
    // Saisonwechsel in Gehälter und Ablösen ein; Titel und Zufallsstände unverändert (Saison 5 Manager 1: 61.083).
    // Poolumverteilung (0x057E3, 0x07C7E): alle Werte neu – Poolumverteilung beim Spielstart und Saisonwechsel (andere
    // Markt-Plätze ab der ersten Liste, Zufall der Hauptquelle beim Wechsel); Konto Manager 1 in allen Saisons positiv.
    // Angebote (0x07169): ab Saison 2 neu – Angebote „von 1 auf n“ nach dem Original (ohne Frist, nur ein
    // Teil der Spieler) und Ruhestand ab 36. Der Testmanager 1 verlängert nur angebotene Verträge und kauft nicht: sein Kader
    // schrumpft (20 → 13 → 12 → 11), in Saison 5 Strafen und Dispozinsen, entlassen (−4.592.736). Manager 0 bleibt spielfähig.
    // Zuschauer (0x4D316): Zuschauerstärke aus den Vereinsfeldern statt den Spielerwerten – nur die Konten ändern sich
    // (Meister, Pokalsieger und Zufallszustand R/C bleiben gleich).
    // Zusammen mit den Transferregeln U4/U5/U9 (Meister, Pokalsieger und R/C ohne sie wie oben, nur die Kontostände weichen ab):
    // neu – sie ändern Spielverlauf, Titel, Konten und Zufallszustand.
    // U4: ab Saison 2 neu – Angebote verfallen (Datei 0x0767A, 0x07626), Computerspieler und
    // Poolplätze enden bei Alter > random(37, 42) mit Nachfolger (Datei 0x2787A; andere Poolbenennung, anderer Zufallsverbrauch).
    // Der passive Testmanager 1 verlängert nur angebotene Verträge: sein Konto fällt in Saison 5 auf −6.990.533.
    // S-K6-c (re-runde-13.md): Fair-Play-Prämie über die Liga der nächsten Saison in deren neuer
    // Satzfolge (Datei 0x2A1E0/0x56409, Mischung 0x5644E vor 0x5645D). Manager 1 bleibt als Letzter in der Oberliga (Konto auf
    // 400.000 DM gesetzt) und verliert in Saison 1 und 3 die Fair-Play-Prämie (100.000 DM) gegen die Nachrücker mit 0 Minuten;
    // danach andere Konten, ab Saison 4 andere Kaufentscheidungen, Titel in Saison 5 und Zufallszustand.
    // U15-a, L13: neu – der fest gewählte Verein tauscht beim Spielstart in die Start-Liga (Datei 0x29CF2, auch innerhalb der Bundesliga); Zufallsverbrauch und Teamwerte ab Spielstart anders.
    // R-K5, L13: neu – Satzfolge vor der Spielvorbereitung aus dem Spielstart-Seed (Datei 0x43A17), Zufallsplatz des Starttauschs als Satzplatz.
    // Nationalteam: neu ab der WM der ersten Saison (Weltmeister 63 statt 52; Konten von Saison 1
    // unverändert) – kein Manager unter den ersten fünf, die WM läuft trotzdem in der WM-Schleife (Datei 0x55570–0x55740): keine
    // Wanderung der Teamwerte vor den WM-Spielen (außer im Tageslauf von Tag 216, Hauptweg), kein Training und kein Markt außer nach bestimmten WM-Tagen (dort 224/228, falsch);
    // damit anderer Zufallsverbrauch ab dem 14. April. Gegenprobe: Schleife nur mit Bundestrainer (alter Stand) → alter Wert.
    // WM-Schleife: neu – die WM-Schleife läuft nach den WM-Spielen der Tage 216, 220 und 230 (Zähler 0x3B7 = Tag + 1) samt Markt-Verfall 0x071BB und ohne Listenwechsel, Takttage (Wanderung, Talentsuche) und Heilung des Hauptwegs mit dem Zähler (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …). Gegenprobe: nur der Hauptweg zurück auf den Remake-Tag → weder alter noch neuer Wert, beide Teile wirken.
    // Titel ab Saison 1 neu; Manager 1 (Verein 30, verlängert nur angebotene Verträge) hat in Saison 5 nur noch 9 statt 11 Spieler,
    // ist nicht spielfähig und wird entlassen (Konto −7.188.716); die Probe prüft weiter nur Manager 0 (im Amt, spielfähig).
    // Tag 216: neu – der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler 217) rechnet wie im Original den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche, Training/Markt/Verträge nach den Remake-Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die Schleife; anderer Zufallsverbrauch ab dem 14. April jeder Saison. Gegenprobe: nur die Core-Änderung zurück → alter Wert.
    // Weltmeister Saison 1 54 statt 52 (Konten von Saison 1 gleich), ab Saison 2 Titel und Konten neu; Manager 1 bleibt in Saison 5
    // spielfähig (Konto 400.000 DM).
    // Neue Spielerfelder: neu durch die neuen Spielerfelder im Abdruck (Zähler und
    // Überträge je Wettbewerb, StoredTableRank), den Spielerwert je Wettbewerb (A135) und das Tabellenfeld der Zuschauerformel
    // (A046, aktive Läufe). Taktik 375h ändert keinen Abdruck.
    // Beide Änderungen (Spielerfelder und Tageszähler mit WM-Schleife) wirken zusammen (jeweils allein → deren Wert).
    // Play-off-Paarung: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte. Meister und Pokalsieger der Saison 1 gleich; der Weltmeister 1993 (nach den Play-offs) und alles Weitere neu.
    // Tageszähler (0x3B7, WM-Schleife ohne Bundestrainer) und Play-off-Paarung (Halbfinale nach 0x144) wirken zusammen.
    // Gegenproben: alte Paarung (Playoffs.cs) → Wert nur mit dem Tageszähler; alter Tagesablauf → Wert nur mit der Paarung.
    // Mit beiden Änderungen: Saison 1 Pokalsieger gleich, Meister und Weltmeister neu; Manager 1
    // ist in Saison 5 nicht mehr spielfähig (Konto −7.327.742), die Probe prüft weiter nur Manager 0.
    // Tagestakt des Hauptwegs: neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert).
    // Halbfinale nach 0x144 und Tagestakt des Hauptwegs wirken zusammen. Gegenproben: Paarung zurück (Playoffs.cs, OriginalImport*.cs,
    // SaveGame.cs) → Wert nur mit dem Tagestakt; alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs,
    // GameState.Manager.cs, Training Mi/So) → Wert nur mit der Paarung.
    // Saisonwechsel und Halt: neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel nach dem Halt
    // (SeasonFlow.RunDays ohne OpenDay) → Wert davor. Ursachen sind die Liste über den Saisonwechsel, der Takt vor dem Halt und die
    // Sommerpause (Stadionbau, Heilung);
    // jede einzeln zurück → anderer Wert. Tendenz, Aufstellung, Heilung je Manager, entlassene Manager einzeln zurück →
    // gleicher Wert.
    // Titel ab Saison 1 neu; Manager 1 (Verein 30, verlängert nur angebotene Verträge, die jetzt nur noch an den Takttagen kommen)
    // verliert ab Saison 3 seinen Kader und zahlt Strafen (Konto −6.762.898 … −24.472.210); die Probe prüft weiter nur Manager 0.
    // Sommerpause wie im Original: neu – Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf
    // Monatsabschlüsse, Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    // Saisonbeginns danach (0x56650). Gegenprobe: ohne Tagesabschluss der Sommerpause → Wert davor; hier zusätzlich das Konto von Manager 0, das die Probe jetzt hält.
    // Sommerpause: neu – Sommerpause ab Zähler 234 = 1. Mai (Datei 0x26F55 setzt 233),
    // kein Tagesabschluss des 30. April (Werbeangebote, April-Abschluss, Börse): anderer Zufallsverbrauch ab Saison 2, Konto Manager 0
    // in Saison 2 2.429.195 statt 2.443.220 (gehalten bei 1 Mio.). Gegenproben: Start 233 und alte Schuldenregel → alter Wert; Start 234
    // und alte Schuldenregel → dieser Wert (die Regel greift mit vier Sommerabschlüssen nicht mehr). Keine Entlassung: Manager 1
    // (Verein 30, Oberliga) wurde im alten Stand entlassen und sein Konto lief weiter (−7.016.851 … −63.624.530); jetzt bleibt er wie
    // im Original unten in der Oberliga und steht am 29. April bei 400.000 DM (S-K1), Saison 4 dazu 100.000 DM Prämie.
    // Tag 0: neu – Tag 0 jeder Saison wird vor dem ersten Menü
    // geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204): Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den
    // 10. September (Zinskonto, Werbeangebote, Bewertung, Börse), Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0
    // weiter nach dem Menü. Anderer Zufallsverbrauch ab dem ersten Tag. Rückschaltprobe: ohne die Öffnung von Tag 0 alle alten Werte.
    // A134: neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: ohne die Änderung alter Wert.
    // Training: neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56,
    // cbw): ab 128 → 50 statt bis 150; andere Belastung, Spielenergie und Ergebnisse ab dem ersten Training. Rückschaltprobe:
    // Squad.Training.cs ohne die Begrenzung → alte Werte.
    // Vereinsfelder: neu – 0x952C schreibt die Felder 0x18–0x1D der Managervereine an Tagen mit
    // Ereignis aus der Aufstellung (Datei 0x54DAA/0x54FBF): andere Zuschauer und Konten. Rückschaltprobe: GameState.DailyRun.cs und
    // CupsNational.AutoLineup.cs ohne die Änderung → alte Werte.
    // Spielvorbereitung: neu – Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert 60/40 über die Stärke 0x368B1, Angriffsbits aus dem letzten Spiel); andere Ergebnisse ab dem ersten Spieltag. Gegenprobe: ohne PrepareMatch → alter Wert.
    // Pool: neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE),
    // 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs
    // ohne die Änderung → alter Wert.
    // Gast-Einsatz: neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast
    // gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49); andere Gast-Einsätze, Ergebnisse und
    // Zufallsverbrauch. Rückschaltprobe: MatchEngine.Preparation.cs ohne die Änderung → alte Werte.
    // A113/A142: neu – Liga-Spielplan über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-
    // Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen ab dem ersten Spieltag. Rückschaltprobe: ohne
    // die Änderung der Wert davor.
    // Zusammen mit den Wettbewerbsregeln ergibt sich ein neuer gemeinsamer Stand. Rückschaltprobe: ohne die Wettbewerbsregeln rot.
    // A130, A066: neu – Startbelastung der Managerkader random(80, 120) wie jeder neue
    // Kaderplatz (Datei 0x42E4C–0x42E5E) statt Energie 50–80, und die Verletzung senkt die Poolform statt der Form des Kaderplatzes
    // (Datei 0x05B34); andere Spielstärke, Ergebnisse und Zufallsverlauf ab dem ersten Spiel bzw. der ersten Verletzung.
    // Rückschaltprobe: Player.Factory.cs/Squad.Setup.cs/MatchEngine.Injuries.cs ohne die Änderung → Werte davor.
    // Zusammen mit den Kaderregeln ergibt sich ein neuer gemeinsamer Stand. Rückschaltprobe: ohne die Kaderregeln rot.
    // 5-Minuten-Strafe: neu – 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus
    // (lrandom-Strom, Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere
    // Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel. Rückschaltprobe: MatchEngine.Original.cs ohne die Änderung → alte Werte.
    // Reihen auf dem Eis: neu – die Reihen auf dem Eis bleiben aus dem Vorspiel stehen
    // (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken,
    // Ergebnisse und Zufallsverlauf ab dem zweiten Managerspiel. Rückschaltprobe: MatchEngine.Live.cs ohne die Zuweisung
    // DefenseLine/AttackLine → alte Werte.
    // A106/A108: neu – Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle
    // (Datei 0x439BB vor der Spielvorbereitung 0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und
    // Wanderung des Spielstarts (Datei 0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem
    // Spielstart. Rückschaltprobe: ohne die Änderung alte Werte.
    // A080: neu – die Spielvorbereitung 0x8365 vergleicht beim Managerverein die
    // Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern
    // auf dem Eis; anderer Einsatz und Angriff der Automatik beider Vereine, andere Ergebnisse und Zufallsverlauf ab dem ersten
    // Managerspiel. Rückschaltprobe: MatchEngine.Live.cs ohne die Änderung → alte Werte.
    // Gemeinsamer Strom: neu – Tageslauf 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Starttendenz (Datei 0x42E6B) im gemeinsamen Strom.
    // Weitere Züge im gemeinsamen Strom: neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Spielstart: neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Eigene Quellen: neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: ohne die Änderung alte Werte.
    // A093: neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel. Rückschaltprobe: ohne die Änderung alte Werte.
    // Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu den Kaderplatzwerten. Rückschaltprobe: ohne die Änderung alte Werte.
    // Nur der Zufallszustand am Ende ändert sich (R1917147897 → R1698558007), Titel und Konten aller Saisons bleiben gleich (Ursache A631: Nachfolger im Pool ohne Namens-, Form-, Talentwurf; Level/Gehalt Leihe A118). Rückschaltprobe: ohne die Änderung alter Zufallszustand.
    // Verletzung außerhalb des Spiels je Kaderplatz
    // im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung
    // (A713, Datei 0x07C7E) ändern den Zufallsverlauf. Rückschaltprobe: ohne die Änderung rot.
    // A672 u. a.: neu – A672 (Feldspieler im Tor, Datei 0x42718–0x42777),
    // A665 (Platztausch bei Zwangsabstieg), A582 (Kündbar der Werbeverträge) und A104 ändern Spielrechnung bzw. Zufallsverbrauch; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: ohne die Änderung alte Werte.
    // Wettbewerbsregeln: neu – A873, A838, A105/A836, A071, Jugend nach den Menüs (A384/A670), Ligamischung aus dem Strom, A101, A677,
    // A553 ändern zusammen mit den Kader-, Pool- und Einzelpunktregeln Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: ohne die Änderungen alte Werte.
    // Markt-Takt: neu – der Markt-Takt würfelt random(0, 3) je Markt-Platz
    // (A829, Datei 0x07215), der Oberliga-Zug fällt am 29. April (A661, Datei 0x56275) und die große Wanderung vor der Mischung
    // (A843/A935, Datei 0x56448); anderer Zufallsverlauf ab dem ersten Takttag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: ohne die Änderung alte Werte.
    // Baufirmen und Sommerpause: neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer
    // Zufallsverlauf ab dem ersten Tagesabschluss. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: ohne die Änderung alte Werte.
    // Stadionschäden: neu – die wöchentlichen Stadionschäden 0x3CFA0
    // (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei 0x3CFC5) und bei 0 je Projekt weiter; anderer
    // Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: ohne die Änderung alte Werte.
    // Ligaspieltag: neu – der Ligaspieltag rechnet je Minute alle
    // Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD; docs/analyse/live-spieltag.md) statt Paarung für
    // Paarung; anderer Zufallsverlauf ab dem ersten Ligaspieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: ohne die Änderung alte Werte.
    // Pokal- und andere Termine: neu – Pokal-, Play-off-, Aufstiegsrunden-, Europapokal-
    // und WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    // MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: ohne die Änderung alte Werte.
    // Verschränkung: neu – verschränkte Liga- und
    // Pokaltermine (0x37A62) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330) zusammen ergeben einen anderen
    // Zufallsverlauf als jede Änderung allein. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: ohne die Verschränkung
    // die Werte davor.
    // Poolspieler: neu – die Poolspieler der Computervereine bekommen nach
    // dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem
    // Kader des Remakes); anderer Zufallsverlauf ab dem ersten Spieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: ohne die Änderung alte Werte.
    // Umbenennen: neu nur das Konto im letzten Abschnitt – 0x5ACA0 setzt beim Umbenennen das
    // Talent des Poolplatzes auf 0 (Datei 0x5AED6–0x5AEFC). Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: ohne die
    // Änderung alter Wert.
    // Poolschleife: neu – die Poolschleife des Saisonendes würfelt
    // random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide
    // gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: ohne die Änderung alte Werte.
    // Sollwert neu: übrige Zugstellen ziehen aus dem rand-Strom des Originals, die Computerkader aus eigenen Original-Strömen
    // statt aus System.Random.
    // Nachrichten: neu – jede Nachricht zieht beim Anlegen random(0, 3) für ihr Datum (0x4B2F6, Datei 0x4B33E), ein Gebot auf
    // einen Marktspieler des Managers legt eine Meldung an (Datei 0x073AB); anderer Zufallsverlauf ab der ersten Nachricht. Kein
    // Originalsollwert, nur interner Abdruck.
    // Bestenliste beim Saisonwechsel: je Manager am Zug Werbebewertung und Spielerwerte aller Manager aus dem rand-Strom (Datei
    // 0x56647 → 0x5D90D → 0x5D04F); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Pokale nach der Sommerpause: Europapokal und DEB-Pokal losen erst nach dem Tagesabschluss der Sommerpause aus (Datei 0x56512 → 0x565FF → 0x56609), vor Bestenliste und Werbung (0x56647); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    // aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe in der Folge des Originals).
    // Verlängerung, Strafbank, Poolstatistik: das erste Tor der Verlängerung entscheidet (Datei 0x383DF), nach einem Gegentor mit
    // zwei Strafen kommt der Spieler von Platz 0 zurück (0x35691), Poolstatistik und Torhüterminuten nur an Ligaterminen (Datei
    // 0x385E0, 0x874D); anderer Zufallsverlauf ab dem ersten K.-o.-Termin.
    // Neu mit dem Trainingsbonus aus dem Tendenzwert (Datei 0x065BD) und den Drittelpausen für alle Vereine (0x84D7(1)).
    // WM-Schleife: neu ab der WM der ersten Saison – je WM-Tag ruft die Schleife das Menü des Bundestrainers (Datei 0x555A3 →
    // 0x44E22), dessen Anfang den Faktor der Gehaltsforderung random(85, 115) zieht (Datei 0x44E3F); anderer Zufallsverlauf ab
    // dem ersten Zug des Bundestrainers. Rückschaltprobe: ohne den Wurf alter Wert.
    // Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der
    // WM-Schleife führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April.
    // Saisons 1 und 2 unverändert, Rückschaltprobe: mit dem Wurf am 29. April alter Wert.
    // Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), Zusatzwurf der ersten WM-Paarung je
    // K.-o.-Termin, Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364); anderer
    // Zufallsverlauf ab der ersten WM bzw. dem ersten Gebot.
    // Werbebewertung ohne die Aufstiegsrunde nach deren letztem Termin (0x44A48 über 0x31CD5); anderer Zufallsverlauf ab der vierten
    // Saison, Saisons 1–3 unverändert. Rückschaltprobe: mit der Aufstiegsrunde bis zum Saisonwechsel alter Wert.
    internal const string Mode4Reference =
        "WorldChampion=52,CupWinner=16,GermanChampion=1,EuropeanCupWinner=2|1055343,400000|WorldChampion=54,CupWinner=12,GermanChampion=0,EuropeanCupWinner=1|2643090,400000|WorldChampion=55,CupWinner=9,GermanChampion=12,EuropeanCupWinner=0|2279533,500000|WorldChampion=54,CupWinner=1,GermanChampion=3,EuropeanCupWinner=12|2127259,500000|WorldChampion=63,CupWinner=16,GermanChampion=21,EuropeanCupWinner=12|2208363,500000|R19618";

    /// <summary>Aktiver Manager (wie in den Mehrsaisonproben der): verlängert jeden angebotenen Vertrag.</summary>
    internal static void ActiveSecondManager(GameState game)
    {
        var club = game.Clubs[game.Managers[1].ClubIndex];
        foreach (var p in club.Players.Where(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1))
            Contracts.Negotiate(game, game.Managers[1], p, p.NoticeYears, Contracts.Demand(p) + 100, false, demandFilled: true);
    }
}

/// <summary> ↔ speichern: Spielmodus und Nationalbuch im Spielstand (Schema 3).</summary>
public class GameModeSaveGameTests
{
    [Fact]
    public void WorldOnly_RoundTrip_KeepsModeCoachAndBookings()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(52, home: true));
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes).Game!;
        Assert.Equal(GameMode.WorldOnly, loaded.National.Mode);
        Assert.Equal(game.National.NationalBookings, loaded.National.NationalBookings);
        Assert.Equal(game.National.NationalAccount, loaded.National.NationalBookings.Sum(b => b.Amount));
        Assert.Equal(bytes, SaveGame.Save(loaded));
    }
}
