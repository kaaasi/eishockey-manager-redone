using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Random;

/// <summary>
/// Nationalspieler des Pools beim Spielstart (Datei 0x2A0B5 → 0x5ACA0 mit Art 0): Der Ländersatz random(52, 63) steht in der gemischten
/// Folge der WM (0x35EDD vor der Spielvorbereitung), und der Satz Deutschlands (DGROUP 0x6AC) wird ohne Bundestrainer neu gezogen
/// (Datei 0x5ADA5–0x5ADC0; Nachbildung <c>r36_regeln.py</c>). In 92 Ständen des Originals steht kein freier Spieler Deutschlands im Pool.
/// </summary>
public class StartNationalPlayersTests
{
    /// <summary>Synthetische Datenbank, in der jedes Land einen vollen Kader hat.</summary>
    private static ClubDatabase NamedNations()
    {
        var data = new byte[ClubDatabase.FileLength];
        for (var i = 0; i < ClubDatabase.ClubsWithSquad; i++)
        {
            var record = ClubDatabase.SquadOffset + i * ClubDatabase.SquadRecordLength;
            Encoding.ASCII.GetBytes($"VEREIN {i}").CopyTo(data, record);
            data[ClubDatabase.StrengthOffset + i * 3] = (byte)(100 - i % 12 * 5);
            for (var slot = 0; i >= NationalTeams.First && slot < ClubDatabase.SquadSize; slot++)
                Encoding.ASCII.GetBytes($"LAND {i} {slot}").CopyTo(data, record + ClubDatabase.NameLength + slot * ClubDatabase.PlayerRecordLength);
        }
        return ClubDatabase.Parse(data);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NewGame_NamesFollowMixedNations_GermanyDrawnAgain(bool worldOnly)
    {
        var redrawn = 0;
        for (var seed = 1; seed <= 10; seed++)
            redrawn += CheckStart(NamedNations(), seed, worldOnly);
        Assert.True(redrawn > 0, "Satz Deutschlands nie gezogen");
    }

    [GameDataFact]
    public void NewGame_OriginalDatabase_NamesFollowMixedNations_GermanyDrawnAgain()
    {
        var redrawn = 0;
        for (var seed = 1; seed <= 10; seed++)
            redrawn += CheckStart(ClubDatabase.Load(TestGameData.Load()), seed, worldOnly: false);
        Assert.True(redrawn > 0, "Satz Deutschlands nie gezogen");
    }

    /// <summary>Rechnet 0x5ACA0 mit einer Kopie des Stroms nach; Rückgabe: Neuzüge des deutschen Satzes.</summary>
    private static int CheckStart(ClubDatabase database, int seed, bool worldOnly)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = 2 });
        if (worldOnly)
            Assert.True(setup.ToggleClubCompetitions());
        var stream = new Dictionary<NewGame.StartStep, OriginalRandomState>();
        List<(int Index, int Club, string Name)> pool = [];
        var game = NewGame.Create(database, setup, seed, (step, g) =>
        {
            stream[step] = g.OriginalRandom.Capture();
            if (step == NewGame.StartStep.Rest)
                pool = [.. g.Transfers.TransferMarket.Pool.Select(s => (s.Index, s.Club, s.Player.Name))];
        });
        var order = game.Cups.WorldCup!.Order;
        var names = game.Transfers.TransferMarket.DatabaseNames.ToDictionary(n => (n.Club, n.Slot), n => n.Name);
        var sim = OriginalRandom.FromState(stream[NewGame.StartStep.Nationals]);
        int[] bounds = [0, 2, 12, 25];
        var used = pool.Where(s => s.Index < 179).Select(s => s.Name).ToHashSet();
        var redrawn = 0;
        for (var i = 179; i < 200; i++)
        {
            var role = i < 184 ? 0 : i < 191 ? 1 : 2;
            while (true)
            {
                int club;
                while ((club = order[TransferRules.Random16(sim, 52, 63) - 52]) == NationalTeams.Germany)
                    redrawn++;
                var slot = TransferRules.Random16(sim, bounds[role], bounds[role + 1] - 1);
                if (TransferRules.Random16(sim, 0, 15) == 0)
                    slot = TransferRules.Random16(sim, 0, 1);
                if (!names.TryGetValue((club, slot), out var name) || !used.Add(name))
                    continue;
                Assert.Equal((i, club, name), pool.Single(s => s.Index == i));
                break;
            }
        }
        Assert.Equal(sim.Capture(), stream[NewGame.StartStep.Rest]);
        return redrawn;
    }
}
