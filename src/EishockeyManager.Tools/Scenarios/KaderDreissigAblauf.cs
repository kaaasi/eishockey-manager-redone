using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Aufstellung mit 30 Kaderplätzen: Original-Stand A706BN (AUGSBURGER EV, Manager 1, SOLBACH auf dem 30. Platz) importieren und
/// die Aufstellung zeigen – Vergleich mit <c>original/spielstaende/bilder/dreste_a706b_aufstellung30.png</c> im Referenz-Repo.
/// Spielstand aus <c>EM_SAVEGAMES</c> oder <c>spielstaende</c> neben dem aufgelösten Ordner <c>gamedata</c>.
/// </summary>
internal static class KaderDreissigAblauf
{
    [Scenario("kader30")]
    private static void Lineup(ScreenDriver d)
    {
        var folder = Environment.GetEnvironmentVariable("EM_SAVEGAMES");
        if (string.IsNullOrEmpty(folder))
        {
            var root = d.Host.Assets.Game.RootDirectory.TrimEnd('/', '\\');
            var real = Directory.ResolveLinkTarget(root, true)?.FullName ?? root;
            folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(real).TrimEnd('/', '\\'))!, "spielstaende");
        }
        var database = ClubDatabase.Load(d.Host.Assets.Game);
        var game = HokCompare.Import(Path.Combine(folder, "A706BN.HOK"), database, 1);
        game.CurrentManager = 1;
        d.Host.Game = game;
        var menu = new MainMenuScreen(d.Host);
        d.Host.Show(new LineupScreen(d.Host, menu));
        d.Move(300, 235);
        d.Save("01_aufstellung30");
    }
}
