using System.Reflection;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Export mit mehr als 24 offenen Nachrichten (<see cref="OriginalImport.MessageSlots"/>): zuerst die zu einem offenen Angebot, dann die
/// neuesten; für entfallene bleibt Pool +0x1E = 0. Mit und ohne Sätze eines importierten Stands.
/// </summary>
public sealed class HokNachrichtenauswahlTests
{
    private const int Slots = OriginalImport.MessageSlots;

    private static GameState Game(bool imported)
    {
        var game = GameState.ImportOriginal(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE05.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 4711, resumeTurn: false);
        Assert.Equal(0, game.Finances.MessagesStored);
        if (!imported)
            typeof(FinanceModule).GetField("_messageResidue", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game.Finances, null);
        return game;
    }

    private static void Offer(GameState game, Player player)
    {
        player.SetNotice(ContractNotice.Offered);
        Assert.NotNull(game.Finances.NotifyAbout(game.Managers[0], player, $"{player.Name} bietet Ihnen an,", "zu verlängern."));
    }

    private static (List<string> Texts, Dictionary<Player, int> Marks) Export(GameState game)
    {
        var saved = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        var block = saved.Block("D294");
        var pool = saved.Block("far:8253");
        var texts = new List<string>();
        for (var k = 0; k < Slots; k++)
        {
            var r = block.AsSpan(k * OriginalImport.MessageRecordLength, OriginalImport.MessageRecordLength);
            if (r[0] == 0)
                continue;
            texts.Add(OriginalImport.MessageLines(r)[1]);
            if ((r[0] & 8) == 0)
                Assert.Equal(k + 1, pool[OriginalSaveGame.PoolRecordLength * r[2] + 0x1E]);
        }
        return (texts, game.Transfers.PoolIndices().ToDictionary(p => p.Key, p => (int)pool[OriginalSaveGame.PoolRecordLength * p.Value + 0x1E]));
    }

    /// <summary>Drei Angebote sind die ältesten von 40 Nachrichten: Sie stehen im Export, dazu die 21 neuesten Meldungen.</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void MoreThanTwentyFour_OffersFirst_ThenNewest(bool imported)
    {
        var game = Game(imported);
        var players = game.Clubs[game.Managers[0].ClubIndex].Players.Take(3).ToList();
        foreach (var player in players)
            Offer(game, player);
        for (var i = 0; i < 37; i++)
            Assert.NotNull(game.Finances.Notify(game.Managers[0], $"Meldung {i}"));
        Assert.Null(game.Finances.Notify(game.Managers[0], "zu viel"));

        var (texts, marks) = Export(game);

        Assert.Equal(Slots, texts.Count);
        Assert.Equal(players.Select(p => $"{p.Name} bietet Ihnen an,").Concat(Enumerable.Range(16, 21).Select(i => $"Meldung {i}")).Order(), texts.Order());
        Assert.All(players, p => Assert.InRange(marks[p], 1, Slots));
        Assert.Equal(40, game.Finances.MessagesStored); // der Export ändert den Posteingang nicht
    }

    /// <summary>Mehr als 24 Angebote: Die neuesten stehen im Export, für die übrigen bleibt Pool +0x1E 0.</summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void MoreOffersThanSlots_DroppedOnesHaveNoPoolMark(bool imported)
    {
        var game = Game(imported);
        var players = game.Clubs[game.Managers[0].ClubIndex].Players.Take(25).ToList();
        Assert.Equal(25, players.Count);
        foreach (var player in players)
            Offer(game, player);
        Assert.NotNull(game.Finances.Notify(game.Managers[0], "Meldung"));

        var (texts, marks) = Export(game);

        Assert.Equal(players.Skip(1).Select(p => $"{p.Name} bietet Ihnen an,").Order(), texts.Order());
        Assert.Equal(0, marks[players[0]]);
        Assert.All(players.Skip(1), p => Assert.InRange(marks[p], 1, Slots));
    }

    /// <summary>Sinkt die Zahl wieder auf 24, stehen alle offenen Nachrichten in den Sätzen, auch die vorher entfallenen.</summary>
    [GameDataFact]
    public void AfterRemoval_DroppedMessagesReturn()
    {
        var game = Game(imported: true);
        var players = game.Clubs[game.Managers[0].ClubIndex].Players.Take(10).ToList();
        foreach (var player in players)
            Offer(game, player);
        for (var i = 0; i < 20; i++)
            game.Finances.Notify(game.Managers[0], $"Meldung {i}");
        Assert.DoesNotContain("Meldung 0", Export(game).Texts);
        foreach (var player in players)
            game.Finances.RemoveMessagesOf(player);
        var (texts, marks) = Export(game);
        Assert.Equal(Enumerable.Range(0, 20).Select(i => $"Meldung {i}").Order(), texts.Order());
        Assert.All(players, p => Assert.Equal(0, marks[p]));
    }
}
