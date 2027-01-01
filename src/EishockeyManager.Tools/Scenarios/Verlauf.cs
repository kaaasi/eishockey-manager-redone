using System.Globalization;
using EishockeyManager.Core;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.Tools.Scenarios;

/// <summary>
/// Ein Tag des Verlaufsvergleichs mit dem Original (<c>tools/dosbox/verlauf-remake.ps1</c>, Bericht
/// <c>docs/analyse/dosbox-verlauf.md</c>): wie ein Tag von <c>tools/dosbox/tage-sichern.ps1</c> im Original – Programmstart mit
/// fester DOS-Uhr, Original-Spielstand im Laden-Dialog importieren, einmal „Tag weiter“ bis zurück ins Hauptmenü, sichern.
/// Ergebnis im Ausgabeordner des Ablaufs: <c>tag.ems</c> (Remake-Stand; <c>emtool hok export</c> macht daraus das HOK für
/// <c>emtool hok diff</c>) und <c>zuege.txt</c> (Zustand der Ströme im Hauptmenü nach dem Laden, Zugprotokoll des Tags je Zug mit
/// Strom, Grenzen, Ergebnis und Bereich).
/// <para>
/// Eingaben über Umgebungsvariablen (der Ablauf hat keine Argumente): <c>EM_VERLAUF_HOK</c> Ausgangsstand (ohne: FILE05.HOK aus dem Spielstandordner),
/// <c>EM_VERLAUF_UHR</c> DOS-Startuhr <c>JJJJ-MM-TTThh:mm:ss</c> wie <c>emtool hok export --uhr</c> (ohne: 1993-09-10T08:00:10), <c>EM_VERLAUF_SRAND</c>
/// Sekunden von der Startuhr bis <c>srand</c> Nr. 2 (Vorgabe 2: gemessen mit <c>tools/dosbox/srand-probe.ps1</c> bei 0,5 s
/// Klickpause am Titelbild; die Probe läuft je Sitzung vorweg).
/// </para>
/// <para>
/// Zur Fehlersuche: <c>EM_VERLAUF_NACHZIEHEN=n</c> stellt rand nach dem Laden um n Schritte des Borland-Generators weiter (z. B.
/// 2, wenn im Remake die Züge zwischen Laden und Hauptmenü fehlen), damit der Vergleich die nächste Abweichung zeigt; die Werte
/// dieser Züge wirken dann nicht. <c>EM_VERLAUF_OHNE_TAG=1</c> sichert direkt nach dem Laden (Rundreise auf demselben Weg).
/// </para>
/// <para>
/// Modus „nur Weltkugel“ mit weniger als 10 Spielern im WM-Kader (nach dem Saisonwechsel leer): Das Original weist „Tag weiter“ ab.
/// Der Ablauf wählt deshalb vorher den Kader mit „auto“ im Bildschirm „Spieler in WM-Kader“ wie
/// <c>tools/dosbox/ablaeufe/weltkugel-auto.txt</c>. <c>EM_VERLAUF_OHNE_AUTO=1</c> lässt ihn leer, klickt „Tag weiter“ und sichert nach der
/// Abweisung wie <c>tools/dosbox/ablaeufe/tag-sichern.txt</c> (Verlauf <c>file80-weltkugel</c> TAG07 → TAG08).
/// </para>
/// <para>
/// Der Ablauf rechnet den Börsentag wie das Original im Tagesabschluss jedes Managers (Vergleichsschalter
/// <see cref="FinanceModule.StockDayPerManager"/>, schon beim Laden: am Markierungstag läuft dort ein Tag samt Tagesabschluss), damit
/// Verläufe mit mehreren Managern über den ersten Tagesabschluss hinaus Zug für Zug vergleichbar bleiben. <c>EM_VERLAUF_BOERSE_SPIEL=1</c>
/// rechnet ihn wie das Spiel einmal je Kalendertag. <c>EM_VERLAUF_MEISTERREST=1</c> (Managernummern ab 0, mit Komma) rechnet die
/// Werbebewertung dieser Manager nach dem Saisonwechsel mit der Meisterrunde aus Resten der Vorsaison wie das Original
/// (<see cref="FinanceModule.ChampionshipRemnant"/>; FILE84: Manager 1).
/// </para>
/// <para>
/// Ebenso läuft an Tagen mit einem Managerverein jede Pokal- und Play-off-Paarung Minute für Minute (Einstellung „Ganzer Tag“,
/// <see cref="GameOptions.ManagerDayMinuteLoop"/>, wie im Original Datei 0x36FEA–0x37028); im Spiel ist sie in der Vorgabe aus.
/// <c>EM_VERLAUF_PAARUNG_SPIEL=1</c> lässt sie aus. <c>tag.ems</c> trägt wieder die geladene Einstellung.
/// </para>
/// <para>
/// Der Listenwechsel zählt seine Durchgänge wie das Original: Die Ligasuche des Ersatzvereins überschreibt den Zähler (Datei
/// 0x49683–0x496B5, Vergleichsschalter <see cref="TransferMarket.OriginalListRounds"/>). <c>EM_VERLAUF_LISTENWECHSEL_SPIEL=1</c> behält
/// ihn wie das Spiel.
/// </para>
/// <para>
/// Behobene Fehler des Originals am Saisonwechsel rechnet der Ablauf wie das Original: Ewige Tabelle ohne gespielte Liga
/// (<see cref="StatisticsModule.OriginalEternalTable"/>, wie das Spiel mit <c>EM_VERLAUF_EWIGE_TABELLE_SPIEL=1</c>), doppelte Poolnamen
/// (<see cref="TransferMarket.OriginalPoolNames"/>, <c>EM_VERLAUF_POOLNAMEN_SPIEL=1</c>) und Länderspiele, WM-Tore und -Vorlagen, die am
/// umbenannten Platz bleiben (<see cref="TransferMarket.OriginalSlotCounters"/>, <c>EM_VERLAUF_PLATZZAEHLER_SPIEL=1</c>).
/// </para>
/// <para>
/// Ebenso das Überschreiben der Oberliga-Paarungen durch die Strafbank von Manager 0 (<see cref="PenaltyBoxRecord.OriginalPairOverwrite"/>,
/// wie das Spiel mit <c>EM_VERLAUF_PAARUNGSLISTE_SPIEL=1</c>).
/// </para>
/// <para>
/// Der Wert eines Torhüters zählt die Gegentore wie das Original (<see cref="OriginalPlayerValueRule"/>, schon beim Laden);
/// <c>EM_VERLAUF_TORHUETERWERT_SPIEL=1</c> rechnet ihn wie das Spiel ohne sie.
/// </para>
/// </summary>
internal static class Verlauf
{
    /// <summary>Höchstzahl der Eingaben bis zum Hauptmenü nach „Tag weiter“ (Abbruchzähler).</summary>
    private const int StepLimit = 1000;

    [Scenario("verlauf-tag")]
    private static void Day(ScreenDriver d)
    {
        // Ohne Vorgabe (Rauchtest, emtool screens ohne Variablen) ein Tag ab FILE05.HOK mit fester Uhr.
        var source = Environment.GetEnvironmentVariable("EM_VERLAUF_HOK") is { Length: > 0 } hok
            ? hok
            : Path.Combine(HokImportAblauf.SaveGamesFolder(d.Host.Assets.Game), "FILE05.HOK");
        var clock = DateTime.ParseExact(
            Environment.GetEnvironmentVariable("EM_VERLAUF_UHR") is { Length: > 0 } uhr ? uhr : "1993-09-10T08:00:10",
            "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        var offset = int.Parse(Environment.GetEnvironmentVariable("EM_VERLAUF_SRAND") is { Length: > 0 } s ? s : "2",
            CultureInfo.InvariantCulture);
        var target = d.OutputDirectory ?? throw new InvalidOperationException("Ablauf ohne Ausgabeordner.");
        Directory.CreateDirectory(target);

        // time(0) bei srand Nr. 2; der Import startet die Original-Ströme daraus (OriginalRandom.StartProgram).
        d.Host.Seed = OriginalClock.Seed(clock.AddSeconds(offset));
        var directory = Path.Combine(Path.GetTempPath(), "em-verlauf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        // [REMAKE] Vergleichsschalter: gilt für Laden und Tag (siehe Klassenkommentar).
        using FinanceModule.StockDayScope? stockDay = Count("EM_VERLAUF_BOERSE_SPIEL") == 0 ? FinanceModule.StockDayPerManager() : null;
        using FinanceModule.ChampionshipRemnantScope? remnant = Environment.GetEnvironmentVariable("EM_VERLAUF_MEISTERREST") is { Length: > 0 } rest
            ? FinanceModule.ChampionshipRemnant([.. rest.Split(',').Select(m => int.Parse(m, CultureInfo.InvariantCulture))])
            : null;
        using TransferMarket.ListRoundScope? listRounds =
            Count("EM_VERLAUF_LISTENWECHSEL_SPIEL") == 0 ? TransferMarket.OriginalListRounds() : null;
        using ComparisonScope? eternalTable = Count("EM_VERLAUF_EWIGE_TABELLE_SPIEL") == 0 ? StatisticsModule.OriginalEternalTable() : null;
        using ComparisonScope? poolNames = Count("EM_VERLAUF_POOLNAMEN_SPIEL") == 0 ? TransferMarket.OriginalPoolNames() : null;
        using ComparisonScope? slotCounters = Count("EM_VERLAUF_PLATZZAEHLER_SPIEL") == 0 ? TransferMarket.OriginalSlotCounters() : null;
        using ComparisonScope? pairs = Count("EM_VERLAUF_PAARUNGSLISTE_SPIEL") == 0 ? PenaltyBoxRecord.OriginalPairOverwrite() : null;
        try
        {
            File.Copy(source, Path.Combine(directory, "VERLAUF.HOK"));
            var context = SaveContext.For(d.Host);
            context.Directory = directory;
            context.AutoSaveOverride = false;
            var originalValue = Count("EM_VERLAUF_TORHUETERWERT_SPIEL") == 0;
            context.Importer = (data, database, seed) => OriginalImport.TryImport(data, database, seed, originalValue);

            var title = new TitleScreen(d.Host);
            d.Host.Show(title);
            d.Host.Show(new SaveLoadScreen(d.Host, title, SaveLoadMode.Load));
            d.Type("verlauf");
            d.Press(Key.Enter);
            if (d.Host.Current is not MainMenuScreen || d.Host.View.GameOrNull is not { } game)
                throw new InvalidOperationException($"{source} nicht geladen (Bildschirm {d.Host.Current?.GetType().Name}).");
            // Zustand im Hauptmenü nach dem Laden: gleich dem, den srand-probe.ps1 im Original aus DGROUP 0x5984/0xE017 liest. Erst
            // ab hier protokolliert: der Import zieht für seinen Hilfsaufbau und setzt die Ströme danach zurück.
            var atMenu = game.OriginalRandom.Capture();
            var skip = Count("EM_VERLAUF_NACHZIEHEN");
            if (skip > 0)
            {
                var state = atMenu.Rand;
                for (var i = 0; i < skip; i++)
                    state = unchecked(state * 0x015A4E35u + 1); // [ORIGINAL] Borland-LCG (rand 0x5984)
                game.OriginalRandom.Restore(atMenu with { Rand = state });
            }
            // [REMAKE] Vergleichsschalter „Ganzer Tag“ (siehe Klassenkommentar).
            var managerDay = game.Options.ManagerDayMinuteLoop;
            game.Options.ManagerDayMinuteLoop = managerDay || Count("EM_VERLAUF_PAARUNG_SPIEL") == 0;
            var date = game.DateText;
            using var log = Draws.Record();

            var dayRun = Count("EM_VERLAUF_OHNE_TAG") == 0;
            if (dayRun && game.National.WorldOnly && game.National.WorldCupSquadTooSmall)
            {
                if (Count("EM_VERLAUF_OHNE_AUTO") == 0)
                    AutoSquad(d);
                else
                {
                    var logo = MainMenuScreen.ContinueLogo;
                    d.Click(logo.X + logo.W / 2, logo.Y + logo.H / 2);
                    var message = (d.Host.Current as MainMenuScreen)?.CoachMessage
                        ?? throw new InvalidOperationException("„Tag weiter“ mit leerem WM-Kader nicht abgewiesen.");
                    d.Frames(message.TotalFrames + 1); // Kurzmeldung schließt von selbst
                    dayRun = false;
                }
            }
            if (dayRun)
                d.NextDay();
            // Hot-Seat: „Tag weiter“ gibt zuerst nur an den nächsten Manager ab (Hauptmenü am selben Datum); erst nach dem
            // letzten läuft der Tag (tools/dosbox/ablaeufe/tag-sichern-2m.txt). Am Saisonwechsel nimmt Enter jede
            // Vertragsverlängerung an wie „Mach ich!“ im Original.
            for (var steps = 0; d.Host.Current is not MainMenuScreen || (dayRun && game.DateText == date); steps++)
            {
                if (steps >= StepLimit)
                    throw new TimeoutException($"Tag nach {steps} Eingaben nicht beendet ({d.Host.Current?.GetType().Name}).");
                if (d.Host.Current is DebCupDrawLiveScreen)
                    d.Press(Key.Escape); // „Kein Gedanke“ wie der rechte Knopf in tage-sichern.ps1
                else
                    d.Advance();
            }

            if (d.Host.View.GameOrNull != game || game.ValueRule.CountsGoalsAgainst != originalValue)
                throw new InvalidOperationException("Spielstand während des Tags ersetzt: Regel des Torhüterwerts nicht mehr gesichert.");
            game.Options.ManagerDayMinuteLoop = managerDay;
            d.Save("01_hauptmenue");
            File.WriteAllBytes(Path.Combine(target, "tag.ems"), SaveGame.Save(game));
            using (var writer = new StreamWriter(Path.Combine(target, "zuege.txt")))
            {
                writer.WriteLine($"# {Path.GetFileName(source)}, Startuhr {clock:yyyy-MM-dd'T'HH:mm:ss}, srand +{offset} s, " +
                                 $"nachgezogen {skip}, Saat {d.Host.Seed}, {date} → {game.DateText}, " +
                                 $"Börsentag {(FinanceModule.IsStockDayPerManager ? "je Manager" : "je Kalendertag")}");
                writer.WriteLine($"# Hauptmenü nach dem Laden: rand 0x{atMenu.Rand:X8}, lrandom {atMenu.LRandom}; " +
                                 $"nach dem Tag: rand 0x{game.OriginalRandom.Capture().Rand:X8}, lrandom {game.OriginalRandom.Capture().LRandom}");
                writer.WriteLine("# Nr\tStrom\tvon\tbis\tErgebnis\tBereich");
                for (var i = 0; i < log.Entries.Count; i++)
                {
                    var e = log.Entries[i];
                    writer.WriteLine(string.Create(CultureInfo.InvariantCulture,
                        $"{i + 1}\t{(e.Source == DrawSource.Rand ? "rand" : "lrandom")}\t{e.Low}\t{e.High}\t{e.Value}\t{e.Scope}"));
                }
            }
            Console.WriteLine($"  {date} → {game.DateText}; Hauptmenü nach dem Laden rand 0x{atMenu.Rand:X8}, lrandom {atMenu.LRandom}; " +
                              $"Tag: {log.Count(DrawSource.Rand)} rand- und {log.Count(DrawSource.LRandom)} lrandom-Züge");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>„Spieler in WM-Kader“ öffnen, „auto“ klicken, zurück ins Hauptmenü.</summary>
    private static void AutoSquad(ScreenDriver d)
    {
        d.OpenTile("Transfer");
        if (d.Host.Current is not NationalSquadScreen)
            throw new InvalidOperationException($"„Spieler in WM-Kader“ nicht geöffnet ({d.Host.Current?.GetType().Name}).");
        var auto = NationalSquadScreen.ButtonRect(1);
        d.Click(auto.X + 5, auto.Y + 5);
        d.Press(Key.Escape);
        if (d.Host.Current is not MainMenuScreen || d.Host.View.Game.National.WorldCupSquadTooSmall)
            throw new InvalidOperationException("WM-Kader nach „auto“ nicht besetzt.");
    }

    private static int Count(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? int.Parse(value, CultureInfo.InvariantCulture) : 0;
}
