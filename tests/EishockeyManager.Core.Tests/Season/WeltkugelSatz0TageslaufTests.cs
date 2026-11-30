using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur weltkugel-satz0, Teil 2 (#1084, A408): Schritt (c) der WM-Schleife (0x07169) im Modus „nur Weltkugel“ wie in den übrigen
/// Modi. [ORIGINAL] 0x07169 liest DGROUP 0xD0B9 nicht (<c>tools/reverse-engineering/abgleich/a408_tageslauf_modus1.py</c>: FILE19
/// Modus 1 und erzwungen 0 mit derselben Aufruffolge, je Kaderplatz Vertragsteil Datei 0x073E3–0x07AEF, Trainingskosten Datei
/// 0x07AF2, Heilung 0x07C12, Training 0x0659C, Aufstellung 0x426BC). Gegenprobe in den Ständen (<c>kaderdiff.py FILE18 FILE48 0</c>):
/// neuer Verletzter, Aufstellungswechsel, Kondition/Technik und Belastung von Satz 0 geändert.
/// </summary>
public class WeltkugelSatz0TageslaufTests
{
    private static (GameState Start, GameState Target) Pair(string a, string b)
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        return (HokCompare.Import(OriginalImportTests.OriginalSave(a + ".HOK"), database, HokCompare.DefaultSeed),
            HokCompare.Import(OriginalImportTests.OriginalSave(b + ".HOK"), database, HokCompare.DefaultSeed));
    }

    /// <summary>
    /// Roter Test aus #1084: Stand FILE18 (Modus 1, Zähler 217) bis zum Halt von FILE48 (219, eine Ausführung von Schritt (c)). Die
    /// Belastung +0x13 jedes Kaderplatzes von Satz 0 folgt dem Training ohne Zufall und steht danach genau wie im Original (13 Plätze
    /// −1); das Konto bleibt wie im Original (Trainingskosten 0x97EE = 0, Datei 0x07AF2 zieht 0 ab). Vorher (Schritt (c) im Modus 1 nur
    /// der Markt): alle 25 Plätze unverändert. Kondition, Technik und Verletzungen ziehen Zufall (Training 0x0659C) und sind nicht
    /// Gegenstand des Vergleichs.
    /// </summary>
    [GameDataFact]
    public void WorldOnly_StepC_File18ToFile48_StrainAndAccountLikeOriginal()
    {
        var (game, target) = Pair("FILE18", "FILE48");
        Assert.True(game.WorldOnly);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var original = target.Clubs[target.Managers[0].ClubIndex].Players;
        var before = club.Players.Select(p => p.Strain).ToList();
        var money = game.Managers[0].Money;
        Assert.Null(HokCompare.PlayTo(game, target));
        Assert.Equal(original.Select(p => p.Name), club.Players.Select(p => p.Name));
        Assert.NotEqual(before, club.Players.Select(p => p.Strain));
        Assert.Equal(original.Select(p => p.Strain), club.Players.Select(p => p.Strain));
        Assert.Equal(target.Managers[0].Money, game.Managers[0].Money);
        Assert.Equal(money, game.Managers[0].Money);
    }

    /// <summary>
    /// FILE19 (217) → FILE20 (231): Im Original lief Schritt (c) zweimal (Belastung von 13 Plätzen −2). Im Remake hängt die Zahl der
    /// Ausführungen an den WM-Spielen (A498: traf die letzte Strafe des Tages das Land des Bundestrainers, entfällt (c)); geprüft
    /// wird deshalb nur, dass dieselben Plätze in dieselbe Richtung und höchstens so weit wie im Original gehen.
    /// </summary>
    [GameDataFact]
    public void WorldOnly_StepC_File19ToFile20_SamePlacesTrained()
    {
        var (game, target) = Pair("FILE19", "FILE20");
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var start = club.Players.Select(p => p.Strain).ToList();
        var original = target.Clubs[target.Managers[0].ClubIndex].Players;
        Assert.Null(HokCompare.PlayTo(game, target));
        Assert.Equal(original.Select(p => p.Name), club.Players.Select(p => p.Name));
        var changed = 0;
        for (var i = 0; i < start.Count; i++)
        {
            int o = original[i].Strain - start[i], r = club.Players[i].Strain - start[i];
            Assert.Equal(Math.Sign(o), Math.Sign(r));
            Assert.InRange(Math.Abs(r), 0, Math.Abs(o));
            changed += r != 0 ? 1 : 0;
        }
        Assert.Equal(original.Where((p, i) => p.Strain != start[i]).Count(), changed);
        Assert.Equal(target.Managers[0].Money, game.Managers[0].Money);
    }
}
