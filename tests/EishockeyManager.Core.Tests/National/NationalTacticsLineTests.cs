using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Nationalteam-Taktik: Heimspiel-Zweig der Spielvorbereitung und Automatik ohne Bundestrainer.
/// </summary>
public class NationalTacticsLineTests
{
    private static readonly ScoreSituation[] AllSituations = Enum.GetValues<ScoreSituation>();

    private static int[] ShownEffort(Tactics t) => AllSituations.Select(s => t.ShownEffort(0, s)).ToArray();

    private static int[] ShownAttack(Tactics t) => AllSituations.Select(s => t.ShownAttack(0, s)).ToArray();

    private static int[] EffortLine(int own, int opponent) => AllSituations.Select(s => Tactics.AutoEffort(own, opponent, s)).ToArray();

    private static int[] AttackLine(int own, int opponent) => AllSituations.Select(s => Tactics.AutoAttack(own, opponent, s)).ToArray();

    private static List<KnockoutMatch> GermanGroupMatches(GameState game) =>
        game.Cups.WorldCup is { } cup
            ? cup.Groups.SelectMany(g => g.Results)
                .Where(m => m.Home == NationalTeams.Germany || m.Away == NationalTeams.Germany).ToList()
            : [];

    /// <summary>
    /// Heimspiel-Zweig der Spielvorbereitung (0x8365 je Paarung, Datei 0x36F27/0x36F5A). Bei jedem WM-Gruppenspiel
    /// Deutschlands steht danach unter „AUTOM.“ die Zeile aus Sicht Deutschlands (eigene Stärke zuerst) – auch bei
    /// Heimspielen. Geprüft wird nur, wo sich die erwartete Zeile von der vorherigen unterscheidet, damit ein fehlender
    /// Heimzweig auffällt. Mutation „Heimzweig aus“ bzw. „Stärken vertauscht“ macht den Test rot.
    /// </summary>
    [Fact]
    public void WorldCup_HomeMatch_RecordsLineFromGermanView()
    {
        var checkedHome = 0;
        var checkedAway = 0;
        foreach (var seed in new[] { 7, 3, 11, 19, 23, 29 })
        {
            var game = GameModeTests.Create(seed, false, true, 2);
            game.Seasons.Continue(); // Modus 1: Sprung zum ersten WM-Termin, Ernennung
            game.National.AutoNominate();
            var tactics = game.National.NationalTactics;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                // A494: [ORIGINAL] Die Vorbereitung liest die Vereinsfelder, die der Tageslauf vor den Spielen
                // mit 0x952C(5) schreibt (hier vorweggenommen, ohne Zufall), und den stehenden Einsatz 0x26; als Gast vergleicht
                // Deutschland mit dem schon geschriebenen Grundwert des Heimlandes (Datei 0x36F27 vor 0x36F5A).
                game.National.UpdateNationalTeamValues();
                var nations = Enumerable.Range(NationalTeams.First, NationalTeams.Last - NationalTeams.First + 1).ToList();
                var strengths = nations.ToDictionary(c => c, game.National.NationalMatchStrength);
                var rewritten = nations.ToDictionary(c => c, c => game.National.NationalMatchStrength(c,
                    Tactics.PreparedEffort(strengths[c], strengths[NationalTeams.Germany])));
                var played = GermanGroupMatches(game).Count;
                var (effortBefore, attackBefore) = (ShownEffort(tactics), ShownAttack(tactics));
                game.Seasons.Continue();
                var matches = GermanGroupMatches(game);
                if (matches.Count == played)
                    continue;
                var match = matches[^1];
                var home = match.Home == NationalTeams.Germany;
                var opponent = home ? match.Away : match.Home;
                var opponentStrength = home ? strengths[opponent] : rewritten[opponent];
                var (effort, attack) = (EffortLine(strengths[NationalTeams.Germany], opponentStrength),
                    AttackLine(strengths[NationalTeams.Germany], opponentStrength));
                if (effort.SequenceEqual(effortBefore) && attack.SequenceEqual(attackBefore))
                    continue;
                Assert.Equal(effort, ShownEffort(tactics));
                Assert.Equal(attack, ShownAttack(tactics));
                if (home)
                    checkedHome++;
                else
                    checkedAway++;
            }
            if (checkedHome > 0 && checkedAway > 0)
                break;
        }
        Assert.True(checkedHome > 0, "kein unterscheidbares Heimspiel Deutschlands gefunden");
        Assert.True(checkedAway > 0, "kein unterscheidbares Auswärtsspiel Deutschlands gefunden");
    }

    /// <summary>
    /// Ohne Bundestrainer schreibt die Automatik immer, gleich welcher Modus in der Taktik steht.
    /// [ORIGINAL] Datei 0x8421–0x842F: Vereinsfeld 0x16 = 0 (kein Manager) → Einsatz- und Angriffszeile werden ohne
    /// Blick auf die Modi geschrieben (0x8443, 0x8496). Für Deutschland setzt die Tagesfunktion das Feld am Tagesende auf 0
    /// (Datei 0x5540E, Satz 0x3D Bytes ab DGROUP 0x9657, Land DGROUP 0x6AC) und nur bei der Ernennung auf 6 (Manager 5,
    /// Datei 0x55494); 0x55752 setzt es wieder auf 0. Vorher blieb ein „SEMI“ des Vorgängers stehen und die Anzeige alt.
    /// </summary>
    [Fact]
    public void VacantNationalTeam_RecordsAutoLine_RegardlessOfModes()
    {
        // Ein Oberligist (Verein 30) kann in der ersten Saison nie
        // ernannt werden (0x34769 durchsucht nur die ersten fünf der 1. Liga) – die Vorbedingung hängt nicht am Zufall.
        foreach (var (seed, club) in new[] { (3, 30), (7, 30) })
        {
            var game = GameModeTests.Create(seed, true, true, club); // Modus 4, passiver Manager eines Oberligisten
            var tactics = game.National.NationalTactics;
            tactics.EffortMode = TacticMode.Semi; // z. B. vom Vorgänger stehen geblieben
            tactics.AttackMode = TacticMode.Semi;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                foreach (var m in game.Managers)
                    m.Money = Math.Max(m.Money, 10_000_000);
                game.Seasons.Continue();
            }
            Assert.Null(game.National.NationalCoach);
            Assert.NotEmpty(GermanGroupMatches(game));
            Assert.Same(tactics, game.National.NationalTactics);
            tactics.EffortMode = TacticMode.Auto;
            tactics.AttackMode = TacticMode.Auto;
            var effort = ShownEffort(tactics);
            var attack = ShownAttack(tactics);
            Assert.True(new[] { EffortLine(0, 0), EffortLine(0, 50) }.Any(l => l.SequenceEqual(effort)), "Einsatz: " + string.Join("/", effort));
            Assert.True(new[] { AttackLine(0, 1), AttackLine(1, 0) }.Any(l => l.SequenceEqual(attack)), "Angriff: " + string.Join("/", attack));
        }
    }

    /// <summary>Gegenprobe zur Automatik ohne Bundestrainer: Mit Bundestrainer bleibt „SEMI“ unberührt (0x8437–0x8441, Modus
    /// des Managers).</summary>
    [Fact]
    public void Coach_Semi_KeepsShownLine()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        game.Seasons.Continue();
        game.National.AutoNominate();
        var tactics = game.National.NationalCoach!.Tactics;
        tactics.EffortMode = TacticMode.Semi;
        tactics.AttackMode = TacticMode.Semi;
        var played = GermanGroupMatches(game).Count;
        for (var guard = 0; GermanGroupMatches(game).Count == played; guard++)
        {
            Assert.True(guard < 3000, "kein WM-Spiel Deutschlands");
            game.Seasons.Continue();
        }
        tactics.EffortMode = TacticMode.Auto;
        tactics.AttackMode = TacticMode.Auto;
        Assert.All(ShownEffort(tactics), v => Assert.Equal(0, v));
        Assert.All(ShownAttack(tactics), v => Assert.Equal(0, v));
    }
    // ---- WM-Statistik (0x3ADE1) ------------------------------------------------------------------------------

    /// <summary>
    /// Mehrsaisonprobe Modus 1 und 4 (Modus 2 als Gegenprobe), vier Saisonwechsel, passiv und aktiv: Jede gespielte WM
    /// hinterlässt genau eine Reihenfolge aller zwölf Länder, gleich der Abschlussreihenfolge der WM; die Punkte folgen
    /// Σ (9 − Platz) über die Plätze 1 … 8 ([ORIGINAL] Datei 0x3B1BA–0x3B229). Modus 2 hat keine WM und keinen Eintrag.
    /// Vorher führte das Remake keine WM-Geschichte, die Kachel „WM-Statistik“ hatte keinen Bildschirm.
    /// </summary>
    [Theory]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void MultiSeason_WorldCupRankings_OnePerWorldCup(bool flag, bool globe, bool active)
    {
        var game = flag ? GameModeTests.Create(3, flag, globe, 2, 30) : GameModeTests.Create(7, flag, globe, 2);
        for (var change = 0; change <= 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                foreach (var m in game.Managers)
                    m.Money = Math.Max(m.Money, 10_000_000);
                if (active && game.National.NationalCoach is { Squad.Count: 0 })
                    game.National.AutoNominate();
                if (active && flag)
                    GameModeTests.ActiveSecondManager(game);
                game.Seasons.Continue();
            }
            if (game.Seasons.Phase == SeasonPhase.GameOver)
                break;
            Assert.Equal(globe ? change + 1 : 0, game.National.WorldCupRankings.Count);
            if (globe)
            {
                Assert.Equal(game.Cups.WorldCup!.Ranking, game.National.WorldCupRankings[^1]);
                Assert.Equal(12, game.National.WorldCupRankings[^1].Distinct().Count());
            }
            var expected = Enumerable.Range(NationalTeams.First, 12).ToDictionary(n => n, n => game.National.WorldCupRankings
                .Select(r => r.ToList().IndexOf(n) + 1).Where(p => p is >= 1 and <= 8).Sum(p => 9 - p));
            Assert.All(expected, e => Assert.Equal(e.Value, game.National.WorldCupPoints(e.Key)));
            if (globe)
                Assert.Equal(36 * game.National.WorldCupRankings.Count, expected.Values.Sum()); // 8 + 7 + … + 1 je WM
            if (change == 4)
                break;
            game.Seasons.StartNextSeason();
        }
    }

    /// <summary>Sichern und Laden behalten die WM-Reihenfolgen.</summary>
    [Fact]
    public void SaveLoad_KeepsWorldCupRankings()
    {
        var game = GameModeTests.Create(7, false, true, 2);
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            game.Seasons.Continue();
        }
        Assert.Single(game.National.WorldCupRankings);
        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(game.National.WorldCupRankings, loaded.Game!.National.WorldCupRankings);
        Assert.Equal(SaveGame.Save(game), SaveGame.Save(loaded.Game));
    }
}
