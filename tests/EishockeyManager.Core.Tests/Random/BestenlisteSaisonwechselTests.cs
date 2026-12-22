using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Bestenliste beim Saisonwechsel als Ereignis im Spielkern. [ORIGINAL] em.exe Datei 0x56636–0x56661: je Manager am Zug
/// (DGROUP 0xA70E) 0x5D90D(1) – bei aktiver Bestenliste (DGROUP 0x256 ≠ 0) für jeden Manager ein Eintrag 0x5D4C2 mit Punkten
/// 0x5D04F, darin Werbebewertung 0x3F833 des Managers am Zug (schreibt 0x97CE, Datei 0x3FB3B) und Spielerwerte 0x49D36, alles aus
/// dem gemeinsamen rand-Strom –, danach dessen Werbeangebote 0x3FB47(0).
/// </summary>
public class BestenlisteSaisonwechselTests
{
    private static GameState Create(StartStrength strength)
    {
        var setup = new GameSetup { StartStrength = strength };
        setup.Managers.Add(new ManagerSetup { Name = "Erster", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "Zweiter", Head = 1, ClubIndex = 14 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 7);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 5000, "Saisonende nicht erreicht");
            foreach (var manager in game.Managers)
                manager.Money = 10_000_000; // keine Entlassung
            game.Seasons.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
        return game;
    }

    /// <summary>
    /// Gleicher Spielstand, einmal mit und einmal ohne Bestenliste (Schlüssel nur über die Start-Stärke abgeschaltet, kurz vor dem
    /// Wechsel): Mit Bestenliste zieht der Saisonwechsel zusätzlich aus dem rand-Strom.
    /// </summary>
    [Fact]
    public void Saisonwechsel_MitBestenliste_ZiehtAusDemGemeinsamenStrom()
    {
        var with = Create(StartStrength.Mittelfeld);
        var without = Create(StartStrength.Mittelfeld);
        Assert.Equal(SaveGame.Save(with), SaveGame.Save(without));
        without.Setup.StartStrength = StartStrength.Abstiegskampf;
        Assert.NotNull(HighscoreRules.Key(with.Setup));
        Assert.Null(HighscoreRules.Key(without.Setup));

        // Bewertungen 0x3F833: je Aufruf genau ein Zug random(32, 32) (Datei 0x3F8F3). Die Gesamtzahl der Züge taugt nicht als
        // Maß, weil die zusätzlichen Züge den Strom verschieben und spätere bedingte Züge mitändern.
        static int Ratings(GameState game)
        {
            using var log = Draws.Record();
            game.Seasons.StartNextSeason();
            return log.Entries.Count(e => e is { Source: DrawSource.Rand, Low: 32, High: 32 });
        }

        var drawsWith = Ratings(with);
        var drawsWithout = Ratings(without);
        // Je Eintrag eine Bewertung (zwei Manager: vier Einträge).
        Assert.True(drawsWith >= drawsWithout + 4, $"mit Bestenliste {drawsWith}, ohne {drawsWithout}");
        Assert.NotEqual(with.OriginalRandom.Capture(), without.OriginalRandom.Capture());
    }

    /// <summary>Je Manager am Zug alle Manager in der Reihenfolge des Originals: M × M Einträge, Kennung 0.</summary>
    [Fact]
    public void Saisonwechsel_JeManagerAmZugAlleManager()
    {
        var game = Create(StartStrength.Mittelfeld);
        Assert.Empty(game.SeasonChangeHighscoreEntries);
        game.Seasons.StartNextSeason();

        var entries = game.SeasonChangeHighscoreEntries;
        Assert.Equal(["Erster", "Zweiter", "Erster", "Zweiter"], entries.Select(e => e.Name));
        Assert.All(entries, e => Assert.Equal(0u, e.Stamp));
        Assert.All(entries, e => Assert.False(e.IsEmpty));
    }

    /// <summary>Ohne Bestenliste zieht der Saisonwechsel keine Einträge.</summary>
    [Fact]
    public void Saisonwechsel_OhneBestenliste_KeineEintraege()
    {
        var game = Create(StartStrength.Mittelfeld);
        game.Setup.StartStrength = StartStrength.Abstiegskampf;
        game.Seasons.StartNextSeason();
        Assert.Empty(game.SeasonChangeHighscoreEntries);
    }
}
