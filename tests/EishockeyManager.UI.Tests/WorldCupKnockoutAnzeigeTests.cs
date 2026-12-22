using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Competitions;

namespace EishockeyManager.UI.Tests;

/// <summary> (R1132 AW-01): Tore der WM-Endrunde stehen bei dem Land, das sie erzielt hat.</summary>
public class WorldCupKnockoutAnzeigeTests
{
    private static GameState CreateGame(int seed)
    {
        var data = new byte[ClubDatabase.FileLength];
        for (var i = 0; i < ClubDatabase.ClubsWithSquad; i++)
        {
            System.Text.Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, ClubDatabase.SquadOffset + i * ClubDatabase.SquadRecordLength);
            data[ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
        }
        var setup = new GameSetup { EuropeAndWorldCup = true };
        setup.Managers.Add(new ManagerSetup { Name = "Trainer", ClubIndex = 5 });
        setup.ToggleClubCompetitions();
        var game = NewGame.Create(ClubDatabase.Parse(data), setup, seed);
        game.Seasons.Continue();
        game.National.AutoNominate();
        return game;
    }

    /// <summary>
    /// Der Kern sortiert nach jedem K.-o.-Termin den Sieger auf den linken Platz; die Übersicht muss die Tore trotzdem dem
    /// Land zuordnen (Probe der Prüfung: Saat 5, vorher 6 von 12 Zeilen falsch).
    /// </summary>
    [Theory]
    [InlineData(5)]
    [InlineData(1)]
    [InlineData(2)]
    public void Rows_ShowGoalsOfTheCountryOnTheSameSide(int seed)
    {
        var game = CreateGame(seed);
        var wm = game.Cups.WorldCup!;
        for (var i = 0; i < 500 && wm.Winner is null; i++)
            game.Seasons.Continue();
        Assert.NotNull(wm.Winner);

        var rows = WorldCupKnockoutScreen.Of(wm).SelectMany(s => s.Rows).ToList();
        var matches = wm.Knockout.SelectMany(r => r).ToList();
        Assert.Equal(matches.Count, rows.Count);
        var swapped = 0;
        foreach (var (row, match) in rows.Zip(matches))
        {
            Assert.True(match.Involves(row.Left) && match.Involves(row.Right));
            var left = row.Left == match.Home ? match.HomeGoals : match.AwayGoals;
            var right = row.Left == match.Home ? match.AwayGoals : match.HomeGoals;
            Assert.Equal((left, right), (row.LeftGoals, row.RightGoals));
            if (row.Left != match.Home)
                swapped++;
        }
        Assert.True(swapped > 0 || seed != 5, "Probe ohne umsortierte Paarung beweist nichts");
    }
}
