using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Season;

/// <summary>
/// [ORIGINAL] Würfe der Werte Deutschlands ohne Bundestrainer (Datei 0x554FD, 0x5552A, 0x55557) nur am Markierungstag nach dem
/// Hauptweg (13. April, Datei 0x553BB → 0x553FF → 0x554CF), nicht am 29. April: Die Markierung 255 am Ende der WM-Schleife
/// springt bei Datei 0x55743 in den Saisonwechsel. Beleg Mitschnitt FILE84 Tag 1 (Referenz-Repo
/// <c>original/spielstaende/verlauf/file84/mitschnitt/tag01/zuege-original.tsv.gz</c>, 16.04. → 10.09.1994): Würfe nur Nr 751–756.
/// </summary>
public sealed class DeutschlandWuerfeSaisonwechselTests
{
    /// <summary><c>time(0)</c> von 09/10/1993 08:00:12 (Startuhr 08:00:10 + 2 s, analyse/dosbox-verlauf.md), auf 16 Bit.</summary>
    private const int Seed = 0x6C4C;

    /// <summary>
    /// FILE84 (15.04.1994, Modus 4, zwei Manager, kein Bundestrainer) ab dem gemessenen Zustand vor Nr 750 bis zur neuen Saison:
    /// Die Werte Deutschlands sind die der Würfe Nr 751–756 (Kondition/Technik Abwehr 92/88, Sturm 90/86), ein zweiter Wurf am
    /// 29. April überschriebe sie.
    /// </summary>
    [GameDataFact]
    public void File84_BisZurNeuenSaison_WerteDeutschlandsAusDenWuerfenNachDemLaden()
    {
        var game = GameState.ImportOriginal(
            OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK"))),
            ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            Seed, originalValue: true);
        Assert.Null(game.National.NationalCoach);
        game.OriginalRandom.Restore(new OriginalRandomState(0x8B8C5DB3, 3_204_375));
        // Abbruchzähler: FILE84 steht kurz vor dem 29. April.
        for (var i = 0; i < 2000 && game.Seasons.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        game.Seasons.StartNextSeason();

        Assert.Null(game.National.NationalCoach);
        Assert.Equal((92, 88, 90, 86), game.National.NationalRatings(NationalTeams.Germany));
    }

    /// <summary>
    /// Synthetisch, Modus 4 ohne Bundestrainer: Nach dem Menü des 14. April zieht das Spiel genau einmal die Werte
    /// Deutschlands (Kondition random(84, 94), Datei 0x554FD), danach bis zur neuen Saison nicht mehr.
    /// </summary>
    [Fact]
    public void Modus4_NachDem13April_KeinWurfDeutschlands()
    {
        var game = TestGames.Create(3); // Saat ohne Bundestrainer (unter 1–12 auch 1, 5, 6 und 9–11)
        Assert.Equal(GameMode.Full, game.National.Mode);
        TestSeason.RunThroughDay(game, SeasonCalendar.ClubSeasonEnd);
        Assert.True(game.Day > SeasonCalendar.ClubSeasonEnd, $"Tag {game.Day}");
        Assert.Null(game.National.NationalCoach); // Testverein nicht unter den ersten fünf, sonst wäre er Bundestrainer
        var start = game.National.NationalRatings(NationalTeams.Germany);
        using (var log = Draws.Record())
        {
            game.Continue(); // Menü des 14. April bestätigt: Würfe vor dem ersten WM-Tag
            Assert.Equal(2, log.Entries.Count(e => e is { Source: DrawSource.Rand, Low: 84, High: 94 }));
        }
        var before = game.National.NationalRatings(NationalTeams.Germany);
        Assert.NotEqual(start, before);

        // Abbruchzähler: vom 14. bis zum 29. April liegen 16 Tage.
        for (var i = 0; i < 100 && game.Seasons.Phase != SeasonPhase.SeasonOver; i++)
            game.Continue();
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);

        Assert.Equal(before, game.National.NationalRatings(NationalTeams.Germany));
    }

    /// <summary>
    /// Laden am Markierungstag mit Ernennung: [ORIGINAL] Nach den Menüs des wieder geöffneten Markierungstags geht Datei 0x553A2
    /// über die Ernennung (Datei 0x55374–0x554CA, Manager unter den ersten fünf der 1. Liga) zu 0x554CF; mit Bundestrainer
    /// ohne Würfe Deutschlands (Datei 0x554D9–0x5556D übersprungen). Stand: <paramref name="file"/> mit dem Verein von Manager 0
    /// per Vereinstausch (Kachel „Neuer“, 0x36169) auf dem Satz des Tabellenersten der 1. Liga.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE84B.HOK")]
    [InlineData("FILE84.HOK")]
    public void MarkierungstagLaden_MitErnennung_KeineWuerfeDeutschlands(string file)
    {
        var bytes = File.ReadAllBytes(OriginalImportTests.OriginalSave(file));
        var save = OriginalSaveGame.Read(bytes);
        var records = save.Block("far:9657");
        var own = Enumerable.Range(0, 36).Single(r => records[r * OriginalSaveGame.ClubRecordLength + 0x16] == 1);
        var first = save.LeaguePlaces(0)[0];
        Assert.True(own < 12, $"Manager 0 nicht in der 1. Liga (Satz {own})");
        if (own != first)
            bytes = OriginalSavePatcher.Patch(bytes, [new("tausch", $"{own}:{first}")], 0);
        var game = GameState.ImportOriginal(OriginalSaveGame.Read(bytes), ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, originalValue: true);
        Assert.True(game.InMarkerDayMenu);
        Assert.Null(game.National.NationalCoach);
        var before = game.National.NationalRatings(NationalTeams.Germany);

        using var log = Draws.Record();
        for (var steps = 0; game.National.NationalCoach is null; steps++)
        {
            Assert.True(steps < game.Managers.Count, $"nach {steps} „Tag weiter“ kein Bundestrainer");
            game.Continue();
        }

        Assert.Equal(0, game.National.NationalCoach.Manager);
        Assert.DoesNotContain(log.Entries, e => e is { Source: DrawSource.Rand, Low: 84, High: 94 });
        Assert.Equal(before, game.National.NationalRatings(NationalTeams.Germany));
    }
}
