using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// [ORIGINAL] Beim Öffnen der Stärken rechnet 0x952C auch die Werte des Bundestrainers neu (Datei 0x5122A–0x51236, Nachbildung
/// <c>b29_staerken.py</c>). Das Remake zeigt sie nur; gespeichert wird erst beim Verlassen der Aufstellung und im Tageslauf.
/// </summary>
public class StaerkenBundestrainerTests
{
    [Fact]
    public void OpeningStrengths_ShowsCurrentCoachLineup_WithoutStoringIt()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Continue();
        game.National.AutoNominate();
        var coach = game.National.NationalCoach!;
        coach.Assign(LineupSlot.Goalkeeper, coach.Rows.First(p => p.Role == PlayerRole.Goalkeeper && p.Available));
        for (var i = 0; i < 3; i++)
            coach.Assign(LineupSlot.Forward(0, i), coach.Rows.First(p => p.Role == PlayerRole.Forward && p.Available && !coach.Formation.Players.Contains(p)));
        game.National.OnNationalLineupLeft();
        var germany = game.Clubs[NationalTeams.Germany];
        StrengthRow Row(bool current) => StrengthTable.Compute(game, [germany], StrengthView.Sturm, exchangeSort: true, currentCoachLineup: current).Single();
        Assert.Equal(Row(false), Row(true));

        var stored = Row(false);
        foreach (var p in coach.Formation.Players)
            p.SetForm(p.Form + 9);
        Assert.Equal(stored, Row(false));
        var shown = Row(true);
        Assert.True(shown.Form > stored.Form);
        Assert.Equal(stored, Row(false)); // Anzeige speichert nichts
        game.National.OnNationalLineupLeft();
        Assert.Equal(shown, Row(false));
    }

    /// <summary>Andere Länder und Vereine zeigen dieselben Werte wie ohne den Schalter.</summary>
    [Fact]
    public void OtherTeams_AreUnchanged()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Continue();
        game.National.AutoNominate();
        foreach (var club in game.Clubs.Where(c => c.Index != NationalTeams.Germany && c.Index <= NationalTeams.Last))
            Assert.Equal(StrengthTable.Compute(game, [club], StrengthView.Gesamt), StrengthTable.Compute(game, [club], StrengthView.Gesamt, currentCoachLineup: true));
    }
}
