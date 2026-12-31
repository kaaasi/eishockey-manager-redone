using EishockeyManager.Core;
using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Aufstellung und Taktik im Halt eines Live-Spiels, alte Reihe eines Verletzten im Nationalteam, dritter Verteidiger und Neuzählung der Feldspieler
/// außerhalb des Spiels. Beleg: Nachbildung <c>tools/reverse-engineering/abweichungen/r36_aufstellung_reste.py</c>.
/// </summary>
public sealed class AufstellungResteTests
{
    private static readonly int[] ManagedClubs = [2, 5, 14];

    private static GameState NewGame(bool rows)
    {
        var setup = new GameSetup();
        foreach (var club in ManagedClubs)
            setup.Managers.Add(new ManagerSetup { Name = $"M{club}", Head = 0, ClubIndex = club });
        var game = Core.NewGame.Create(TestGames.CreateDatabase(), setup, 1);
        if (!rows)
            foreach (var club in ManagedClubs.Skip(1))
                game.Clubs[club].SetWatchMode(0);
        return game;
    }

    /// <summary>Halt an einem Ligaspieltag, Minute 3 gerechnet, mit einem Managerverein mit bzw. ohne eigene Reihe.</summary>
    private static (GameSession Session, LiveRun Run, LiveTeam Team, Club Club) Halt(bool row)
    {
        var session = new GameSession(NewGame(row));
        for (var day = 0; day < 60; day++)
        {
            var run = session.StartLive();
            while (!run.Completed)
            {
                foreach (var match in run.Day!.Matches)
                    foreach (var (team, club) in new[] { (match.HomeTeam, match.Home), (match.AwayTeam, match.Away) })
                        if (match.Stepped && run.Day.LiveDisplay && team is { Managed: true } && (match.Row is not null) == row)
                        {
                            for (var minute = 0; minute < 3; minute++)
                                Assert.True(run.Step());
                            return (session, run, team, club);
                        }
                run.Release();
            }
        }
        throw new InvalidOperationException("Kein passender Halt in 60 Tagen.");
    }

    private static void Finish(LiveRun run)
    {
        while (!run.Completed)
            run.Release();
        Assert.False(run.Aborted);
    }

    /// <summary>
    /// [ORIGINAL] 0x48E62 schreibt beim Verlassen des Taktikbildschirms Vereinsfeld 0x26 = Grundwert + Zuschlag „Unentschieden“ in jedem Modus (Datei
    /// 0x4902B–0x4903E), auch ohne Änderung; die Angriffsbits 0x2C nicht. Ohne Reihe gilt der Einsatz bis zum Spielende, mit Reihe bis zum Nachführen
    /// in der nächsten geraden Minute (0x939A, außer „MANUELL“). Vorher blieb der Einsatz des laufenden Spiels stehen.
    /// </summary>
    [Theory]
    [InlineData(false, TacticMode.Auto)]
    [InlineData(false, TacticMode.Semi)]
    [InlineData(false, TacticMode.Manual)]
    [InlineData(true, TacticMode.Auto)]
    [InlineData(true, TacticMode.Semi)]
    [InlineData(true, TacticMode.Manual)]
    public void TaktikImHalt_EinsatzSofort_AngriffNicht(bool row, TacticMode mode)
    {
        var (session, run, team, club) = Halt(row);
        team.Effort = 11;
        var attack = team.AttackLevel;
        Assert.False(run.BeginIntervention(team, club));
        var actions = session.Actions;
        actions.Squads.SetEffortMode(false, TacticMode.Semi);
        actions.Squads.SetAttackMode(false, TacticMode.Semi);
        // „SEMI“ beginnt mit den Werten der Automatik (Datei 0x48CA2–0x48D15).
        Assert.NotEqual(0, club.Tactics.Effort(0, ScoreSituation.Base));
        actions.Squads.StepEffort(false, 0, ScoreSituation.Base, 33 - club.Tactics.Effort(0, ScoreSituation.Base));
        actions.Squads.StepEffort(false, 0, ScoreSituation.Tied, 9 - club.Tactics.Effort(0, ScoreSituation.Tied));
        foreach (var situation in Enum.GetValues<ScoreSituation>())
            actions.Squads.StepAttack(false, 0, situation, -club.Tactics.Attack(0, situation));
        actions.Squads.StepAttack(false, 0, ScoreSituation.Base, attack == 7 ? 6 : 7);
        actions.Squads.SetEffortMode(false, mode);
        actions.Squads.SetAttackMode(false, mode);
        var expected = mode == TacticMode.Auto
            ? club.Tactics.ShownEffort(0, ScoreSituation.Base) + club.Tactics.ShownEffort(0, ScoreSituation.Tied)
            : 42;

        Assert.Equal((team, club), run.Intervention);
        actions.Matches.LeaveScreen(team, club, InterventionMode.Tactics);

        Assert.Equal(expected, team.Effort);
        Assert.Equal(attack, team.AttackLevel);
        Assert.True(run.EndIntervention());
        if (!row || mode == TacticMode.Manual)
        {
            Finish(run);
            Assert.Equal(expected, team.Effort);
            Assert.Equal(attack, team.AttackLevel);
            Assert.Equal((expected, attack), (club.Tactics.MatchEffort, club.Tactics.MatchAttack));
            return;
        }
        Assert.True(run.Step()); // Minute 4: 0x939A
        if (mode == TacticMode.Semi)
            Assert.NotEqual(attack, team.AttackLevel);
        Finish(run);
    }

    /// <summary>
    /// [ORIGINAL] Jedes Verlassen der Aufstellung ruft 0x952C (Datei 0x41513–0x4151A), auch nach einem Klick auf Kopf oder Logo: Die Vereinsfelder
    /// 0x18–0x1D kommen aus den Kaderplätzen des laufenden Spiels, ein Bestrafter (+0x0A = 0) zählt nicht. Vorher rechnete das Verlassen ihn mit.
    /// </summary>
    [Fact]
    public void AufstellungImHalt_VereinsfelderOhneBestraften()
    {
        var (session, run, team, club) = Halt(row: true);
        var boxed = team.Squad!.Players.First(p => p is { Dressed: true, Goalie: false, Position: 2 });
        var place = team.Box.Count;
        Assert.InRange(place, 0, 1);
        team.Box.Add(place, 2);
        team.Box.Occupants[place] = boxed;
        boxed.Dressed = false;
        var all = MatchEngine.ClubLineupTeamValues(club);

        Assert.False(run.BeginIntervention(team, club));
        session.Actions.Matches.LeaveScreen(team, club, InterventionMode.Lineup);

        var (defense, attack, _) = MatchEngine.ManagedTeamValues(team.Squad);
        Assert.True(defense.Condition < all.Defense.Condition);
        Assert.Equal((defense, attack), MatchEngine.ClubFieldValues(club));
        Assert.True(run.EndIntervention());
        Assert.False(boxed.Dressed);
        Finish(run);
    }

    /// <summary>
    /// [ORIGINAL] Ein ersetzter Verletzter des Nationalteams behält seine Reihe +0x15: Das Aufstellen schreibt nur den Ersatz (Datei 0x41533). Nach der
    /// Heilung setzt ihn der Rechtsklick als Ersatz mit +0x15 = 0 ein (Datei 0x41208–0x41210). Vorher war die Reihe sofort 0.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nationalteam_ErsetzterVerletzterBehaeltReihe(bool inMatch)
    {
        var game = GameModeTests.Create(7, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        coach.SetAutoLineup(false);
        var slot = LineupSlot.Forward(1, 0);
        var injured = coach.Formation[slot]!;
        var substitute = coach.Rows.First(p => p.Role == PlayerRole.Forward && coach.IsDressed(p) && !coach.Formation.Contains(p));
        injured.SetInjuredGames(4);
        int? line = 1;

        Assert.Equal(LineupResult.Assigned, inMatch
            ? coach.ClickPlayerInMatch(substitute, ref line, right: false)
            : coach.ClickPlayer(substitute, ref line, right: false));

        Assert.Same(substitute, coach.Formation[slot]);
        Assert.False(coach.Formation.Contains(injured));
        Assert.Equal((0x82, 0x82), (coach.SlotLine(injured), coach.SlotLine(substitute)));
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        var index = coach.Rows.ToList().IndexOf(injured);
        var again = loaded.Game!.National.NationalCoach!;
        Assert.Equal(0x82, again.SlotLine(again.Rows[index]));

        injured.SetInjuredGames(0);
        Assert.Equal(LineupResult.Dressed, coach.Dress(injured));
        Assert.Equal(0, coach.SlotLine(injured));
    }

    /// <summary>
    /// [ORIGINAL] Auch die Neuaufstellung lässt +0x15 des Verletzten stehen (0x426BC schreibt nur Ausgewählte, wie beim Verein); Ersatz hat 0.
    /// </summary>
    [Fact]
    public void Nationalteam_NeuaufstellungLaesstReiheDesVerletzten()
    {
        var game = GameModeTests.Create(7, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        var injured = coach.Formation[LineupSlot.Defender(2, 0)]!;
        injured.SetInjuredGames(4);

        coach.AutoFormation();

        Assert.False(coach.Formation.Contains(injured));
        Assert.Equal(3, coach.SlotLine(injured));
        Assert.All(coach.Rows.Where(p => coach.StatusOf(p) == PlayerStatus.Reserve), p => Assert.Equal(0, coach.SlotLine(p)));
    }

    /// <summary>
    /// Export und Import führen +0x15 im Satz 5: Ein ersetzter Verletzter schreibt seine alte Reihe. FILE18 im Modus „nur Weltkugel“.
    /// </summary>
    [GameDataFact]
    public void Nationalteam_ExportTraegtReiheDesVerletzten()
    {
        var game = Import("FILE18.HOK");
        var coach = game.National.NationalCoach!;
        coach.SetAutoLineup(false);
        var slot = LineupSlot.Forward(1, 0);
        var injured = coach.Formation[slot]!;
        var substitute = coach.Rows.First(p => p.Role == PlayerRole.Forward && coach.IsDressed(p) && !coach.Formation.Contains(p));
        injured.SetInjuredGames(4);
        coach.DropInjuredFromDressed();
        int? line = 1;
        Assert.Equal(LineupResult.Assigned, coach.ClickPlayer(substitute, ref line, right: false));

        var exported = OriginalExport.Export(game, OriginalExportTests.RawDatabase());

        var pool = game.Transfers.PoolIndices();
        var squad = OriginalSaveGame.Read(exported).Block("5DC3").AsSpan(OriginalImport.NationalRecord * 0x618, 0x618).ToArray();
        byte[] Slot(Player p) => Enumerable.Range(0, NationalCoach.MaxSquad).Select(k => squad.AsSpan(k * 0x34, 0x34).ToArray()).Single(s => s[0x0F] == pool[p]);
        Assert.Equal((0x82, 0), (Slot(injured)[0x15], Slot(injured)[0x0A]));
        Assert.Equal((0x82, 1), (Slot(substitute)[0x15], Slot(substitute)[0x0A]));
        var again = GameState.ImportOriginal(OriginalSaveGame.Read(exported), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 1);
        var twin = again.National.NationalCoach!;
        Assert.Equal(coach.Rows.Select(coach.SlotLine), twin.Rows.Select(twin.SlotLine));
    }

    /// <summary>
    /// [ORIGINAL] FILE73, Manager 1: Nimmt man einen der beiden gezeichneten Verteidiger der Reihe 3 heraus, bleibt die Zelle bis zum Verlassen leer;
    /// beim nächsten Aufbau (Datei 0x40478–0x404D7) steht der dritte (T.STERFLING) in der freien Zelle, die Reihe in Kaderfolge. Seine Reihe +0x15 und
    /// die Teamwerte ändert das nicht. Vorher blieb die Zelle leer, obwohl er spielte.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void DritterVerteidiger_RuecktBeimVerlassenInDieFreieZelle(int index)
    {
        var game = Import("FILE73.HOK");
        var club = game.Clubs[game.Managers[1].ClubIndex];
        var third = club.Players.Single(p => p.Name == "T.STERFLING");
        var grid = LineupGrid.Build(club.Lineup);
        var taken = LineupSlot.Defender(2, index);
        var other = club.Lineup[LineupSlot.Defender(2, 1 - index)]!;
        game.OnLineupLeft(club);
        Assert.False(club.Lineup.Contains(third)); // ohne freie Zelle bleibt alles stehen

        club.ClearLineupSlot(taken, grid);
        Assert.Null(grid.PlayerAt(club.Lineup, taken));
        var values = MatchEngine.ClubLineupTeamValues(club);
        game.OnLineupLeft(club);

        Assert.Equal([other, third], [club.Lineup[LineupSlot.Defender(2, 0)], club.Lineup[LineupSlot.Defender(2, 1)]]);
        Assert.Equal(3, club.SlotLine(third));
        Assert.True(club.IsDressed(third));
        Assert.Equal(values, MatchEngine.ClubLineupTeamValues(club));
    }

    /// <summary>
    /// [ORIGINAL] 0x952C zählt die Feldspieler auch außerhalb des Spiels neu (Datei 0x9567 → 0x38A36). In den Originalständen, vor deren Sichern 0x952C
    /// zuletzt lief, steht dieselbe Rechnung schon in den Vereinsfeldern 0x32, 0x2E und 0x2C Bit 3.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE01.HOK")]
    [InlineData("FILE24.HOK")]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE52.HOK")]
    [InlineData("FILE73.HOK")]
    [InlineData("FILE84.HOK")]
    public void Neuzaehlung_AusserhalbDesSpiels_WieImStand(string file)
    {
        var game = Import(file);
        var seen = 0;
        foreach (var club in game.Managers.Select(m => game.Clubs[m.ClubIndex]))
        {
            var before = (club.Tactics.MatchSkaters, club.Tactics.MatchDefenseLine, club.Tactics.GoaliePulledAtEnd);
            club.Tactics.RecordRecount(club.Tactics.MatchDefenseLine, 0, !before.GoaliePulledAtEnd);
            MatchEngine.WriteClubLineupValues(club);
            Assert.Equal(before, (club.Tactics.MatchSkaters, club.Tactics.MatchDefenseLine, club.Tactics.GoaliePulledAtEnd));
            seen++;
        }
        Assert.True(seen > 0);
    }

    /// <summary>
    /// [ORIGINAL] Endet ein Spiel mit herausgenommenem Torhüter (0x2C Bit 3), löscht die Neuzählung das Bit vor den nächsten Spielen (Datei 0x54FBF vor
    /// 0x855D): Der Managerverein beginnt mit seiner Abwehrreihe, nicht mit Reihe 3. Vorher stellte das Bit ihn auf Reihe 3 um.
    /// </summary>
    [Fact]
    public void TorhueterDraussen_StelltDieAbwehrreiheNichtUm()
    {
        var game = NewGame(rows: true);
        var club = game.Clubs[ManagedClubs[0]];
        club.Tactics.RecordMatchLines(1, 1);
        club.Tactics.RecordGoaliePulled(true);

        game.OnLineupLeft(club);
        club.Tactics.StartMatchAfterPulledGoalie();

        Assert.Equal((1, 5), (club.Tactics.MatchDefenseLine, club.Tactics.MatchSkaters));
        Assert.False(club.Tactics.GoaliePulledAtEnd);
    }

    /// <summary>[ORIGINAL] Ohne Torhüter: Abwehrreihe 0x2E = 0 (Datei 0x38A2A), mit drei Verteidigern der Reihe 1 sechs Feldspieler und Bit 3.</summary>
    [Fact]
    public void Neuzaehlung_OhneTorhueter()
    {
        var game = NewGame(rows: true);
        var club = game.Clubs[ManagedClubs[0]];
        club.Tactics.RecordMatchLines(2, 0);
        club.ClearLineupSlot(LineupSlot.Goalkeeper);
        game.OnLineupLeft(club);
        Assert.Equal((0, 5, false), (club.Tactics.MatchDefenseLine, club.Tactics.MatchSkaters, club.Tactics.GoaliePulledAtEnd));

        int? line = 0;
        var sixth = club.Players.First(p => p.Role == PlayerRole.Defender && !club.Lineup.Contains(p) && p.Available);
        Assert.Equal(LineupResult.Assigned, club.ClickPlayer(sixth, ref line, right: false));
        game.OnLineupLeft(club);
        Assert.Equal((0, 6, true), (club.Tactics.MatchDefenseLine, club.Tactics.MatchSkaters, club.Tactics.GoaliePulledAtEnd));
    }

    /// <summary>
    /// Mehrsaisonprobe (vier Saisonwechsel, passiver und aktiver Manager): Bit 3 steht nach jedem Schritt genau bei sechs Feldspielern, die Zahl ist
    /// gültig, und kein Eingesetzter mit Reihe bleibt ohne Zelle, solange in seiner Hälfte eine frei ist.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mehrsaison_ZaehlungUndZellenStimmig(bool active)
    {
        var game = TestGames.Create(3);
        var season = game.Season;
        var seasons = 0;
        RngTwinProbeTests.Run(game, active, afterStep: g =>
        {
            var club = g.Clubs[g.Managers[0].ClubIndex];
            Assert.InRange(club.Tactics.MatchSkaters, 0, 6);
            Assert.Equal(club.Tactics.MatchSkaters == 6, club.Tactics.GoaliePulledAtEnd);
            foreach (var p in club.Players.Where(p => !club.Lineup.Contains(p) && club.IsFielded(p) && p.Role != PlayerRole.Goalkeeper))
                Assert.DoesNotContain(Lineup.SlotsOfLine((p.LastLine & 0x7F) - 1, (p.LastLine & 0x80) != 0 ? PlayerRole.Forward : PlayerRole.Defender),
                    s => club.Lineup[s] is null);
            if (g.Season != season)
                (season, seasons) = (g.Season, seasons + 1);
        });
        Assert.Equal(4, seasons);
    }

    private static GameState Import(string save) => GameState.ImportOriginal(
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(save))),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed);
}
