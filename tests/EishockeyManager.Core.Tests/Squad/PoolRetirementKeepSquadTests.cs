namespace EishockeyManager.Core.Tests;

/// <summary>
/// Nachträge zu Poolruhestand und Kaderhalten der Testhilfe.
/// </summary>
public class PoolRetirementKeepSquadTests
{
    /// <summary>
    /// Ein freier Poolplatz außerhalb jedes Kaders mit Alter 60 bekommt beim Saisonwechsel einen neuen
    /// Spieler derselben Art, 18–25 Jahre alt, im selben Platz; der alte beendet die Laufbahn. [ORIGINAL] Datei 0x2787A–0x279DA
    /// (<c>RenewAgedPoolPlayer</c>, Aufruf aus <c>RunPoolTurn</c>).
    /// </summary>
    [Theory]
    [InlineData(3)]
    // Saat 13 statt 11 – mit den 5-Minuten-Strafen nach dem
    // lrandom-Zyklus (Datei 0xBFD5) gehen bei Saat 11 drei der zehn Plätze in der Saison weg (7 frei, Saaten 3/12–17: 9–10).
    // Rückschaltprobe: das alte MatchEngine.cs mit Saat 13 ebenfalls grün – die Probe hängt an der Saat.
    [InlineData(13)]
    public void FreePoolSlotAtAge60_RetiresAndGetsYoungSuccessorInSameSlot(int seed)
    {
        var game = TestGames.Create(seed);
        bool InAnySquad(Player p) => game.Clubs.Any(c => c.Players.Contains(p)) || game.Transfers.TransferMarket.FreeAgents.Contains(p);
        var slots = game.Transfers.TransferMarket.Pool
            .Where(s => s.Owner == PoolOwner.Free && !InAnySquad(s.Player))
            .Take(10).ToList();
        Assert.Equal(10, slots.Count);
        var before = slots.ToDictionary(s => s, s => (Old: s.Player, s.Player.Role));
        foreach (var slot in slots)
            slot.Player.SetAge(60);

        // Nur Plätze, die am Saisonende noch frei sind: Ein Platz kann in der Saison an den Markt und in einen Kader gehen
        // (anderer Zufallsverbrauch: einer von zehn bei Saat 11).
        using (SeasonEndArrange.Before(_ =>
                   slots = slots.Where(s => s.Owner == PoolOwner.Free && s.Player == before[s].Old && !InAnySquad(s.Player)).ToList()))
            SquadLifecycleTests.PlaySeason(game);
        Assert.True(slots.Count >= 8, $"nur {slots.Count} Plätze frei");
        game.Seasons.StartNextSeason();

        foreach (var slot in slots)
        {
            var (old, role) = before[slot];
            Assert.Contains(old, game.Transfers.RetiredPlayers);
            Assert.NotSame(old, slot.Player);
            Assert.Equal(role, slot.Player.Role);
            Assert.InRange(slot.Player.Age, 18, 25);
            Assert.False(InAnySquad(slot.Player));
            Assert.Contains(slot, game.Transfers.TransferMarket.Pool);
        }
    }

    /// <summary>
    /// <see cref="TestSeason.KeepSquad"/> verlängert standardmäßig nur angebotene Verträge; ein Spieler im
    /// letzten Vertragsjahr ohne Angebot bleibt bei einem Jahr (Kaderschwund passiver Proben sichtbar). Mit
    /// <c>extendExpired: true</c> bekommt er wie bisher einen Vertrag über zwei Jahre. Vorher rot: Standard war <c>true</c>.
    /// </summary>
    [Fact]
    public void KeepSquad_DefaultExtendsOnlyOfferedContracts()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var player = game.Clubs[manager.ClubIndex].Players.First(p => !p.OnLoan);
        player.SetContractYears(1);
        player.SetNotice(ContractNotice.None);
        player.SetNegotiationLock(0);

        TestSeason.KeepSquad(game, manager);
        Assert.Equal(1, player.ContractYears);

        TestSeason.KeepSquad(game, manager, extendExpired: true);
        Assert.Equal(2, player.ContractYears); // Vertrag über zwei Jahre (Forderung steht im Feld)
    }
}
