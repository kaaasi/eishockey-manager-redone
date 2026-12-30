using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Minuten-Vorgabe mit dünn besetzter vierter Reihe: Fällt sie durch Strafe oder Verletzung weg, während sie spielt, liest das Original
/// (Datei 0x0916F–0x091B6) hinter der Vorgabe-Tabelle weiter. Das ist ein Fehler des Originals; der Ring beginnt hier wieder bei Reihe 1.
/// </summary>
public class MinutesPresetFourthLineTests
{
    private static LivePlayer Skater(int position, bool dressed) => new()
    {
        Player = new Player { Name = "P", Role = PlayerRole.Forward }.With(condition: 60, technique: 60, form: 50),
        Position = position, Dressed = dressed, Energy = 90,
    };

    /// <summary>Reihe 4 steht auf dem Eis, ihr einziger Spieler fällt weg: nach Ablauf der Vorgabe folgt Reihe 1.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ChangeLines_FourthLineGone_ContinuesWithFirstLine(int part)
    {
        var tactics = new Tactics { LineChange = LineChangeMode.MinutesPreset };
        for (var line = 0; line < Tactics.Blocks; line++)
            tactics.SetMinutes(line, forwards: part == 1, 5); // Vorgabe 3/2/2/1
        var squad = new LiveSquad { Tactics = tactics };
        squad.Players.Add(Skater((part << 7) + 4, dressed: false));
        var team = new LiveTeam { Energy = 90, Squad = squad, Managed = true, LineChange = LineChangeMode.MinutesPreset };
        team.SetLine(part, 3);
        var opponent = new LiveTeam { Energy = 90 };
        var lines = new List<int>();
        for (var minute = 0; minute < 6; minute++)
        {
            OriginalMinutes.ChangeLines(team, opponent);
            lines.Add(team.Line(part));
        }
        Assert.Equal([3, 0, 0, 0, 0, 1], lines);
    }

    /// <summary>
    /// Spieltage mit Aufstellung von Hand, Minuten-Vorgabe 5/5/5/5 und je einem Verteidiger und Stürmer in Reihe 4: Vorher brach
    /// jedes dieser Spiele in der Hauptrunde mit einer <see cref="IndexOutOfRangeException"/> ab.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void MatchDays_ThinFourthLine_NoCrash(int seed)
    {
        var game = TestGames.Create(seed);
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        club.Tactics.LineChange = LineChangeMode.MinutesPreset;
        for (var line = 0; line < Tactics.Blocks; line++)
        {
            club.Tactics.SetMinutes(line, forwards: false, 5);
            club.Tactics.SetMinutes(line, forwards: true, 5);
        }
        var fourthLinePlayed = 0;
        for (var day = 0; day < 20 && !game.RegularSeasonOver; day++)
        {
            fourthLinePlayed += LineUpByHand(club) ? 1 : 0;
            TestSeason.PlayMatchDay(game);
        }
        Assert.True(fourthLinePlayed >= 10, $"Reihe 4 nur an {fourthLinePlayed} Spieltagen besetzt");
    }

    /// <summary>Torhüter, Reihe 4 mit je einem Verteidiger und Stürmer, dann die Reihen 1–3; true, wenn Reihe 4 besetzt ist.</summary>
    private static bool LineUpByHand(Club club)
    {
        club.ClearLineup();
        var free = club.Players.Where(p => p.Available).ToList();
        void Fill(LineupSlot slot)
        {
            if (free.FirstOrDefault(p => p.Role == slot.Role) is not { } player)
                return;
            free.Remove(player);
            club.AssignToLineup(slot, player);
        }

        Fill(LineupSlot.Goalkeeper);
        Fill(LineupSlot.Defender(3, 0));
        Fill(LineupSlot.Forward(3, 0));
        for (var block = 0; block < 3; block++)
        {
            for (var i = 0; i < Lineup.DefendersPerBlock; i++)
                Fill(LineupSlot.Defender(block, i));
            for (var i = 0; i < Lineup.ForwardsPerBlock; i++)
                Fill(LineupSlot.Forward(block, i));
        }
        return club.Lineup[LineupSlot.Defender(3, 0)] is not null && club.Lineup[LineupSlot.Forward(3, 0)] is not null;
    }
}
