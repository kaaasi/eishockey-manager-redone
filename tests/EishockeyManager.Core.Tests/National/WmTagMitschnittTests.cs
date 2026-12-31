using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests.National;

/// <summary>
/// WM-Tage im Modus „nur Weltkugel“ gegen das Original (Referenz-Repo <c>original/spielstaende/verlauf/file80-weltkugel/</c>): Mitschnitt
/// der Zugfolge TAG07 → „auto“ → AUTO08 (<c>zweite-saison/mitschnitt-auto08</c>) und Feldvergleich der Tage.
/// </summary>
public sealed class WmTagMitschnittTests
{
    private const string Folder = "verlauf/file80-weltkugel/";

    /// <summary>Zustand der Ströme im Original (<c>mitschnitt-auto08/zustand.txt</c>): nach dem Laden, nach „auto“, nach dem Tag.</summary>
    private static readonly OriginalRandomState Loaded = new(0x1C85A748, 3_204_375);
    private static readonly OriginalRandomState AfterAuto = new(0x0F524B72, 3_204_375);
    private static readonly OriginalRandomState AfterDay = new(0xB50C5F50, 1_135_895);

    private static byte[] Bytes(string file) => File.ReadAllBytes(TransferOriginalTests.OriginalSave(Folder + file));

    private static GameSession Load(string file) => new(GameState.ImportOriginal(OriginalSaveGame.Read(Bytes(file)),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed, originalValue: true));

    /// <summary>„Tag weiter“ wie in der Oberfläche: Menüaufbau, Tag, Menüaufbau.</summary>
    private static void PlayDay(GameSession session)
    {
        session.Do(g => g.OnMainMenu(g.ActiveManager, isReturn: true));
        session.Continue();
        session.Do(g => g.OnMainMenu(g.ActiveManager, isReturn: false));
    }

    /// <summary>Abweichende Felder außer dem Konto von Satz 5 (kein Etat beim Laden, <see cref="NationalModule.ReappointNationalCoachAfterLoad"/>).</summary>
    private static List<string> Differences(string file, GameSession session)
    {
        var original = Bytes(file);
        var export = OriginalExport.Export(session.Game, OriginalExportTests.RawDatabase());
        return HokDiff.Compare(original, OriginalSaveGame.Read(original), export, OriginalSaveGame.Read(export))
            .Where(d => !(d.Block == "965B" && d.Record == OriginalImport.NationalRecord && d.Field?.Name == "Konto (Drittel-DM)"))
            .Select(d => d.ToString()!).ToList();
    }

    /// <summary>
    /// [ORIGINAL] Alle 1.848 rand- und 11.260 lrandom-Züge des WM-Tags (ab „auto“) gleich in Folge, Grenzen und Ergebnis; danach AUTO08 feldgleich
    /// bis auf den Etat des Ladens.
    /// </summary>
    [GameDataFact]
    public void Tag07_Auto_WmTag_ZuegeUndFelderWieAuto08()
    {
        var original = BoersentagJeManagerTests.OriginalDraws(Folder + "zweite-saison/mitschnitt-auto08/zuege-original.tsv.gz", first: 0);
        Assert.Equal((1848, 11_260), (original.Count(e => e.Source == DrawSource.Rand), original.Count(e => e.Source == DrawSource.LRandom)));
        using var stockDay = FinanceModule.StockDayPerManager();
        var session = Load("TAG07.HOK");
        Assert.Equal(Loaded, session.Game.OriginalRandom.Capture());

        using var log = Draws.Record();
        session.Do(g => g.National.AutoNominate());
        Assert.Equal(AfterAuto, session.Game.OriginalRandom.Capture());
        PlayDay(session);

        var remake = log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();
        foreach (var source in new[] { DrawSource.Rand, DrawSource.LRandom })
        {
            Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, source));
            Assert.Equal(original.Count(e => e.Source == source), remake.Count(e => e.Source == source));
        }
        Assert.Equal(AfterDay, session.Game.OriginalRandom.Capture());
        var differences = Differences("zweite-saison/auto/AUTO08.HOK", session);
        Assert.True(differences.Count == 0, string.Join("\n", differences));
    }

    /// <summary>[ORIGINAL] Gruppentermine der ersten WM: jeder Tag für sich geladen und gespielt, feldgleich bis auf den Etat des Ladens.</summary>
    [GameDataTheory]
    [InlineData("TAG00.HOK", "TAG01.HOK")]
    [InlineData("TAG01.HOK", "TAG02.HOK")]
    [InlineData("TAG02.HOK", "TAG03.HOK")]
    [InlineData("TAG03.HOK", "TAG04.HOK")]
    public void Gruppentermin_Feldgleich(string from, string to)
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        var session = Load(from);
        PlayDay(session);
        var differences = Differences(to, session);
        Assert.True(differences.Count == 0, string.Join("\n", differences));
    }

    /// <summary>
    /// [ORIGINAL] K.-o.-Termine der ersten WM (Mitschnitte <c>mitschnitt/tag05</c>, <c>mitschnitt/tag06</c>): alle Züge in Folge, Grenzen und
    /// Ergebnis gleich, danach feldgleich bis auf den Etat des Ladens. Mit der Einstellung „Ganzer Tag“
    /// (<see cref="GameOptions.ManagerDayMinuteLoop"/>): Deutschland spielt, also laufen im Original alle vier Paarungen durch die
    /// Minutenschleife (Merker Datei 0x36FEA). TAG05 → TAG06 geht für Deutschland in die Verlängerung: kein Verletzungswurf nach Minute 60
    /// (<see cref="OriginalMinutes.InjuriesPossible"/>).
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG04.HOK", "TAG05.HOK", "mitschnitt/tag05", 1154, 8675, 0xA5C5E6BE, 477_975)]
    [InlineData("TAG05.HOK", "TAG06.HOK", "mitschnitt/tag06", 742, 8841, 0xF9AD84BA, 2_817_047)]
    public void KoTermin_ZuegeUndFelderWieImOriginal(string from, string to, string recording, int rand, int lrandom, uint randAfter, int lrandomAfter)
    {
        var original = BoersentagJeManagerTests.OriginalDraws(Folder + recording + "/zuege-original.tsv.gz", first: 0);
        Assert.Equal((rand, lrandom), (original.Count(e => e.Source == DrawSource.Rand), original.Count(e => e.Source == DrawSource.LRandom)));
        using var stockDay = FinanceModule.StockDayPerManager();
        var session = Load(from);
        Assert.Equal(Loaded, session.Game.OriginalRandom.Capture());
        session.Do(g => g.Options.ManagerDayMinuteLoop = true);
        using var log = Draws.Record();
        PlayDay(session);

        var remake = log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();
        foreach (var source in new[] { DrawSource.Rand, DrawSource.LRandom })
        {
            Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, source));
            Assert.Equal(original.Count(e => e.Source == source), remake.Count(e => e.Source == source));
        }
        Assert.Equal(new OriginalRandomState(randAfter, lrandomAfter), session.Game.OriginalRandom.Capture());
        var differences = Differences(to, session);
        Assert.True(differences.Count == 0, string.Join("\n", differences));
    }
}
