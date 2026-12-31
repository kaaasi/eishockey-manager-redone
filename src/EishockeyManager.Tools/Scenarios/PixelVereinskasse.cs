using EishockeyManager.Core;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Finanzen und Stadion im Zustand der Originalbilder des Nutzers (Referenz-Repo, <c>original/spielstaende/bilder</c>, gleiche Namen), Vergleich
/// mit <c>tools/pixelvergleich.py</c>. In diesen Bildern steht der Mauszeiger im Bild; er bleibt als Abweichung übrig.
/// </summary>
internal static class PixelVereinskasse
{
    [Scenario("pixel-vereinskasse")]
    private static void Run(ScreenDriver d)
    {
        Open(d, "FILE08.HOK", "Finanzen");
        Shot(d, "file08_2_bank_nachher");

        Open(d, "FILE15.HOK", "Stadion");
        Shot(d, "file15_2_stadion");
        Open(d, "FILE15.HOK", "Finanzen");
        Shot(d, "file15_3_finanzen");

        Open(d, "FILE41.HOK", "Finanzen");
        Shot(d, "file41_2_finanzen_bank_ausgangslage");
        d.Click(95, 30);
        d.Move(60, 92);
        d.Save("file41_3_finanzen_hinweis_bank-abheben-leihen-4prozent");
        d.Move(230, 92);
        d.Save("file41_4_finanzen_hinweis_sparbuch-einzahlen-1prozent");
        SetAmount(d, false, 883_000);
        d.Save("file41_5_finanzen_balken-links_883000");
        SetAmount(d, true, 521_000);
        d.Save("file41_6_finanzen_balken-rechts_521000");

        Open(d, "FILE41.HOK", "Finanzen");
        var stock = FinanceScreen.StockSelectArea(0);
        d.Click(stock.X + 10, stock.Y + 10);
        d.Move(60, 92);
        d.Save("file41_7_finanzen_aktie-herrenhaeuser-kaufen");
        d.Move(230, 92);
        d.Save("file41_8_finanzen_aktie-herrenhaeuser-verkaufen");

        Open(d, "FILE41.HOK", "Stadion");
        Shot(d, "file43_2_stadion_ist_vorher");
        d.RightClick(100, 232);
        Shot(d, "file43_3_stadion_bau-tabelle_leer");
        d.RightClick(100, 232);
        Select(d, StadiumFeature.Sitzkomfort);
        d.Save("file43_4_stadion_sitze-mit-kissen_370000");

        Open(d, "FILE43.HOK", "Stadion");
        d.RightClick(100, 232);
        Shot(d, "file43_6_stadion_bau-tabelle_sitzkomfort-noch-8-wochen");
        d.RightClick(100, 232); // Reihenfolge wie bei der Aufnahme: Rechts neben der Tabelle bleibt die Klammer der Tabelle „Bau“ stehen
        Shot(d, "file43_7_stadion_ist_nachher_konto-668860");

        Open(d, "FILE43A.HOK", "Stadion");
        Shot(d, "file44_1_stadion_ist_43a-geladen_konto-20mio");
        Select(d, StadiumFeature.Kino);
        d.Save("file44_2_stadion_kino-klein_520000");
    }

    /// <summary>Betrag über den Balken setzen: Klicks von der Mitte nach außen, bis er erreicht ist.</summary>
    private static void SetAmount(ScreenDriver d, bool right, long amount)
    {
        var screen = (FinanceScreen)d.Host.Current!;
        for (var pixels = 1; pixels < 155 && screen.Amount != amount; pixels++)
            d.Click(right ? 160 + pixels : 158 - pixels, 93);
        if (screen.Amount != amount)
            throw new InvalidOperationException($"Betrag {amount} nicht einstellbar.");
    }

    private static void Select(ScreenDriver d, StadiumFeature feature)
    {
        var row = StadiumScreen.FeatureRow((int)feature);
        d.Click(row.X + 5, row.Y + 2);
        d.Move(319, 239);
    }

    private static void Open(ScreenDriver d, string save, string tile)
    {
        PixelAbgleich.Load(d, save);
        d.OpenTile(tile);
    }

    private static void Shot(ScreenDriver d, string name)
    {
        d.Move(319, 239);
        d.Save(name);
    }
}
