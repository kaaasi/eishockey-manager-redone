using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>Folge der Nachrichten nach dem Laden eines HOK im Zug von Manager 0.</summary>
public sealed class HokNachrichtenfolgeTests
{
    /// <summary>
    /// [ORIGINAL] Datei 0x54E45 und 0x54EA2–0x54EA9: Auch nach dem Laden ordnet 0x4B127 die Nachrichten vor dem Menü von Manager 0, nicht im
    /// Zug eines anderen Managers. Die Schlüssel (+1) der Sätze sind dafür verdreht.
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(1)]
    public void Load_InMenuOfFirstManager_SortsMessages(int turn)
    {
        const int length = OriginalImport.MessageRecordLength;
        var folder = Path.GetDirectoryName(OriginalImportTests.OriginalSave("FILE20.HOK"))!;
        var tested = 0;
        foreach (var file in Directory.EnumerateFiles(folder, "*.HOK", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var save = OriginalSaveGame.Read(File.ReadAllBytes(file));
            var block = save.Block("D294");
            // Sätze von Manager 0 ohne Spieler (+0: Bit 3, untere Bits = Manager), dem Manager am Zug zugeschrieben.
            var records = Enumerable.Range(0, FinanceModule.MessageCapacity).Where(k => (block[k * length] & 0x0F) == 8).ToList();
            if (records.Count < 2 || save.Block("0386")[0] <= turn)
                continue;
            for (var k = 0; k < records.Count; k++)
            {
                block[records[k] * length] |= (byte)turn;
                block[records[k] * length + 1] = (byte)(20 + k); // aufsteigend, das Original zeigt absteigend
            }
            save.Block("A70E")[0] = (byte)turn;
            var game = GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), 4711, resumeTurn: true);
            if (!game.HasMainPathMenus(game.CurrentDay) || game.CurrentManager != turn)
                continue;
            var keys = game.Finances.Inbox(game.Managers[turn]).Reverse().Where(m => m.Player is null).Select(m => m.Day).ToList();
            Assert.True(keys.Count >= 2, file);
            Assert.Equal(turn == 0 ? keys.OrderDescending() : keys.Order(), keys);
            tested++;
        }
        Assert.True(tested > 0, "kein passender Stand");
    }
}
