using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Hauptmenü mit Tabellenkurve und mit Nachrichtenleiste nach dem Laden eines Original-Spielstands. Bildnamen wie im Referenz-Repo
/// (Fensterfotos: Spielbild ab (1 | 26), doppelte Größe); Spielstände wie bei <see cref="PixelAbgleich"/>.
/// </summary>
internal static class PixelReste
{
    private static readonly string[] Curves =
    [
        "file03_7_hauptmenue_20sept", "file24_4_hauptmenue_24sept1993", "file25_1_hauptmenue_27sept1993", "file37_1_hauptmenue_heiss-verletzt",
        "file38_1_hauptmenue_15-12_pokalspiel", "file39_2_hauptmenue_17-12", "file40_01_hauptmenue_20-12",
        "file61_78_hauptmenue_17-09-1993_vor-dem-3-spieltag", "file63_105_hauptmenue_20-09-1993_vor-dem-4-spieltag",
        "file65_7_hauptmenue_spieler2", "file76_07_hauptmenue_spieler2_20091993",
    ];

    private static readonly string[] NewsBars =
        ["file37a_1_hauptmenue_hedos-interessiert-schiffl", "file41_1_hauptmenue_nachrichtenleiste_keine-nachricht"];

    [Scenario("pixel-hauptmenue-kurve")]
    private static void Run(ScreenDriver d)
    {
        foreach (var name in Curves.Concat(NewsBars))
        {
            PixelAbgleich.Load(d, name[..name.IndexOf('_')].ToUpperInvariant() + ".HOK");
            if (NewsBars.Contains(name))
                d.Click(MainMenuScreen.ManagerHead.X + 5, MainMenuScreen.ManagerHead.Y + 5);
            d.Move(319, 239);
            d.Save(name);
        }
    }
}
