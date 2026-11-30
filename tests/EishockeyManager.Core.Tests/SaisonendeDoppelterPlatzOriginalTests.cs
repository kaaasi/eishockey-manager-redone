using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur abgleich-a667, Fortsetzung 1 (#1099, Entscheidung R28-E1 = A): Fenster „Saisonende“ mit doppeltem Platz in der
/// Aufstiegsrunde zeigt Sätze wie das Original. Aufnahme A667 (Referenz-Repo PR #44, FILE84 → FILE85, Bild `file85_01`):
/// Spalte Bundesliga grün zweimal ES WEIßWASSER, Spalte Zweite Liga rot KÖLNER EC und EC BAD NAUHEIM, grün EC BAD NAUHEIM und
/// EV FÜSSEN, Spalte Oberliga rot EC KASSEL und SC MEMMINGEN (docs/analyse/abgleich-a667.md).
/// </summary>
public class SaisonendeDoppelterPlatzOriginalTests
{
    // em.exe-Sätze wie FILE84 (0–11 Bundesliga, 12–23 2. Liga, 24–35 Oberliga).
    private const int Koeln = 3, Kassel = 15, Weisswasser = 16, Memmingen = 23, Fuessen = 33, Nauheim = 34;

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

    /// <summary>Gruppentabellen wie FILE84: Gruppe 0 nach dem Einschub [15, 16, 3, 3], Gruppe 1 [34, 33, 16, 23].</summary>
    private static SeasonRecord File84Record() => Record([Kassel, Weisswasser, 2, Koeln], [Nauheim, Fuessen, 20, Memmingen], Koeln, Weisswasser);

    [Fact]
    public void Synthetic_File84_GroupTables_AsInReport()
    {
        var record = File84Record();
        // Ligen (A667 = X) unverändert: Weißwasser Bundesliga, Köln 2. Liga, Kassel Oberliga.
        Assert.Equal([Weisswasser], record.PromotedInto[League.Bundesliga]);
        Assert.Equal([Koeln], record.RelegatedInto[League.ZweiteLiga]);
        Assert.Equal([Nauheim, Fuessen], record.PromotedInto[League.ZweiteLiga]);
        Assert.Equal([Kassel, Memmingen], record.RelegatedInto[League.Oberliga]);
        Assert.Equal([new InnerMove(League.ZweiteLiga, Kassel, Koeln), new InnerMove(League.ZweiteLiga, Weisswasser, Kassel)], record.InnerMoves);
    }

    [Fact]
    public void Synthetic_File84_SeasonEndWindow_ShowsPlacesOfDoubleSlot()
    {
        // Vorher: grün Bundesliga einmal Weißwasser, rot Zweite Liga nur Köln.
        var record = File84Record();
        Assert.Equal([Weisswasser, Weisswasser], GameState.ShownPromotedInto(record, League.Bundesliga));
        Assert.Equal([Koeln, Nauheim], GameState.ShownRelegatedInto(record, League.ZweiteLiga));
        Assert.Equal([Nauheim, Fuessen], GameState.ShownPromotedInto(record, League.ZweiteLiga));
        Assert.Equal([Kassel, Memmingen], GameState.ShownRelegatedInto(record, League.Oberliga));
        Assert.Empty(GameState.ShownRelegatedInto(record, League.Bundesliga));
        Assert.Empty(GameState.ShownPromotedInto(record, League.Oberliga));
    }

    [Fact]
    public void Synthetic_DoubleSlotInSecondGroup_ShowsPlacesToo()
    {
        // Zwangsabsteiger der 2. Liga stand schon auf Platz 4 der Aufstiegsrunde 2. Liga/Oberliga: [24, 25, 16, 16].
        // em.exe Tausche (16, 24), (16, 25): Satz 16 trägt danach Verein 25, Satz 24 Verein 16, Satz 25 Verein 24.
        var record = Record([12, 13, 10, 11], [24, 25, 20, Weisswasser], -1, Weisswasser);
        Assert.Equal([25], record.PromotedInto[League.ZweiteLiga]);
        Assert.Equal([Weisswasser], record.RelegatedInto[League.Oberliga]);
        Assert.Equal([25, 25], GameState.ShownPromotedInto(record, League.ZweiteLiga));
        Assert.Equal([Weisswasser, 24], GameState.ShownRelegatedInto(record, League.Oberliga));
        // Gruppe 0 ohne Zwangsabstieg: Listen wie gespeichert.
        Assert.Equal([12, 13], GameState.ShownPromotedInto(record, League.Bundesliga));
        Assert.Equal([10, 11], GameState.ShownRelegatedInto(record, League.ZweiteLiga));
    }

    /// <summary>
    /// #1111 P3-1 (Probe aus Review #1113): doppelter Platz in beiden Gruppen mit demselben Zweitligisten (Weißwasser) – Zweig Oberliga
    /// von <c>ShownSlotsOfLowerLeague</c> bildet über den Satz der 2. Liga nach Gruppe 0 ab. [ORIGINAL] nur aus dem Disassembly
    /// (Datei 0x56339–0x5636D), ohne DOSBox-Beleg. Mutation „<c>m.Club</c> ohne Abbildung“ → [Kassel, Weisswasser] statt [Kassel, Nauheim].
    /// </summary>
    [Fact]
    public void Synthetic_DoubleSlotInBothGroups_SameClub_MapsOberligaSlotsThroughFirstGroup()
    {
        var record = Record([Kassel, Weisswasser, 2, Koeln], [Nauheim, Fuessen, 20, Weisswasser], Koeln, Weisswasser);
        Assert.Equal([Kassel, Nauheim], GameState.ShownRelegatedInto(record, League.Oberliga));
        Assert.Equal([Koeln, Fuessen], GameState.ShownRelegatedInto(record, League.ZweiteLiga));
        Assert.Equal([Fuessen, Fuessen], GameState.ShownPromotedInto(record, League.ZweiteLiga));
    }

    private static GameState PlayToSeasonEnd(string file)
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var game = OriginalImport.TryImport(File.ReadAllBytes(TransferOriginalTests.OriginalSave(file)), database, 1993).Game!;
        game.OnMainMenu(game.ActiveManager, isReturn: false);
        // Abbruchzähler: FILE84 steht kurz vor dem 29. April; 2000 Schritte reichen weit.
        for (var i = 0; i < 2000 && game.Phase != SeasonPhase.SeasonOver; i++)
        {
            game.Continue();
            game.OnMainMenu(game.ActiveManager, isReturn: false);
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
        return game;
    }

    [GameDataFact]
    public void File84_SeasonEndWindow_ShowsPlacesOfDoubleSlot_LikeOriginal()
    {
        var game = PlayToSeasonEnd("FILE84.HOK");
        var record = game.History[^1];
        string[] Names(IEnumerable<int> clubs) => clubs.Select(c => game.Clubs[c].Name).ToArray();

        // Ligen der neuen Saison stimmen schon (FILE85); hier nur die Anzeige des Fensters „Saisonende“ (`file85_01`).
        Assert.Equal(["ES WEIßWASSER", "ES WEIßWASSER"], Names(GameState.ShownPromotedInto(record, League.Bundesliga)));
        Assert.Equal(["KÖLNER EC", "EC BAD NAUHEIM"], Names(GameState.ShownRelegatedInto(record, League.ZweiteLiga)));
        Assert.Equal(["EC BAD NAUHEIM", "EV FÜSSEN"], Names(GameState.ShownPromotedInto(record, League.ZweiteLiga)));
        Assert.Equal(["EC KASSEL", "SC MEMMINGEN"], Names(GameState.ShownRelegatedInto(record, League.Oberliga)));
        // Daten für die Ligen unverändert.
        Assert.Equal(["ES WEIßWASSER"], Names(record.PromotedInto[League.Bundesliga]));
        Assert.Equal(["KÖLNER EC"], Names(record.RelegatedInto[League.ZweiteLiga]));
    }
}
