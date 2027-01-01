using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Season;

/// <summary>
/// Saisonwechsel im Modus „nur Weltkugel“ gegen das Original: Verlauf <c>verlauf/file80-weltkugel</c> TAG06 → TAG07 (28.04.1994 →
/// 14.04.1995) mit Mitschnitt aller Zufallszüge (<c>mitschnitt/tag07/zuege-original.tsv.gz</c>).
/// </summary>
public sealed class WeltkugelSaisonwechselTests
{
    private const string Folder = "verlauf/file80-weltkugel/";

    private static GameState Import(string file) => Import(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))));

    private static GameState Import(OriginalSaveGame save) =>
        GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), BoersentagJeManagerTests.Seed, originalValue: true);

    /// <summary>
    /// „Tag weiter“ ab TAG06 bis ins Hauptmenü der zweiten Saison mit den Vergleichsschaltern des Ablaufs <c>verlauf-tag</c>; das
    /// Protokoll beginnt nach dem Laden.
    /// </summary>
    private static (GameState Game, List<DrawRecord> Draws) PlayTag07()
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        using var eternalTable = StatisticsModule.OriginalEternalTable();
        using var poolNames = TransferMarket.OriginalPoolNames();
        using var slotCounters = TransferMarket.OriginalSlotCounters();
        var game = Import(Folder + "TAG06.HOK");
        Assert.Equal(0x1C85A748u, game.OriginalRandom.Capture().Rand);
        var minuteLoop = game.Options.ManagerDayMinuteLoop;
        game.Options.ManagerDayMinuteLoop = true;
        using var log = Draws.Record();
        PlayToNextSeason(game);
        game.Continue(); // Ernennung in der WM-Schleife, im Hauptmenü der eine Zug 0x44E3F
        game.Options.ManagerDayMinuteLoop = minuteLoop;
        return (game, [.. log.Entries]);
    }

    private static void PlayToNextSeason(GameState game)
    {
        var season = game.Season;
        for (var steps = 0; game.Season == season; steps++)
        {
            Assert.True(steps < 400, "Saisonwechsel nicht erreicht");
            if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                game.Seasons.StartNextSeason();
            else
                game.Continue();
        }
    }

    /// <summary>Satz im Original (wie im HOK) statt Vereinsindex, damit Spiel und TAG07 vergleichbar sind.</summary>
    private static List<(int Index, string Name, int Record)> Pool(GameState game)
    {
        var slotOf = OriginalExport.Slots(game);
        return [.. game.Transfers.TransferMarket.Pool.OrderBy(s => s.Index).Select(s => (s.Index, s.Player.Name, slotOf[s.Club]))];
    }

    private static byte[] Block(GameState game, string name) =>
        OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase())).Block(name);

    private static byte[] Tag07Block(string name) =>
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(Folder + "TAG07.HOK"))).Block(name);

    /// <summary>
    /// [ORIGINAL] Alle 8.284 rand- und 9.698 lrandom-Züge gleich in Grenzen und Ergebnis. Rot ohne die Umverteilung 0x07C7E (Zug 7.594),
    /// mit Namen aus dem Kader des Managervereins (Zug 1.493) und mit dem Land am Poolplatz der Nominierten (Zug 8.123: zwei
    /// Marktspieler und sechs Kaderspieler fehlten in Gruppe 0).
    /// </summary>
    [GameDataFact]
    public void Tag06BisTag07_AlleZuegeGleich()
    {
        var original = BoersentagJeManagerTests.OriginalDraws(Folder + "mitschnitt/tag07/zuege-original.tsv.gz");
        var remake = PlayTag07().Draws.Where(e => !e.Scope.Contains(TransferModule.ComputerSquadScope))
            .Select(e => (e.Source, e.Low, e.High, e.Value)).ToList();
        Assert.Equal((8284, 9698), (original.Count(d => d.Source == DrawSource.Rand), original.Count(d => d.Source == DrawSource.LRandom)));
        Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.Rand));
        Assert.Equal(-1, BoersentagJeManagerTests.FirstDeviation(original, remake, DrawSource.LRandom));
    }

    /// <summary>
    /// Umverteilung 0x07C7E und neue Namen 0x5ACA0: Name und Vereinssatz aller 199 Poolplätze wie in TAG07, Grundwerte nach der
    /// Wanderung 0x054D9 ebenso. Die Zähler der Umverteilung beginnen nach dem Laden bei 0 (DGROUP 0x48FB steht nicht im Spielstand).
    /// </summary>
    [GameDataFact]
    public void Tag06BisTag07_PoolWieOriginal()
    {
        var (game, _) = PlayTag07();
        var target = Import(Folder + "TAG07.HOK");

        Assert.Equal(Pool(target), Pool(game));
        Assert.Equal(Tag07Block("far:8253"), Block(game, "far:8253"));
    }

    /// <summary>
    /// [ORIGINAL] Der Verein eines Nominierten steht in Satz 5 +0x0C, solange Pool +0x1D das Land zeigt; am Saisonende (Datei
    /// 0x557B0–0x557E3) kommt er zurück. MERK (Poolplatz 11) und KUHNKE (166) stehen auf dem Markt und sind in TAG06 nominiert:
    /// Sätze 3 und 4, nach der Mischung 8 und 7.
    /// </summary>
    [GameDataFact]
    public void Saisonende_NominierteAufDemMarkt_VereinKommtZurueck()
    {
        var (game, _) = PlayTag07();
        var slotOf = OriginalExport.Slots(game);
        foreach (var (index, record) in new[] { (11, 8), (166, 7) })
        {
            var slot = game.Transfers.TransferMarket.Pool.Single(s => s.Index == index);
            Assert.Equal((PoolOwner.Market, record), (slot.Owner, slotOf[slot.Club]));
            Assert.NotEqual(NationalTeams.Germany, game.Transfers.TransferMarket.Listings.Single(l => l.Player == slot.Player).From.Index);
        }
    }

    /// <summary>[ORIGINAL] Herausnehmen (Datei 0x3CA71), auch vor „auto“ (Datei 0x3CA06), schreibt Pool +0x1D zurück.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Herausnehmen_ImportierterKader_VereinKommtZurueck(bool auto)
    {
        var game = Import(Folder + "TAG06.HOK");
        var members = game.National.NationalCoach!.Squad.ToList();
        Assert.Equal(29, members.Count);
        Assert.All(members, m => Assert.NotEqual(NationalTeams.Germany, m.Club));
        Assert.All(members, m => Assert.Equal(NationalTeams.Germany, game.Transfers.TransferMarket.Pool.Single(s => s.Player == m.Source).Club));

        if (auto)
            game.National.AutoNominate();
        else
            foreach (var member in members)
                Assert.Equal(NominationResult.Removed, game.National.ToggleNomination(member.Player));

        Assert.All(members, m => Assert.Equal(m.Club, game.Transfers.TransferMarket.Pool.Single(s => s.Player == m.Source).Club));
        Assert.All(game.National.NationalCoach.Squad, m => Assert.NotEqual(NationalTeams.Germany, m.Club));
    }

    /// <summary>
    /// [ABWEICHUNG] Saisonverlauf ohne Ligaspiele: Das Original (Datei 0x55B48–0x55CC4) schreibt eine Play-off-Stufe 0x33 und DEB-Pokal 1 aus der
    /// Auslosung, obwohl nichts gespielt wurde; das Remake schreibt Platz 1 und keine Pokalteilnahme (30). [ORIGINAL] Kaderplätze 16 und 17: Nach dem Training des letzten WM-Tags stellt 0x07169 Satz 0 neu auf (Datei 0x07C07).
    /// </summary>
    [GameDataFact]
    public void Tag06BisTag07_VerlaufUndAufstellungWieOriginal()
    {
        var (game, _) = PlayTag07();
        Assert.True(game.Managers[0].AutoLineupEnabled);
        Assert.Equal(new byte[] { 0x33, 0x00, 0x01, 0x00 }, Tag07Block("965B")[0x18..0x1C]);
        Assert.Equal(new byte[] { 0x01, 0x00, 0x1E, 0x00 }, Block(game, "965B")[0x18..0x1C]);

        static List<byte> Lines(byte[] squad) => [.. Enumerable.Range(0, 25).Select(k => squad[k * OriginalSaveGame.SquadSlotLength + 0x15])];
        Assert.Equal((0x83, 0x00), (Lines(Tag07Block("5DC3"))[16], Lines(Tag07Block("5DC3"))[17]));
        Assert.Equal(Lines(Tag07Block("5DC3")), Lines(Block(game, "5DC3")));
    }

    /// <summary>
    /// [ORIGINAL] Kennzeichen des Saisonendes +0xF3 im Modus „nur Weltkugel“: Der Sprung zum ersten WM-Tag (Datei 0x54CEE–0x54D38 → 0x553FF)
    /// überspringt Löschen und Bit 0x40. FILE54 (Verein auf Platz 5 der 1. Liga) bleibt bei 0, FILE92 (Verein bleibt in der Oberliga)
    /// bekommt 03 wie FILE93, und ein vorher gesetztes Byte bleibt stehen.
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE54.HOK", 0, 0x00)]
    [InlineData("FILE92.HOK", 0, 0x03)]
    [InlineData("FILE54.HOK", 0x03, 0x03)]
    public void KennzeichenDesSaisonendes_OhneLoeschenUndPlatzbit(string file, int before, int expected)
    {
        var game = Import(file);
        game.Managers[0].SetSeasonEndFlags(before);
        for (var steps = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 400, "Saisonende nicht erreicht");
            game.Continue();
        }
        Assert.Equal(expected, game.Managers[0].SeasonEndFlags);
    }

    /// <summary>
    /// [ORIGINAL] 0x5667A: Ewige Tabelle mit Platzfeld 0 je Verein (52, 35, 15 Punkte) und den stehenden Titelträgern, dazu Platzliste
    /// 0x5CCB, Titelbytes, Auslosungen von DEB- und Europapokal und Gegner der Rekorde wie in TAG07.
    /// </summary>
    [GameDataTheory]
    [InlineData("8257")]
    [InlineData("5CCB")]
    [InlineData("0387")]
    [InlineData("D0E6")]
    [InlineData("0388")]
    [InlineData("5CFB")]
    [InlineData("CFFC")]
    [InlineData("CED8")]
    [InlineData("AB7B")]
    public void Tag06BisTag07_BlockWieOriginal(string block)
    {
        Assert.Equal(Tag07Block(block), Block(PlayTag07().Game, block));
    }

    /// <summary>
    /// [ABWEICHUNG] Ohne gespielte Liga bleibt die Ewige Tabelle am Saisonwechsel stehen, Punkte wie Titel; das Original schreibt sie fort
    /// (Datei 0x5667A), im Remake nur mit dem Vergleichsschalter. Vier Wechsel, importierter Stand.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void EwigeTabelle_OhneLiga_BleibtStehen(bool original)
    {
        using ComparisonScope? scope = original ? StatisticsModule.OriginalEternalTable() : null;
        var game = Import(Folder + "TAG07.HOK"); // zweite Saison, Tabelle nicht leer
        var before = Eternal(game);
        Assert.Contains(before, e => e.Points > 0);
        for (var change = 0; change < 4; change++)
        {
            game.Continue(); // Ernennung
            game.National.AutoNominate(); // ohne Kader weist „Tag weiter“ ab
            PlayToNextSeason(game);
            Assert.Equal(!original, before.SequenceEqual(Eternal(game)));
        }
    }

    private static List<(int Club, long Points, int, int, int)> Eternal(GameState game) =>
        [.. game.Statistics.EternalTable.OrderBy(e => e.Club).Select(e => (e.Club, (long)e.Points, e.Championships, e.CupWins, e.EuropeanCupWins))];

    /// <summary>
    /// Mehrsaisonprobe am importierten Stand, passiv und aktiv (Kader neu gewählt, Freundschaftsspiele): fünf Saisonwechsel. Jeder Platz
    /// hat genau einen Spieler, kein Name steht doppelt im Pool, der Managerkader bleibt, die Umverteilung läuft einmal und füllt die Bundesliga auf 154 Plätze, kein Ligaplatz steht auf Deutschland, und der Stand übersteht Sichern und Laden.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mehrsaison_Weltkugel_PoolBleibtStimmig(bool active)
    {
        var game = Import(Folder + "TAG06.HOK");
        var squad = game.Clubs[game.Managers[0].ClubIndex].Players.ToList();
        for (var change = 0; change < 5; change++)
        {
            if (change > 0)
            {
                game.Continue(); // Ernennung
                game.National.AutoNominate(); // ohne Kader weist „Tag weiter“ ab
            }
            if (change > 0 && active)
                for (var opponent = NationalTeams.First; opponent <= NationalTeams.Last; opponent++)
                    if (opponent != NationalTeams.Germany)
                        game.National.PlayFriendly(opponent, home: opponent % 2 == 0);
            using var log = Draws.Record();
            PlayToNextSeason(game);

            var pool = game.Transfers.TransferMarket.Pool;
            Assert.Equal(199, pool.Select(s => s.Player).Distinct().Count());
            Assert.Equal(199, pool.Select(s => s.Player.Name).Distinct().Count());
            Assert.Equal(squad, game.Clubs[game.Managers[0].ClubIndex].Players);
            Assert.DoesNotContain(pool, s => s.Index <= 179 && s.Club == NationalTeams.Germany);
            Assert.Equal(154, pool.Count(s => s.Index <= 179 && game.Clubs[s.Club].League == League.Bundesliga));
            Assert.Equal(1, log.Entries.Count(e => e is { Source: DrawSource.Rand, Low: 5, High: 15 } && e.Scope.StartsWith("Saisonwechsel")));
            var bytes = SaveGame.Save(game);
            Assert.Equal(bytes, SaveGame.Save(SaveGame.Load(bytes).Game!));
        }
    }
}
