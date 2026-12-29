using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// A713 und A945. Belege im Bericht
/// <c>docs/analyse/re-d-reste.md</c> und in <c>tools/reverse-engineering/abweichungen/a713_poolgruppen.py</c> bzw.
/// <c>a945_verlorener_platz.py</c>.
/// </summary>
public class ReDRestePoolTests
{
    private static GameState Create(int seed, params int[] clubs)
    {
        var setup = new GameSetup();
        foreach (var club in clubs)
            setup.Managers.Add(new ManagerSetup
            {
                Name = $"M{club}", ClubIndex = club, StartLeague = club < 12 ? League.Bundesliga : League.Oberliga,
            });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    private static void PlayToSeasonOver(GameState game, Action<GameState>? arrange = null)
    {
        using var before = arrange is null ? null : SeasonEndArrange.Before(arrange);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 20_000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            game.Continue();
        }
    }

    private static List<int> Group3(GameState game) =>
        Enumerable.Range(0, PoolDistributionRules.NoLeagueClubs).Where(c => TransferMarket.PoolGroup(game, c) == 3).ToList();

    /// <summary>
    /// A713: Gruppe 3 der Poolverteilung 0x07C7E sind die Plätze 36 … 42, nicht die sieben Vereine ohne Liga mit dem
    /// kleinsten Index. [ORIGINAL] DGROUP 0x7C6/0x7C7 = 0 … 11, 12 … 23, 24 … 35, 36 … 42 (kein Schreiber); die Ligamischung
    /// 0x35EDD lässt die Positionen 36 … 47 stehen (<c>a713_poolgruppen.py</c>). Wählt ein Manager beim Start Verein 45, liegt
    /// der Verdrängte auf Satz 45 und gehört zu keiner Gruppe. Rot vorher: Gruppe 3 = [26, 36, 37, 38, 39, 40, 41].
    /// </summary>
    [Fact]
    public void A713_Group3_IsRecords36To42_AfterStartPickOutside()
    {
        var game = Create(1, 45);
        var expected = game.Seasons.OutsidePlaces().Take(PoolDistributionRules.NoLeagueCount).OrderBy(c => c).ToList();
        Assert.Equal(Enumerable.Range(36, 7), expected);
        Assert.Equal(expected, Group3(game));
        var displaced = game.Seasons.OutsidePlaces()[45 - SeasonModule.FirstOutsidePlace];
        Assert.True(displaced < SeasonModule.FirstOutsidePlace, "Verdrängter auf Satz 45");
        Assert.Equal(-1, TransferMarket.PoolGroup(game, displaced));
    }

    /// <summary>
    /// A713 nach einem echten Oberliga-Austausch (Mehrsaisonprobe, vier Saisonwechsel): Gruppe 3 bleibt genau die Plätze
    /// 36 … 42, alle ohne Liga; der Oberliga-Absteiger übernimmt den Platz seines Nachrückers (Datei 0x29C78–0x29CF7) und
    /// liegt damit in Gruppe 3, wenn der Nachrücker von Platz 36 … 41 kam (random(36, 41), Datei 0x56275).
    /// </summary>
    [Fact]
    public void A713_Group3_FollowsOutsidePlaces_OverFourSeasonChanges()
    {
        var game = Create(3, 5);
        var movedIn = false;
        for (var season = 0; season < 4; season++)
        {
            PlayToSeasonOver(game);
            game.Seasons.StartNextSeason();
            var places = game.Seasons.OutsidePlaces().Take(PoolDistributionRules.NoLeagueCount).ToList();
            Assert.Equal(places.OrderBy(c => c), Group3(game));
            Assert.All(places, c => Assert.Null(game.Clubs[c].League));
            movedIn |= places.Any(c => c < SeasonModule.FirstOutsidePlace);
        }
        Assert.True(movedIn, "Ein Oberliga-Absteiger liegt nach dem Austausch auf Platz 36 … 41");
    }

    /// <summary>
    /// Pool-Mehrsaisonprobe mit zwei Managern (passiv Verein 5, aktiv Verein 45 – Start auf dem Platz des
    /// Verdrängten, Verträge werden jedes Jahr verlängert), vier Saisonwechsel, drei Saaten: Gruppe 3 bleibt die ersten sieben
    /// Außenplätze, der Verdrängte auf Satz 45 liegt in keiner Gruppe, kein Spieler steht zweimal im Pool, freie Plätze
    /// sind nicht älter als 42 (A713/A945).
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void PoolProbe_TwoManagers_OverFourSeasonChanges(int seed)
    {
        var game = Create(seed, 5, 45);
        for (var season = 0; season < 4; season++)
        {
            foreach (var p in game.Clubs[45].Players)
                p.SetContractYears(Math.Max(p.ContractYears, 3)); // aktiver Manager verlängert jeden Vertrag
            PlayToSeasonOver(game);
            game.Seasons.StartNextSeason();
            var places = game.Seasons.OutsidePlaces().Take(PoolDistributionRules.NoLeagueCount).ToList();
            Assert.Equal(places.OrderBy(c => c), Group3(game));
            Assert.All(places, c => Assert.Null(game.Clubs[c].League));
            var pool = game.Transfers.TransferMarket.Pool;
            Assert.Equal(pool.Count, pool.Select(s => s.Player).Distinct(ReferenceEqualityComparer.Instance).Count());
            Assert.All(pool.Where(s => s.Owner != PoolOwner.Taken), s => Assert.True(s.Player.Age <= 42, $"Alter {s.Player.Age}"));
        }
    }

    /// <summary>
    /// A945: Der Platz eines nach Vertragsende verlorenen Spielers (Besitzer bleibt Manager) wird bei
    /// Alter &gt; random(37, 42) neu angelegt. [ORIGINAL] Schleifenkopf Datei 0x2769E–0x27732: kein Kaderplatz (0x4C6B6 liefert
    /// Null) → 0x2787A, Neuanlage Datei 0x27947–0x279D6 ohne Schreiben des Besitzers +0x1A (<c>a945_verlorener_platz.py</c>:
    /// Platz 7, Besitzer 0). Rot vorher: Alter 46.
    /// </summary>
    [Fact]
    public void A945_LostSlot_IsRenewedWhenOld()
    {
        var game = Create(1, 5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        foreach (var p in club.Players)
            p.With(contractYears: 3, age: 25);
        var lost = club.Players[3];
        var index = game.Transfers.TransferMarket.Pool.First(s => ReferenceEquals(s.Player, lost)).Index;
        lost.SetContractYears(1);
        PlayToSeasonOver(game);
        game.Seasons.StartNextSeason();
        Assert.Same(lost, game.Transfers.TransferMarket.Pool[index - 1].Player);
        lost.SetAge(45); // nach dem Altern 46 > 42
        PlayToSeasonOver(game);
        game.Seasons.StartNextSeason();
        var slot = game.Transfers.TransferMarket.Pool[index - 1];
        Assert.Equal(PoolOwner.Taken, slot.Owner);
        Assert.Equal(0, slot.Manager);
        Assert.NotSame(lost, slot.Player);
        Assert.InRange(slot.Player.Age, 18, 25);
        Assert.Contains(lost, game.Transfers.RetiredPlayers);
    }

    /// <summary>
    /// A945: Plätze auf der Transferliste (Besitzer 4) werden <b>nicht</b> neu angelegt. [ORIGINAL] 0x4C6B6 sucht
    /// den Kaderplatz auch im Markt-Satz 4; der Schleifenkopf vergleicht dessen Satz mit
    /// DGROUP 0xA70E und überspringt den Platz (Datei 0x2770C–0x27714; <c>a945_verlorener_platz.py</c>, dritter Lauf: Platz 9 mit
    /// Kaderplatz in Satz 4 bleibt Alter 45, 198 Würfe). Die Liste bleibt über den Saisonwechsel stehen. Gegenprobe zum
    /// Vorschlag (dort ohne Kaderplatz nachgebildet): das Remake war hier schon gleich.
    /// </summary>
    [Fact]
    public void A945_MarketSlot_IsNotRenewed()
    {
        var game = Create(1, 5);
        var players = new Dictionary<int, Player>();
        PlayToSeasonOver(game, g =>
        {
            foreach (var s in g.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Market))
            {
                players.Add(s.Index, s.Player);
                s.Player.SetAge(45);
            }
        });
        Assert.NotEmpty(players);
        game.Seasons.StartNextSeason();
        foreach (var (i, p) in players)
        {
            Assert.Same(p, game.Transfers.TransferMarket.Pool[i - 1].Player);
            Assert.Equal(46, p.Age);
        }
    }

    /// <summary>
    /// A945: Der Wurf Alter &gt; random(37, 42) fällt im Zug jedes Managers. [ORIGINAL] Die Schleife Datei
    /// 0x2769E–0x279EA liegt in der Managerschleife von 0x26F20 (Datei 0x279ED–0x279FA bis [0x386]); das Altern 0x274A7 nur bei
    /// Manager 0 (<c>a945_verlorener_platz.py</c>: 199 Würfe je Zug). Mit zwei Managern und Alter 38 endet die Laufbahn mit
    /// 1 − (5/6)² ≈ 0,31 statt 1/6. Rot vorher: 84 von 420 ≈ 0,20. Zehn Saaten statt drei: Die Quote hängt am Zufallsverlauf
    /// vor der Poolschleife (Saaten 1–3 ergeben 97 von 425, 1–10 375 von 1413 ≈ 0,27, 16–55 ≈ 0,28). Saaten 11–20 statt 1–10:
    /// mit der Verlängerung des Originals (erstes Tor entscheidet) ergeben 1–10 326 von 1408 ≈ 0,23, 11–40 1190 von 4240 ≈ 0,28.
    /// </summary>
    [Fact]
    public void A945_FreeSlot_RollsOncePerManager()
    {
        int renewed = 0, total = 0;
        foreach (var seed in Enumerable.Range(11, 10))
        {
            var game = Create(seed, 5, 6);
            var free = new List<PoolSlot>();
            PlayToSeasonOver(game, g =>
            {
                free = g.Transfers.TransferMarket.Pool.Where(s => s.Owner == PoolOwner.Free).ToList();
                foreach (var s in free)
                    s.Player.SetAge(37);
            });
            game.Seasons.StartNextSeason();
            foreach (var s in free)
            {
                total++;
                // Das Umbenennen ersetzt den Spieler mit denselben Werten (Alter 38); neu angelegt heißt Alter 18 … 25.
                if (game.Transfers.TransferMarket.Pool[s.Index - 1].Player.Age < 30)
                    renewed++;
            }
        }
        Assert.True(renewed > total * 0.24, $"{renewed} von {total}");
        Assert.True(renewed < total * 0.40, $"{renewed} von {total}");
    }
}
