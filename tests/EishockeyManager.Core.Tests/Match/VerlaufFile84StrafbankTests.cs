using EishockeyManager.Core;
using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Freigabe der Strafbank ohne eingetragenen Spieler (<c>SquadResidue.cs</c>): 0x35691 schreibt auf Platz −1 des
/// Managersatzes, den 30. Platz des Satzes davor.
/// </summary>
public sealed class VerlaufFile84StrafbankTests
{
    private const int LastSlot = OriginalSaveGame.SquadSlotsPerManager - 1;

    /// <summary>
    /// [ORIGINAL] Datei 0x35733–0x3579A: In FILE84 laufen am 20.09.1994 zwei Strafen von Manager 1 ohne Eintrag ab (Torhüter); Satz 0
    /// Platz 29 +0x0A = 1 (TAG04). Vorher schrieb das Remake dort nichts. Am Tag davor (TAG02 → TAG03) bleibt der Platz leer.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG02.HOK", "TAG03.HOK", 0)]
    [InlineData("TAG03.HOK", "TAG04.HOK", 1)]
    public void Tag_DreissigsterPlatzWieImOriginal(string from, string to, int dressed)
    {
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/" + to)));
        Assert.Equal(dressed, original.Block("5DC3")[LastSlot * OriginalSaveGame.SquadSlotLength + 0x0A]);
        var exported = Export(VerlaufFile84NachrichtenTests.PlayDay(from));
        for (var record = 0; record < OriginalImport.MarketRecord; record++)
            Assert.Equal(Slot(original, record), Slot(exported, record));
    }

    /// <summary>
    /// [ORIGINAL] Der Satz 0xD095 ist nach dem Programmstart 0 und behält „eingesetzt“ (0xD096) nach der Freigabe; Platz 1 rückt als Kopie
    /// nach und bleibt stehen (Datei 0x357C6–0x35806). Manager 0 schreibt nicht auf einen Kaderplatz.
    /// </summary>
    [GameDataFact]
    public void Freigabe_OhneEintrag_SchreibtLetztesEingesetzt()
    {
        var game = Import();
        Assert.Equal(0, Dressed(game, 0));

        var record = PenaltyBoxRecord.Of(game, 1);
        record.Return(0); // Torhüterstrafe vor jeder Spielerstrafe: 0xD096 = 0
        Assert.Equal(0, Dressed(game, 0));

        record.Enter(0);
        record.Return(0); // Spieler zurück; Platz 0 = Kopie von Platz 1 (0)
        record.Return(0);
        Assert.Equal(0, Dressed(game, 0));

        record.Enter(1);
        record.Return(1);
        record.Return(1);
        Assert.Equal(1, Dressed(game, 0));

        PenaltyBoxRecord.Of(game, 0).Enter(1);
        PenaltyBoxRecord.Of(game, 0).Return(1);
        PenaltyBoxRecord.Of(game, 0).Return(1);
        Assert.Equal([0, 0, 0], Enumerable.Range(1, 3).Select(m => Dressed(game, m)));

        // Ein HOK trägt den Satz nicht (Programmstart: 0), der Spielstand des Remakes schon.
        PenaltyBoxRecord.Of(game, 1).Enter(0);
        PenaltyBoxRecord.Of(game, 1).EndDay();
        game.Squads.WriteBeforeFirstSlot(1, dressed: false);
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(0, Dressed(loaded, 0));
        PenaltyBoxRecord.Of(loaded, 1).Return(0);
        Assert.Equal(1, Dressed(loaded, 0));
    }

    /// <summary>
    /// Nahtlos und nach dem Laden weitergespielt bleibt derselbe Stand: TAG05, drei Tage, dann ein vierter mit einer Freigabe ohne
    /// Eintrag (vorher Satz 0 Platz 29 +0x0A 1 gegen 0, weil „eingesetzt“ des zuletzt Bestraften nicht im Spielstand stand).
    /// </summary>
    [GameDataFact]
    public void Freigabe_OhneEintrag_NachDemLadenWieNahtlos()
    {
        var seamless = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG05.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed, originalValue: true);
        for (var i = 0; i < 3; i++)
            seamless.Continue();
        var loaded = SaveGame.Load(SaveGame.Save(seamless)).Game!;
        seamless.Continue();
        loaded.Continue();
        Assert.Equal(SaveGame.Save(seamless), SaveGame.Save(loaded));
    }

    private static GameState Import() => GameState.ImportOriginal(
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/TAG03.HOK"))),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed, originalValue: true);

    private static OriginalSaveGame Export(GameState game) =>
        OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    private static int Dressed(GameState game, int record) =>
        Export(game).Block("5DC3")[record * 0x618 + LastSlot * OriginalSaveGame.SquadSlotLength + 0x0A];

    private static string Slot(OriginalSaveGame save, int record) => Convert.ToHexString(
        save.Block("5DC3").AsSpan(record * 0x618 + LastSlot * OriginalSaveGame.SquadSlotLength, OriginalSaveGame.SquadSlotLength));
}
