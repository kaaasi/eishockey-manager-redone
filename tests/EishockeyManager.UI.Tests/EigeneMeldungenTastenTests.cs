using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Meldungen, die es nur im Remake gibt, schließen auch mit Enter und Escape; die Taste wirkt danach nicht weiter. Meldungen des Originals
/// bleiben beim Linksklick (0x4C246).
/// </summary>
public sealed class EigeneMeldungenTastenTests
{
    private static InputState Pressed(Key key)
    {
        var input = new InputState();
        input.Keys.Add(key);
        return input;
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    public void OwnMessage_ClosesPageByPage_OriginalMessageStays(Key key)
    {
        var box = new MessageBox();
        box.ShowOwn("1", "2", "3", "4", "5");
        Assert.True(box.Update(Pressed(Key.Space)));
        Assert.Equal(4, box.Lines.Count);
        Assert.True(box.Update(Pressed(key)));
        Assert.Equal(["5"], box.Lines);
        Assert.True(box.Update(Pressed(key)));
        Assert.False(box.Visible);

        box.Show("Meldung", "des Originals");
        Assert.True(box.Update(Pressed(key)));
        Assert.True(box.Visible);
    }

    /// <summary>
    /// Kauf bis „Ihr Angebot wurde angenommen !“ (em.exe zeigt den Text nirgends), Enter bzw. Escape: Meldung zu, Transferliste bleibt, kein neues
    /// Fenster, Spielstand gleich. Vorher schloss nur ein Klick.
    /// </summary>
    [GameDataTheory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    public void AcceptedPurchase_KeyClosesMessageOnly(Key key)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Game;
        game.ActiveManager.SetMoney(50_000_000);
        d.OpenTile("Transfer");
        var screen = Assert.IsType<TransferScreen>(d.Host.Current);
        var index = game.Transfers.TransferMarket.Listings.ToList().FindIndex(l => l.Seller is null && !l.IsFreeAgent);
        var listing = game.Transfers.TransferMarket.Listings[index];
        var buy = TransferScreen.EntryBuy(index);
        d.Click(buy.X + 5, buy.Y + 2);
        d.Type((listing.Price * 2).ToString());
        d.Press(Key.Enter);
        Assert.NotNull(screen.Contract);
        d.Press(Key.Enter); // „Mach' ich!“ zur Forderung
        if (screen.Dialog is not null)
            d.Press(Key.Escape); // Sponsorzuschuss: „Lieber nicht.“
        Assert.Equal(TransferMarket.Message(TransferResult.Accepted), screen.Message.Lines);

        var save = SaveGame.Save(game);
        d.Press(key);
        Assert.False(screen.Message.Visible);
        d.Frames(3);
        Assert.Same(screen, d.Host.Current);
        Assert.Null(screen.Dialog);
        Assert.Null(screen.Contract);
        Assert.False(screen.Message.Visible);
        Assert.Equal(save, SaveGame.Save(game));
    }

    /// <summary>
    /// Laden/Sichern: Die eigene Meldung zu einem unzulässigen Namen schließt mit der Taste; Enter lädt nicht noch einmal, Escape bricht den Dialog
    /// nicht ab.
    /// </summary>
    [GameDataTheory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    public void SaveLoadOwnMessage_KeyClosesMessageOnly(Key key)
    {
        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = Path.Combine(Path.GetTempPath(), "em-meldung-" + Guid.NewGuid().ToString("N")); // entsteht nicht: nichts wird gesichert
        context.AutoSaveOverride = false;
        d.StartNewGame();
        var menu = d.Host.Current!;
        var screen = new SaveLoadScreen(d.Host, menu, SaveLoadMode.Load);
        d.Host.Show(screen);
        d.Frame();
        d.Type("con");
        d.Press(Key.Enter);
        Assert.Equal(["Dieser Name ist nicht erlaubt !"], screen.MessageLines);
        d.Press(key);
        Assert.Empty(screen.MessageLines);
        d.Frames(3);
        Assert.Empty(screen.MessageLines);
        Assert.Same(screen, d.Host.Current);
    }
}
