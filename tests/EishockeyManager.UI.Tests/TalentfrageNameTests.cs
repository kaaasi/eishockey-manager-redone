using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>Rückfrage „Talent“ im Transfer-Bildschirm.</summary>
public class TalentfrageNameTests
{
    /// <summary>[ORIGINAL] Überschrift ist der Name des Managers am Zug (em.exe Datei 0x46969–0x46971 übergibt DGROUP 0xA70E an 0x4C246).</summary>
    [GameDataFact]
    public void Question_ShowsNameOfManagerOnTurn()
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe1", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "Testname", Head = 1, ClubIndex = 14 });
        d.Host.Start(NewGame.Create(d.Host.Assets.Database, setup, 5));
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();

        Assert.Equal("Probe1", TalentTitle(d));
        d.Press(Key.Escape); // Rückfrage
        d.Press(Key.Escape); // Transfer
        d.NextDay(); // Zugwechsel
        Assert.Equal("Testname", TalentTitle(d));
    }

    private static string TalentTitle(ScreenDriver d)
    {
        d.OpenTile("Transfer");
        d.Click(TransferScreen.TalentButton.X + 5, TransferScreen.TalentButton.Y + 5);
        var dialog = Assert.IsType<TransferScreen>(d.Host.Current).Dialog;
        Assert.Equal(TransferDialog.DialogKind.Talent, dialog!.Kind);
        return dialog.AsDialog().Title;
    }
}
