using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.National;

/// <summary>
/// Pool +0x13 (Ausländerkennung) und +0x19 (Länderspiele) über Export, Wiedereinlesen und Saisonwechsel
/// (<c>CupsNational.GameState.cs</c>, <c>OriginalExport.Squads.cs</c>, <c>Transfer.PoolNames.cs</c>).
/// </summary>
public sealed class WmPoolfelderTests
{
    private static OriginalSaveGame Read(string file) =>
        OriginalSaveGame.Read(File.ReadAllBytes(TransferOriginalTests.OriginalSave(file)));

    private static GameState Import(OriginalSaveGame save) =>
        GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), seed: 1, resumeTurn: false);

    private static void PlayToNextSeason(GameState game)
    {
        var season = game.Season;
        for (var step = 0; game.Season == season; step++)
        {
            Assert.True(step < 400, "Saisonwechsel nicht erreicht");
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                game.Seasons.StartNextSeason();
            else
                game.Continue();
        }
    }

    private static List<(int Index, bool Foreigner, int Caps)> Fields(GameState game) =>
        game.Transfers.TransferMarket.Pool.OrderBy(s => s.Index).Select(s => (s.Index, s.Player.IsForeigner, s.Player.Caps)).ToList();

    private static void AssertRoundTrip(GameState game)
    {
        var expected = Fields(game);
        var actual = Fields(Import(OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()))));
        Assert.Equal(expected.Count, actual.Count);
        var wrong = expected.Zip(actual).Where(x => x.First != x.Second).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} Plätze anders:\n" + string.Join("\n", wrong));
    }

    /// <summary>Der Export schreibt beide Felder aus dem laufenden Spiel: neues Spiel, vor und nach einem Saisonwechsel.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Export_NeuesSpiel_KennungUndLaenderspieleWieImSpiel(bool worldOnly)
    {
        var setup = new GameSetup();
        if (worldOnly)
            Assert.True(setup.ToggleClubCompetitions());
        setup.Managers.Add(new ManagerSetup { Name = "Joerg", ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, 5);
        Assert.Contains(game.Transfers.TransferMarket.Pool, s => s.Player.IsForeigner); // sonst prüft die Probe nichts
        AssertRoundTrip(game);
        PlayToNextSeason(game);
        Assert.Contains(game.Transfers.TransferMarket.Pool, s => s.Player.IsForeigner && s.Owner == PoolOwner.Free);
        AssertRoundTrip(game);
    }

    /// <summary>Dasselbe an importierten Ständen: nach dem Wechsel zählt der neue Name, nicht das Byte des gelesenen Satzes.</summary>
    [GameDataTheory]
    [InlineData("FILE77.HOK")]
    [InlineData("FILE78.HOK")]
    [InlineData("verlauf/file80-weltkugel/TAG06.HOK")]
    [InlineData("verlauf/file80-weltkugel/TAG07.HOK")]
    public void Export_NachSaisonwechsel_KennungUndLaenderspieleWieImSpiel(string file)
    {
        var game = Import(Read(file));
        AssertRoundTrip(game);
        PlayToNextSeason(game);
        AssertRoundTrip(game);
    }

    /// <summary>
    /// [ORIGINAL] Der Saisonwechsel 0x5ACA0 kopiert nur 0x14 Byte an den Platz (Datei 0x5AED6–0x5AEFC); Pool +0x19 bleibt am Platz stehen
    /// (TAG06 → TAG07: 29 Plätze mit Zähler, 21 davon umbenannt). Im Remake nur mit den Vergleichsschaltern des Verlaufs.
    /// </summary>
    [GameDataFact]
    public void Saisonwechsel_LaenderspieleBleibenAmPlatz_WieTag07()
    {
        var before = Read("verlauf/file80-weltkugel/TAG06.HOK");
        var after = Import(Read("verlauf/file80-weltkugel/TAG07.HOK"));
        Assert.Equal(29, Fields(after).Count(f => f.Caps != 0));
        var names = Import(before).Transfers.TransferMarket.Pool.ToDictionary(s => s.Index, s => s.Player.Name);
        Assert.Equal(21, after.Transfers.TransferMarket.Pool.Count(s => s.Player.Caps != 0 && s.Player.Name != names[s.Index]));

        using var poolNames = TransferMarket.OriginalPoolNames();
        using var slotCounters = TransferMarket.OriginalSlotCounters();
        var game = Import(before);
        PlayToNextSeason(game);
        Assert.Equal(Fields(after).Select(f => (f.Index, f.Caps)), Fields(game).Select(f => (f.Index, f.Caps)));
    }

    /// <summary>
    /// Weitere Wechsel ab TAG07: Auch ein Platz, der nur einen neuen Namen bekommt (kein Tausch mit einem Datenbankspieler), behält seinen
    /// Zähler. [ORIGINAL] wie oben (Datei 0x5AED6–0x5AEFC).
    /// </summary>
    [GameDataFact]
    public void Saisonwechsel_UmbenannterPlatz_BehaeltLaenderspiele()
    {
        using var poolNames = TransferMarket.OriginalPoolNames();
        using var slotCounters = TransferMarket.OriginalSlotCounters();
        var game = Import(Read("verlauf/file80-weltkugel/TAG07.HOK"));
        var renamed = 0;
        for (var change = 0; change < 3; change++)
        {
            Dictionary<int, (string Name, int Caps)> before;
            var season = game.Season;
            var steps = 0;
            do
            {
                Assert.True(steps++ < 400, "Saisonwechsel nicht erreicht");
                before = game.Transfers.TransferMarket.Pool.ToDictionary(s => s.Index, s => (s.Player.Name, s.Player.Caps));
                if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                    game.Seasons.StartNextSeason();
                else
                    game.Continue();
            }
            while (game.Season == season);
            foreach (var slot in game.Transfers.TransferMarket.Pool.Where(s => before.ContainsKey(s.Index)))
            {
                Assert.Equal((slot.Index, before[slot.Index].Caps), (slot.Index, slot.Player.Caps));
                if (slot.Player.Caps != 0 && slot.Player.Name != before[slot.Index].Name)
                    renamed++;
            }
        }
        Assert.True(renamed > 0, "kein umbenannter Platz mit Länderspielen");
    }

    /// <summary>
    /// [ORIGINAL] 0x5ACA0 überspringt freie Plätze, deren Verein (+0x1D) ein Manager führt (Datei 0x5AD3C–0x5AD6E): Name und Kennung
    /// bleiben. Probe: FILE77 Platz 48 PODLAHA, in der Datenbank Ausländer, im Stand +0x13 = 0.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Saisonwechsel_FreierPlatzMitManagerverein_BehaeltKennung(bool managerClub)
    {
        var game = Import(Read("FILE77.HOK"));
        var slot = game.Transfers.TransferMarket.Pool.Single(s => s.Index == 48);
        Assert.Equal(("PODLAHA", PoolOwner.Free, false), (slot.Player.Name, slot.Owner, slot.Player.IsForeigner));
        if (managerClub)
            slot.Club = game.Managers[0].ClubIndex;
        PlayToNextSeason(game);
        slot = game.Transfers.TransferMarket.Pool.Single(s => s.Index == 48);
        if (managerClub)
            Assert.Equal(("PODLAHA", false), (slot.Player.Name, slot.Player.IsForeigner));
        else
            Assert.NotEqual("PODLAHA", slot.Player.Name); // Gegenprobe: sonst wird der Platz umbenannt
    }
}
