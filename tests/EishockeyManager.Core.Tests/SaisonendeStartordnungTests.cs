using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur saisonende, Teil 1 (#1127, Review #1123 P2-1): Startordnung der Folgesaison nach doppeltem Platz in der Aufstiegsrunde.
/// [ORIGINAL] em.exe behält die Platzliste DGROUP 0x5CCB und tauscht Vereinssätze (0x36169), erst Gruppe 0 (Bundesliga/2. Liga),
/// dann Gruppe 1 (2. Liga/Oberliga, Datei 0x56137–0x5636D). FILE85 (Platzliste 0x5CCB, Bild `file85_17`): 2. Liga
/// EC BAD NAUHEIM, KÖLNER EC, ERC SCHWENNINGEN, …, ESC FRANKFURT, EV FÜSSEN.
/// </summary>
public class SaisonendeStartordnungTests
{
    // em.exe-Sätze wie FILE84 (0–11 Bundesliga, 12–23 2. Liga, 24–35 Oberliga), Abschlusstabellen = Satzfolge.
    private const int Koeln = 11, Kassel = 13, Weisswasser = 12, Memmingen = 23, Fuessen = 24, Nauheim = 25;

    private static League Level(int c) => (League)(c / GameState.ClubsPerLeague);

    /// <summary>Saisonrückblick wie <c>RecordRelegationGroup</c> und <c>ApplyForcedRelegation</c> ihn aus den Gruppentabellen füllen.</summary>
    private static SeasonRecord Record(int[] upper, int[] lower, int forcedUpper, int forcedLower)
    {
        var record = new SeasonRecord
        {
            Season = 0,
            FinalTables = Enum.GetValues<League>().ToDictionary(l => l, l => (IReadOnlyList<int>)Enumerable.Range((int)l * 12, 12).ToArray()),
        };
        if (forcedUpper >= 0)
            GameState.InsertForcedRelegation(upper, 0, forcedUpper, c => Level(c) == League.Bundesliga);
        if (forcedLower >= 0)
            GameState.InsertForcedRelegation(lower, 0, forcedLower, c => Level(c) == League.ZweiteLiga);
        foreach (var (places, up, down) in new[] { (upper, League.Bundesliga, League.ZweiteLiga), (lower, League.ZweiteLiga, League.Oberliga) })
        {
            bool IsUpper(int c) => Level(c) == up;
            var (promoted, relegated) = GameState.RelegationExchange(places, IsUpper);
            record.PromotedInto[up].AddRange(promoted);
            record.RelegatedInto[down].AddRange(relegated);
            record.InnerMoves.AddRange(GameState.InnerMoves(places, IsUpper).Select(m => new InnerMove(down, m.Slot, m.Club)));
        }
        GameState.ResolveDoubleMoves(record, upper, c => Level(c) == League.Bundesliga);
        return record;
    }

    /// <summary>
    /// Sätze nach em.exe: je Tausch der Gruppe 0, dann der Gruppe 1 die Vereine zweier Sätze tauschen (0x36169). Liefert die Liste
    /// „Satz → Verein“ nach allen Tauschen; Gruppentabellen nach dem Einschub des Zwangsabsteigers.
    /// </summary>
    private static int[] SwapSlots(int[] upper, int[] lower)
    {
        var at = Enumerable.Range(0, 36).ToArray();
        foreach (var (places, up) in new[] { (upper, League.Bundesliga), (lower, League.ZweiteLiga) })
        {
            var rising = places.Take(2).Where(c => Level(c) != up).ToList();
            var falling = places.Skip(2).Take(2).Where(c => Level(c) == up).ToList();
            for (var k = 0; k < Math.Min(rising.Count, falling.Count); k++)
                (at[falling[k]], at[rising[k]]) = (at[rising[k]], at[falling[k]]);
        }
        return at;
    }

    [Fact]
    public void Synthetic_File84_DoubleSlot_SecondLeagueStartsLikeSwappedPlaceList()
    {
        // Gruppentabellen wie FILE84: Gruppe 0 [Kassel, Weißwasser, 2, Köln] (Köln Zwangsabsteiger → Platz 3 und 4),
        // Gruppe 1 [Bad Nauheim, Füssen, 20, Memmingen] (Weißwasser Zwangsabsteiger → Platz 3).
        int[] upper = [Kassel, Weisswasser, 2, Koeln], lower = [Nauheim, Fuessen, 20, Memmingen];
        var record = Record(upper.ToArray(), lower.ToArray(), Koeln, Weisswasser);
        GameState.InsertForcedRelegation(upper, 0, Koeln, c => Level(c) == League.Bundesliga);
        GameState.InsertForcedRelegation(lower, 0, Weisswasser, c => Level(c) == League.ZweiteLiga);
        var at = SwapSlots(upper, lower);

        foreach (var league in Enum.GetValues<League>().Where(l => l != League.Oberliga))
        {
            var expected = Enumerable.Range((int)league * 12, 12).Select(s => at[s]).ToList();
            var members = expected.Order().ToList();
            Assert.Equal(expected, LeagueTable.SuccessorOrder(record, league, members));
        }
        // Vorher: 2. Liga [Köln, 14, …, 22, Füssen, Bad Nauheim] – Satz von Weißwasser nahm den Zwischenstand (Kassel), der in die
        // Oberliga weiterzieht; Bad Nauheim wurde hinten angehängt.
        Assert.Equal(Nauheim, LeagueTable.SuccessorOrder(record, League.ZweiteLiga, Enumerable.Range(12, 12).Select(s => at[s]).ToList())[0]);
    }

    [Fact]
    public void Synthetic_DoubleSlotInSecondGroup_OberligaStartsLikeSwappedPlaceList()
    {
        // Doppelter Platz nur in Gruppe 1 (Weißwasser auf Platz 3 und 4): em.exe Tausche (12, 24), (12, 25).
        int[] upper = [14, 15, 10, 11], lower = [24, 25, 20, Weisswasser];
        var record = Record(upper.ToArray(), lower.ToArray(), -1, Weisswasser);
        GameState.InsertForcedRelegation(lower, 0, Weisswasser, c => Level(c) == League.ZweiteLiga);
        var at = SwapSlots(upper, lower);

        foreach (var league in Enum.GetValues<League>())
        {
            // Oberliga ohne die Sätze der Regionalliga-Runde (Plätze 11/12 bleiben, LeftOberliga leer).
            var expected = Enumerable.Range((int)league * 12, 12).Select(s => at[s]).ToList();
            Assert.Equal(expected, LeagueTable.SuccessorOrder(record, league, expected.Order().ToList()));
        }
    }

    [GameDataFact]
    public void File84_SeasonChange_SecondLeagueStartOrder_LikeFile85()
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var game = OriginalImport.TryImport(File.ReadAllBytes(TransferOriginalTests.OriginalSave("FILE84.HOK")), database, 1993).Game!;
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        // Abbruchzähler: FILE84 steht kurz vor dem 29. April; 2000 Schritte reichen weit.
        for (var i = 0; i < 2000 && game.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
        game.StartNextSeason();
        string[] Order(League league) => LeagueTable.Compute(game, league, TableView.Gesamt, 0).Select(r => r.Club.Name).ToArray();

        // [ORIGINAL] FILE85 Platzliste DGROUP 0x5CCB (Sätze 12–23 bzw. 0–11 und 24–33; Oberliga-Neulinge 34/35 ausgelost), `file85_17`.
        Assert.Equal(
        [
            "EC BAD NAUHEIM", "KÖLNER EC", "ERC SCHWENNINGEN", "AUGSBURGER EV", "EHC 80 NÜRNBERG", "EC HANNOVER", "EV LANDSBERG",
            "EHC ESSEN-WEST", "ECD SAUERLAND", "SV BAYREUTH", "ESC FRANKFURT", "EV FÜSSEN",
        ], Order(League.ZweiteLiga));
        Assert.Equal(
        [
            "KREFELDER EV", "EC HEDOS MÜNCHEN", "ESV KAUFBEUREN", "EC RATINGEN", "DÜSSELDORFER EG", "MANNHEIMER ERC", "EV LANDSHUT",
            "SB ROSENHEIM", "EISBÄREN BERLIN", "SC PREUSSEN BERLIN", "EHC FREIBURG", "ES WEIßWASSER",
        ], Order(League.Bundesliga));
        Assert.Equal(
        [
            "SC MEMMINGEN", "EC KASSEL", "TSV ERDING", "EA KEMPTEN", "ESC WOLFSBURG", "EC BAD TÖLZ", "ETC TIMMENDORF", "SC RIESSERSEE",
            "HEC HEILBRONN", "SCHALKER HAIE",
        ], Order(League.Oberliga).Take(10));
    }
}
