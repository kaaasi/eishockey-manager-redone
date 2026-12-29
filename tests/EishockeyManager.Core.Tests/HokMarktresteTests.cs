using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Reste freigegebener Markt-Plätze hinter der Liste (<c>SquadResidue.cs</c>, 0x425B6 mit letztem Platz 10).
/// </summary>
public sealed class HokMarktresteTests
{
    private const int Seed = 4711;
    private const int Length = OriginalSaveGame.SquadSlotLength;

    private static string Slot(OriginalSaveGame save, int k) =>
        Convert.ToHexString(save.Block("5DC3").AsSpan(OriginalImport.MarketRecord * 0x618 + k * Length, Length));

    private static (GameState Game, OriginalSaveGame Original, byte[] Raw) Import(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        return (GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed), original, raw);
    }

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export hinter der Liste Nullen; das Original trägt dort die Kopie des zuletzt aufgerückten
    /// Platzes mit +0x0F = 0 (FILE41 Platz 10, FILE43/FILE43A Plätze 8–10, FILE44A/FILE46 Plätze 7–10; je 14 Byte, Regeln
    /// „ungenutzte Marktplätze“ +0x0E, +0x10–0x14, +0x19, +0x28–0x2F).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE41.HOK")]
    [InlineData("FILE43.HOK")]
    [InlineData("FILE43A.HOK")]
    [InlineData("FILE44A.HOK")]
    [InlineData("FILE44B.HOK")]
    [InlineData("FILE46.HOK")]
    public void Export_KeepsResidueBehindList(string file)
    {
        var (game, original, raw) = Import(file);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        var residues = 0;
        for (var k = game.Transfers.TransferMarket.Listings.Count; k <= TransferMarket.LastMarketSlot; k++)
        {
            Assert.Equal(Slot(original, k), Slot(exported, k));
            if (Slot(original, k) != new string('0', 2 * Length))
                residues++;
        }
        Assert.True(residues > 0, "Stand ohne Rest hinter der Liste");
    }

    /// <summary>
    /// [ORIGINAL] Der Spieler auf dem Markt-Platz ist nicht eingesetzt (+0x0A = 0, Datei 0x47093), auch nicht nach der Rückkehr in den Kader
    /// (FILE84 HOHENADL, Export Verlauf FILE84 Tag 1 Satz 0 Platz 10). Im Kader des Hilfsaufbaus kann er dagegen als Ersatz eingesetzt
    /// sein, je nach dessen Zufallsfolge; der Test stellt diesen Fall vor der Übernahme von Hand her.
    /// </summary>
    [GameDataFact]
    public void MarketPlayerDressedBeforeImport_ReturnsUndressed()
    {
        var (game, original, raw) = Import("FILE84.HOK");
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var player = game.Transfers.TransferMarket.Listings.Single(l => l.Seller == game.Managers[0]).Player;
        PlayerFactory.InsertSlot(club, player, managerSquad: true);
        if (club.DressedCount >= Club.MaxDressed)
            Assert.Equal(LineupResult.Undressed, club.Undress(club.Dressed.First(p => !club.Lineup.Contains(p))));
        Assert.Equal(LineupResult.Dressed, club.Dress(player));

        game.Squads.ApplySquad(original, club, 0, OriginalImport.ClubIndices(original, ClubDatabase.Parse(raw)), []);

        Assert.DoesNotContain(player, club.Players);
        PlayerFactory.InsertSlot(club, player, managerSquad: true);
        Assert.False(club.IsDressed(player));
    }

    /// <summary>
    /// [ORIGINAL] Freigabe eines Platzes vor Platz 10 (FILE41: zehn Angebote, Rest auf Platz 10): die Plätze dahinter rücken auf,
    /// der Rest von Platz 10 steht danach auf Platz 9 und 10 (wie FILE43). Spielstand sichern und laden behält ihn.
    /// </summary>
    [GameDataFact]
    public void Removal_MovesResidueForward()
    {
        var (game, original, raw) = Import("FILE41.HOK");
        var market = game.Transfers.TransferMarket;
        Assert.Equal(10, market.Listings.Count);
        var residue = Slot(original, 10);
        Assert.NotEqual(new string('0', 2 * Length), residue);

        market.Unlist(market.Listings[3], game);

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(residue, Slot(exported, 9));
        Assert.Equal(residue, Slot(exported, 10));
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        var again = OriginalSaveGame.Read(OriginalExport.Export(loaded, raw));
        Assert.Equal(residue, Slot(again, 9));
        Assert.Equal(residue, Slot(again, 10));
    }

    /// <summary>
    /// [ORIGINAL] Ist Platz 10 belegt, bleibt nach einer Freigabe sein Bild mit +0x0F = 0 stehen (0x426B2; FILE41: Platz 10 =
    /// Platz 9 ohne Poolindex). Gilt für die Rücknahme eines eigenen Angebots wie für den Listenwechsel.
    /// </summary>
    [GameDataFact]
    public void Removal_OfFullMarket_LeavesImageOfLastSlot()
    {
        var (game, _, raw) = Import("FILE41.HOK");
        var market = game.Transfers.TransferMarket;
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        // Ein Stürmer: 0x42CB1 sortiert nach Spielerart ein (Transfer.MarketSlot.cs), er steht hinter der Liste.
        var player = club.Players.Where(p => p.Role == PlayerRole.Forward).First(p => market.Offer(game, manager, p) == TransferResult.Accepted);
        Assert.Equal(TransferMarket.MaxListings, market.Listings.Count);
        Assert.Same(player, market.Listings[TransferMarket.LastMarketSlot].Player);
        var image = game.Transfers.MarketSlotImage(market.Listings[TransferMarket.LastMarketSlot]);
        Assert.NotEqual(0, image[0x0F]);
        image[0x0F] = 0;

        market.Unlist(market.Listings[0], game);

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(image), Slot(exported, 10));
        Assert.Equal(player.Name, market.Listings[9].Player.Name);
        Assert.NotEqual(0, exported.Block("5DC3")[OriginalImport.MarketRecord * 0x618 + 9 * Length + 0x0F]);
    }

    /// <summary>
    /// [ORIGINAL] 0x42CB1 (Datei 0x42DCD–0x42E22): Kommt ein Torhüter vor die Verteidiger, rücken die folgenden Plätze bis Platz 10
    /// samt den Resten hinter der Liste um einen nach hinten; der Rest von Platz 10 geht
    /// verloren.
    /// </summary>
    [GameDataFact]
    public void Offer_SortedIn_MovesResidueBackward()
    {
        var (game, _, raw) = Import("FILE43.HOK");
        var market = game.Transfers.TransferMarket;
        var manager = game.Managers[0];
        var count = market.Listings.Count;
        Assert.InRange(count, 1, TransferMarket.LastMarketSlot - 1);
        Assert.Contains(market.Listings, l => l.Player.Role != PlayerRole.Goalkeeper);
        var keepers = market.Listings.TakeWhile(l => l.Player.Role == PlayerRole.Goalkeeper).Count();
        // Reste unterscheidbar machen: Platz k trägt k in +0x10.
        for (var k = count; k <= TransferMarket.LastMarketSlot; k++)
        {
            var marked = new byte[Length];
            marked[0x10] = (byte)k;
            market.SetMarketResidue(k, marked);
        }
        var keeper = game.Clubs[manager.ClubIndex].Players.First(p => p.Role == PlayerRole.Goalkeeper);

        Assert.Equal(TransferResult.Accepted, market.Offer(game, manager, keeper));

        Assert.Same(keeper, market.Listings[keepers].Player);
        var squad = OriginalSaveGame.Read(OriginalExport.Export(game, raw)).Block("5DC3");
        for (var k = count + 1; k <= TransferMarket.LastMarketSlot; k++)
            Assert.Equal(k - 1, squad[OriginalImport.MarketRecord * 0x618 + k * Length + 0x10]);
    }
}
