using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Regressionstest: Jeder Zugangspfad in einen Kader liefert einen vollständigen
/// Spieler – Alter, im Kader eindeutige Rückennummer, gültige Werte, Energie und Vertrag.
/// Die Prüfung steht bewusst hier im Test und nicht nur in <see cref="PlayerFactory.Validate"/>,
/// damit der Test die Fabrik nicht mit ihrer eigenen Regel abnimmt.
/// </summary>
public class PlayerFactoryTests
{
    private static void AssertComplete(Club club, Player p)
    {
        var where = $"{p.Name} ({club.Name})";
        Assert.False(string.IsNullOrWhiteSpace(p.Name), where);
        Assert.InRange(p.Age, 15, 45);
        Assert.InRange(p.Talent, 0, 9);
        Assert.InRange(p.Condition, 1, Player.MaxValue);
        Assert.InRange(p.Technique, 1, Player.MaxValue);
        Assert.InRange(p.Form, 1, Player.MaxValue);
        Assert.InRange(p.Energy, 1, 100);
        Assert.InRange(p.Number, 1, 99);
        Assert.True(club.Players.Count(q => q.Number == p.Number) == 1, $"Rückennummer {p.Number} doppelt: {where}");
        Assert.InRange(p.ContractYears, Contracts.MinYears, Contracts.MaxYears);
        Assert.True(p.MonthlySalary >= Contracts.MinSalary, $"Gehalt {p.MonthlySalary}: {where}");
        Assert.Contains(p, club.Players);
    }

    [Fact]
    public void GameStart_EverySquadPlayerIsComplete()
    {
        var game = TestGames.Create();
        var clubs = game.Clubs.Where(c => c.Players.Count > 0).ToList();
        Assert.NotEmpty(clubs);
        foreach (var club in clubs)
            foreach (var p in club.Players)
                AssertComplete(club, p);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TransferMarket_BoughtOrLoanedPlayerIsComplete(bool loan)
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        manager.SetMoney(5_000_000);
        var listing = game.Transfers.TransferMarket.Listings[0];
        listing.Player.SetNumber(club.Players[0].Number); // gleiche Nummer wie ein eigener Spieler

        var offer = (loan ? listing.LoanFee : listing.Price) * 135 / 100; // 135 %: im Original immer angenommen (über random(110, 130) %, 0x4991D)
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Buy(game, manager, listing, offer, loan));
        AssertComplete(club, listing.Player);
        Assert.Equal(loan, listing.Player.OnLoan);
    }

    [Fact]
    public void TransferMarket_PlayerSoldToComputerClubGetsFreeNumber()
    {
        // Saat 2: Der Bieter von 0x059B8 ist eine Satznummer 0 … 42; im Testspiel haben die Sätze 36 … 42 keinen Kader (bei
        // Saat 1 bietet Satz 39). Die Probe hängt an der Saat.
        var game = TestGames.Create(2);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        var player = club.Players.Last(p => p.Role == PlayerRole.Forward);
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, manager, player));
        var listing = game.Transfers.TransferMarket.ListingOf(player)!;
        TestSeason.RunUntil(game, () => game.Transfers.TransferMarket.Bids.Count > 0);
        var bid = Assert.Single(game.Transfers.TransferMarket.Bids);
        var buyer = bid.Buyer;
        Assert.True(buyer.Players.Count > 0, $"Vorbedingung verletzt: Bieter {buyer.Name} ohne Kader");
        player.SetNumber(buyer.Players[0].Number);

        game.Transfers.TransferMarket.Accept(game, bid);
        AssertComplete(buyer, player);
    }

    [Fact]
    public void TalentSearch_TalentIsComplete() // „Spion“ der Transferliste (Talent aus dem Pool)
    {
        var successes = 0;
        // Die Probe hängt an der Saat (Saat 1): Startbelastung 80–120 (A130, Datei 0x42E4C), Spielplan über die Satzfolge,
        // Spielabrechnung 0x544C0 mit random(0, 4) je Kaderplatz vor jedem Spiel eines Managervereins (A093, Datei
        // 0x548A8–0x548E7), Verletzung außerhalb des Spiels (A864, Datei 0x07462–0x07548) und Alterung verlorener Pool-Spieler
        // (A391) bestimmen den Zufallsverlauf. Bei anderen Saaten bleiben entweder alle 15 Suchen erfolglos oder eine Suche
        // läuft über das Saisonende (Continue im Saisonende); Saat 1 vermeidet beides.
        // Saat 2 statt 1 – Länder- und Ligamischung am Saisonwechsel ziehen aus lrandom (Datei 0x35EDD), anderer rand-Verlauf ab dem ersten Saisonwechsel; bei 1 bleiben alle 15 Suchen erfolglos. Die Probe hängt an der Saat.
        // Saat 1 statt 2 – die Werbebewertung am Anfang des ersten Tageslaufs und die Platzwahl ohne Meisterplatz ziehen beim Spielstart (Datei 0x54CC2, 0x29CCC), anderer
        // Verlauf; unter 1–12 scheitern nur 2 und 8. Die Probe hängt an der Saat.
        var game = TestGames.Create(1);
        var manager = game.ActiveManager;
        var club = game.Clubs[manager.ClubIndex];
        // Die Finanz-Zufallsquelle hängt nicht vom Spielstand-Seed ab: mehrere Suchen in einem Spiel statt mehrerer Spiele.
        // Mit dem Zufallsverlauf des gemeinsamen Stroms endet die erste
        // Saison nach fünf erfolglosen Suchen (Erfolg je Suche 1 : SuccessDie). Die Probe geht deshalb über das Saisonende hinaus
        // in die nächste Saison, statt nach der ersten Saison aufzuhören.
        for (var search = 0; search < 15 && successes == 0; search++)
        {
            while (game.Seasons.Phase != SeasonPhase.Running)
            {
                if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                    game.Seasons.StartNextSeason();
                else
                    game.Continue();
            }
            manager.SetMoney(1_000_000);
            TestSeason.KeepSquad(game, manager);
            var before = club.Players.ToList();
            Assert.Equal(TalentSearchStart.Started, search % 2 == 0
                ? game.Finances.StartTalentSearch(manager)
                : TalentScout.Search(game, manager));
            for (var i = 0; i < 400 && game.Finance(manager).TalentSearch is not null; i++)
                game.Continue();
            Assert.Null(game.Finance(manager).TalentSearch);

            foreach (var talent in club.Players.Except(before).Where(p => p.ContractYears is 2 or 3 && p.Age is >= 18 and <= 21))
            {
                successes++;
                AssertComplete(club, talent);
            }
        }
        Assert.True(successes > 0, "Keine erfolgreiche Talentsuche in 15 Versuchen");
    }
}
