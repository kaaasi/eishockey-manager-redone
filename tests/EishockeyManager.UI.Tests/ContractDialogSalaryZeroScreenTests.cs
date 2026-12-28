using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Anzeige im Verhandlungsfenster (A117, DOSBox-Bild <c>file76_11</c>).</summary>
public class ContractDialogSalaryZeroScreenTests
{
    /// <summary>
    /// A117: Eingabe 0 im Gehaltsfeld zeigt „0 DM“ (Bild <c>file76_11</c>: A.KRINNER, „Gehalt / Monat : 0 DM“); die 0 bleibt im Feld.
    /// „Mach' ich!“ ersetzt sie durch das bisherige Gehalt und lässt den Spieler entscheiden (Datei 0x4AC57, <c>ContractFieldsTests</c>).
    /// </summary>
    [GameDataFact]
    public void ContractDialog_SalaryZero_ShowsZeroDm()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var p = game.Clubs[game.ActiveManager.ClubIndex].Players[0];
        var rect = ContractsScreen.DialogRect(24);

        var typed = new ContractDialog(p, rect, ContractFields.Open(2, 30_000), 0, () => 0, (fields, _) => fields, () => null);
        var field = typed.SalaryField;
        typed.Update(new InputState { MouseX = field.X + 2, MouseY = field.Y + 2, LeftClick = true });
        typed.Update(new InputState { Text = "0" });
        var enter = new InputState();
        enter.Keys.Add(Key.Enter);
        typed.Update(enter);
        Assert.Equal(0, typed.Salary);

        // Gleiches Bild wie ein Fenster, dessen Gehalt ohne Eingabe 0 DM ist.
        var zero = new ContractDialog(p, rect, ContractFields.Open(2, 0), 0, () => 0, (fields, _) => fields, () => null);
        var a = new Surface();
        var b = new Surface();
        typed.Draw(a, d.Host.Assets);
        zero.Draw(b, d.Host.Assets);
        Assert.Equal(b.Pixels, a.Pixels);
    }
}
