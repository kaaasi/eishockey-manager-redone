using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Spur live-rechtsklick, Teil 3 (A678, #1086): Eingriff im Pokalspiel aus FILE89 (KÖLNER EC, Reihe 1 ohne Torhüter), Torhüterreihe
/// wählen, MAYR per Rechtsklick ins Tor – Vergleich mit den DOSBox-Bildern <c>file90_1_kader_waehrend_spiel</c> und
/// <c>file90_3_rechtsklick_feldspieler_im_tor</c> (Referenz-Repo, <c>original/spielstaende/bilder/</c>). Spielstand aus
/// <c>EM_SAVEGAMES</c> oder <c>spielstaende</c> neben dem aufgelösten Ordner <c>gamedata</c>. Vor dem Spiel ist HEISS ausgesetzt
/// (FILE90: +0x0A 1 → 0), Gegner und Spielverlauf sind nicht die der Aufnahme.
/// </summary>
internal static class LiveRechtsklick
{
    [Scenario("live-rechtsklick")]
    private static void Rechtsklick(ScreenDriver d)
    {
        var result = OriginalImport.TryImport(File.ReadAllBytes(Path.Combine(SaveGamesFolder(d.Host.Assets.Game), "FILE89.HOK")),
            d.Host.Assets.Database, 1);
        var game = result.Game ?? throw new InvalidOperationException(result.Error);
        d.Host.Game = game;
        var club = game.Clubs.Single(c => c.Name == "KÖLNER EC");
        club.AutoLineupEnabled = false;
        club.Undress(club.Players.Single(p => p.Name == "HEISS"));
        var opponent = game.Clubs.First(c => c.Index != club.Index && c.League == club.League);
        var day = LiveMatchDay.Begin(game, [new LiveFixture(club, opponent, MatchCompetition.DebCup, KnockOut: true, game.Random)]);
        day.Step();

        var screen = new LineupScreen(d.Host, new MainMenuScreen(d.Host)) { InMatch = true };
        d.Host.Show(screen);
        d.Click(LineupScreen.GoalieBox.X + 4, LineupScreen.GoalieBox.Y + 4);
        d.Move(130, 200); d.Save("01_kader_waehrend_spiel");

        var mayr = club.Players.Single(p => p.Name == "MAYR");
        var row = TeamUi.Rows(club).ToList().IndexOf(mayr);
        var y = LineupScreen.FirstRowY + LineupScreen.RowPitch * row + 2;
        d.RightClick(186, y);
        d.Move(186, y); d.Save("02_rechtsklick_feldspieler_im_tor");
    }

    private static string SaveGamesFolder(GameData game)
    {
        var folder = Environment.GetEnvironmentVariable("EM_SAVEGAMES");
        if (!string.IsNullOrEmpty(folder))
            return folder;
        var root = game.RootDirectory.TrimEnd('/', '\\');
        var real = Directory.ResolveLinkTarget(root, true)?.FullName ?? root;
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(real).TrimEnd('/', '\\'))!, "spielstaende");
    }
}
