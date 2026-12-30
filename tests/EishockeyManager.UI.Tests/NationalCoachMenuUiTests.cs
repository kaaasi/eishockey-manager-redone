using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Tests;

/// <summary>Nebenbefunde im Menü des Bundestrainers.</summary>
public class NationalCoachMenuUiTests
{
    private static MenuTile Tile(string name) => MenuTiles.Small.SelectMany(r => r).Single(t => t.Name == name);

    /// <summary>Modus „nur Weltkugel“ auf synthetischer Datenbank (ohne Originaldaten).</summary>
    private static GameState WorldOnly()
    {
        var data = new byte[Formats.ClubDatabase.FileLength];
        for (var i = 0; i < Formats.ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, Formats.ClubDatabase.SquadOffset + i * Formats.ClubDatabase.SquadRecordLength);
            data[Formats.ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.ToggleClubCompetitions();
        var game = NewGame.Create(Formats.ClubDatabase.Parse(data), setup, 22);
        Assert.Equal(GameMode.WorldOnly, game.National.Mode);
        return game;
    }

    /// <summary>
    /// Regressionstest (vorher rot: „Transfer“ und „Training“ blieben während der WM offen). [ORIGINAL] Datei
    /// 0x4509E–0x450A4: Sperrbytes DGROUP 0x518C/0x518D = WM-Stufe 0x7AE. Nach der Ernennung vor dem ersten Termin offen
    /// (`file11_03`), ab dem ersten gespielten Termin gesperrt (`file19_26`: Aufst., Taktik offen, drei gesperrt, ein Fisch);
    /// in der neuen Saison wieder offen.
    /// </summary>
    [Fact]
    public void CoachMenu_TransferTraining_LockedFromFirstWorldCupDate()
    {
        var game = WorldOnly();
        game.Continue(); // Sprung zur WM, Ernennung
        Assert.NotNull(game.National.NationalCoach);
        foreach (var name in new[] { "Aufstellung", "Taktik", "Transfer", "Training" })
            Assert.False(NationalMenu.IsLocked(game, Tile(name)), name);
        Assert.True(NationalMenu.IsLocked(game, Tile("Verträge")));

        game.National.AutoNominate();
        game.Continue(); // erster WM-Termin
        Assert.True(game.National.NationalCoachMenu);
        foreach (var name in new[] { "Aufstellung", "Taktik" })
            Assert.False(NationalMenu.IsLocked(game, Tile(name)), name);
        foreach (var name in new[] { "Verträge", "Transfer", "Training" })
            Assert.True(NationalMenu.IsLocked(game, Tile(name)), name);

        while (game.Seasons.Phase == SeasonPhase.Running)
            game.Continue();
        game.Seasons.StartNextSeason();
        game.Continue();
        Assert.NotNull(game.National.NationalCoach);
        Assert.False(NationalMenu.IsLocked(game, Tile("Transfer")));
        Assert.False(NationalMenu.IsLocked(game, Tile("Training")));
    }

    private sealed class Dummy(ScreenHost host) : Screen(host)
    {
        public override void Update(InputState input, GameActions actions) { }
        public override void Draw(Surface surface, GameView view) { }
    }

    /// <summary>
    /// A293 (Sitzung 5RD2-02): Regressionstest (vorher rot: „Paarungen → WM“ begann immer mit Gruppe 1).
    /// [ORIGINAL] Im Zug des Bundestrainers öffnet die Kachel nach den fünf Gruppenterminen (WM-Stufe 5, Datei 0x44B15–0x44B1C)
    /// „WM-Endrundenspiele“ (DOSBox `file49_7`); „Gruppe“ führt zu „Gruppe 1   5.Spieltag“ (`file49_8`). Davor die Gruppenseite.
    /// Das gilt nur bei Stufe = 5 und nur beim ersten Aufbau eines Zugs (Datei 0x45961 → 0x44FBD umgeht
    /// 0x44A48); sonst die gemerkte Seite (Datei 0x458A2–0x458BB). Bei Stufe 6 also die zuletzt gezeigte Gruppe.
    /// </summary>
    [Fact]
    public void CoachMenu_WorldCupPairings_OpensKnockoutFromStageFive()
    {
        var game = WorldOnly();
        game.Continue();
        game.National.AutoNominate();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        var menu = new Dummy(host);
        var open = MenuEntries.All["WM"];
        while (game.National.WorldCupStage < WorldCupKnockoutScreen.CoachStartStage)
        {
            Assert.IsType<CupPairingsScreen>(open(host, menu));
            game.Continue();
        }
        Assert.True(game.National.NationalCoachMenu);
        var knockout = Assert.IsType<WorldCupKnockoutScreen>(open(host, menu));
        host.Show(knockout);
        var b = WorldCupKnockoutScreen.Button;
        knockout.Update(new InputState { MouseX = b.X + 2, MouseY = b.Y + 2, LeftClick = true }, host.Actions);
        var group = Assert.IsType<CupPairingsScreen>(host.Current);
        Assert.Equal("Gruppe 1   5.Spieltag", group.Title);

        game.Continue(); // Viertelfinale gespielt: Stufe 6, neuer Zug
        Assert.Equal(WorldCupKnockoutScreen.CoachStartStage + 1, game.National.WorldCupStage);
        var remembered = Assert.IsType<CupPairingsScreen>(open(host, menu)); // gemerkt: Gruppe 1 (vorher rot: Endrunde)
        Assert.Equal(0, remembered.Group);
    }

    /// <summary>
    /// Regressionstest (vorher rot: wieder die Endrunde). Stufe 5, erster Aufbau →
    /// Endrunde; „Gruppe“ → „Gruppe 1   5.Spieltag“; Rückkehr ins Hauptmenü (<c>OnMainMenu(isReturn: true)</c>) und die Kachel
    /// erneut → [ORIGINAL] die gemerkte Gruppenseite (Datei 0x45961 → 0x44FBD umgeht 0x44A48, Datei 0x458A2–0x458BB).
    /// Die gemerkte Seite ist Zustand der Oberfläche: Spielstand und Spielzustand bleiben unberührt.
    /// </summary>
    [Fact]
    public void CoachMenu_WorldCupPairings_ReturnInSameTurn_KeepsRememberedGroup()
    {
        var game = WorldOnly();
        game.Continue();
        game.National.AutoNominate();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        var menu = new Dummy(host);
        var open = MenuEntries.All["WM"];
        while (game.National.WorldCupStage < WorldCupKnockoutScreen.CoachStartStage)
            game.Continue();
        game.OnMainMenu(game.Managers[0], isReturn: false);
        var knockout = Assert.IsType<WorldCupKnockoutScreen>(open(host, menu));
        host.Show(knockout);
        var b = WorldCupKnockoutScreen.Button;
        knockout.Update(new InputState { MouseX = b.X + 2, MouseY = b.Y + 2, LeftClick = true }, host.Actions);
        Assert.Equal("Gruppe 1   5.Spieltag", Assert.IsType<CupPairingsScreen>(host.Current).Title);

        game.OnMainMenu(game.Managers[0], isReturn: true);
        var before = SaveGame.Save(game);
        var again = Assert.IsType<CupPairingsScreen>(open(host, menu));
        Assert.Equal("Gruppe 1   5.Spieltag", again.Title);
        Assert.Equal(before, SaveGame.Save(game));
    }

    /// <summary>
    /// Regressionstest für das Rücksetzen der gemerkten WM-Seite beim Saisonwechsel (Mutation M5a –
    /// Zeile in <c>WorldCupPairingsPages.Of</c> auskommentiert – macht ihn rot: die Kachel zeigte in der neuen Saison Gruppe 2).
    /// [ORIGINAL] Datei 0x5649D–0x564BA: Der Saisonwechsel kopiert die Startwerte 0x5128 … 0x512C nach 0x5123 … 0x5127, die Seite
    /// der Kachel „WM“ ist danach wieder Gruppe 1. Ablauf: „nur Weltkugel“, „WM“, „Gruppe 2“, Kachel erneut →
    /// Gruppe 2; Saisonende, <c>StartNextSeason</c>, <c>Continue</c>, Kachel → Gruppe 1.
    /// </summary>
    [Fact]
    public void CoachMenu_WorldCupPairings_SeasonChange_ResetsRememberedGroup()
    {
        var game = WorldOnly();
        game.Continue();
        game.National.AutoNominate();
        var host = new ScreenHost(null!) { Session = new GameSession(game) };
        var menu = new Dummy(host);
        var open = MenuEntries.All["WM"];
        game.OnMainMenu(game.Managers[0], isReturn: false);
        var first = Assert.IsType<CupPairingsScreen>(open(host, menu));
        Assert.Equal(0, first.Group);
        host.Show(first);
        var b = CupPairingsScreen.Buttons[2];
        first.Update(new InputState { MouseX = b.X + 2, MouseY = b.Y + 2, LeftClick = true }, host.Actions);
        Assert.Equal(1, Assert.IsType<CupPairingsScreen>(host.Current).Group);
        game.OnMainMenu(game.Managers[0], isReturn: true);
        Assert.Equal(1, Assert.IsType<CupPairingsScreen>(open(host, menu)).Group);

        for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
        {
            Assert.True(guard < 100, "Saisonende nicht erreicht");
            game.Continue();
        }
        game.Seasons.StartNextSeason();
        game.Continue();
        game.OnMainMenu(game.Managers[0], isReturn: false);
        Assert.True(game.National.WorldCupStage < WorldCupKnockoutScreen.CoachStartStage);
        Assert.Equal(0, Assert.IsType<CupPairingsScreen>(open(host, menu)).Group);
    }

    /// <summary>
    /// Hinweis (Regressionstest, vorher rot: Rechtsklick auf einen Platz leerte ihn, der Bildschirm blieb offen).
    /// [ORIGINAL] Derselbe Code wie beim Verein (Datei 0x40364): Die rechte Taste (DGROUP 0x5A16 = 3) erreicht Blöcke und Plätze
    /// nicht (Datei 0x40886–0x4088D) und verlässt außerhalb der Listenzeilen den Bildschirm (Datei 0x40D6B–0x40D78). Die linke
    /// Taste wählt die Reihe (Datei 0x40890–0x40943) und leert einen belegten Platz (Datei 0x40AA3–0x40D0D); war „automatisch
    /// aufstellen“ an, schaltet sie es ab und meldet „Auto-Aufstellung / ist deaktiviert !“ (Datei 0x40ACF–0x40AF3).
    /// </summary>
    [GameDataFact]
    public void NationalLineup_RightClickOnSlotLeaves_LeftClickClears()
    {
        var (d, game) = NationalLineupScreenTests.StartWorldOnly();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        var slot = LineupSlot.Defender(0, 0);
        var placed = coach.Formation[slot];
        Assert.NotNull(placed);

        d.OpenTile("Aufstellung");
        Assert.IsType<NationalLineupScreen>(d.Host.Current);
        d.Frame();
        NationalLineupScreenTests.ClickSlot(d, slot, right: true);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
        Assert.Same(placed, coach.Formation[slot]);
        Assert.True(coach.AutoLineupEnabled);

        d.OpenTile("Aufstellung");
        var screen = Assert.IsType<NationalLineupScreen>(d.Host.Current);
        d.Frame();
        NationalLineupScreenTests.ClickSlot(d, slot);
        Assert.IsType<NationalLineupScreen>(d.Host.Current);
        Assert.Null(coach.Formation[slot]);
        Assert.False(coach.IsDressed(placed));
        Assert.Equal(0, screen.SelectedLine);
        Assert.False(coach.AutoLineupEnabled);
        Assert.Equal(["Auto-Aufstellung", "ist deaktiviert !"], screen.Message.Lines);
        d.Frames(100);

        var box = LineupScreen.BlockBox(1);
        d.RightClick(box.X + 1, box.Y + 1); // Block ohne Platz: ebenfalls zurück
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>
    /// Regressionstest gegen die Mutation „Bedingung nie wahr“. [ORIGINAL] Datei 0x40ACF–0x40AF3
    /// schaltet „automatisch aufstellen“ ab, Datei 0x40B37–0x40B5D: ein Gesperrter mit Restdauer (+0x0D ≠ 0,
    /// +0x09 &amp; 3 ≠ 0) bleibt auf dem Platz, Meldung „Spieler ist“ / „noch gesperrt !“ (DGROUP 0x1255/0x1251). Einen Verletzten
    /// (Status 2) überspringt der Aufbau (Datei 0x403FA–0x4041F): Sein Platz ist leer, der Klick ändert nichts (Datei 0x40AC4).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void NationalLineup_LeftClickOnInjuredOrSuspended_Stays_MessageOnlyForSuspended(bool suspended)
    {
        var (d, game) = NationalLineupScreenTests.StartWorldOnly();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        var slot = LineupSlot.Defender(0, 0);
        var placed = coach.Formation[slot]!;
        if (suspended)
            placed.SetSuspendedGames(1);
        else
            placed.SetInjuredGames(2);

        d.OpenTile("Aufstellung");
        var screen = Assert.IsType<NationalLineupScreen>(d.Host.Current);
        d.Frame();
        NationalLineupScreenTests.ClickSlot(d, slot);
        Assert.IsType<NationalLineupScreen>(d.Host.Current);
        Assert.Same(placed, coach.Formation[slot]);
        Assert.Equal(suspended, coach.IsDressed(placed)); // [ORIGINAL] die Verletzung löscht +0x0A (Datei 0x5C50)
        Assert.Equal(!suspended, coach.AutoLineupEnabled);
        Assert.Equal(suspended ? ["Spieler ist", "noch gesperrt !"] : [], screen.Message.Lines);
    }
}
