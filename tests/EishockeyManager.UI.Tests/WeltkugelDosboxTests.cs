using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Statistics;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Befunde aus den DOSBox-Aufnahmen „nur Weltkugel“ (`docs/dosbox-befunde.md`). Die
/// Bildnamen beziehen sich auf den Ordner `dosbox/nur-weltkugel/` im Referenz-Repo.
/// </summary>
public class WeltkugelDosboxTests
{
    private static readonly MenuTile HighscoreTile = MenuTiles.Small[0][5];

    /// <summary>Spiel auf synthetischer Datenbank (ohne Originaldaten) im Modus 1, 2 oder 4.</summary>
    private static GameState Synthetic(GameMode mode, int seed = 3)
    {
        var data = new byte[Formats.ClubDatabase.FileLength];
        for (var i = 0; i < Formats.ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, Formats.ClubDatabase.SquadOffset + i * Formats.ClubDatabase.SquadRecordLength);
            data[Formats.ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        if (mode == GameMode.WorldOnly)
            setup.ToggleClubCompetitions();
        if (mode == GameMode.ClubOnly)
            setup.ToggleEuropeAndWorldCup();
        // Die Saat ist so gewählt, dass der Manager im Modus 4 in vier Saisons Bundestrainer wird (Vorbedingung
        // „Verein 2, stark“ nach dem Starttausch; Probe MultiSeason_ActiveCoach_FirstFriendlySetsEnergy).
        // Sie hängt an der Folge der Ziehungen aus dem gemeinsamen
        // Zufallsstrom (Lader beim Spielstart Datei 0x439BB, Pool Datei 0x29896, Starttendenz Datei 0x42E6B,
        // Tageslauf 0x07169 Datei 0x07402–0x07AEF, Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE,
        // Platzwahl Datei 0x29C91, Startwerte Datei 0x29DA4, Markt Datei 0x43A83, Pokalauslosungen Datei 0x298B1 und
        // 0x43A8C sowie Pokalspiele); ändert sich eine davon, ist die Saat neu zu suchen.
        // Saat 3 statt 28 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; bei 28 wird der Manager nicht in vier Saisons Bundestrainer, unter 1–40 erfüllen 3, 5, 7, 8 … die
        // Vorbedingung.
        var game = NewGame.Create(Formats.ClubDatabase.Parse(data), setup, seed);
        Assert.Equal(mode, game.National.Mode);
        // Vorbedingung „Verein 2, stark“ wie NationalCoachMode4MenuTests
        // (0x98F8: Managerverein spielt sonst mit den Werten seiner Spieler).
        ManagedSquads.PlayAtDatabaseStrength(game);
        return game;
    }

    /// <summary>
    /// DOSBox <c>07_kachelreihe_manager_highscore_offen.png</c>: Im Modus „nur Weltkugel“ ist „Highscore“ in der Reihe Manager
    /// des Bundestrainers schon vor der Ernennung offen, die übrigen fünf Kacheln gesperrt. [ORIGINAL] Datei 0x45020–0x4504A:
    /// Der Platz wird beim Aufbau mit „DGROUP 0x256 = 0 oder (Manager 5 und Modus 4)“ überschrieben, die Ernennung (0xD0BA)
    /// wird nicht abgefragt. Modus 1 hat immer die Bestenliste 30000, also bleibt die Kachel auch nach der Ernennung offen.
    /// Vorher sperrte das Remake die ganze Reihe (Sperrtabelle DGROUP 0x5159 + 42 ohne die Überschreibung).
    /// </summary>
    [Fact]
    public void Mode1_CoachMenu_HighscoreOpen_BeforeAndAfterAppointment()
    {
        var game = Synthetic(GameMode.WorldOnly);
        Assert.True(game.National.NationalCoachMenu);
        Assert.Null(game.National.NationalCoach);
        Assert.Equal("Highscore", HighscoreTile.Name);
        Assert.False(NationalMenu.IsLocked(game, HighscoreTile));
        foreach (var tile in MenuTiles.Small[0].Take(5))
            Assert.True(NationalMenu.IsLocked(game, tile), tile.Name);

        game.Continue(); // „und tschüß…“: Sprung zum ersten WM-Termin, Ernennung
        Assert.NotNull(game.National.NationalCoach);
        Assert.True(game.National.NationalCoachMenu);
        Assert.False(NationalMenu.IsLocked(game, HighscoreTile));
        foreach (var tile in MenuTiles.Small[0].Take(5))
            Assert.True(NationalMenu.IsLocked(game, tile), tile.Name);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x4502C: Im Modus 4 sperrt das Original „Highscore“ im Zug des Bundestrainers ausdrücklich, auch wenn die
    /// Spielvorbereitung eine Bestenliste hat (Video <c>eisbaeren_f24_00049</c>). Unverändert.
    /// </summary>
    [Fact]
    public void Mode4_CoachHighscore_StaysLocked()
    {
        var game = Synthetic(GameMode.Full);
        Assert.False(NationalMenu.CoachHighscoreLocked(Synthetic(GameMode.WorldOnly)));
        Assert.True(NationalMenu.CoachHighscoreLocked(game));
    }

    /// <summary>
    /// DOSBox <c>07</c> → <c>19_highscore.png</c>: Die Kachel öffnet im Menü des Bundestrainers die Bestenliste (Schlüssel 30000)
    /// mit „Joerg – DEUTSCHLAND“. Öffnen ändert den Spielzustand nicht.
    /// </summary>
    [GameDataFact]
    public void Mode1_CoachMenu_HighscoreTile_OpensList()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        d.Click(20, 60);
        var cell = SetupScreen.HeadCell(3);
        d.Click(cell.X + 5, cell.Y + 5);
        d.Type("LetsShow");
        d.Press(Key.Enter);
        d.ChooseClub(2);
        d.Click(SetupScreen.ModeFlag.X + 5, SetupScreen.ModeFlag.Y + 5);
        d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);
        var game = d.Host.View.Game;
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        Assert.True(game.National.NationalCoachMenu);
        Assert.Equal(HighscoreRules.WorldOnlyKey, HighscoreRules.Key(game.Setup));

        var before = StateFingerprint.Of(game);
        d.OpenTile("Highscore");
        Assert.IsType<HighscoreScreen>(d.Host.Current);
        Assert.Equal(before, StateFingerprint.Of(game));
        var entry = HighscoreRules.Entry(game, 0, 0);
        Assert.Equal("LetsShow", entry.Name);
        Assert.Equal(game.Clubs[NationalTeams.Germany].Name, entry.Club);
        Assert.Equal(1, entry.Score);
    }

    /// <summary>
    /// DOSBox <c>24_paarungen_wm_endrunde_vor_den_spielen.png</c>: „WM-Endrundenspiele“ vor den Spielen zeigt
    /// „Die Paarungen stehen noch nicht fest...“ und den Knopf „Gruppe“. [ORIGINAL] Datei 0x3337B–0x333C8: Wettbewerb 3 und
    /// WM-Stufe DGROUP 0x7AE &lt; 5 → Text DGROUP 0x1E58 (Zeiger 0x924) mit Schrift 0xC143 (Flow), zentriert 0 … 319, Grundlinie
    /// Rahmenoberkante + 0x10 + 0x12, Farbe 30, Schatten 0; Rahmen ohne Zeilen (n = 0 → 5 Teile ab y = 70, wie im Bild).
    /// Vorher blieb das Fenster leer.
    /// </summary>
    [GameDataFact]
    public void WorldCupKnockout_BeforeKnockout_ShowsNotYetKnown()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        Assert.Empty(game.Cups.WorldCup!.KnockoutPairings(0));
        var state = StateFingerprint.Of(game);
        d.Host.Show(new WorldCupKnockoutScreen(d.Host, d.Host.Current!));
        d.Move(0, 0);
        d.Frame();
        Assert.Equal(state, StateFingerprint.Of(game));

        var (parts, y) = WorldCupKnockoutScreen.FrameFor(0, 0, live: false);
        Assert.Equal((5, 70), (parts, y));
        var before = d.Surface.Pixels.ToArray();
        CompetitionWidgets.Centered(d.Surface, d.Host.Assets.Flow, 0, 319, y + 34, WorldCupKnockoutScreen.NotYetKnown,
            Colors.TileBackground, Colors.Black);
        CompetitionWidgets.Centered(d.Surface, d.Host.Assets.Mini, 160, 160, 221, "Gruppe", Colors.White, null);
        Assert.Equal(before, d.Surface.Pixels);

        // Knopf „Gruppe“ führt zur Gruppenansicht
        d.Click(WorldCupKnockoutScreen.Button.X + 5, WorldCupKnockoutScreen.Button.Y + 5);
        Assert.IsType<WorldCupScreen>(d.Host.Current);
    }

    /// <summary>
    /// DOSBox <c>32_wm_vorbereitung_gegner_usa.png</c>, <c>33_…_kanada.png</c>, <c>34_…_schweden.png</c>: Kosten eines
    /// Heimspiels (Vorgabe „Heim“, Bild 31) 100.000, 120.000 und 110.000 DM. DOSBox <c>39</c>/<c>40</c>: Freundschaftsspiele
    /// lassen keine Zeit vergehen (Datum bleibt der 14. April) und werden vom Nationalkonto bezahlt. Schon vorher richtig;
    /// Regressionstest.
    /// </summary>
    [GameDataFact]
    public void Friendlies_CostsAndNoTimeAdvance_AsInDosbox()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        d.Click(20, 60);
        var cell = SetupScreen.HeadCell(3);
        d.Click(cell.X + 5, cell.Y + 5);
        d.Type("LetsShow");
        d.Press(Key.Enter);
        d.ChooseClub(2);
        d.Click(SetupScreen.ModeFlag.X + 5, SetupScreen.ModeFlag.Y + 5);
        d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);
        // „Los jetzt!“ springt schon zum ersten WM-Termin (Ernennung)
        var game = d.Host.View.Game;
        Assert.NotNull(game.National.NationalCoach);
        game.National.AutoNominate();

        int Nation(string name) => game.Clubs.Single(c => c.Index >= NationalTeams.First && c.Index <= NationalTeams.Last
            && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)).Index;
        Assert.Equal(100_000, NationalCoach.FriendlyCost(Nation("USA"), home: true));
        Assert.Equal(120_000, NationalCoach.FriendlyCost(Nation("Kanada"), home: true));
        Assert.Equal(110_000, NationalCoach.FriendlyCost(Nation("Schweden"), home: true));

        d.OpenTile("Training");
        var screen = Assert.IsType<FriendliesScreen>(d.Host.Current);
        Assert.True(screen.Home);
        var day = game.CurrentDay;
        var played = game.Cups.PlayedMatchDays;
        var account = game.National.NationalAccount;
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(Nation("Schweden"), home: true));
        Assert.Equal(day, game.CurrentDay);
        Assert.Equal(played, game.Cups.PlayedMatchDays);
        Assert.Equal(account - 110_000, game.National.NationalAccount);
    }

    /// <summary>
    /// DOSBox <c>25</c> → <c>45</c>: Vor den Freundschaftsspielen Energie 56–79, nach drei Spielen bei allen 46.
    /// [ORIGINAL] Datei 0x3BB51 (<c>mov byte [bx+0x5DD6],0x46</c>, Schleife über 29 Plätze ab 0x3BB22): Das Öffnen von
    /// „WM Vorbereitung“ setzt die Energie aller belegten Kaderplätze auf 70. [APPROX]
    /// Das Remake setzt sie beim ersten Freundschaftsspiel der Saison, weil Bildschirme beim
    /// Öffnen nichts ändern. A184: Das Byte 0x5DD6 − 0x5DC3 = +0x13 ist die Belastung,
    /// keine Energie; die Spalte E zeigt Belastung · 10 / 15 (Datei 0x4235E), also 70 → 46 – kein Abzug je Spiel.
    /// </summary>
    [Fact]
    public void FirstFriendly_SetsSquadEnergyTo70()
    {
        var game = Synthetic(GameMode.WorldOnly);
        game.Continue(); // Ernennung
        var coach = game.National.NationalCoach!;
        game.National.AutoNominate();
        Assert.NotEmpty(coach.Squad);
        var outsider = game.National.NationalCandidates().Select(c => c.Player).First(p => !coach.Contains(p));
        var i = 0;
        foreach (var m in coach.Squad)
            m.Player.SetEnergy(50 + i++ % 30);
        outsider.SetEnergy(55);
        var opponent = NationalTeams.First == coach.Nation ? NationalTeams.First + 1 : NationalTeams.First;
        game.National.NationalAccount = 10_000_000;

        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(opponent, home: false));
        Assert.All(coach.Squad, m => Assert.Equal(NationalCoach.FriendlyEnergy, m.Player.Strain));
        Assert.All(coach.Squad, m => Assert.Equal(46, TrainingRules.ExhaustionDisplay(m.Player))); // DOSBox: Spalte E 46
        Assert.Equal(55, outsider.Energy);

        // A551: [ORIGINAL] Nach jedem Spiel zeichnet „WM Vorbereitung“ neu (Datei 0x3C291 → 0x3B929) und setzt
        // die Belastung wieder auf 70 (0x3BB51) – auch nach dem zweiten Spiel (DOSBox 25 → 45: nach drei Spielen alle 46; FILE19
        // alle +0x13 = 70). Bis dahin prüfte der Test „ein zweites Spiel setzt nicht erneut“ (Energie 40 bliebe); Rückschaltprobe:
        // alter Code → 40 → rot.
        coach.Squad[0].Player.SetEnergy(40);
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(opponent, home: false));
        Assert.Equal(150 - NationalCoach.FriendlyEnergy, coach.Squad[0].Player.Energy);
    }

    /// <summary>Abgelehntes erstes Freundschaftsspiel (kein Geld) setzt keine Energie.</summary>
    [Fact]
    public void RejectedFriendly_KeepsEnergy()
    {
        var game = Synthetic(GameMode.WorldOnly);
        game.Continue();
        var coach = game.National.NationalCoach!;
        game.National.AutoNominate();
        foreach (var m in coach.Squad)
            m.Player.SetEnergy(51);
        game.National.NationalAccount = 0;
        var opponent = NationalTeams.First == coach.Nation ? NationalTeams.First + 1 : NationalTeams.First;
        Assert.Equal(FriendlyResult.NotEnoughMoney, game.National.PlayFriendly(opponent, home: false));
        Assert.All(coach.Squad, m => Assert.Equal(51, m.Player.Energy));
    }

    /// <summary>
    /// Öffnen von „WM Vorbereitung“ bleibt zustandsrein (Architekturregel), obwohl das Original dabei die Energie setzt
    /// (0x3BB51); erst das erste Spiel setzt sie.
    /// </summary>
    [GameDataFact]
    public void OpeningFriendlies_KeepsState_FirstFriendlySetsEnergy()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new TitleScreen(d.Host));
        d.Frame();
        d.Click(160, 120);
        d.Click(20, 60);
        var cell = SetupScreen.HeadCell(3);
        d.Click(cell.X + 5, cell.Y + 5);
        d.Type("LetsShow");
        d.Press(Key.Enter);
        d.ChooseClub(2);
        d.Click(SetupScreen.ModeFlag.X + 5, SetupScreen.ModeFlag.Y + 5);
        d.Click(SetupScreen.StartButton.X + 10, SetupScreen.StartButton.Y + 10);
        // „Los jetzt!“ springt schon zum ersten WM-Termin (Ernennung)
        var game = d.Host.View.Game;
        game.National.AutoNominate();
        foreach (var m in game.National.NationalCoach!.Squad)
            m.Player.SetEnergy(60);
        var before = StateFingerprint.Of(game);
        d.Host.Show(new FriendliesScreen(d.Host, d.Host.Current!));
        d.Move(0, 0);
        d.Frame();
        Assert.Null(StateFingerprint.FirstDifference(before, StateFingerprint.Of(game)));

        var opponent = NationalTeams.First == game.National.NationalCoach.Nation ? NationalTeams.First + 1 : NationalTeams.First;
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(opponent, home: false));
        Assert.All(game.National.NationalCoach.Squad, m => Assert.Equal(NationalCoach.FriendlyEnergy, m.Player.Strain));
    }

    /// <summary>
    /// Mehrsaisonprobe (Abnahme der Spur): vier Saisonwechsel im Modus 2 und 4 (passiver Manager) und im Modus 1; die
    /// Kachelsperren der Reihe Manager und der WM-Kacheln bleiben in jeder Saison wie im Original.
    /// </summary>
    [Theory]
    [InlineData(GameMode.WorldOnly)]
    [InlineData(GameMode.ClubOnly)]
    [InlineData(GameMode.Full)]
    public void MultiSeason_LocksStable(GameMode mode)
    {
        var game = Synthetic(mode);
        var first = game.Season;
        for (var guard = 0; game.Season < first + 4; guard++)
        {
            Assert.True(guard < 20000, "Saisonwechsel nicht erreicht");
            foreach (var m in game.Managers)
                m.SetMoney(Math.Max(m.Money, 10_000_000));
            if (game.National.NationalCoachMenu)
                Assert.Equal(mode == GameMode.Full, NationalMenu.IsLocked(game, HighscoreTile));
            else
                Assert.Equal(TileLocks.IsLocked(game, HighscoreTile), NationalMenu.IsLocked(game, HighscoreTile));
            if (mode == GameMode.ClubOnly)
                Assert.All(NationalMenu.WorldTiles, name =>
                    Assert.True(NationalMenu.IsLocked(game, MenuTiles.Small.SelectMany(t => t).Single(t => t.Name == name))));
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                game.Seasons.StartNextSeason();
            else
                game.Continue();
        }
        Assert.Equal(first + 4, game.Season);
        if (mode == GameMode.WorldOnly)
            Assert.True(game.National.NationalCoachMenu);
    }

    /// <summary>
    /// Mehrsaisonprobe mit aktivem Bundestrainer: vier Saisonwechsel im Modus 1, 2 und 4; in jeder Saison mit
    /// Bundestrainer setzt das erste Freundschaftsspiel die Energie des Kaders auf 70, Modus 2 hat nie einen.
    /// </summary>
    [Theory]
    [InlineData(GameMode.WorldOnly)]
    [InlineData(GameMode.ClubOnly)]
    [InlineData(GameMode.Full)]
    public void MultiSeason_ActiveCoach_FirstFriendlySetsEnergy(GameMode mode)
    {
        // Modus 4 mit Saat 2: bei 3 wird der Manager in keiner Saison Bundestrainer (alle Zugstellen aus den Original-Strömen).
        // Modus 4 mit Saat 4 statt 2 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; bei 1–3 wird der Manager in
        // keiner Saison Bundestrainer, 4 und 5 erfüllen die Vorbedingung.
        var game = Synthetic(mode, mode == GameMode.Full ? 4 : 3);
        var first = game.Season;
        var seasonsWithFriendly = new HashSet<int>();
        for (var guard = 0; game.Season < first + 4; guard++)
        {
            Assert.True(guard < 20000, "Saisonwechsel nicht erreicht");
            foreach (var m in game.Managers)
                m.SetMoney(Math.Max(m.Money, 10_000_000));
            if (game.National.NationalCoach is { } coach && coach.Friendlies.Count == 0 && !seasonsWithFriendly.Contains(game.Season))
            {
                game.National.AutoNominate();
                Assert.NotEmpty(coach.Squad);
                foreach (var m in coach.Squad)
                    m.Player.SetEnergy(55);
                var opponent = NationalTeams.First == coach.Nation ? NationalTeams.First + 1 : NationalTeams.First;
                Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(opponent, home: false));
                Assert.All(coach.Squad, m => Assert.Equal(NationalCoach.FriendlyEnergy, m.Player.Strain));
                seasonsWithFriendly.Add(game.Season);
            }
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                game.Seasons.StartNextSeason();
            else
                game.Continue();
        }
        Assert.Equal(first + 4, game.Season);
        // Modus 1: jede Saison Bundestrainer; Modus 4: nur in Saisons mit Ernennung am 13. April (Managerwert,
        // CupsNationalMode.cs) – wie viele, hängt an den Spielergebnissen (zwei, eine von vier), geprüft wird mindestens eine und nicht jede; Modus 2: nie.
        if (mode == GameMode.Full)
            Assert.InRange(seasonsWithFriendly.Count, 1, 3);
        else
            Assert.Equal(mode == GameMode.WorldOnly ? 4 : 0, seasonsWithFriendly.Count);
    }
}
