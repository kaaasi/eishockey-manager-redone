using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Zustand, der nach einem Spieltag im Spielstand stehen bleibt (Verlauf FILE52 TAG01–08 im Referenz-Repo,
/// <c>original/spielstaende/verlauf/file52/</c>; Vergleich Remake-Tag gegen <c>TAGnn.HOK</c> mit <c>emtool hok diff</c>).
/// </summary>
public sealed class TageszustandNachSpielTests
{
    private const int ManagerClub = 2;

    private static GameState NewGame(int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = ManagerClub });
        return Core.NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>
    /// [ORIGINAL] Die Drittelpause 0x84D7(1) am Anfang jedes Abschnitts der Minutenschleife 0x37A62 (Datei 0x37A86) gilt für alle
    /// Vereinsplätze und Managerkader. Am K.-o.-Termin mit Verlängerung (Abschnitte 61–65 und 66–70, Datei 0x37254/0x37276)
    /// erholen sich darum auch die nach 60 Minuten entschiedenen Paarungen zweimal, bevor ihre Energie im Satz bleibt. Verlauf
    /// FILE52 Tag 5/6: Kaderplätze +0x1B und Vereinsfelder 0x1F–0x25 des Managervereins im Original um 2 · 19 höher (höchstens 90)
    /// als am Ende der 60 Minuten. Rot vor der Änderung: der Satz hielt die Energie von Minute 60.
    /// </summary>
    [Fact]
    public void Verlaengerung_EntschiedenePaarungErholtSichZweimal()
    {
        var found = false;
        for (var seed = 0; seed < 60 && !found; seed++)
        {
            var game = NewGame(seed);
            var random = OriginalRandom.FromSeed(seed);
            var fixtures = Enumerable.Range(0, 6)
                .Select(i => new LiveFixture(game.Clubs[2 * i], game.Clubs[2 * i + 1], MatchCompetition.League, true, random))
                .ToList();
            var day = LiveMatchDay.Begin(game, fixtures);
            while (day.Minute < 60)
                day.Step();
            var managed = day.MatchOf(ManagerClub)!;
            if (managed.Running || !day.Running)
            {
                day.Finish();
                continue;
            }
            found = true;
            var team = managed.Setup.HomeTeam;
            var lines = Enumerable.Range(0, Club.LineEnergyFields).Select(f => team.LineEnergy(f / 4, f % 4)).ToArray();
            var slots = team.Squad!.Players.Select(p => (p.Player, p.Energy)).ToList();
            Assert.Contains(lines, e => e < MatchEngine.PreparedEnergy - 20);

            day.Finish();

            static int Twice(int e) => MatchEngine.RecoveredEnergy(MatchEngine.RecoveredEnergy(e));
            for (var f = 0; f < Club.LineEnergyFields; f++)
                Assert.Equal(Twice(lines[f]), game.Clubs[ManagerClub].StoredLineEnergy(f));
            Assert.All(slots, s => Assert.Equal(Twice(s.Energy), s.Player.MatchEnergy));
        }
        Assert.True(found, "kein K.-o.-Termin mit Verlängerung und entschiedener Managerpaarung gefunden");
    }

    /// <summary>
    /// [ORIGINAL] Ein Termin ohne Paarung (DEB-Pokal-Termin, an dem alle Duelle schon entschieden sind) läuft nicht durch den
    /// Spieltagsablauf 0x36B5D, also auch nicht durch 0x84D7(0) und das Zurücksetzen der Anzeigereihen 0xA88D. Verlauf FILE52
    /// Tag 7 (Ligaspiel, danach Pokaltermin mit nur der Auslosung 0x3489D aus 0x34F62): Vereinsfelder 0x1F–0x25 der
    /// Managerpaarung und 0xA88D bleiben auf dem Stand des Ligaspiels. Rot vor der Änderung: alles wieder 90 bzw. 0xFF.
    /// </summary>
    [Fact]
    public void TerminOhnePaarung_LaesstEnergieUndAnzeigereiheStehen()
    {
        var game = NewGame(1);
        var club = game.Clubs[ManagerClub];
        for (var f = 0; f < Club.LineEnergyFields; f++)
            club.SetStoredLineEnergy(f, 40 + f);
        game.Cups.SetShownRowHome(0, 5);

        var reports = MatchEngine.PlayDate(game, []);

        Assert.Empty(reports);
        for (var f = 0; f < Club.LineEnergyFields; f++)
            Assert.Equal(40 + f, club.StoredLineEnergy(f));
        Assert.Equal(5, game.Cups.ShownRowHome(0));
    }

    /// <summary>
    /// [ORIGINAL] Training 0x0659C (Datei 0x065BD–0x065CF): Grundbonus −3 + (Kaderplatz +0x0E − 30) / 3; +0x0E ist der
    /// Tendenzwert (<see cref="Player.TrendScore"/>), nicht das Alter. Verlauf FILE52: mit dem Alter senkte das Training
    /// Kondition, Technik und die Halbbytes +0x19 öfter als im Original (Tag 1, 2, 3, 5, 6, 7, 8; danach auch andere
    /// Aufstellungen an Tag 2, 3, 6). Rot vor der Änderung: der Bonus hing am Alter.
    /// </summary>
    [Fact]
    public void Training_GrundbonusAusDemTendenzwert()
    {
        var plan = new TrainingPlan();
        plan.Prepare(level: 3);
        int Bonus(int age, int trendScore)
        {
            var p = new Player { Name = "TEST", Role = PlayerRole.Forward }
                .With(condition: 50, technique: 50, form: 50, age: age, trendScore: trendScore);
            return TrainingRules.Apply(p, plan, 3, OriginalRandom.FromSeed(1)).Bonus;
        }

        Assert.Equal(Bonus(20, 45), Bonus(34, 45));
        Assert.Equal(Bonus(25, 30) + 10, Bonus(25, 60));
        Assert.Equal(Bonus(25, 30) + 1, Bonus(25, 33));
    }
}
