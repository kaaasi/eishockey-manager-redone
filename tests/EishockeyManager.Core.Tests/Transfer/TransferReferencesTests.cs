using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests.Transfer;

/// <summary>Verweise der Oberfläche nach einem Rücksprung (<see cref="TransferReferences"/>).</summary>
public sealed class TransferReferencesTests
{
    /// <summary>
    /// Ein ausgeschiedener Manager behält seine Vereinsnummer. Führt danach ein anderer Manager den Verein, trifft der Verweis nach dem
    /// Rücksprung (neues Objekt mit denselben Werten) den, der noch spielt – unabhängig von der Reihenfolge, auch für Verweise, die ihn enthalten.
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void FindManager_SkipsDismissedManagerOfSameClub(int dismissed, int playing)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 7 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);
        game.Managers[dismissed].SetDismissed(true);
        game.Managers[dismissed].SetClubIndex(game.Managers[playing].ClubIndex);

        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        var after = loaded.Game!;
        Assert.Same(after.Managers[playing], after.Find(game.Managers[playing]));
        Assert.Same(game.Managers[dismissed], game.Find(game.Managers[dismissed])); // Manager dieses Stands bleibt er selbst

        var listing = game.Transfers.TransferMarket.Listings[0];
        var purchase = after.Find(new TransferPurchase(listing, game.Managers[playing], 0, 1, 0));
        Assert.Same(after.Managers[playing], purchase?.Buyer);
    }
}
