using EishockeyManager.Tests.Support;
namespace EishockeyManager.Core.Tests;

/// <summary>
/// A1050: Kaderlauf des Saisonwechsels zwischen Vertragsablauf und Poolschleife wie in em.exe 0x26F20
/// (<c>docs/analyse/a1050-kaderlauf.md</c>, Nachbildung <c>tools/reverse-engineering/abgleich/a1050_kaderlauf.py</c>).
/// </summary>
public class A1050KaderlaufTests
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

    /// <param name="arrange">Aufbau unmittelbar vor der ersten Poolschleife des Saisonendes.</param>
    /// <returns>Schritte des letzten Tages.</returns>
    private static IReadOnlyList<SeasonStep> PlayToSeasonOver(GameState game, Action<GameState>? arrange = null)
    {
        IReadOnlyList<SeasonStep> steps = [];
        using var before = arrange is null ? null : SeasonEndArrange.Before(arrange);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 20_000, "Saisonende nicht erreicht");
            if (game.National.NationalTurn && game.National.NationalCoach!.Squad.Count == 0)
                game.National.AutoNominate();
            steps = game.Continue();
        }
        return steps;
    }

    /// <summary>
    /// Meldungen des Fensters „Saisonende“ für den ersten Manager. [ORIGINAL] 0x4B2F6 zeigt sie sofort (Datei 0x2790B, 0x4B5C7), der Aufrufer
    /// löscht den Satz danach (Datei 0x2791D); im Posteingang steht sie nie.
    /// </summary>
    private static List<string[]> SeasonEndMessages(GameState game, IReadOnlyList<SeasonStep> steps)
    {
        var messages = steps.OfType<SeasonEndMessageStep>().Where(s => s.Manager == 0).Select(s => s.Message.Lines.ToArray()).ToList();
        Assert.All(messages, m => Assert.DoesNotContain(game.Finance(game.Managers[0]).Inbox, i => i.Lines.SequenceEqual(m)));
        return messages;
    }

    private static PoolSlot SlotOf(GameState game, Player p) =>
        game.Transfers.TransferMarket.Pool.First(s => ReferenceEquals(s.Player, p));

    /// <summary>Anzahl der Würfe aus dem gemeinsamen Strom zwischen zwei Zuständen (höchstens 50).</summary>
    private static int Draws(OriginalRandomState from, OriginalRandomState to)
    {
        var r = OriginalRandom.FromState(from);
        for (var n = 0; n <= 50; n++)
        {
            if (r.Capture().Equals(to))
                return n;
            r.Next();
        }
        return -1;
    }

    private static Player Regular(GameState game, Club club, int skip = 0) =>
        club.Players.Where(p => !p.OnLoan && p.InjuredGames == 0).Skip(skip).First();

    /// <summary>
    /// A1050-1: Laufbahnende bei Vertragsende (Laufzeit 0, Ruhestand angekündigt) liegt im Original in der Poolschleife im Zug des
    /// Managers: Meldung, Kaderplatz frei, Besitzer 6 und neue Startwerte im selben Platz (Datei 0x278AB–0x279D6;
    /// <c>a1050_kaderlauf.py</c> Pool 11: Alter 18, Besitzer 6). Rot vorher: das Remake beendete die Laufbahn im Kaderlauf, der
    /// Platz behielt die Werte des alten Spielers (Alter 36 statt 18 … 25).
    /// </summary>
    [Fact]
    public void RetiringAtContractEnd_SlotIsRenewedInPoolLoop()
    {
        var game = Create(1, 5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        foreach (var p in club.Players)
            p.SetContractYears(3);
        var old = Regular(game, club);
        var slot = SlotOf(game, old);
        var steps = PlayToSeasonOver(game, _ => old.With(contractYears: 1, notice: ContractNotice.Retiring, age: 34));
        Assert.Contains(SeasonEndMessages(game, steps), m => m.SequenceEqual(SquadRules.RetirementText(old)));

        game.Seasons.StartNextSeason();

        Assert.DoesNotContain(old, club.Players);
        Assert.Contains(old, game.Transfers.RetiredPlayers);
        Assert.NotSame(old, slot.Player);
        Assert.Equal(PoolOwner.Free, slot.Owner);
        Assert.InRange(slot.Player.Age, 18, 25);
        Assert.Equal(old.Role, slot.Player.Role);
    }

    /// <summary>
    /// A1050-2: Sportinvalide (Kaderplatz +0x0D = 0xFF) verlassen am Saisonende den Kader: mit Versicherung Leistung · 60 und
    /// „NAME ist invalide.“, Kaderplatz frei, Besitzer 6, neue Startwerte (Datei 0x27722–0x27877 → 0x27906–0x279D6;
    /// <c>a1050_kaderlauf.py</c> Pool 12: Konto + 100 · 60, Alter 18, Besitzer 6). Rot vorher: der Spieler blieb im Kader.
    /// </summary>
    [Fact]
    public void PermanentlyInjured_LeavesAtSeasonEnd_WithInsurancePayout()
    {
        var game = Create(1, 5);
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        foreach (var p in club.Players)
            p.SetContractYears(3);
        var invalid = Regular(game, club);
        var slot = SlotOf(game, invalid);
        var steps = PlayToSeasonOver(game, _ => invalid.With(injuredGames: PlayerInjuries.Permanent, insurancePremium: 100));

        game.Seasons.StartNextSeason();

        Assert.DoesNotContain(invalid, club.Players);
        Assert.Contains(invalid, game.Transfers.RetiredPlayers);
        Assert.Equal(PoolOwner.Free, slot.Owner);
        Assert.InRange(slot.Player.Age, 18, 25);
        Assert.Contains(SeasonEndMessages(game, steps), m => m.Length == 2 && m[0] == invalid.Name + " ist invalide."
                                                             && m[1].EndsWith("6.000 DM", StringComparison.Ordinal));
    }

    /// <summary>
    /// A1050-2 ohne Versicherung: Nachricht Art 6 „NAME ist Sportinvalide.“ / „Er verläßt Ihre Mannschaft
    /// endgültig.“ (Datei 0x2773F–0x27765; Text em.exe Datei ab 0x19500, Eintrag 53 + 6), Konto unverändert, Platz frei und neu.
    /// Rot vorher: „NAME ist invalide.“.
    /// </summary>
    [Fact]
    public void PermanentlyInjured_WithoutInsurance_ReportsSportInvalid()
    {
        var game = Create(1, 5);
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        foreach (var p in club.Players)
            p.SetContractYears(3);
        var invalid = Regular(game, club);
        var slot = SlotOf(game, invalid);
        var steps = PlayToSeasonOver(game, _ => invalid.With(injuredGames: PlayerInjuries.Permanent, insurancePremium: 0));

        game.Seasons.StartNextSeason();

        Assert.DoesNotContain(invalid, club.Players);
        Assert.Contains(invalid, game.Transfers.RetiredPlayers);
        Assert.Equal(PoolOwner.Free, slot.Owner);
        Assert.InRange(slot.Player.Age, 18, 25);
        var messages = SeasonEndMessages(game, steps);
        Assert.Contains(messages, m => m.SequenceEqual([invalid.Name + " ist Sportinvalide.", "Er verläßt Ihre Mannschaft endgültig."]));
        Assert.DoesNotContain(messages, m => m[0] == invalid.Name + " ist invalide.");
    }

    /// <summary>
    /// R1173 P3-1: Kaderplatz eines ausgeschiedenen Managers (nur aus älteren Spielständen) mit Laufzeit 0 und angekündigtem
    /// Ruhestand. Die Managerschleife von 0x26F20 läuft bis [0x386], auch für Entlassene (Datei 0x279ED–0x279FA); das Remake
    /// beendet die Laufbahn im Rückfall. Rot vorher: der Spieler blieb mit Laufzeit 0 im Kader.
    /// </summary>
    [Fact]
    public void DismissedManager_RetiringAtContractEnd_LeavesSquad()
    {
        var game = Create(1, 5, 6);
        var club = game.Clubs[6];
        foreach (var p in club.Players)
            p.SetContractYears(3);
        var old = Regular(game, club);
        PlayToSeasonOver(game, g =>
        {
            g.Managers[1].SetDismissed(true);
            old.With(contractYears: 1, notice: ContractNotice.Retiring);
        });

        game.Seasons.StartNextSeason();

        Assert.DoesNotContain(old, club.Players);
        Assert.Contains(old, game.Transfers.RetiredPlayers);
    }

    /// <summary>
    /// A1050-3: Die Poolschleife würfelt random(37, 42) auch für jeden Platz mit Kaderplatz des Managers am Zug (Datei
    /// 0x27722–0x27732 → 0x27897), nicht für Plätze im Kader eines anderen Managers und nicht für Sportinvalide
    /// (<c>a1050_kaderlauf.py</c>: Zug 0 Pool 10, 11, 14, 15; Zug 1 Pool 13; Pool 12 ohne Wurf). Rot vorher: kein Wurf.
    /// </summary>
    [Fact]
    public void PoolLoop_DrawsOncePerSquadPlace_OfManagerAtTurn()
    {
        var game = Create(1, 5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var p = Regular(game, club);
        p.With(age: 25, contractYears: 2, notice: ContractNotice.None);
        var slot = SlotOf(game, p);

        var before = game.OriginalRandom.Capture();
        game.Transfers.RenewAgedPoolPlayer(slot);
        Assert.Equal(1, Draws(before, game.OriginalRandom.Capture()));
        Assert.Same(p, slot.Player);
        Assert.Contains(p, club.Players);
    }

    /// <summary>A1050-3, Gegenprobe: im Zug eines anderen Managers und für Sportinvalide kein Wurf random(37, 42).</summary>
    [Fact]
    public void PoolLoop_NoDraw_ForOtherManagerOrInvalid()
    {
        var game = Create(1, 5, 6);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var p = Regular(game, club);
        var slot = SlotOf(game, p);

        var before = game.OriginalRandom.Capture();
        game.Transfers.RenewAgedPoolPlayer(slot, turn: 1);
        Assert.Equal(0, Draws(before, game.OriginalRandom.Capture()));

        var invalid = Regular(game, club, 1);
        invalid.SetInjuredGames(PlayerInjuries.Permanent);
        var invalidSlot = SlotOf(game, invalid);
        before = game.OriginalRandom.Capture();
        game.Transfers.RenewAgedPoolPlayer(invalidSlot, turn: 0);
        // ohne random(37, 42): der Datumswurf der Meldung Art 6 (0x4B2F6 über Datei 0x2790B, Wurf 0x4B33E) und die vier Würfe
        // der Neuanlage (Alter, s, Kondition, Technik; Datei 0x2794F–0x279BF)
        Assert.Equal(5, Draws(before, game.OriginalRandom.Capture()));
        Assert.DoesNotContain(invalid, club.Players);
    }

    /// <summary>
    /// A1050-4: Die erste Schleife löscht in jedem Kaderplatz die Angebotsbits +0x09 &amp; 0xC0 (Datei 0x274EB): ein offenes
    /// unaufgefordertes Angebot überlebt den Saisonwechsel nicht. Rot vorher: das Angebot blieb stehen.
    /// </summary>
    [Fact]
    public void UnsolicitedOffer_IsClearedAtSeasonChange()
    {
        var game = Create(1, 5);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        foreach (var p in club.Players)
            p.SetContractYears(3);
        Player? player = null;
        PlayToSeasonOver(game, g =>
        {
            player = Regular(g, club);
            player.SetUnsolicitedOffer(g.Clubs[0]);
        });

        game.Seasons.StartNextSeason();

        Assert.Contains(player!, club.Players);
        Assert.Null(player!.UnsolicitedOffer);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): vier Saisonwechsel, passiver Manager (Verein 5) und aktiver Manager (Verein 6, verlängert
    /// jeden Vertrag). Je Saison je Manager ein Spieler mit angekündigtem Ruhestand im letzten Vertragsjahr und ein Sportinvalider:
    /// beide verlassen den Kader, ihr Platz ist neu angelegt und frei. Danach dürfen ihn nur zwei Abläufe besetzen: die Jugend des zweiten
    /// Managers, die in dessen Zug (Datei 0x2728C–0x27320) nach der Poolschleife des ersten kommt (Datei 0x2769E–0x279EA), und der
    /// Listenwechsel an Tag 0 (Datei 0x54E65–0x54E7C). Danach steht kein Spieler mit Laufzeit 0 und
    /// angekündigtem Ruhestand mehr im Kader, kein Spieler zweimal im Pool und kein Angebot ist offen.
    /// </summary>
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void FourSeasonChanges_PassiveAndActive(int seed)
    {
        var game = Create(seed, 5, 6);
        for (var season = 0; season < 4; season++)
        {
            foreach (var p in game.Clubs[6].Players)
                p.SetContractYears(Math.Max(p.ContractYears, 3)); // aktiver Manager verlängert jeden Vertrag
            var leaving = new List<(Player Player, PoolSlot Slot, Manager Manager)>();
            PlayToSeasonOver(game, Arrange);

            void Arrange(GameState g)
            {
              foreach (var manager in g.Managers)
              {
                var club = game.Clubs[manager.ClubIndex];
                var candidates = club.Players.Where(p => !p.OnLoan && p.InjuredGames == 0 && p.Notice == ContractNotice.None
                                                         && game.Transfers.TransferMarket.Pool.Any(s => ReferenceEquals(s.Player, p)))
                    .Take(2).ToList();
                // Der passive Manager verlängert nicht; sein Kader leert sich über die Jahre (dann ohne Kandidaten).
                Assert.True(candidates.Count == 2 || manager.ClubIndex == 5, $"Saison {season} Verein {club.Index}");
                if (candidates.Count < 2)
                    continue;
                candidates[0].With(contractYears: 1, notice: ContractNotice.Retiring);
                candidates[1].SetInjuredGames(PlayerInjuries.Permanent);
                leaving.AddRange(candidates.Select(p => (p, SlotOf(game, p), manager)));
              }
            }

            game.Seasons.StartNextSeason();

            var youth = game.Seasons.History[^1].Managers.Single(m => m.Manager == 1).Events.Count(e => e == SeasonEvent.YouthJoined);
            foreach (var (p, slot, manager) in leaving)
            {
                Assert.DoesNotContain(game.Clubs, c => c.Players.Contains(p));
                Assert.InRange(slot.Player.Age, 18, 25);
                if (slot.Owner == PoolOwner.Taken && manager == game.Managers[0])
                    Assert.True(game.Clubs[game.Managers[1].ClubIndex].Players.Contains(slot.Player) && --youth >= 0, slot.Player.Name);
                else if (slot.Owner == PoolOwner.Market)
                    Assert.Contains(game.Transfers.TransferMarket.Listings, l => l.FromPool && l.Player == slot.Player);
                else
                    Assert.Equal(PoolOwner.Free, slot.Owner);
            }
            foreach (var manager in game.Managers)
                Assert.All(game.Clubs[manager.ClubIndex].Players, p =>
                {
                    Assert.False(p.ContractYears == 0 && p.Notice == ContractNotice.Retiring, p.Name);
                    Assert.Null(p.UnsolicitedOffer);
                    Assert.NotEqual(PlayerInjuries.Permanent, p.InjuredGames);
                });
            var pool = game.Transfers.TransferMarket.Pool;
            Assert.Equal(pool.Count, pool.Select(s => s.Player).Distinct(ReferenceEqualityComparer.Instance).Count());
        }
    }
}
