using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Gedeutete Restfelder des HOK (<c>ApplyInterpretedFields</c>): Anzeigereihen DGROUP 0xA88D,
/// Block des Taktikbildschirms DGROUP 0xCAE3, Byte DGROUP 0x22C,
/// Unterlegener des DEB-Pokal-Endspiels DGROUP 0x38B, Managerwert 965B+0xF0 (<c>ManagerResidue.cs</c>).
/// </summary>
public sealed class HokRestfelderTests
{
    private const int Seed = 4711;

    /// <summary>
    /// [ORIGINAL] Vorher schrieb der Export 0xA88D–0xA890 = 0 (FILE03: Original 02 FF FF FF, FILE76: 0C 11 FF FF), 0xCAE3 = 0
    /// (FILE33: Manager 0 Block 1), 0x22C nicht (FILE18: 1) und 0x38B = 0 (FILE44A, FILE46: Satz 1, Unterlegener des
    /// DEB-Pokal-Endspiels) und
    /// den Managerwert 965B+0xF0 = 0 (FILE03 17, FILE14 100, FILE38 13). Runden 0x5CF3: ohne Pokal im Remake 0 statt 1 (FILE10
    /// Europapokal, FILE11 DEB-Pokal), 0x5CF5 = 0 statt 3 nach den ersten Play-offs (FILE14, FILE22); 0x7AD = 1 statt 0 in der
    /// zweiten Saison ohne DEB-Pokal (FILE21). 0xA8A0 = Monat statt Monat des letzten Tageslaufs (FILE13/FILE16: 0 statt 8), 0xCFFB = 0 statt
    /// 0x10 nach dem Halbfinale der WM (FILE20), Freundschaftsspiele des letzten Amts 0 statt Deutschland – Schweden 2:1 (FILE21), Zug 0xA70E/0xA70D
    /// = 0 statt 5 im Modus „nur Weltkugel“ (FILE11, FILE21), Über-/Unterzahl des Satzes 5 (+0x177) 0 statt 1,0,0,90,3,5 (FILE20, FILE21), Zeile 3 von 0x5C4B 0 statt
    /// Freundschaftsspiel 2:1 (FILE19) bzw. Tore der K.-o.-Termine (FILE20).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE01.HOK")]
    [InlineData("FILE03.HOK")]
    [InlineData("FILE14.HOK")]
    [InlineData("FILE18.HOK")]
    [InlineData("FILE33.HOK")]
    [InlineData("FILE76.HOK")]
    [InlineData("FILE44A.HOK")]
    [InlineData("FILE46.HOK")]
    [InlineData("FILE38.HOK")]
    [InlineData("FILE10.HOK")]
    [InlineData("FILE11.HOK")]
    [InlineData("FILE21.HOK")]
    [InlineData("FILE22.HOK")]
    [InlineData("FILE13.HOK")]
    [InlineData("FILE16.HOK")]
    [InlineData("FILE20.HOK")]
    [InlineData("FILE48.HOK")]
    [InlineData("FILE19.HOK")]
    public void Export_KeepsInterpretedFields(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(Convert.ToHexString(original.Block("A88D")), Convert.ToHexString(exported.Block("A88D")));
        Assert.Equal(Convert.ToHexString(original.Block("CAE3")), Convert.ToHexString(exported.Block("CAE3")));
        // [ORIGINAL] Im Modus „nur Weltkugel“ sichert das Laden den eingeschalteten Schalter „WM-Spiele“ neu (Datei 0x5541F: 0x22C := 0x229).
        Assert.Equal(original.Block("021D")[(game.National.WorldOnly ? 0x229 : 0x22C) - 0x21D], exported.Block("021D")[0x22C - 0x21D]);
        Assert.Equal(original.Block("038B")[0], exported.Block("038B")[0]);
        for (var m = 0; m < 6; m++)
            Assert.Equal(original.Block("965B")[m * OriginalSaveGame.ManagerRecordLength + 0xF0],
                exported.Block("965B")[m * OriginalSaveGame.ManagerRecordLength + 0xF0]);
        Assert.Equal(Convert.ToHexString(original.Block("5CF3")), Convert.ToHexString(exported.Block("5CF3")));
        Assert.Equal(original.Block("07A9")[4], exported.Block("07A9")[4]);
        Assert.Equal(original.Block("A8A0")[0], exported.Block("A8A0")[0]);
        Assert.Equal(Convert.ToHexString(original.Block("CFF8")), Convert.ToHexString(exported.Block("CFF8")));
        Assert.Equal(original.Block("A70E")[0], exported.Block("A70E")[0]);
        Assert.Equal(original.Block("A70D")[0], exported.Block("A70D")[0]);
        foreach (var block in new[] { "D0DB", "D0D3", "D0CB", "D0C3" })
            Assert.Equal(Convert.ToHexString(original.Block(block)), Convert.ToHexString(exported.Block(block)));
        Assert.Equal(Convert.ToHexString(original.Block("5C4B")), Convert.ToHexString(exported.Block("5C4B")));
        var record5 = OriginalImport.NationalRecord * OriginalSaveGame.ManagerRecordLength + 0x177;
        Assert.Equal(Convert.ToHexString(original.Block("965B").AsSpan(record5, 12)), Convert.ToHexString(exported.Block("965B").AsSpan(record5, 12)));
    }

    /// <summary>
    /// [ORIGINAL] Spielstart: 0xA88D = 0. Der Spieltagsablauf 0x36B5D setzt die vier Bytes auf 0xFF, die Live-Anzeige trägt den
    /// Heimverein der Reihe ein (Managerverein zum Zusehen markiert, eine Reihe).
    /// </summary>
    [Fact]
    public void MatchDay_RecordsHomeClubOfRow()
    {
        var game = TestGames.Create();
        for (var p = 0; p < 4; p++)
            Assert.Equal(CompetitionModule.ShownRowNeverSet, game.Cups.ShownRowHome(p));
        TestSeason.PlayMatchDay(game);
        var row = Assert.Single(game.Matches.LiveScoreboard!.Rows);
        Assert.Equal(row.HomeClub, game.Cups.ShownRowHome(0));
        for (var p = 1; p < 4; p++)
            Assert.Equal(CompetitionModule.ShownRowEmpty, game.Cups.ShownRowHome(p));
        var saved = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(row.HomeClub, saved.Cups.ShownRowHome(0));
    }

    /// <summary>[ORIGINAL] Der Block des Taktikbildschirms gilt je Zug (Manager am Zug bzw. Bundestrainer) und bleibt im Spielstand.</summary>
    [Fact]
    public void TacticsBlock_IsKeptPerTurn()
    {
        var game = TestGames.Create();
        Assert.Equal(0, game.TacticsBlock(national: false));
        game.SetTacticsBlock(national: false, 2);
        game.SetTacticsBlock(national: true, 1);
        var saved = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(2, saved.TacticsBlock(national: false));
        Assert.Equal(1, saved.TacticsBlock(national: true));
    }

    /// <summary>[ORIGINAL] Nach dem Endspiel steht der andere Verein der Paarung in DGROUP 0x38B (0x34B76, Datei 0x34EDF).</summary>
    [Fact]
    public void DebCupFinal_RecordsRunnerUp()
    {
        var game = TestGames.Create();
        Assert.Equal(CompetitionModule.NoDebCupFinal, game.Cups.DebCupRunnerUp);
        var final = new CupTie(4, 9);
        final.WritableGames.Add(new KnockoutMatch(0, 9, 4, 1, 3));
        final.WritableGames.Add(new KnockoutMatch(0, 4, 9, 5, 2));
        game.Cups.RecordDebCupFinal(final);
        Assert.Equal(9, game.Cups.DebCupRunnerUp);
        Assert.Equal(9, SaveGame.Load(SaveGame.Save(game)).Game!.Cups.DebCupRunnerUp);
    }

    /// <summary>
    /// [ORIGINAL] Den Managerwert DGROUP 0x974B schreibt nur 0x952C mit Schalter 1 (Tageslauf nach den Zügen, Datei 0x54FBF);
    /// Schalter 0 (Tag mit Ereignis vor den Zügen, Verlassen der Aufstellung) lässt ihn stehen. Spielstart: 0.
    /// </summary>
    [Fact]
    public void ManagerValue_StoredOnlyBySwitchOne()
    {
        var game = TestGames.Create();
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        Assert.Equal(0, manager.StoredManagerValue);
        game.UpdateManagerTeamValues();
        Assert.Equal(0, manager.StoredManagerValue);
        game.UpdateManagerTeamValues(storeManagerValue: true);
        var expected = MatchEngine.ManagedTeamValues(LiveSquad.Create(club, 0, null), nineOrMore: !game.Finances.IsShortHanded(club)).ManagerValue;
        Assert.Equal(expected, manager.StoredManagerValue);
        Assert.InRange(manager.StoredManagerValue, 1, 40);
        Assert.Equal(expected, SaveGame.Load(SaveGame.Save(game)).Game!.Managers[0].StoredManagerValue);
    }

    /// <summary>[ORIGINAL] Der Tageslauf schreibt den Managerwert an Tagen mit Ereignis (Datei 0x54FA1–0x54FC4).</summary>
    [Fact]
    public void ManagerValue_WrittenByDailyRun()
    {
        var game = TestGames.Create();
        for (var i = 0; i < 3 && game.Managers[0].StoredManagerValue == 0; i++)
            TestSeason.PlayMatchDay(game);
        Assert.NotEqual(0, game.Managers[0].StoredManagerValue);
    }

    /// <summary>[ORIGINAL] Jeder Tageswechsel setzt DGROUP 0xA8A0 auf den Monat des Tags (Datei 0x54D3E).</summary>
    [Fact]
    public void DayRun_RecordsMonth()
    {
        var game = TestGames.Create();
        Assert.Equal(8, game.Finances.DayRunMonth); // Spielstart im September
        game.Finances.SetDayRunMonth(3);
        TestSeason.PlayMatchDay(game);
        Assert.Equal(8, game.Finances.DayRunMonth);
        Assert.Equal(8, SaveGame.Load(SaveGame.Save(game)).Game!.Finances.DayRunMonth);
    }

    /// <summary>[ORIGINAL] Nach dem Amtsende bleiben die Freundschaftsspiele auf ihren Plätzen stehen (Datei 0x30EBE löscht nur die Zahl).</summary>
    [Fact]
    public void FriendlyResidue_KeptAfterOffice()
    {
        var game = TestGames.Create();
        var coach = game.National.AppointNationalCoach(game.Managers[0]);
        var match = new FriendlyMatch(NationalTeams.Germany, NationalTeams.Germany + 1, 2, 1, 0);
        coach.AddFriendly(match);
        game.National.StartNationalSeason();
        Assert.Null(game.National.NationalCoach);
        Assert.Equal(match, game.National.FriendlyResidue(0));
        Assert.Null(game.National.FriendlyResidue(1));
        Assert.Equal(match, SaveGame.Load(SaveGame.Save(game)).Game!.National.FriendlyResidue(0));
    }

    /// <summary>
    /// [ORIGINAL] Die Über-/Unterzahl-Zähler des Satzes 5 überdauern Amtsende und Ernennung (FILE20 → FILE21: 1,0,0,90,3,5);
    /// vorher begann jedes Amt bei 0.
    /// </summary>
    [Fact]
    public void NationalPowerPlay_KeptAcrossOffices()
    {
        var game = TestGames.Create();
        var coach = game.National.AppointNationalCoach(game.Managers[0]);
        coach.PowerPlayCounts[3] = 90;
        game.National.StartNationalSeason();
        Assert.Equal(90, game.National.NationalPowerPlayCounts[3]);
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(90, loaded.National.NationalPowerPlayCounts[3]);
        Assert.Equal(90, loaded.National.AppointNationalCoach(loaded.Managers[0]).PowerPlayCounts[3]);
    }

    /// <summary>
    /// [ORIGINAL] Das Freundschaftsspiel lässt seine Tore in DGROUP 0x5CAB/0x5CAC stehen (0x30365); die Anmeldung der WM zum
    /// Saisonbeginn leert sie (0x30427).
    /// </summary>
    [Fact]
    public void FriendlyRow_KeptUntilCleared()
    {
        var game = TestGames.Create();
        var coach = game.National.AppointNationalCoach(game.Managers[0]);
        game.National.NationalAccount = 10_000_000;
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(NationalTeams.Germany + 1, home: true));
        Assert.Equal(coach.Friendlies[^1], game.National.FriendlyRow);
        Assert.Equal(coach.Friendlies[^1], SaveGame.Load(SaveGame.Save(game)).Game!.National.FriendlyRow);
        game.National.StartNationalSeason();
        Assert.Null(game.National.FriendlyRow);
    }

    /// <summary>
    /// [ORIGINAL] Satz 5 ist ein Kaderplatz wie bei den Vereinen (Zähler, eingespielte Reihe, Vertrag, Gehalt), +0x0C = 0x80 + Satz des
    /// Vereins. Vorher schrieb der Export nur Poolindex, Werte, Reihe und „eingesetzt“ (FILE18: +0x0B, +0x0C, +0x0E, +0x14, +0x19,
    /// +0x28/+0x29 je Platz 0; FILE19: Tore +0x22, eingespielte Reihe +0x02). Offen: +0x1A/+0x1B (ungedeutet) und +0x15 eines nicht
    /// aufgestellten Stürmers (FILE19 Platz 25).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE18.HOK")]
    [InlineData("FILE19.HOK")]
    [InlineData("FILE20.HOK")]
    [InlineData("FILE47.HOK")]
    [InlineData("FILE48.HOK")]
    [InlineData("FILE49.HOK")]
    public void Export_WritesNationalSquadSlots(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        for (var k = 0; k < NationalCoach.MaxSquad; k++)
        {
            var at = OriginalImport.NationalRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength;
            var a = original.Block("5DC3").AsSpan(at, OriginalSaveGame.SquadSlotLength);
            var b = exported.Block("5DC3").AsSpan(at, OriginalSaveGame.SquadSlotLength);
            for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
                if (i is not (0x15 or 0x1A or 0x1B))
                    Assert.True(a[i] == b[i], $"Platz {k} +0x{i:X2}: Original {a[i]}, Export {b[i]}");
        }
    }
}
