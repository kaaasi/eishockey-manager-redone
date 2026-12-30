using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Verlauf ab FILE73 (13.09. → 25.10.1993, zwei Manager, 15 Tage) gegen den Mitschnitt des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file73/mitschnitt/tagNN/zuege-original.tsv.gz</c>), jeder Tag aus dem Stand des Originals vom Vortag.
/// </summary>
public sealed class VerlaufFile73Tests
{
    /// <summary>Blöcke, die nach dem Tag gleich sind (ohne Nachrichtenspeicher D294: Speicherreste hinter dem Text).</summary>
    private static readonly string[] Blocks = ["965B", "far:9657", "far:8253", "5DC3", "C313", "A0CB", "8257", "D0F4", "AB7B", "D014"];

    /// <summary>
    /// [ORIGINAL] Alle rand- und lrandom-Züge des Tags sind gleich in Grenzen und Ergebnis, ebenso die Blöcke. Vorher wich jeder Tag schon in der
    /// ersten Spielminute ab: Der dritte Verteidiger der Reihe 3 von Manager 1 (+0x15 = 3, eingesetzt) spielte nicht mit
    /// (<see cref="Club.IsFielded"/>). Danach: Platzfelder (<see cref="FinanceModule.RankSlot"/>), Bieter nach Platznummer (TAG02), Zuschauer nach
    /// den Teamwerten mit dem dritten Verteidiger, Fernsehangebote 5–9 (TAG11). Die Überschreibung der Oberliga-Paarungen (TAG01, TAG06, TAG12)
    /// rechnet der Vergleichsschalter <see cref="PenaltyBoxRecord.OriginalPairOverwrite"/>.
    /// </summary>
    /// <param name="day">Tag des Verlaufs.</param>
    /// <param name="except">Blöcke mit begründetem Rest (Bericht dosbox-verlauf.md).</param>
    [GameDataTheory]
    [InlineData(1, "far:8253", "5DC3")] // Tore auf freie Plätze in der überschriebenen Paarung
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6, "far:9657", "AB7B")] // Neuzählung außerhalb des Spiels, 0:0 einer entschiedenen Pokalpaarung
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12, "far:8253", "5DC3")]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    public void Tag_ZuegeUndFelderWieImOriginal(int day, params string[] except)
    {
        var original = BoersentagJeManagerTests.OriginalDraws($"verlauf/file73/mitschnitt/tag{day:D2}/zuege-original.tsv.gz");
        var (game, remake) = PlayDay(day, pairOverwrite: true);

        Assert.Equal(-1, FirstDeviation(original, remake, DrawSource.Rand));
        Assert.Equal(-1, FirstDeviation(original, remake, DrawSource.LRandom));

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));
        var expected = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(Save(day))));
        foreach (var block in Blocks.Except(except))
            Assert.True(expected.Block(block).AsSpan().SequenceEqual(exported.Block(block)), $"Tag {day}: Block {block} weicht ab");
    }

    /// <summary>
    /// Im Spiel bleibt der Fehler des Originals behoben: Ohne Vergleichsschalter rechnet jede Paarung mit ihren angesetzten Vereinen; der Tag
    /// weicht erst nach der Torhüterstrafe von Manager 0 vom Mitschnitt ab (Minute 52), nicht in der ersten Spielminute.
    /// </summary>
    [GameDataFact]
    public void Tag1_OhneSchalter_PaarungenBleibenStehen()
    {
        var original = BoersentagJeManagerTests.OriginalDraws("verlauf/file73/mitschnitt/tag01/zuege-original.tsv.gz");
        var (_, remake) = PlayDay(1, pairOverwrite: false);
        Assert.InRange(FirstDeviation(original, remake, DrawSource.LRandom), 20_000, 28_000);
    }

    /// <summary>
    /// [ORIGINAL] Ein Eingriff ohne Änderung lässt +0x0A und +0x15 aller Kaderplätze stehen (Gitteraufbau 0x403A5–0x404E8 liest nur; +0x15
    /// schreiben nur die Klickwege 0x40CF8, 0x41210, 0x4158A und 0x415AB): Der dritte Verteidiger der Reihe 3 spielt weiter mit, alle Züge des
    /// Tags bleiben gleich dem Mitschnitt.
    /// </summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(9)]
    public void EingriffOhneAenderung_ZuegeWieImOriginal(int day)
    {
        var original = BoersentagJeManagerTests.OriginalDraws($"verlauf/file73/mitschnitt/tag{day:D2}/zuege-original.tsv.gz");
        var interventions = 0;
        var (_, remake) = PlayDay(day, pairOverwrite: true, session =>
        {
            var run = session.StartLive();
            while (!run.Completed)
            {
                var club = session.Game.Clubs[session.Game.Managers[1].ClubIndex];
                var team = run.Day!.Matches.SelectMany(m => new[] { m.HomeTeam, m.AwayTeam })
                    .SingleOrDefault(t => t is { Managed: true } && t.Squad!.Players.Any(p => club.Players.Contains(p.Player)));
                if (interventions == 0 && team is not null)
                {
                    var before = Lines(team);
                    Assert.False(run.BeginIntervention(team, club));
                    Assert.True(run.EndIntervention());
                    Assert.Equal(before, Lines(team));
                    interventions++;
                }
                run.Release();
            }
        });

        Assert.Equal(1, interventions);
        Assert.Equal(-1, FirstDeviation(original, remake, DrawSource.Rand));
        Assert.Equal(-1, FirstDeviation(original, remake, DrawSource.LRandom));

        static List<(string Name, int Position, bool Dressed)> Lines(LiveTeam team) =>
            team.Squad!.Players.Select(p => (p.Player.Name, p.Position, p.Dressed)).ToList();
    }

    /// <summary>
    /// [ORIGINAL] Klick auf den dritten Verteidiger in der Kaderliste, ohne gewählte Reihe (Datei 0x40F1E–0x41210, Nachbildung
    /// <c>r35_dritter_verteidiger.py</c>): Beide Tasten nehmen ihn aus seinem Platz (+0x15 = 0) und wählen seine Reihe; links ist er danach nicht
    /// eingesetzt, rechts Ersatz. Die beiden anderen Verteidiger bleiben.
    /// </summary>
    [GameDataTheory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void DritterVerteidiger_KlickNimmtIhnAusDerReihe(bool right, bool dressed)
    {
        var game = Import("FILE73.HOK");
        var club = game.Clubs[game.Managers[1].ClubIndex];
        var third = club.Players.Single(p => p.Name == "T.STERFLING");
        var lineup = club.Lineup.Players.ToList();
        int? line = null;

        Assert.Equal(LineupResult.TakenOut, club.ClickPlayer(third, ref line, right));

        Assert.Equal(2, line);
        Assert.Equal(dressed, club.IsDressed(third));
        Assert.False(club.IsFielded(third));
        Assert.Equal(0, club.SlotLine(third));
        Assert.Equal(lineup, club.Lineup.Players);
    }

    /// <summary>
    /// [ORIGINAL] Derselbe Klick im Spiel: links aus dem Platz, aber weiter eingesetzt (+0x0A = 1, Datei 0x4115F); rechts bleibt alles stehen
    /// (Datei 0x41287–0x4129E), auch bei gewählter Reihe.
    /// </summary>
    [GameDataTheory]
    [InlineData(false, null, LineupResult.TakenOut, 2, 0)]
    [InlineData(false, 0, LineupResult.TakenOut, 2, 0)]
    [InlineData(true, null, LineupResult.Unchanged, null, 3)]
    [InlineData(true, 3, LineupResult.Unchanged, 3, 3)]
    public void DritterVerteidiger_KlickImSpiel(bool right, int? line, LineupResult result, int? lineAfter, int slotLine)
    {
        var game = Import("FILE73.HOK");
        var club = game.Clubs[game.Managers[1].ClubIndex];
        var third = club.Players.Single(p => p.Name == "T.STERFLING");

        Assert.Equal(result, club.ClickPlayerInMatch(third, ref line, right));

        Assert.Equal(lineAfter, line);
        Assert.True(club.IsDressed(third));
        Assert.False(club.Lineup.Contains(third));
        Assert.Equal(slotLine, club.SlotLine(third));
    }

    /// <summary>
    /// [ORIGINAL] FILE73: SEYLLER, DENISIUK und T.STERFLING (Manager 1) tragen +0x15 = 3 und sind eingesetzt. Das Gitter zeigt nur zwei, im Spiel, in
    /// den Teamwerten und im Managerwert (0x952C: 22 = Managersatz +0xF0) zählen alle drei.
    /// </summary>
    [GameDataFact]
    public void DritterVerteidigerDerReihe3_SpieltMit()
    {
        var game = Import("FILE73.HOK");
        var club = game.Clubs[game.Managers[1].ClubIndex];
        var third = club.Players.Single(p => p.Name == "T.STERFLING");

        Assert.False(club.Lineup.Contains(third));
        Assert.True(club.IsFielded(third));
        Assert.Equal(3, LiveSquad.Create(club, 0, null).Players.Count(p => p.Dressed && p.Position == 3));
        Assert.Equal(22, MatchEngine.ClubLineupTeamValues(club).ManagerValue);
    }

    /// <summary>
    /// [ORIGINAL] 0x388F6 zählt für die Neun-Spieler-Regel jeden Platz mit +0x0A und +0x15: Acht im Gitter und der dritte Verteidiger sind neun.
    /// </summary>
    [GameDataFact]
    public void DritterVerteidiger_ZaehltZuDenNeun()
    {
        var game = Import("FILE73.HOK");
        var club = game.Clubs[game.Managers[1].ClubIndex];
        foreach (var player in club.Lineup.Players.Skip(FinanceModule.MinimumPlayers - 1).ToList())
            club.ClearLineupSlot(club.Lineup.FindSlot(player)!.Value);
        Assert.Equal(FinanceModule.MinimumPlayers - 1, club.Lineup.Count);
        Assert.False(game.Finances.IsShortHanded(club));

        club.Undress(club.Players.Single(p => p.Name == "T.STERFLING"));
        Assert.True(game.Finances.IsShortHanded(club));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x54608–0x5464A: Die Zuschauerformel liest das Tabellenfeld DGROUP 0x8288, wie es der letzte Spieltag geschrieben hat. Vorher
    /// rechnete das Remake den Platz aus den Ergebnissen.
    /// </summary>
    [GameDataFact]
    public void Zuschauer_LesenDasGespeicherteTabellenfeld()
    {
        var game = Import(Save(3));
        var manager = game.Managers[0];
        var (home, away) = (game.Clubs[manager.ClubIndex], game.Clubs[game.Managers[1].ClubIndex]);
        int Spectators(int place)
        {
            home.StoreTableRank(place);
            return game.Finances.Spectators(home, away, game.Finance(manager).Stadium, game.Cups.PlayedMatchDays + 1, OriginalRandom.FromSeed(1));
        }
        Assert.True(Spectators(0) > Spectators(11));
    }

    /// <summary>
    /// [ORIGINAL] Platzfelder vergangener Spieltage bleiben, wie sie der Stand trägt (Halbbytes DGROUP 0x828B): Spieltag 2 des SC PREUSSEN BERLIN
    /// Platz 10. Vorher rechnete das Remake sie aus den Ergebnissen neu und kam bei Gleichstand auf Platz 11.
    /// </summary>
    [GameDataFact]
    public void Platzfelder_BleibenNachDemImport()
    {
        var game = Import(Save(3));
        var club = game.Clubs[game.Managers[0].ClubIndex];
        Assert.Equal(game.Cups.PlayedMatchDays, game.Finances.RankSlotsRecorded);
        Assert.Equal([7, 9, 11, 10], Enumerable.Range(0, 4).Select(i => game.Finances.RankSlot(club, i)));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x07A81: Der bietende Verein richtet sich nach dem Pooleintrag mit der Nummer des Kaderplatzes, nicht nach dem Spieler. Platz 0
    /// liest den leeren Pooleintrag 0.
    /// </summary>
    [GameDataFact]
    public void Bieterstaerke_NachPlatznummer()
    {
        var game = Import("FILE73.HOK");
        var market = game.Transfers.TransferMarket;
        var player = game.Clubs[game.Managers[0].ClubIndex].Players[5];
        var pool = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE73.HOK"))).Block("far:8253");
        Assert.Equal(0, market.SlotNumberStrength(0, player));
        for (var k = 1; k < OriginalSaveGame.SquadSlotsPerManager; k++)
        {
            var entry = pool.AsSpan(k * OriginalSaveGame.PoolRecordLength);
            Assert.Equal((entry[0x15] + entry[0x16] + entry[0x17]) / 3, market.SlotNumberStrength(k, player));
        }
    }

    private static string Save(int day) => day == 0 ? "FILE73.HOK" : $"verlauf/file73/TAG{day:D2}.HOK";

    private static GameState Import(string save) => GameState.ImportOriginal(
        OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(save))),
        ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
        BoersentagJeManagerTests.Seed);

    /// <summary>
    /// Erste Abweichung einer Zugfolge oder −1. Ein Zug mit unlesbaren Grenzen (untere über oberer Grenze, TAG01 Nr 26180, TAG15 Nr 7205:
    /// Lesefehler des Mitschnitts) zählt als Zug, wird aber nicht verglichen.
    /// </summary>
    private static int FirstDeviation(List<(DrawSource Source, int Low, int High, int Value)> original,
        List<(DrawSource Source, int Low, int High, int Value)> remake, DrawSource source)
    {
        var o = original.Where(d => d.Source == source).ToList();
        var r = remake.Where(d => d.Source == source).ToList();
        for (var i = 0; i < Math.Min(o.Count, r.Count); i++)
            if (o[i] != r[i] && o[i].Low <= o[i].High)
                return i;
        return o.Count == r.Count ? -1 : Math.Min(o.Count, r.Count);
    }

    private static (GameState Game, List<(DrawSource Source, int Low, int High, int Value)> Draws) PlayDay(int day, bool pairOverwrite,
        Action<GameSession>? next = null)
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        using ComparisonScope? pairs = pairOverwrite ? PenaltyBoxRecord.OriginalPairOverwrite() : null;
        var game = Import(Save(day - 1));
        game.Options.ManagerDayMinuteLoop = true;
        var date = game.DateText;
        var session = new GameSession(game);
        using var log = Draws.Record();
        for (var steps = 0; game.DateText == date; steps++)
        {
            Assert.True(steps < 4, $"Tag nach {steps} „Tag weiter“ nicht beendet");
            if (next is null)
                game.Continue();
            else
                next(session);
        }
        return (game, log.Entries.Select(e => (e.Source, e.Low, e.High, e.Value)).ToList());
    }
}
