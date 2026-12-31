using EishockeyManager.Tests.Support;
using EishockeyManager.Core;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;

namespace EishockeyManager.UI.Tests;

/// <summary>Jugendteams, Nachrichtenleiste und Posteingang mit den Originaldateien (ohne „gamedata“ übersprungen).</summary>
public class YouthInboxScreenTests
{
    [GameDataFact]
    public void YouthBars_SetFunding()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Jugend");
        Assert.IsType<YouthScreen>(d.Host.Current);
        var youth = d.Host.View.Game.Finance(d.Host.View.Game.ActiveManager).Youth;

        d.Click(YouthScreen.Bar(0).Right - 1, YouthScreen.Bar(0).Y + 4);
        d.Click(YouthScreen.Bar(2).X + 7, YouthScreen.Bar(2).Y + 4);
        Assert.Equal(10_000, youth[0].Funding);
        Assert.Equal(4_000, youth[2].Funding); // ⌊7 · 40.000 / 70 / 2.000⌋ · 2.000
        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>
    /// A328: Der „Spion“ gehört nur zur Transferliste (em.exe Datei 0x465F1, DGROUP 0x1339); ein Klick in
    /// das Fenster „Jugendteams“ fragt nichts und verändert nichts.
    /// </summary>
    [GameDataFact]
    public void ChartWindow_HasNoTalentSearch()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Jugend");
        Assert.IsType<YouthScreen>(d.Host.Current);
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        var money = me.Money;

        d.Click(150, 100);
        Assert.Null(game.Finance(me).TalentSearch);
        Assert.Equal(money, me.Money);
        Assert.IsType<YouthScreen>(d.Host.Current); // nur die rechte Taste schließt (em.exe Datei 0x3A85C)
    }

    [GameDataFact]
    public void NewsBar_OpensInbox_WhereQuestionsAreAnswered()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        var message = game.Finances.Notify(me, "Testmeldung", "zweite Zeile")!;
        d.Host.Current!.Enter(); // Menü neu aufbauen: das Kennzeichen „neue Nachricht“ zeigt die Leiste (0x4527C)
        Assert.Equal(0, NewsBar.Shown(game));
        d.Frame();
        // Zeichnen der Leiste ändert nichts (AGENTS.md §4); kein Feld „gelesen“

        d.Click(100, 210);
        var inbox = Assert.IsType<InboxScreen>(d.Host.Current);
        Assert.Same(message, Assert.Single(inbox.Page));
        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);

        // Frage: Vertragsverlängerung
        game.Finances.Ads(me).Offers[AdSlotKind.Fernsehen][1] = new SponsorOffer(AdSlotKind.Fernsehen, 1, 1, 1, 12_000);
        var contract = game.Finances.AcceptOffer(me, new AdSlot(AdSlotKind.Fernsehen), 1)!;
        game.Finances.Ads(me).WritableContracts.Remove(contract);
        var question = new Message { Kind = MessageKind.SponsorRenewal, Day = game.Day, Lines = ["Möchten Sie den Vertrag mit", "4 SAT verlängern ?"], Contract = contract };
        game.Finance(me).WritableInbox.Add(question);

        // Die Kachel „Neuer“ öffnet die Spielvorbereitung; der Posteingang kommt über die Nachrichtenleiste (oben belegt).
        d.Host.Show(new InboxScreen(d.Host, d.Host.Current!));
        Assert.IsType<InboxScreen>(d.Host.Current);
        var yes = InboxScreen.YesButton(0);
        d.Click(yes.X + 5, yes.Y + 5);
        Assert.False(question.IsQuestion);
        Assert.NotNull(game.Finances.Ads(me).ContractAt(new AdSlot(AdSlotKind.Fernsehen)));
    }
}
