using EishockeyManager.Formats;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Gegenstück zu den DOSBox-Abläufen <c>tools/dosbox/ablaeufe/pixel-*.txt</c>: Original-Spielstand im Laden-Dialog
/// importieren und dieselben Klicks wie im Original spielen (gleiche Spielkoordinaten, Rechtsklick an derselben Stelle).
/// Bildnamen wie im Referenz-Repo (<c>original/spielstaende/bilder/pixel_*.png</c>), Vergleich mit
/// <c>tools/pixelvergleich.py</c>. Spielstände aus <c>EM_SAVEGAMES</c> oder <c>spielstaende</c> neben <c>gamedata</c>.
/// </summary>
internal static class PixelAbgleich
{
    // Große Kacheln x = 8 + 77 · (i mod 4), y = 80 + 60 · (i div 4); kleine Kacheln x = 3 + 53 · i, y = 201 (je Mitte).
    private static readonly (string Key, int X, int Y, string[] Tiles, (int X, int Y) Back)[] Groups =
    [
        ("manager", 44, 108, ["finanzen", "werbung", "stadion", "jugend", "neuer", "highscore"], (160, 120)),
        ("mannschaft", 121, 108, ["aufstellung", "taktik", "vertraege", "transfer", "training"], (120, 232)),
        ("statistiken", 198, 108, ["totale", "frueher", "verein", "spieler", "fairplay", "wm_statistik"], (160, 120)),
        ("tabellen", 275, 108,
            ["tabelle_1liga", "tabelle_2liga", "tabelle_oberliga", "tabelle_debpokal", "tabelle_europapokal", "tabelle_wm"], (160, 120)),
        ("paarungen", 44, 168,
            ["paarungen_1liga", "paarungen_2liga", "paarungen_oberliga", "paarungen_debpokal", "paarungen_europapokal", "paarungen_wm"],
            (160, 120)),
        ("staerken", 121, 168, ["staerken_1liga", "staerken_2liga", "staerken_oberliga", "staerken_laender"], (160, 120)),
        ("gemischtes", 198, 168, ["laden", "sichern", "einstellungen"], (160, 120)),
    ];

    private const int SettleLimit = 20000;

    [Scenario("pixel-file85")]
    private static void File85(ScreenDriver d)
    {
        foreach (var group in Groups)
        {
            Load(d, "FILE85.HOK");
            if (group.Key == "manager")
                Shot(d, "pixel_hauptmenue");
            Click(d, group.X, group.Y);
            Shot(d, "pixel_kachel_" + group.Key);
            for (var i = 0; i < group.Tiles.Length; i++)
            {
                if (i > 0)
                    Click(d, group.X, group.Y);
                Click(d, 27 + 53 * i, 220);
                Shot(d, "pixel_" + group.Tiles[i]);
                if (group.Tiles[i] == "neuer")
                    Click(d, 262, 212); // „Los jetzt!“ ohne neuen Manager zurück
                else
                    Back(d, group.Back);
            }
            if (group.Key == "gemischtes")
            {
                Shot(d, "remake_nach_rueckkehr"); // im Original steht die Kachelreihe von „Gemischtes“ noch
                Click(d, 275, 168); // „und tschüß…“
                Shot(d, "pixel_tschuess");
            }
        }
    }

    /// <summary>Wie <c>spieltag-ergebnisse-tabelle</c>: Ergebnisse und Tabelle aller Ligen an, Tag weiter, jede Seite.</summary>
    [Scenario("pixel-file85-spieltag")]
    private static void File85MatchDay(ScreenDriver d)
    {
        Load(d, "FILE85.HOK");
        Click(d, 198, 168);
        Click(d, 133, 220);
        Shot(d, "pixel_spieltag_einstellungen_vorher");
        foreach (var (x, y) in new[] { (227, 150), (257, 150), (287, 150), (227, 164), (257, 164), (287, 164) })
            Click(d, x, y);
        Shot(d, "pixel_spieltag_einstellungen_nachher");
        d.RightClick(160, 120);
        Settle(d);
        Click(d, 294, 53);
        // Im Original läuft der Tag nach diesem Klick (Manager 0 hat in FILE85 schon abgegeben); das Remake gibt nach dem
        // Import erst an Manager 0 ab: dessen Hauptmenü festhalten und noch einmal klicken.
        if (d.Host.Current is MainMenuScreen)
        {
            Shot(d, "remake_zug_manager0");
            Click(d, 294, 53);
        }
        Pages(d, "pixel_spieltag_seite", 40);
    }

    /// <summary>
    /// Wie <c>pixel-saisonende</c>: A706.HOK, „Tag weiter“, bis der Saisonwechsel beginnt, dann die Seiten nach Inhalt benannt.
    /// Im Original schließt der zweite Klick erst die Nachricht des zweiten Managers; das Remake zeigt dort keine Nachricht und
    /// beginnt den Wechsel schon beim zweiten Klick (Bild <c>pixel_saisonende_zug_spieler2</c>).
    /// </summary>
    [Scenario("pixel-a706-saisonende")]
    private static void A706SeasonEnd(ScreenDriver d)
    {
        Load(d, "A706.HOK");
        Shot(d, "pixel_saisonende_hauptmenue_vorher");
        Click(d, 294, 53);
        Shot(d, "pixel_saisonende_zug_spieler2");
        for (var i = 0; i < 3 && d.Host.Current is MainMenuScreen; i++)
            Click(d, 294, 53);
        // Die Banner der übrigen WM-Termine laufen von selbst ab (DOSBox fotografiert erst das Weltmeisterbild).
        while (d.Host.Current is MatchDayScreen { CurrentBanner: not null })
            d.Frame();
        Settle(d);
        foreach (var page in new[] { "weltmeister", "uebersicht", "ereignisse_spieler1", "ereignisse_spieler2" })
        {
            Shot(d, "pixel_saisonende_" + page);
            Back(d, (160, 120));
        }
        Shot(d, "pixel_saisonende_frage_pokal");
    }

    /// <summary>
    /// Lädt den Stand über den Laden-Dialog. Der Zwischenordner bleibt bis zum Programmende stehen, damit die Dialoge
    /// „Laden“/„Sichern“ den Spielstand wie im Original (Laufwerk D:) in der Liste zeigen.
    /// </summary>
    internal static void Load(ScreenDriver d, string name)
    {
        var directory = Path.Combine(Path.GetTempPath(), "em-pixel-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        File.Copy(Path.Combine(SaveGamesFolder(d.Host.Assets.Game), name), Path.Combine(directory, name));
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(directory, recursive: true);
        var context = SaveContext.For(d.Host);
        context.Directory = directory;
        context.AutoSaveOverride = false;
        var title = new TitleScreen(d.Host);
        d.Host.Show(title);
        d.Host.Show(new SaveLoadScreen(d.Host, title, SaveLoadMode.Load));
        d.Type(Path.GetFileNameWithoutExtension(name).ToLowerInvariant());
        d.Press(Key.Enter);
        Settle(d);
    }

    private static void Click(ScreenDriver d, int x, int y)
    {
        d.Click(x, y);
        Settle(d);
    }

    private static void Back(ScreenDriver d, (int X, int Y) at)
    {
        d.RightClick(at.X, at.Y);
        Settle(d);
    }

    /// <summary>Seitenfolge wie <c>seiten</c> im DOSBox-Ablauf: ruhiges Bild fotografieren, Rechtsklick in die Mitte.</summary>
    private static void Pages(ScreenDriver d, string name, int max)
    {
        for (var i = 1; i <= max; i++)
        {
            if (d.Host.Current is MainMenuScreen)
                return;
            Shot(d, name + i);
            d.RightClick(160, 120);
            Settle(d);
        }
    }

    /// <summary>Bild ruhig: Zeiger unten rechts (wie die DOSBox-Fotos), dann Bilder, bis sich 60 Bilder lang nichts ändert.</summary>
    private static void Settle(ScreenDriver d)
    {
        d.Move(319, 239);
        var last = (byte[])d.Surface.Pixels.Clone();
        for (int frames = 0, quiet = 0; quiet < 60 && frames < SettleLimit; frames++)
        {
            d.Move(319, 239);
            if (d.Surface.Pixels.AsSpan().SequenceEqual(last))
                quiet++;
            else
            {
                quiet = 0;
                d.Surface.Pixels.CopyTo(last, 0);
            }
        }
    }

    private static void Shot(ScreenDriver d, string name)
    {
        Settle(d);
        d.Save(name);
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
