using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spiele des Nationalteams (Freundschaftsspiel, WM) zählen Spiele, Tore, Vorlagen und Strafen bei den Spielern der
/// Aufstellung des Bundestrainers; Torhüterminuten und Gegentore zählen sie nicht (die zählt nur der Ligateil).
/// Ohne die Zählung blieben alle Kadersummen 0.
/// </summary>
public class NationalCountersTests
{
    [Fact]
    public void Friendly_CreditsTheNationalLineup()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        var lineup = coach.Lineup();
        var opponent = coach.Nation == NationalTeams.First ? NationalTeams.First + 1 : NationalTeams.First;
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(opponent, home: true));

        var match = coach.Friendlies[^1];
        var own = match.Home == coach.Nation ? match.HomeGoals : match.AwayGoals;
        var against = match.Home == coach.Nation ? match.AwayGoals : match.HomeGoals;
        Assert.All(lineup.Players, p => Assert.True(p.Games > 0, $"{p.Name} ohne Spiel"));
        // [ORIGINAL] Gegentore zählt 0xA3F7 nur bei Wettbewerbscode 7 (Liga, Datei 0x0A3FD);
        // das Freundschaftsspiel hat Code 0xD (Datei 0x30390) – vorher hier `against`.
        Assert.True(against >= 0);
        Assert.Equal(0, lineup.Goalkeeper!.GoalsAgainst);
        // [ORIGINAL] Torhüterminuten zählt 0x874D nur aus der Minutenschleife der Ligen (Datei 0x37F8B); das Freundschaftsspiel
        // läuft über die Zeilen (Datei 0x38428 ruft nur die Energie) – vorher hier 60 oder 70.
        Assert.Equal(0, lineup.Goalkeeper.GoalieMinutes);
        Assert.InRange(lineup.Players.Sum(p => p.Goals), 0, own);
    }

    [Fact]
    public void WorldCup_CreditsTheNationalLineupWithoutGoalieCounters()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        // [ORIGINAL] Der WM-Lauf rechnet über 0x36B5D mit Ligamaske 0 ab (Datei 0x30F58–0x30F65): Torhüterminuten zählt 0x874D nur
        // im Ligateil (Datei 0x37F8B), Gegentore 0xA3F7 nur bei Wettbewerbscode 7. DOSBox-Beleg FILE18 → WM-Tag 1: Torhüter mit
        // Spiel, Satz 5 +0x03 und Poolfelder +0x1B/+0x1F bleiben 0.
        var keeperSlot = coach.Lineup().Goalkeeper!;
        var keeper = coach.SourceOf(keeperSlot);
        var lineup = coach.Lineup().Players.ToList();
        var sources = lineup.Select(coach.SourceOf).ToList();
        var before = (keeper.GoalieMinutes, keeper.GoalsAgainst, keeperSlot.GoalieMinutes, keeperSlot.GoalsAgainst);
        for (var guard = 0; keeperSlot.EuropeGames == 0 && guard < 400 && game.National.NationalCoach is not null; guard++)
            game.Seasons.Continue();
        Assert.True(keeperSlot.EuropeGames > 0, "WM-Spiel des Bundestrainers nicht erreicht");
        Assert.Equal(before, (keeper.GoalieMinutes, keeper.GoalsAgainst, keeperSlot.GoalieMinutes, keeperSlot.GoalsAgainst));
        // A628: [ORIGINAL] Spiele der WM bucht 0x544C0 am Kaderplatz des Satzes 5 (Datei
        // 0x5492E–0x5499E), nicht am Vereinsplatz – vorher hier „> 0“ (Ligazähler am Spieler).
        Assert.Equal(0, sources.Sum(p => p.Games));
        Assert.True(lineup.Sum(p => p.EuropeGames) > 0, "Satz 5 zählt die WM-Spiele nicht");
    }
}
