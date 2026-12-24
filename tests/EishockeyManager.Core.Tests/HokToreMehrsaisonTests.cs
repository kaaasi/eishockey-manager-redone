using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Mehrsaisonprobe der Zähler aus <c>MatchEngine.Statistics.cs</c>, <c>MatchEngine.PenaltyBox.cs</c>, dem Markt-Platz der
/// Poolangebote und der Länderwanderung: vier Saisonwechsel ab dem importierten Verlauf FILE52, passiver und aktiver Manager.
/// </summary>
public sealed class HokToreMehrsaisonTests
{
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void FourSeasonChanges_CountersStayConsistent(bool active)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file52/TAG02.HOK")));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), 4711);
        var own = game.Clubs[game.Managers[0].ClubIndex];
        var season = game.Season;
        var changes = 0;
        var vacantGoals = 0;
        RngTwinProbeTests.Run(game, active, afterStep: g =>
        {
            // Nach jedem Tag: Strafbank des Managervereins leer (Datei 0x550A0), Merker [0xE2A7] ein Kaderplatz.
            Assert.Equal(0, own.Tactics.MatchPenaltyBox & 0x77);
            Assert.InRange(g.Matches.ScorerRegister.Slot, 0, OriginalSaveGame.SquadSlotsPerManager - 1);
            // Länder genau einmal in der Wanderung, in der Folge ihrer Sätze.
            var nations = MatchEngine.DriftOrder(g).Where(c => c.Index >= NationalTeams.First).Select(c => c.Index).ToList();
            Assert.Equal(OriginalExport.NationRecords(g), nations);
            if (g.Season != season)
            {
                season = g.Season;
                changes++;
            }
            else if (g.Cups.PlayedMatchDays % 10 != 0)
                return;
            var exported = OriginalSaveGame.Read(OriginalExport.Export(g, raw));
            vacantGoals = Math.Max(vacantGoals, exported.Block("far:8253")[0x1B]);
            var listings = g.Transfers.TransferMarket.Listings.ToList();
            for (var k = 0; k < Math.Min(listings.Count, OriginalSaveGame.SquadSlotsPerManager); k++)
                if (listings[k].FromPool)
                    Assert.True(OriginalImport.SquadSlot(exported, OriginalImport.MarketRecord, k)[0x1C..0x28].IndexOfAnyExcept((byte)0) < 0);
            var loaded = SaveGame.Load(SaveGame.Save(g)).Game!;
            Assert.Equal(g.Matches.ScorerRegister.Slot, loaded.Matches.ScorerRegister.Slot);
        });
        Assert.Equal(4, changes);
        Assert.True(vacantGoals >= 2, "keine Tore auf dem freien Managersatz gezählt");
    }
}
