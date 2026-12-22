using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// weitere Manager im laufenden Spiel (Kachel „Neuer“ → Spielvorbereitung im
/// Hinzufügen-Modus, em.exe 0x28165 mit DGROUP 0x386 &gt; 0).
/// </summary>
public class AddManagerTests
{
    private static GameState MidSeason(int matchDays = 3)
    {
        var game = TestGames.Create();
        for (var i = 0; i < matchDays; i++)
            TestSeason.PlayMatchDay(game);
        return game;
    }

    private static ManagerSetup Newcomer(int? club = 7) => new() { Name = "Neu", Head = 4, ClubIndex = club };

    [Fact]
    public void AddManager_MidSeason_SeatsPoolSquadWithStartValues()
    {
        var game = MidSeason();
        var level = game.Setup.Managers[0].Level;
        var chosen = game.Clubs[7].Name;

        var manager = game.Seasons.AddManager(Newcomer());

        Assert.Equal(2, game.Managers.Count);
        Assert.Same(manager, game.Managers[1]);
        // Der Platztausch (Datei 0x29C3B) zieht aus dem Spielzufall; der gewählte Verein kann den Platz
        // wechseln, deshalb über den Namen statt über Platz 7.
        Assert.Equal(chosen, game.Clubs[manager.ClubIndex].Name);
        Assert.Equal(level, manager.Level);
        Assert.Equal(FinanceRules.StartMoney(level), manager.Money); // [ORIGINAL] Datei 0x29BD5
        var club = game.Clubs[manager.ClubIndex];
        // [ORIGINAL] Kadertabelle DGROUP 0x169 nach Start-Liga Bundesliga: 2/10/13
        Assert.Equal(2, club.Players.Count(p => p.Role == PlayerRole.Goalkeeper));
        Assert.Equal(10, club.Players.Count(p => p.Role == PlayerRole.Defender));
        Assert.Equal(13, club.Players.Count(p => p.Role == PlayerRole.Forward));
        var start = SquadSetup.StartBase(League.Bundesliga, StartStrength.Mittelfeld);
        var pool = game.Transfers.TransferMarket.Pool;
        foreach (var p in club.Players)
        {
            var slot = Assert.Single(pool, s => ReferenceEquals(s.Player, p));
            Assert.Equal(PoolOwner.Taken, slot.Owner);
            Assert.Equal(manager.ClubIndex, slot.Club);
            Assert.InRange(slot.Index, 1, 179); // keine Nationalspieler (Datei 0x29962)
            Assert.InRange(p.Age, 19, 31);
            Assert.InRange(p.Technique, start - 2, start + 2);
            Assert.InRange(p.Condition, start - 2, start + 2);
            Assert.InRange(p.Form, 40, 60);
            Assert.InRange(p.Strain, 80, 120);
            Assert.Equal(1, p.ContractYears); // [ORIGINAL] 0x42CB1(i, 1, …) → +0x0B = 1
            Assert.True(p.MonthlySalary > 0);
            Assert.Empty(PlayerFactory.Validate(club, p));
        }
        Assert.Equal(Enumerable.Range(1, club.Players.Count), club.Players.Select(p => p.Number));
        Assert.Equal(2, game.Setup.Managers.Count);
        Assert.Equal(League.Bundesliga, game.Setup.Managers[1].StartLeague);
    }

    [Fact]
    public void AddManager_KeepsTurnAndGivesNewcomerTheSameDay()
    {
        var game = MidSeason();
        var day = game.Day;
        var played = game.PlayedMatchDays;

        game.Seasons.AddManager(Newcomer());

        Assert.Equal(0, game.CurrentManager); // [ORIGINAL] Datei 0x4575B–0x45761: Manager am Zug bleibt
        Assert.False(game.IsLastTurnOfDay);
        game.Seasons.Continue();
        Assert.Equal(1, game.CurrentManager);
        Assert.Equal(day, game.Day);
        Assert.Equal(played, game.PlayedMatchDays);
    }

    /// <summary>
    /// A464: Kader, Platztausch und Startwerte des Neuen ziehen aus dem gemeinsamen
    /// Strom (Spielvorbereitung im Hinzufügen-Modus, Datei 0x2993A–0x29EF7, alle Würfe über 0x38:0x847). Vorher prüfte der Test das
    /// Gegenteil (eigene Quelle, Hauptquelle unberührt); die Folge der Würfe rechnet SharedStreamTalentStadiumTests nach.
    /// </summary>
    [Fact]
    public void AddManager_DrawsFromSharedStream()
    {
        var game = MidSeason();
        var before = game.OriginalRandom.Capture();

        game.Seasons.AddManager(Newcomer());

        Assert.NotEqual(before, game.OriginalRandom.Capture());
    }

    [Fact]
    public void AddManager_WithoutClub_PicksFreeClubOfStartLeague()
    {
        var game = MidSeason();

        var manager = game.Seasons.AddManager(Newcomer(club: null));

        Assert.NotEqual(game.Managers[0].ClubIndex, manager.ClubIndex);
        Assert.Equal(League.Bundesliga, game.Clubs[manager.ClubIndex].League);
    }

    [Fact]
    public void AddManager_Rejects_TakenClub_EmptyName_AndFifthManager()
    {
        var game = MidSeason(0);
        Assert.Throws<ArgumentException>(() => game.Seasons.AddManager(Newcomer(game.Managers[0].ClubIndex)));
        Assert.Throws<ArgumentException>(() => game.Seasons.AddManager(new ManagerSetup { Name = "", ClubIndex = 8 }));
        Assert.Single(game.Managers);

        // A464: Der Platztausch der Neuen (Datei 0x29C3B) zieht aus dem
        // gemeinsamen Strom; welchen Platz ein Neuer übernimmt, hängt damit vom Stand des Stroms ab (mit festen Vereinen 8, 9, 10 war
        // je nach Stand einer schon vergeben, „nicht wählbar“). Die Neuen nehmen deshalb den jeweils ersten freien Verein. Geprüft
        // wird die Sperre bei vier Managern, nicht der Verein.
        int Free() => Enumerable.Range(0, NewGame.SelectableClubs).First(c => !game.Seasons.IsClubManaged(c));
        game.Seasons.AddManager(Newcomer(Free()));
        game.Seasons.AddManager(new ManagerSetup { Name = "Drei", ClubIndex = Free() });
        game.Seasons.AddManager(new ManagerSetup { Name = "Vier", ClubIndex = Free() });

        Assert.False(game.Seasons.CanAddManager); // [ORIGINAL] Datei 0x45057: Sperre bei vier Managern
        Assert.Throws<InvalidOperationException>(() => game.Seasons.AddManager(new ManagerSetup { Name = "Fünf", ClubIndex = Free() }));
        Assert.Equal(4, game.Managers.Count);
    }

    [Fact]
    public void AddManager_RemovesMarketSlotsOfTheClub()
    {
        var game = MidSeason();
        var club = game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.Seller is null && !game.Seasons.IsClubManaged(l.From.Index)
            && l.From.Index < NewGame.SelectableClubs)?.From;
        Assert.NotNull(club);

        game.Seasons.AddManager(Newcomer(club.Index));

        Assert.DoesNotContain(game.Transfers.TransferMarket.Listings, l => l.From == club);
    }

    [Fact]
    public void AddManager_SurvivesSaveAndLoad()
    {
        var game = MidSeason();
        game.Seasons.AddManager(Newcomer());

        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;

        Assert.Equal(2, loaded.Managers.Count);
        Assert.Equal("Neu", loaded.Managers[1].Name);
        Assert.Equal(game.Clubs[7].Players.Select(p => p.Name), loaded.Clubs[7].Players.Select(p => p.Name));
        Assert.Equal(SaveGame.Save(game), SaveGame.Save(loaded));
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): Manager kommt in Saison 1 hinzu, dann vier Saisonwechsel; Manager 0 passiv,
    /// der neue aktiv (verlängert seine Verträge). Beide bleiben im Spiel, Kader und Pool bleiben stimmig.
    /// </summary>
    [Fact]
    public void AddManager_MultiSeason_FourSeasonChanges_PassiveAndActive()
    {
        var game = MidSeason(5);
        var added = game.Seasons.AddManager(Newcomer());

        for (var change = 0; change < 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 5000, "Saisonende nicht erreicht");
                foreach (var manager in game.Managers)
                    manager.Money = 10_000_000; // keine Entlassung
                TestSeason.KeepSquad(game, added, extendExpired: true);
                game.Seasons.Continue();
            }
            Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
            game.Seasons.StartNextSeason();
        }

        Assert.Equal(GameState.FirstSeason + 4, game.Season);
        Assert.Equal(2, game.Managers.Count);
        Assert.All(game.Managers, m => Assert.False(m.Dismissed));
        var squad = game.Clubs[added.ClubIndex].Players;
        Assert.InRange(squad.Count, 18, 29);
        Assert.All(squad, p => Assert.Empty(PlayerFactory.Validate(game.Clubs[added.ClubIndex], p)));
        var pooled = game.Transfers.TransferMarket.Pool.Select(s => s.Player).ToHashSet(ReferenceEqualityComparer.Instance);
        Assert.All(squad.Where(p => !p.OnLoan), p => Assert.Contains(p, pooled));
        Assert.Equal(2, game.Seasons.History[^1].Managers.Count);
    }

    private static GameState Reload(GameState game)
    {
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        return loaded.Game!;
    }

    /// <summary>
    /// Neues Spiel → sichern → laden → Manager hinzufügen → Spieltage → sichern/laden bytegleich.
    /// Der Spielstandleser legte die Managerliste als Array an; <see cref="SeasonModule.AddManager"/> warf danach und hatte
    /// <c>Setup.Managers</c> schon verlängert.
    /// </summary>
    [Fact]
    public void AddManager_AfterLoad_ThenMatchDays_SaveLoadIsByteIdentical()
    {
        var game = Reload(MidSeason());

        var added = game.Seasons.AddManager(Newcomer());
        for (var i = 0; i < 6; i++)
            game.Seasons.Continue();

        Assert.Equal(2, game.Managers.Count);
        Assert.Equal(game.Managers.Count, game.Setup.Managers.Count);
        Assert.Same(added, game.Managers[1]);
        var saved = SaveGame.Save(game);
        var loaded = Reload(game);
        Assert.Equal(saved, SaveGame.Save(loaded));
        Assert.Equal("Neu", loaded.Managers[1].Name);
        // Auch das geladene Spiel nimmt weitere Manager an (bis vier).
        // A512: Der Platztausch (Datei 0x29C3B) zieht aus dem Spielzufall, den die 11 Würfe der
        // Baufirmen je Tag (Datei 0x3ED19–0x3ED48) verschieben; „Neu“ kann dabei auf Platz 8 landen – daher der erste freie Verein ab 8.
        var third = Enumerable.Range(8, NewGame.SelectableClubs - 8).First(c => loaded.Managers.All(m => m.ClubIndex != c));
        loaded.Seasons.AddManager(new ManagerSetup { Name = "Drei", Head = 5, ClubIndex = third });
        Assert.Equal(3, loaded.Managers.Count);
        Assert.Equal(3, loaded.Setup.Managers.Count);
    }

    /// <summary>Wie oben mit Originaldaten (1 Manager, Verein 2, Seed 5; Neuer Verein 7).</summary>
    [GameDataFact]
    public void AddManager_AfterLoad_OriginalData_SaveLoadIsByteIdentical()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        var game = Reload(NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, 5));

        game.Seasons.AddManager(new ManagerSetup { Name = "N", Head = 3, ClubIndex = 7 });
        for (var i = 0; i < 3; i++)
            TestSeason.PlayMatchDay(game);

        Assert.Equal(2, game.Managers.Count);
        Assert.Equal(2, game.Setup.Managers.Count);
        Assert.NotEmpty(game.Clubs[7].Players);
        var saved = SaveGame.Save(game);
        Assert.Equal(saved, SaveGame.Save(Reload(game)));
    }

    /// <summary>
    /// Abgelehntes Hinzufügen ändert nichts (alle Prüfungen vor der ersten Änderung); <c>Setup.Managers</c> und
    /// <c>Managers</c> bleiben gleich lang, auch im geladenen Spiel.
    /// </summary>
    [Fact]
    public void AddManager_Rejected_LeavesGameUnchanged()
    {
        var game = Reload(MidSeason());
        var before = SaveGame.Save(game);

        Assert.Throws<ArgumentException>(() => game.Seasons.AddManager(Newcomer(game.Managers[0].ClubIndex)));
        Assert.Throws<ArgumentException>(() => game.Seasons.AddManager(new ManagerSetup { Name = "", ClubIndex = 8 }));
        Assert.Throws<ArgumentException>(() => game.Seasons.AddManager(Newcomer(NewGame.SelectableClubs)));

        Assert.Single(game.Managers);
        Assert.Single(game.Setup.Managers);
        Assert.Equal(before, SaveGame.Save(game));
    }

    /// <summary>
    /// Mehrere Zeilen der Spielvorbereitung („Los jetzt!“) werden erst alle geprüft, dann alle angelegt;
    /// scheitert eine, bleibt das Spiel unverändert.
    /// </summary>
    [Fact]
    public void AddManagers_ChecksAllRowsBeforeAddingAny()
    {
        var game = Reload(MidSeason());
        var before = SaveGame.Save(game);

        Assert.Throws<ArgumentException>(() => game.Seasons.AddManagers([Newcomer(7), new ManagerSetup { Name = "B", ClubIndex = 7 }]));
        Assert.Throws<InvalidOperationException>(() => game.Seasons.AddManagers(
        [
            Newcomer(7), new ManagerSetup { Name = "B", ClubIndex = 8 }, new ManagerSetup { Name = "C", ClubIndex = 9 },
            new ManagerSetup { Name = "D", ClubIndex = 10 },
        ]));
        Assert.Equal(before, SaveGame.Save(game));

        game.Seasons.AddManagers([Newcomer(7), new ManagerSetup { Name = "B", ClubIndex = 8 }]);
        Assert.Equal(3, game.Managers.Count);
        Assert.Equal(3, game.Setup.Managers.Count);
    }

    /// <summary>
    /// Werbeangebote und Tendenz des Neuen ziehen aus <see cref="GameState.FinanceRandom"/> und
    /// <see cref="GameState.TrendRandom"/> ([APPROX] in <see cref="SeasonModule.AddManager"/>); gleiche Spiele bleiben nach dem
    /// Hinzufügen gleich, auch über weitere Tage.
    /// </summary>
    [Fact]
    public void AddManager_IsDeterministic_ForEqualGames()
    {
        var a = MidSeason();
        var b = Reload(MidSeason());

        a.Seasons.AddManager(Newcomer());
        b.Seasons.AddManager(Newcomer());
        for (var i = 0; i < 4; i++)
        {
            a.Seasons.Continue();
            b.Seasons.Continue();
        }

        Assert.Equal(SaveGame.Save(a), SaveGame.Save(b));
        Assert.NotEmpty(a.Finance(a.Managers[1]).Sponsoring.Offers);
    }

    /// <summary>
    /// Mehrsaisonprobe mit Laden, Originaldaten, ohne Geldfixierung: Manager 0 passiv, der neue kommt nach dem
    /// Laden an Spieltag 3 hinzu und hält seinen Kader. Nach jedem der vier Saisonwechsel sichern und mit dem geladenen Spiel
    /// weiter; Sichern/Laden bleibt bytegleich, keiner wird entlassen, das Geld bleibt ganzzahlig im Buch erklärt.
    /// </summary>
    [GameDataFact]
    public void AddManager_AfterLoad_MultiSeason_OriginalData_WithoutMoneyFixing()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, 5);
        for (var i = 0; i < 3; i++)
            TestSeason.PlayMatchDay(game);
        game = Reload(game);
        game.Seasons.AddManager(new ManagerSetup { Name = "N", Head = 3, ClubIndex = 7 });
        var firstSeason = game.Season;

        for (var change = 0; change < 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 5000, "Saisonende nicht erreicht");
                TestSeason.KeepSquad(game, game.Managers[1], extendExpired: true);
                game.Seasons.Continue();
            }
            TestSeason.KeepSquad(game, game.Managers[0]);
            TestSeason.KeepSquad(game, game.Managers[1], extendExpired: true);
            game.Seasons.StartNextSeason();
            var saved = SaveGame.Save(game);
            game = Reload(game);
            Assert.Equal(saved, SaveGame.Save(game));
        }

        Assert.Equal(firstSeason + 4, game.Season);
        Assert.Equal(2, game.Managers.Count);
        Assert.Equal(2, game.Setup.Managers.Count);
        Assert.All(game.Managers, m => Assert.False(m.Dismissed));
        var club = game.Clubs[game.Managers[1].ClubIndex];
        Assert.InRange(club.Players.Count, 18, 29);
        Assert.All(club.Players, p => Assert.Empty(PlayerFactory.Validate(club, p)));
        Assert.Equal(2, game.Seasons.History[^1].Managers.Count);
    }
}
