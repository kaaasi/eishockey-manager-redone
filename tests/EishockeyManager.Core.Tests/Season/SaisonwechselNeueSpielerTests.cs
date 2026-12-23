using EishockeyManager.Core.Tests.Random;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests.Season;

/// <summary>
/// Neue Spieler der freien Poolplätze am Saisonwechsel (em.exe Datei 0x5ACA0), wo das Remake Fehler des Originals behebt: Herkunft der Namen
/// des Managervereins.
/// </summary>
public sealed class SaisonwechselNeueSpielerTests
{
    /// <summary>Neues Spiel mit Originaldatenbank: Modus „nur Weltkugel“ oder Vorgabe.</summary>
    private static GameState NewOriginalGame(bool worldOnly, int club, int seed)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", ClubIndex = club, StartLeague = NewGame.DatabaseLeague(club) ?? League.Oberliga });
        if (worldOnly)
            Assert.True(setup.ToggleClubCompetitions());
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed);
        Assert.Equal(worldOnly, game.WorldOnly);
        return game;
    }

    /// <summary>Bis nach dem nächsten Saisonwechsel; im Modus „nur Weltkugel“ mit automatisch gewähltem Kader.</summary>
    private static void PlaySeason(GameState game)
    {
        var season = game.Season;
        for (var steps = 0; game.Season == season; steps++)
        {
            Assert.True(steps < 1000, "Saisonwechsel nicht erreicht");
            foreach (var manager in game.Managers)
                manager.Money = Math.Max(manager.Money, 10_000_000); // keine Entlassung
            if (game.Phase == SeasonPhase.SeasonOver)
                game.StartNextSeason();
            else
            {
                game.Continue();
                if (game.NationalCoach is { Squad.Count: 0 })
                    game.AutoNominate();
            }
        }
    }

    private static List<(int Index, string Name)> Names(GameState game) =>
        [.. game.TransferMarket.Pool.Select(s => (s.Index, s.Player.Name))];

    /// <summary>
    /// [ABWEICHUNG] Im Modus „nur Weltkugel“ kommen die Namen des Managervereins immer aus dem Kader Deutschlands, auch im nie gesicherten
    /// Spiel; im Original erst, nachdem das Sichern „DEUTSCHLAND“ über den Vereinsnamen geschrieben hat (Datei 0x5B54F–0x5B57F). Rot mit
    /// den Namen des Vereinskaders.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public void NurWeltkugel_NieGesichert_NamenAusDemKaderDeutschlands(int club, int seed)
    {
        var game = NewOriginalGame(worldOnly: true, club, seed);
        var before = Names(game);
        var names = game.TransferMarket.DatabaseNames;
        var league = Enumerable.Range(0, 24).Where(c => c != club).ToHashSet();
        var elsewhere = names.Where(n => league.Contains(n.Club)).Select(n => n.Name).ToHashSet();
        var germany = names.Where(n => n.Club == NationalTeams.Germany && !elsewhere.Contains(n.Name)).Select(n => n.Name).ToHashSet();
        var own = names.Where(n => n.Club == club && !elsewhere.Contains(n.Name)).Select(n => n.Name).ToHashSet();
        Assert.NotEmpty(germany);
        Assert.NotEmpty(own);

        PlaySeason(game);

        var renamed = Names(game).Except(before).Where(s => s.Index < 179).Select(s => s.Name).ToList();
        Assert.Contains(renamed, germany.Contains);
        Assert.DoesNotContain(renamed, own.Contains);
    }

    /// <summary>Sichern und Ausleiten als HOK vor dem Saisonwechsel ändern die neuen Namen und die Zugfolge nicht.</summary>
    [GameDataFact]
    public void NurWeltkugel_SichernAendertDieNamenNicht()
    {
        var never = NewOriginalGame(worldOnly: true, club: 1, seed: 2);
        var saved = NewOriginalGame(worldOnly: true, club: 1, seed: 2);
        saved = SaveGame.Load(SaveGame.Save(saved)).Game!;
        OriginalExport.Export(saved, OriginalExportTests.RawDatabase());

        PlaySeason(never);
        PlaySeason(saved);

        Assert.Equal(Names(never), Names(saved));
        Assert.Equal(never.OriginalRandom.Capture(), saved.OriginalRandom.Capture());
    }
}
