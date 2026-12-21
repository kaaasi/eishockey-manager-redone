using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Poolwerte (+0x15/+0x16) neben dem Kaderplatz (+0x10/+0x11).
/// Das Training schreibt nur den Kaderplatz (<see cref="Player.SetSlotStrengths"/>). Mehrsaisonprobe der Poolwerte.
/// </summary>
public class SlotPoolValuesMultiSeasonTests
{
    private static Dictionary<Player, (int Condition, int Technique)> PoolOf(Club club)
    {
        var map = new Dictionary<Player, (int, int)>(ReferenceEqualityComparer.Instance);
        foreach (var p in club.Players)
            map[p] = p.PoolStrengths;
        return map;
    }

    /// <summary>
    /// Vier Spieltage mit Training ändern die Kaderplätze, nicht die Poolwerte – auch nicht bei
    /// Spielern, deren Poolwert vorher gleich dem Kaderplatz war (null). [ORIGINAL] FILE50→FILE63, FILE02→FILE03, FILE71→FILE74:
    /// Kader +0x10/+0x11 geändert, Pool +0x15/+0x16 nie. Vorher wanderte der Poolwert mit (SPIELER 15: Pool 80/80 → 80/79).
    /// </summary>
    [Fact]
    public void Training_KeepsPoolValues_AlsoWhenEqualToSlot()
    {
        var game = TestGames.Create(1); // Saat 1: gleicher und trainierter Platz vorhanden (Spielrechnung (MatchEngine*) und Wanderung 0x9D1B aus den Original-Strömen); die Probe hängt an der Saat
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var before = club.Players.Select(p => (p, Slot: (p.Condition, p.Technique), Pool: p.PoolStrengths,
            Equal: p.PoolCondition is null || p.PoolTechnique is null)).ToList();

        for (var i = 0; i < 4; i++)
            TestSeason.PlayMatchDay(game);

        var stayed = before.Where(b => club.Players.Contains(b.p)).ToList();
        Assert.Contains(stayed, b => b.Equal && b.Slot != (b.p.Condition, b.p.Technique)); // Vorbedingung: gleich und trainiert
        Assert.All(stayed, b => Assert.Equal(b.Pool, b.p.PoolStrengths));
    }

    /// <summary><see cref="Player.SetSlotStrengths"/> hält einen gleichen Poolwert fest, ein abweichender bleibt.</summary>
    [Fact]
    public void SetSlotStrengths_PinsEqualPoolValue_KeepsDifferentOne()
    {
        var p = new Player { Name = "PROBE", Role = PlayerRole.Defender, Condition = 80, Technique = 80 };
        p.SetPoolStrengths(80, 75, hasSlot: true);
        Assert.Equal((null, (int?)75), (p.PoolCondition, p.PoolTechnique));

        p.SetSlotStrengths(82, 79);

        Assert.Equal((82, 79), (p.Condition, p.Technique));
        Assert.Equal((80, 75), p.PoolStrengths);
        p.SetSlotStrengths(82, 79); // unverändert: nichts festzuhalten
        Assert.Equal((80, 75), p.PoolStrengths);
    }

    /// <summary>
    /// Mehrsaisonprobe (4 Saisonwechsel, passiver und aktiver Manager, Level 5): Innerhalb einer Saison bleiben die Poolwerte
    /// der Kaderspieler stehen (nur die Drift 0x054D9 am Saisonwechsel ändert sie, A714); alle Poolwerte bleiben in 1 … 99, Pool und
    /// Kaderplatz gehen auseinander, und der Spielstand trägt Kader- und Poolwerte (Schema 55).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_FourChanges_PoolValuesOnlyDriftAtSeasonChange(bool active)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", Head = 0, ClubIndex = 2, Level = 5 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, seed: 7);
        var club = game.Clubs[game.ActiveManager.ClubIndex];
        var pool = PoolOf(club);
        var changes = 0;
        var drifted = 0;
        RngTwinProbeTests.Run(game, active, afterStep: g =>
        {
            foreach (var p in club.Players)
                if (pool.TryGetValue(p, out var was) && changes == 0)
                    Assert.Equal(was, p.PoolStrengths);
            if (changes > 0)
            {
                Assert.All(g.TransferMarket.Pool, s =>
                {
                    var (c, t) = s.Player.PoolStrengths;
                    Assert.InRange(c, 1, 99);
                    Assert.InRange(t, 1, 99);
                });
                drifted = Math.Max(drifted, club.Players.Count(p => p.PoolCondition is not null || p.PoolTechnique is not null));
                changes = 0;
            }
            pool = PoolOf(club);
        }, beforeChange: _ => changes++);
        Assert.True(drifted > 3, $"abweichende Poolwerte: höchstens {drifted}");
        var loaded = SaveGameTests.AssertRoundTrip(game);
        Assert.Equal(club.Players.Select(p => (p.Condition, p.Technique, p.PoolStrengths)),
            loaded.Clubs[club.Index].Players.Select(p => (p.Condition, p.Technique, p.PoolStrengths)));
    }

    /// <summary>
    /// mit Originaldatenbank: nach vier Saisonwechseln tragen Export → Import Kader- und Poolwerte der Managerspieler
    /// (Kader +0x10/+0x11, Pool +0x15/+0x16).
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_OriginalDatabase_ExportImportKeepsPoolValues(bool active)
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        // Saat 19: Der Zufallsverlauf hängt an vielen Quellen: Verletzung außerhalb des Spiels und Alterung verlorener Pool-Spieler
        // (A864/A391), Markt-Takt (A829, Datei 0x07215), Baufirmen (A512/A526: 11 Würfe je Manager und Tag, Datei 0x3ED19–0x3ED48,
        // Sommerpause je Manager verschränkt), Torwürfe der Poolspieler mit dem gewürfelten Rollenwert (Datei 0x5077–0x52CB),
        // Stadionschäden (0x3CFA0, Datei 0x3D330), Minutenrechnung der Liga-, Pokal-, Play-off- und WM-Termine (0x37A62, Datei
        // 0x380D0–0x3853E, MatchEngine.PlayDate), Neuanlage bei Alter > random(37, 42) (Datei 0x2770C–0x27717, 0x279ED–0x279FA),
        // Poolspieler der Computervereine mit Werten nach dem Spieltag (0x5028/0x4DB6) und die Poolschleife des Saisonendes
        // (random(37, 42) auch für jeden Kaderplatz des Managers am Zug, Datei 0x27897; Laufbahnende bei Vertragsende und
        // Sportinvalide Datei 0x278AB–0x279D6). Die Probe braucht eine Saat, bei der der passive Manager nach vier Wechseln noch
        // einen abweichenden Poolwert trägt und der aktive Managerkader nicht leer ist (Vorbedingung): Saat 19 erfüllt beides,
        // Saat 17 nicht (kein abweichender Poolwert passiv), Saat 18 nicht (aktiver Kader leer). Mit der Spielrechnung aus den
        // Original-Strömen erfüllt Saat 1 beides, mit allen Zugstellen aus den Original-Strömen Saat 3, mit dem Aufdecken des
        // DEB-Pokal-Endspiels (Datei 0x349E3) Saat 2, mit der Bestenliste beim Saisonwechsel aus dem rand-Strom (Datei 0x56647 →
        // 0x5D90D) Saat 1 (bei 2 kein abweichender Poolwert passiv; unter 1–16 erfüllen 1, 7, 10, 11 und 16 die Vorbedingung).
        // Mit den Pokalen nach der Sommerpause (Datei 0x56512 → 0x565FF → 0x56609) Saat 2 (bei 1 passiv kein abweichender
        // Poolwert; unter 1–16 erfüllen 2, 3, 4, 6, 7 und 12 die Vorbedingung). Die Probe hängt an der Saat.
        // Saat 5 statt 2 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Verlauf; bei 2 passiv kein abweichender Poolwert.
        // Unter 1–9 erfüllen 5, 8 und 9 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 2 statt 5 – im Modus 4 zieht das Menü des Bundestrainers je WM-Tag den Faktor der Gehaltsforderung (Datei 0x555A3 →
        // 0x44E22, 0x44E3F), anderer Verlauf ab der ersten WM; bei 5 passiv kein abweichender Poolwert. Unter 1–16 erfüllen 2, 4, 7,
        // 8, 10, 13 und 16 die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        // Saat 1 statt 2 – Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF), anderer Verlauf
        // ab dem ersten 29. April; bei 2 passiv und aktiv kein abweichender Poolwert. Unter 1–16 erfüllen 1, 3–9, 11, 13 und 14
        // die Vorbedingung passiv und aktiv. Die Probe hängt an der Saat.
        var game = OriginalExportTests.NewGameForExport(database, 1);
        RngTwinProbeTests.Run(game, active);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        Assert.Contains(club.Players, p => p.PoolCondition is not null || p.PoolTechnique is not null);

        var again = GameState.ImportOriginal(OriginalSaveGame.Read(OriginalExport.Export(game, raw)), database, 3);

        var imported = again.Clubs[again.Managers[0].ClubIndex].Players;
        Assert.Equal(club.Players.Select(p => (p.Name, p.Condition, p.Technique, p.PoolStrengths)),
            imported.Select(p => (p.Name, p.Condition, p.Technique, p.PoolStrengths)));
    }
}
