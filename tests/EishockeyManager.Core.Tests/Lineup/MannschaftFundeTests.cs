using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Trainingsplan, Taktikwerte und Zellen der Aufstellung. Beleg der Taktik: Nachbildung
/// <c>tools/reverse-engineering/abweichungen/r36_funde_mannschaft.py</c>.
/// </summary>
public sealed class MannschaftFundeTests
{
    private static readonly ScoreSituation[] Situations = Enum.GetValues<ScoreSituation>();

    private static Club OwnClub(GameState game) => game.Clubs[game.ActiveManager.ClubIndex];

    private static int[] Shown(Tactics t, int block, bool attack = false) =>
        [.. Situations.Select(s => attack ? t.ShownAttack(block, s) : t.ShownEffort(block, s))];

    private static int[] Own(Tactics t, int block, bool attack = false) => [.. Situations.Select(s => attack ? t.Attack(block, s) : t.Effort(block, s))];

    private static void SetOwn(Tactics t, int block, int[] effort)
    {
        for (var i = 0; i < effort.Length; i++)
            t.SetEffort(block, (ScoreSituation)i, effort[i]);
    }

    private static void SetOwnAttack(Tactics t, int block, int[] attack)
    {
        for (var i = 0; i < attack.Length; i++)
            t.SetAttack(block, (ScoreSituation)i, attack[i]);
    }

    private static GameState NewGame(int level)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2, Level = level });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, 3);
    }

    // ---- Training ----------------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Der freie Plan bei Level 5 und der Standardplan entstehen nur beim Spielstart (0x6B33, einziger Aufrufer Datei 0x29B66). Der Plan
    /// des Spielers bleibt über 60 Trainingstage, auch 28-mal „Special“. Vorher setzte ihn der Tageslauf an jedem Trainingstag zurück.
    /// </summary>
    [Theory]
    [InlineData(5, false)]
    [InlineData(5, true)]
    [InlineData(3, true)]
    public void EigenerTrainingsplan_BleibtUeber60Trainingstage(int level, bool onlySpecial)
    {
        var game = NewGame(level);
        var plan = game.ActiveManager.Training;
        Assert.Equal(level == 5 ? 28 : 8, plan.Count(TrainingKind.Free));
        var wanted = new TrainingKind[28];
        for (var i = 0; i < 28; i++)
            plan[i / 4, i % 4] = wanted[i] = onlySpecial ? TrainingKind.Special : (TrainingKind)(i % TrainingPlan.Kinds);

        var days = 0;
        for (var last = game.CurrentDay; days < 60;)
        {
            game.ActiveManager.SetMoney(Math.Max(game.ActiveManager.Money, 10_000_000)); // keine Entlassung
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
            {
                game.Seasons.StartNextSeason();
                last = game.CurrentDay;
                continue;
            }
            game.Continue();
            days += Enumerable.Range(last + 1, Math.Max(0, game.CurrentDay - last)).Count(SquadModule.IsTrainingDay);
            last = game.CurrentDay;
        }

        Assert.Equal(wanted, Enumerable.Range(0, 28).Select(i => game.ActiveManager.Training[i / 4, i % 4]));
    }

    // ---- Taktik ------------------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] „SEMI“ beginnt mit den gezeigten Werten der Automatik, für Einsatz und Angriff zugleich (Datei 0x48CA2–0x48D15); nach dem Verlassen
    /// hat der Verein einen Einsatz. Vorher standen dort 0 0 0 0 0 0, und die Mannschaft spielte ohne Einsatz.
    /// </summary>
    [Fact]
    public void Semi_BeginntMitDenWertenDerAutomatik()
    {
        var game = NewGame(3);
        TestSeason.PlayMatchDay(game);
        var actions = new GameSession(game).Actions;
        var t = OwnClub(game).Tactics;
        SetOwn(t, 0, [70, 1, 2, 3, 9, 20]);
        var (effort, attack) = (Shown(t, 0), Shown(t, 0, attack: true));
        Assert.NotEqual(0, effort[0]);

        actions.Squads.SetEffortMode(false, TacticMode.Semi);

        t = OwnClub(actions.View.Game).Tactics;
        Assert.Equal((effort, attack), (Own(t, 0), Own(t, 0, attack: true)), new PairComparer());
        Assert.Equal(effort, Shown(t, 0));
        actions.Squads.LeaveTactics(null);
        Assert.Equal(effort[0] + effort[3], OwnClub(actions.View.Game).Tactics.MatchEffort);
        Assert.NotEqual(0, OwnClub(actions.View.Game).Tactics.MatchEffort);
    }

    private sealed class PairComparer : IEqualityComparer<(int[], int[])>
    {
        public bool Equals((int[], int[]) x, (int[], int[]) y) => x.Item1.SequenceEqual(y.Item1) && x.Item2.SequenceEqual(y.Item2);

        public int GetHashCode((int[], int[]) obj) => 0;
    }

    /// <summary>[ORIGINAL] Zurück auf „AUTOM.“ bleiben die gezeigten Werte bis zum nächsten Spiel stehen, ein erneutes „SEMI“ findet sie wieder.</summary>
    [Fact]
    public void Semi_AutomatikUndZurueck_BehaeltEingaben()
    {
        var t = new Tactics();
        t.RecordAutoLine(50, 50);
        t.SwitchEffortMode(TacticMode.Semi, 1);
        t.SetEffort(1, ScoreSituation.Base, 45);
        t.SwitchEffortMode(TacticMode.Auto, 1);
        Assert.Equal([45, 0, 25, 20, 30, 0], Shown(t, 1));
        t.SwitchEffortMode(TacticMode.Semi, 1);
        Assert.Equal([45, 0, 25, 20, 30, 0], Own(t, 1));
        t.SwitchEffortMode(TacticMode.Manual, 1);
        t.SwitchEffortMode(TacticMode.Semi, 1);
        Assert.Equal([45, 0, 25, 20, 30, 0], Own(t, 1));
        Assert.All(Own(t, 0), v => Assert.Equal(0, v)); // andere Blöcke unberührt
    }

    /// <summary>[ABWEICHUNG] „Spiel nur mit 2 Reihen“ lässt die eigenen Werte stehen; das Original überschreibt sie (Datei 0x48CA2).</summary>
    [Fact]
    public void ZweiReihen_UeberschreibtEigeneWerteNicht()
    {
        var game = NewGame(3);
        TestSeason.PlayMatchDay(game);
        SetOwn(OwnClub(game).Tactics, 0, [70, 1, 2, 3, 9, 20]);
        var actions = new GameSession(game).Actions;
        actions.Squads.SetLineChange(false, LineChangeMode.TwoLinesOnly);
        Assert.Equal([70, 1, 2, 3, 9, 20], Own(OwnClub(actions.View.Game).Tactics, 0));
    }

    /// <summary>
    /// [ORIGINAL] Beim Verlassen zählt der gezeigte Block (Reiter 2: 50 + 5 = 55, wieder Reiter 1: 70 + 3 = 73). [ABWEICHUNG] Bei „AUTOM.“ ändert der
    /// Reiter nichts; im Original stünde der Einsatz danach auf den eigenen Werten. Vorher zählte immer Block 1.
    /// </summary>
    [Theory]
    [InlineData(TacticMode.Semi, 1, 55)]
    [InlineData(TacticMode.Semi, 0, 73)]
    [InlineData(TacticMode.Manual, 1, 55)]
    [InlineData(TacticMode.Auto, 1, 80)]
    public void Blockreiter_GewaehlterBlockZaehlt(TacticMode mode, int block, int expected)
    {
        var game = NewGame(3);
        var t = OwnClub(game).Tactics;
        t.RecordAutoLine(50, 50); // 60/0/25/20/30/0
        SetOwn(t, 0, [70, 1, 2, 3, 9, 20]);
        SetOwn(t, 1, [50, 5, 5, 5, 5, 5]);
        t.EffortMode = mode;
        var actions = new GameSession(game).Actions;

        actions.Squads.SetTacticsBlock(false, 1);
        actions.Squads.SetTacticsBlock(false, block);
        actions.Squads.LeaveTactics(null);

        Assert.Equal(expected, OwnClub(actions.View.Game).Tactics.MatchEffort);
        if (mode == TacticMode.Auto)
            Assert.Equal([60, 0, 25, 20, 30, 0], Shown(OwnClub(actions.View.Game).Tactics, block));
    }

    /// <summary>
    /// [ORIGINAL] Der Reiter lädt auch bei „AUTOM.“ die eigenen Werte seines Blocks (Datei 0x485DD–0x4864A), „SEMI“ kopiert sie danach auf sich selbst:
    /// Kein Block verliert Eingaben, auch nach Verlassen, Sichern und Laden. Vorher bekam der neu gewählte Block die gezeigte Zeile.
    /// </summary>
    [Theory]
    [InlineData(TacticMode.Semi, false, false, false)]
    [InlineData(TacticMode.Auto, false, false, false)]
    [InlineData(TacticMode.Auto, true, false, false)]
    [InlineData(TacticMode.Auto, false, true, false)]
    [InlineData(TacticMode.Auto, false, false, true)]
    public void Blockreiter_DannSemi_BehaeltEigeneWerte(TacticMode start, bool back, bool saved, bool attackMode)
    {
        int[] first = [70, 1, 2, 3, 9, 20], second = [50, 5, 5, 5, 5, 5], attack = [1, 1, 2, 3, 0, 0];
        var game = NewGame(3);
        TestSeason.PlayMatchDay(game);
        var t = OwnClub(game).Tactics;
        t.EffortMode = start;
        SetOwn(t, 0, first);
        SetOwn(t, 1, second);
        for (var b = 0; b < 2; b++)
            for (var i = 0; i < attack.Length; i++)
                t.SetAttack(b, (ScoreSituation)i, attack[i]);
        var actions = new GameSession(game).Actions;
        actions.Squads.SetEffortMode(false, TacticMode.Auto);
        actions.Squads.SetTacticsBlock(false, 1);
        if (back)
            actions.Squads.SetTacticsBlock(false, 0);
        if (saved)
        {
            actions.Squads.LeaveTactics(null);
            var loaded = SaveGame.Load(SaveGame.Save(actions.View.Game));
            Assert.True(loaded.Success, loaded.Error);
            actions = new GameSession(loaded.Game!).Actions;
        }
        if (attackMode)
            actions.Squads.SetAttackMode(false, TacticMode.Semi);
        else
            actions.Squads.SetEffortMode(false, TacticMode.Semi);

        t = OwnClub(actions.View.Game).Tactics;
        Assert.Equal(first, Own(t, 0));
        Assert.Equal(second, Own(t, 1));
        Assert.All(new[] { 0, 1 }, b => Assert.Equal(attack, Own(t, b, attack: true)));
    }

    /// <summary>
    /// Angriff 0 in allen Zeilen ist eine gültige Eingabe: Hat der Block einen Einsatz, behält „SEMI“ sie nach dem Reiterklick wie das Original
    /// (0x485DD–0x4864A). Vorher bekam er die Zeile der Automatik 0/4/5/6/7/4.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Blockreiter_DannSemi_BehaeltAngriffNull(bool matchBetween)
    {
        var game = NewGame(3);
        TestSeason.PlayMatchDay(game);
        var t = OwnClub(game).Tactics;
        t.EffortMode = t.AttackMode = TacticMode.Semi;
        SetOwn(t, 1, [50, 0, 0, 0, 0, 0]);
        SetOwnAttack(t, 0, [1, 1, 2, 3, 0, 0]); // sonst stünden auch in der gezeigten Zeile nur Nullen
        var actions = new GameSession(game).Actions;
        actions.Squads.SetTacticsBlock(false, 1);
        actions.Squads.SetTacticsBlock(false, 0);
        actions.Squads.SetAttackMode(false, TacticMode.Auto);
        if (matchBetween)
            TestSeason.PlayMatchDay(actions.View.Game);
        actions.Squads.SetTacticsBlock(false, 1);
        actions.Squads.SetAttackMode(false, TacticMode.Semi);
        Assert.Equal([0, 0, 0, 0, 0, 0], Own(OwnClub(actions.View.Game).Tactics, 1, attack: true));
    }

    /// <summary>
    /// [ORIGINAL] „SEMI“ auf „AUTOM.“ im Halt: Das Nachführen 0x939A liest weiter die gezeigten Werte (70 + 1/2/3/9/20, Angriff 1 + 1), erst die
    /// Vorbereitung des nächsten Spiels schreibt die Automatik (Nachbildung <c>r36_funde_reste.py</c>, Abschnitt 2). Die eigenen Werte bleiben.
    /// </summary>
    [Theory]
    [InlineData(3, 71)]
    [InlineData(1, 72)]
    [InlineData(0, 73)]
    [InlineData(-1, 79)]
    [InlineData(-3, 90)]
    public void Automatik_ImSpiel_SpieltMitDenGezeigtenWertenWeiter(int goalDifference, int effort)
    {
        var t = new Tactics();
        t.RecordAutoLine(50, 50);
        t.EffortMode = t.AttackMode = TacticMode.Semi;
        SetOwn(t, 0, [70, 1, 2, 3, 9, 20]);
        for (var i = 0; i < Tactics.Situations; i++)
            t.SetAttack(0, (ScoreSituation)i, 1);
        t.SwitchEffortMode(TacticMode.Auto, 0);
        t.SwitchAttackMode(TacticMode.Auto, 0);
        Assert.Equal((effort, 2), (t.FollowedEffort(0, goalDifference, 50, 50), t.FollowedAttack(0, goalDifference, 50, 50)));
        Assert.Equal([70, 1, 2, 3, 9, 20], Own(t, 0));

        t.RecordAutoLine(50, 50); // nächstes Spiel
        Assert.Equal((t.EffectiveEffort(0, goalDifference, 50, 50), t.EffectiveAttack(0, goalDifference, 50, 50)),
            (t.FollowedEffort(0, goalDifference, 50, 50), t.FollowedAttack(0, goalDifference, 50, 50)));
        Assert.Equal([70, 1, 2, 3, 9, 20], Own(t, 0));
    }

    /// <summary>
    /// [ORIGINAL] Dasselbe im laufenden Spiel: Nach „AUTOM.“ im Halt folgen Einsatz und Angriff den eigenen Werten, im nächsten Spiel der Automatik.
    /// </summary>
    [GameDataFact]
    public void Automatik_ImHalt_WirktErstImNaechstenSpiel()
    {
        var (run, session, team, club) = File73Halt();
        club.Tactics.EffortMode = club.Tactics.AttackMode = TacticMode.Semi;
        for (var b = 0; b < Tactics.Blocks; b++)
        {
            SetOwn(club.Tactics, b, [5, 0, 0, 0, 0, 0]);
            SetOwnAttack(club.Tactics, b, [1, 0, 0, 0, 0, 0]); // die Automatik ergibt nie 1
        }
        club.Tactics.StoreShownLine(team.TacticsBlock);
        Assert.False(run.BeginIntervention(team, club));
        session.Actions.Squads.SetEffortMode(false, TacticMode.Auto);
        session.Actions.Squads.SetAttackMode(false, TacticMode.Auto);
        session.Actions.Matches.LeaveScreen(team, club, InterventionMode.Tactics);
        Assert.True(run.EndIntervention());
        var efforts = new List<int>();
        var attacks = new List<int>();
        while (run.Step())
        {
            efforts.Add(team.Effort);
            attacks.Add(team.AttackLevel);
        }
        Assert.True(efforts.Count > 2);
        Assert.All(efforts, e => Assert.InRange(e, 0, 5));
        Assert.All(attacks.Skip(1), a => Assert.Equal(1, a)); // der erste Schritt ist eine ungerade Minute, nachgeführt wird in geraden
        while (!run.Completed)
            run.Release();
        Assert.Equal([5, 0, 0, 0, 0, 0], Own(club.Tactics, 0));
        Assert.Equal([1, 0, 0, 0, 0, 0], Own(club.Tactics, 0, attack: true));
    }

    /// <summary>
    /// [ABWEICHUNG] Ein leerer Block bekommt nach dem Reiterklick mit „SEMI“ die gezeigte Zeile, sonst spielte die Mannschaft ohne Einsatz. Nach dem
    /// nächsten Spiel gilt wieder die Automatik (0x8365), auch für einen Block mit eigenen Werten.
    /// </summary>
    [Fact]
    public void Blockreiter_LeererBlockUndNaechstesSpiel()
    {
        var t = new Tactics();
        t.RecordAutoLine(50, 50);
        t.SelectTab(1);
        t.SwitchEffortMode(TacticMode.Semi, 1);
        Assert.Equal([60, 0, 25, 20, 30, 0], Own(t, 1));

        t.SetEffort(1, ScoreSituation.Base, 45);
        t.SwitchEffortMode(TacticMode.Auto, 1);
        t.SelectTab(1);
        t.RecordAutoLine(50, 50);
        t.SwitchEffortMode(TacticMode.Semi, 1);
        Assert.Equal([60, 0, 25, 20, 30, 0], Own(t, 1));
    }

    /// <summary>[ORIGINAL] Das Spiel rechnet mit dem gewählten Block, ein Reiter im Halt gilt ab dem Verlassen.</summary>
    [GameDataFact]
    public void GewaehlterBlock_ErreichtDasLaufendeSpiel()
    {
        var (run, session, team, club) = File73Halt();
        Assert.Equal(session.Game.Squads.TacticsBlockOf(club), team.TacticsBlock);
        club.Tactics.EffortMode = TacticMode.Semi;
        SetOwn(club.Tactics, 0, [90, 0, 0, 0, 0, 0]);
        SetOwn(club.Tactics, 1, [60, 0, 0, 0, 0, 0]);
        Assert.False(run.BeginIntervention(team, club));
        session.Actions.Squads.SetTacticsBlock(false, 1);
        session.Actions.Matches.LeaveScreen(team, club, InterventionMode.Tactics);
        Assert.Equal((1, 60), (team.TacticsBlock, team.Effort));
        Assert.True(run.EndIntervention());
        Assert.True(run.Step());
        Assert.InRange(team.Effort, 1, 60);
        while (!run.Completed)
            run.Release();

        var next = MatchEngine.LiveTeamOf(session.Game, club, session.Game.Clubs.First(c => c != club), managed: true, managerMatch: true);
        Assert.Equal(1, next.TacticsBlock);
    }

    /// <summary>[ORIGINAL] Der Bundestrainer spielt mit dem Block seines Zugs 5 (DGROUP 0xCAE3 + 5), Einsatz und Angriff.</summary>
    [Fact]
    public void Nationalteam_SpieltMitDemGewaehltenBlock()
    {
        var coach = Coach(out var game);
        coach.Tactics.EffortMode = coach.Tactics.AttackMode = TacticMode.Semi;
        SetOwn(coach.Tactics, 0, [90, 0, 0, 0, 0, 0]);
        SetOwn(coach.Tactics, 1, [40, 0, 0, 0, 0, 0]);
        coach.Tactics.SetAttack(1, ScoreSituation.Base, 6);
        game.SetTacticsBlock(national: true, 1);
        var team = MatchEngine.NationalLiveTeam(game, coach.Nation, 50, 50, managerMatch: true);
        Assert.Equal((40, 6, 1), (team.Effort, team.AttackLevel, team.TacticsBlock));
        OriginalMinutes.FollowTactics(team, 0);
        Assert.Equal(6, team.AttackLevel);
    }

    /// <summary>[ORIGINAL] Auch das Nachführen im Spiel (0x939A) liest die Werte des gewählten Blocks.</summary>
    [Fact]
    public void Blockreiter_GiltImSpiel()
    {
        var t = new Tactics { EffortMode = TacticMode.Semi };
        SetOwn(t, 0, [70, 1, 2, 3, 9, 20]);
        SetOwn(t, 1, [50, 5, 6, 7, 8, 9]);
        var team = new LiveTeam { Managed = true, Tactics = t, TacticsBlock = 1 };
        OriginalMinutes.FollowTactics(team, -3);
        Assert.Equal(59, team.Effort);
    }

    /// <summary>
    /// [ORIGINAL] Verlassen kürzt Zuschläge auf 100 − Grundwert (Datei 0x48E98–0x48EDC): „hoher Rückstand“ 60 bei Grundwert 60 wird 40.
    /// </summary>
    [Fact]
    public void Verlassen_KuerztZuschlaege()
    {
        var game = NewGame(3);
        var t = OwnClub(game).Tactics;
        t.EffortMode = TacticMode.Semi;
        t.SetEffort(0, ScoreSituation.HighDeficit, 60);
        t.SetEffort(0, ScoreSituation.Tied, 30);
        t.SetEffort(0, ScoreSituation.Base, 60); // die Grenze des Grundwerts lässt „hoher Rückstand“ aus
        Assert.Equal([60, 0, 0, 30, 0, 60], Shown(t, 0));

        game.Squads.OnTacticsLeft(OwnClub(game));

        Assert.Equal([60, 0, 0, 30, 0, 40], Shown(t, 0));
        Assert.Equal(90, t.MatchEffort);
    }

    // ---- Aufstellung -------------------------------------------------------------------------------------------------

    /// <summary>
    /// [ORIGINAL] Jeder Aufbau ordnet die Hälften lückenlos in Kaderfolge (Datei 0x40478–0x404D7): Eine geleerte Zelle ist nach dem Verlassen die
    /// letzte ihrer Hälfte. Bis dahin und beim Öffnen ändert sich nichts.
    /// </summary>
    [Fact]
    public void GeleerteZelle_NachDemVerlassenLueckenlos()
    {
        var game = NewGame(3);
        var club = OwnClub(game);
        var before = Lineup.SlotsOfLine(1, PlayerRole.Forward).Select(s => club.Lineup[s]!).ToList();
        club.ClearLineupSlot(LineupSlot.Forward(1, 0), LineupGrid.Build(club.Lineup));
        Assert.Null(club.Lineup[LineupSlot.Forward(1, 0)]);
        LineupGrid.Build(club.Lineup);
        Assert.Null(club.Lineup[LineupSlot.Forward(1, 0)]);
        var values = MatchEngine.ClubLineupTeamValues(club);

        game.OnLineupLeft(club);

        Assert.Equal([before[1], before[2], null], Lineup.SlotsOfLine(1, PlayerRole.Forward).Select(s => club.Lineup[s]));
        Assert.Equal(values, MatchEngine.ClubLineupTeamValues(club));

        // Der Neue kommt ans Ende seiner Reihe und steht nach dem Verlassen in Kaderfolge.
        int? line = 1;
        club.ClickPlayer(before[0], ref line, right: false);
        Assert.Same(before[0], club.Lineup[LineupSlot.Forward(1, 2)]);
        game.OnLineupLeft(club);
        Assert.Equal(before, Lineup.SlotsOfLine(1, PlayerRole.Forward).Select(s => club.Lineup[s]));
    }

    private static NationalCoach Coach(out GameState game)
    {
        game = GameModeTests.Create(7, flag: false, globe: true, 5);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.AutoFormation();
        return coach;
    }

    [Fact]
    public void Nationalteam_GeleerteZelle_NachDemVerlassenLueckenlos()
    {
        var coach = Coach(out var game);
        var before = Lineup.SlotsOfLine(1, PlayerRole.Forward).Select(s => coach.Formation[s]!).ToList();
        coach.ClearSlot(LineupSlot.Forward(1, 0));
        Assert.Null(coach.Formation[LineupSlot.Forward(1, 0)]);
        game.National.OnNationalLineupLeft();
        Assert.Equal([before[1], before[2], null], Lineup.SlotsOfLine(1, PlayerRole.Forward).Select(s => coach.Formation[s]));
    }

    /// <summary>
    /// [ORIGINAL] Wer von Hand herausgenommen wird, hat +0x15 = 0 (Datei 0x40B69–0x40C98, 0x41210), auch wenn er vorher verletzt war. Vorher blieb
    /// nach Verletzung, Heilung und Herausnehmen die alte Reihe stehen.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nationalteam_HerausgenommenerNachHeilung_OhneReihe(bool fromList)
    {
        var coach = Coach(out _);
        var slot = LineupSlot.Defender(2, 0);
        var player = coach.Formation[slot]!;
        player.SetInjuredGames(4);
        coach.AutoFormation();
        player.SetInjuredGames(0);
        coach.AutoFormation();
        var cell = coach.Formation.FindSlot(player);
        Assert.NotNull(cell);

        int? line = null;
        if (fromList)
            Assert.Equal(LineupResult.TakenOut, coach.ClickPlayer(player, ref line, right: false));
        else
            coach.ClearSlot(cell.Value);

        Assert.Equal(0, coach.SlotLine(player));
    }

    /// <summary>
    /// [ORIGINAL] 0x952C für das Land zählt in dessen Vereinssatz (Datei 0x9567 → 0x38A36): Feldspieler 5, Bit 3 gelöscht, die Abwehrreihe bleibt.
    /// </summary>
    [Fact]
    public void Nationalteam_NeuzaehlungImSatzDesLandes()
    {
        var coach = Coach(out var game);
        var fields = game.National.NationFieldTactics(coach.Nation);
        fields.RecordMatchLines(1, 1);
        fields.RecordGoaliePulled(true);
        game.National.OnNationalLineupLeft();
        Assert.Equal((5, 1, false), (fields.MatchSkaters, fields.MatchDefenseLine, fields.GoaliePulledAtEnd));
    }

    private static (LiveRun Run, GameSession Session, LiveTeam Team, Club Club) File73Halt()
    {
        var game = GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE73.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed);
        var session = new GameSession(game);
        for (var day = 0; day < 10; day++)
        {
            var run = session.StartLive();
            while (!run.Completed)
            {
                foreach (var match in run.Day!.Matches)
                    foreach (var (team, club) in new[] { (match.HomeTeam, match.Home), (match.AwayTeam, match.Away) })
                        if (match.Stepped && team is { Managed: true } && club.Players.Any(p => p.Name == "T.STERFLING" && club.IsFielded(p) && !club.Lineup.Contains(p)))
                            return (run, session, team, club);
                run.Release();
            }
        }
        throw new InvalidOperationException("Kein Halt mit T.STERFLING.");
    }

    /// <summary>
    /// [ORIGINAL] Verletzt sich ein Verteidiger der Reihe 3, zeigt die im Halt geöffnete Aufstellung den dritten sofort in dessen Zelle (Datei
    /// 0x403FA–0x4041F, 0x40478–0x404D7); der Verletzte behält seine Reihe. Vorher rückte er erst nach dem Spiel nach.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void VerletzterVerteidigerImHalt_DritterStehtInDerZelle(int index)
    {
        var (run, session, team, club) = File73Halt();
        var third = club.Players.Single(p => p.Name == "T.STERFLING");
        var hurt = club.Lineup[LineupSlot.Defender(2, index)]!;
        var other = club.Lineup[LineupSlot.Defender(2, 1 - index)]!;
        var live = team.PenaltyPlayers!.Players.Single(p => p.Player == hurt);

        // wie 0x38B8F: Verletzung im laufenden Spiel
        hurt.SetInjuredGames(4);
        live.Dressed = false;
        team.DropInjuredFromDressed!();

        Assert.Equal([other, third], new[] { 0, 1 }.Select(i => LineupGrid.Build(club.Lineup).PlayerAt(club.Lineup, LineupSlot.Defender(2, i))));
        Assert.Equal((3, 3), (club.SlotLine(hurt), club.SlotLine(third)));
        Assert.False(run.BeginIntervention(team, club));
        session.Actions.Matches.LeaveScreen(team, club, InterventionMode.Lineup);
        Assert.Equal((3, false), (live.Position, live.Dressed));
        Assert.Equal((3, true), (team.PenaltyPlayers.Players.Single(p => p.Player == third) is var s ? s.Position : 0, s.Dressed));
    }

    /// <summary>[ORIGINAL] Auch im Halt rückt der dritte beim Verlassen in eine von Hand geleerte Zelle (nächster Aufbau, Datei 0x40478–0x404D7).</summary>
    [GameDataFact]
    public void GeleerteZelleImHalt_DritterRuecktBeimVerlassenNach()
    {
        var (run, session, team, club) = File73Halt();
        var third = club.Players.Single(p => p.Name == "T.STERFLING");
        Assert.False(run.BeginIntervention(team, club));
        club.ClearLineupSlotInMatch(LineupSlot.Defender(2, 0));
        Assert.False(club.Lineup.Contains(third));
        session.Actions.Matches.LeaveScreen(team, club, InterventionMode.Lineup);
        Assert.True(club.Lineup.Contains(third));
    }

    // ---- Mehrsaisonprobe ---------------------------------------------------------------------------------------------

    /// <summary>
    /// Vier Saisonwechsel, passiver und aktiver Manager: Der eigene Trainingsplan bleibt, „SEMI“ behält Einsatz und Block, und nach jedem Schritt
    /// steht jeder Verletzte ohne Zelle.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mehrsaison_PlanUndTaktikBleiben(bool active)
    {
        var game = TestGames.Create(3);
        var plan = game.Managers[0].Training;
        for (var i = 0; i < 28; i++)
            plan[i / 4, i % 4] = (TrainingKind)(i % TrainingPlan.Kinds);
        TestSeason.PlayMatchDay(game);
        game.SetTacticsBlock(national: false, 1);
        var line = Shown(OwnClub(game).Tactics, 1);
        OwnClub(game).Tactics.SwitchEffortMode(TacticMode.Semi, 1);
        var season = game.Season;
        var seasons = 0;
        RngTwinProbeTests.Run(game, active, afterStep: g =>
        {
            var club = g.Clubs[g.Managers[0].ClubIndex];
            Assert.All(Enumerable.Range(0, 28), i => Assert.Equal((TrainingKind)(i % TrainingPlan.Kinds), g.Managers[0].Training[i / 4, i % 4]));
            if (club.Tactics.EffortMode == TacticMode.Semi && !active)
                Assert.Equal(line, Shown(club.Tactics, 1));
            Assert.DoesNotContain(club.Lineup.Players, p => !p.Available);
            if (g.Season != season)
                (season, seasons) = (g.Season, seasons + 1);
        });
        Assert.Equal(4, seasons);
    }
}
