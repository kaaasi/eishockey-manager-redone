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
        for (var guard = 0; game.Finances.FinanceDay <= LastLeagueDay; guard++)
        {
            Assert.True(guard < 1000);
            me.SetMoney(Math.Max(me.Money, 1_000_000));
            game.Continue();
        }
        var youth = game.Finance(me).Youth;
        youth[0].MoveTo(1 * YouthTeam.TeamsPerLeague + 1); // 2. Platz 2. Liga
        youth[1].MoveTo(1 * YouthTeam.TeamsPerLeague + 11); // 12. Platz 2. Liga
        youth[2].MoveTo(0 * YouthTeam.TeamsPerLeague + 3); // 4. Platz 1. Liga
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 1000);
            me.SetMoney(Math.Max(me.Money, 1_000_000));
            game.Continue();
        }
        // [ORIGINAL] Der Jugendwechsel 0x3A13B läuft am 29. April (Datei 0x55889, Saisonwechsel
        // Schritt 3) vor dem Fenster „Saisonende“ (Datei 0x5645D), das die Junioren-Stärke für die Jugend am Saisonende liest – auf dem
        // Bildschirm „Saisonende“ also schon gewechselt, beim Saisonwechsel nicht noch einmal.
        Assert.Equal((1, 12), (youth[0].League, youth[0].Rank));
        Assert.Equal((3, 2), (youth[1].League, youth[1].Rank));
        Assert.Equal((1, 6), (youth[2].League, youth[2].Rank));
        game.Seasons.StartNextSeason();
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
        game.Finances.YouthSeasonChange(me);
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
        game.Finances.YouthSeasonChange(me);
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
        game.Finances.SetYouthFunding(me, YouthTeamKind.Junioren, YouthTeam.MaxFunding(YouthTeamKind.Junioren));
        var moved = 0;
        var leagueDays = SeasonCalendar.DaysOf(DayEvents.League).ToHashSet();
        for (var guard = 0; game.Finances.FinanceDay <= LastLeagueDay + 20; guard++)
        {
            Assert.True(guard < 1000);
            me.SetMoney(Math.Max(me.Money, 1_000_000));
            var before = youth.Select(t => (t.Strength, t.Position)).ToArray();
            var from = game.CurrentDay;
            game.Continue();
            // A384/A670: Die Jugend eines Tages läuft nach dessen Menüs (Datei 0x55003–0x5502C), ein Fortsetzen rechnet also die
            // Ligaspieltage vom Halt (einschließlich) bis zum nächsten Halt (ausschließlich), dazu Tag 0 im ersten Schritt.
            var days = Enumerable.Range(from, game.CurrentDay - from).Count(leagueDays.Contains);
            for (var t = 0; t < youth.Count; t++)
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
                    game.Finances.SetYouthFunding(me, kind, YouthTeam.MaxFunding(kind));
            var log = new List<string>();
            for (var change = 0; change < 4; change++)
            {
                for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
                {
                    Assert.True(guard < 1000, "Saisonende nicht erreicht");
                    me.SetMoney(Math.Max(me.Money, 1_000_000));
                    if (active)
                        TestSeason.KeepSquad(game, me, extendExpired: true); // Abdruck mit gehaltenem Kader
                    game.Continue();
                }
                game.Seasons.StartNextSeason();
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
        // (siehe bei den Sollwerten); die Richtung (aktiv ≥ +15, passiv ≤ −15) wird oben getrennt geprüft.
        Assert.Equal(active ? ExpectedActive : ExpectedPassive, run);
    }

    // Interner Abdruck des Zufallsverlaufs, kein Originalsollwert: Er ändert sich mit jeder Regel, die Spielrechnung oder
    // Zufallsverbrauch vor der Jugendrechnung berührt; ein neuer Wert braucht eine Begründung im PR. Hängt unter anderem an der Zugfolge
    // des Saisonwechsels (Datei 0x5645D–0x56661), an den Vereinssätzen der Auslosung (Datei 0x343C9) und der Poolverteilung (0x07EF1) und am neuen
    // Markt-Platz nach Spielerart (0x42CB1, Datei 0x42D55–0x42E22), an der Werbebewertung des Spielstarts (Datei 0x54CC2), am gesperrten
    // Meisterplatz (Datei 0x29CCC), an Schütze und Vorlage je Penaltyschuss (0x541D9, Datei 0x5406C–0x54083) und an der Neuzählung der
    // Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8), ebenso an den Pokalterminen mit allen Paarungen Minute für Minute (Datei
    // 0x36FEA–0x37028).
    // Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf.
    // Play-offs und Aufstiegsrunden in einer Minutenschleife (Datei 0x31A3C), Torhüterwert ohne Gegentore ([ABWEICHUNG], PlayerValueRule).
    private const string ExpectedActive =
        "0:Schueler:2/11/64;0:Jugend:2/11/66;0:Junioren:2/11/65;1:Schueler:1/11/78;1:Jugend:1/12/78;1:Junioren:1/11/77;2:Schueler:1/6/83;2:Jugend:1/6/81;2:Junioren:1/6/82;3:Schueler:1/6/82;3:Jugend:1/6/84;3:Junioren:1/6/82";
    private const string ExpectedPassive =
        "0:Schueler:2/2/70;0:Jugend:2/2/68;0:Junioren:2/2/65;1:Schueler:2/6/58;1:Jugend:2/6/58;1:Junioren:3/2/56;2:Schueler:3/2/52;2:Jugend:3/2/50;2:Junioren:3/6/49;3:Schueler:3/6/43;3:Jugend:3/6/43;3:Junioren:3/6/43";
}
