using EishockeyManager.Tests.Support;
using EishockeyManager.Tools.Scenarios;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Rauchtest der Bildschirmfoto-Abläufe (<c>emtool screens</c>): Jeder Ablauf läuft einmal bis zum
/// Ende durch und schreibt mindestens ein Bild. So fällt ein gebrochener Ablauf sofort auf.
/// Zusätzlich muss die Bildzahl je Ablauf stimmen; ein verlorenes <c>d.Save(…)</c> in der Mitte
/// eines Ablaufs (z. B. <c>02_saisonende_karriere_03555</c> in <c>transfer-vertrag-kauf-saisonende</c>) fällt so auf. Ein neuer
/// Ablauf ohne Eintrag in <see cref="ExpectedImages"/> braucht mindestens ein Bild; Zahl hier eintragen, sobald der Ablauf steht.
/// Braucht die Originaldateien, läuft also nur im Lauf mit Daten.
/// </summary>
public class ScenarioSmokeTests
{
    /// <summary>Abläufe, die Einstellungen ändern; sie laufen in <see cref="SettingsScreenTests"/>.</summary>
    private static readonly string[] ChangesSettings = ["einstellungen"];

    public static IEnumerable<object[]> Names => ScenarioRunner.All.Keys.Except(ChangesSettings).Select(k => new object[] { k });

    public static IEnumerable<object[]> SettingsNames => ChangesSettings.Select(k => new object[] { k });

    /// <summary>Bilder je Ablauf (<c>emtool screens gamedata &lt;ziel&gt;</c>).</summary>
    internal static readonly IReadOnlyDictionary<string, int> ExpectedImages = new Dictionary<string, int>
    {
        ["aufstellung-reihen"] = 1,
        ["aufstellung"] = 6,
        ["boerse-start"] = 2,
        ["bundestrainer-modus4"] = 6,
        ["credits"] = 3,
        ["cup-paarungen"] = 5,
        ["debpokal-auslosung"] = 8,
        ["einstellungen"] = 4,
        ["europapokal"] = 6,
        ["fehlerbericht"] = 7,
        ["finanzen"] = 9,
        ["gegner-fenster"] = 3,
        ["highscore"] = 2,
        ["hok-import"] = 4,
        ["infofile-kurve"] = 4,
        ["jugend-original"] = 2,
        ["jugend"] = 3,
        ["kursregler"] = 4,
        ["live-aufstieg-europapokal"] = 4,
        ["live-bausteine"] = 2,
        ["live-eingriff"] = 3,
        ["live-rechtsklick"] = 2,
        ["live-spiel"] = 5,
        ["live-spielende"] = 1,
        ["live-torszene"] = 5,
        ["live-verschraenkt-2"] = 2,
        ["live-verschraenkt-3"] = 2,
        ["meldungen"] = 5,
        ["mogelguru"] = 2,
        ["nationalteam-2"] = 3,
        ["nationalteam-taktik"] = 2,
        ["nationalteam"] = 8,
        ["neuer-manager"] = 3,
        ["nurfahne"] = 5,
        ["optionen"] = 5,
        ["paarungen-liga"] = 5,
        ["pixel-aufstieg"] = 3,
        ["pixel-auslosung"] = 4,
        ["pixel-debpokal"] = 4,
        ["pixel-europapokal"] = 6,
        ["pixel-hauptmenue-kurve"] = 13,
        ["pixel-paarungen"] = 6,
        ["pixel-playoff"] = 2,
        ["pixel-saisonende-symbole"] = 2,
        ["pixel-verein-bundestrainer"] = 5,
        ["pixel-verein-weltkugel"] = 3,
        ["pixel-verein"] = 7,
        ["pixel-wm"] = 2,
        ["posteingang"] = 4,
        ["posteingang-voll"] = 5,
        ["saison"] = 8,
        ["saison_aufstieg"] = 5,
        ["setup"] = 10,
        ["speichern-original"] = 3,
        ["speichern"] = 8,
        ["spielerinfo"] = 10,
        ["spieltag"] = 4,
        ["stadion"] = 8,
        ["spielvorbereitung"] = 14,
        ["staerken"] = 5,
        ["statistik"] = 4,
        ["statistiken-verein"] = 5,
        ["statistiken"] = 8,
        ["tabelle-original"] = 3,
        ["tabelle-saison2"] = 1,
        ["tabellen-pokale"] = 4,
        ["tabellen"] = 3,
        ["taktik"] = 6,
        ["torszene-dauer"] = 11, // Bilder der Fehlversuche bis zum Penaltyschießen zählen mit; ihre Zahl hängt am Zufallsverlauf
        ["training"] = 5,
        ["transfer-angebot"] = 1,
        ["transfer-vertrag-kauf-saisonende"] = 2,
        ["transfer-vertrag"] = 2,
        ["transfer"] = 6,
        ["und-tschuess"] = 3,
        ["vereinsfenster"] = 2,
        ["vertraege"] = 6,
        ["verlauf-tag"] = 1,
        ["weltkugel-dosbox"] = 2,
        ["weltkugel"] = 8,
        ["werbung-original"] = 4,
        ["werbung"] = 15,
        ["wettbewerbe"] = 4,
        ["wm-kader-original"] = 26,
        ["wm-statistik"] = 2,
        ["wm"] = 5,
        ["zusehen"] = 6,
    };

    [GameDataTheory]
    [MemberData(nameof(Names))]
    public void Scenario_RunsAndWritesImages(string name)
    {
        Run(name);
        SettingsCollection.AssertDefaults(); // sonst gehört der Ablauf zu ChangesSettings
    }

    internal static void Run(string name)
    {
        var target = Path.Combine(Path.GetTempPath(), "em-smoke-" + Guid.NewGuid().ToString("N"));
        try
        {
            ScenarioRunner.Run(TestGameData.Load(), target, [name]);
            var folder = Path.Combine(target, name);
            Assert.True(Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*.png").Any(),
                $"Ablauf \"{name}\" schrieb kein Bild.");
            if (ExpectedImages.TryGetValue(name, out var expected))
                Assert.Equal(expected, Directory.EnumerateFiles(folder, "*.png").Count());
        }
        finally
        {
            if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
        }
    }

    [Fact]
    public void ExpectedImages_NamesExistingScenarios()
    {
        Assert.All(ExpectedImages.Keys, k => Assert.True(ScenarioRunner.All.ContainsKey(k), $"Ablauf \"{k}\" gibt es nicht."));
    }
}
