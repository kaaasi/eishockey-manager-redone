using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Befund Statusbit 0x40 „Verein unter den ersten fünf der 1. Liga“.
/// Befund vorher: Das Remake kannte das Ereignis nicht; im Fenster „Saisonende“ fehlte Symbol 8 (Weltkugel).
/// [ORIGINAL] em.exe Datei 0x553A2–0x553F2: An Tagen mit Markierung 255 (13. und 29. April) ruft das Original
/// <c>0xE8:0x93(0x7F)</c> (Datei 0x34769), löscht danach das Statusbyte jedes Managers (DGROUP 0x974E + 0x1AF · Manager)
/// und setzt Bit 0x40, wenn <c>0xE8:0x93(Manager)</c> wahr ist – das heißt: sein Verein steht auf den Plätzen 1–5 der
/// Tabelle der 1. Liga (DGROUP 0x5CCB, Liga · 12 + Platz) –, aber nicht im Spielmodus 2 (Datei 0x553DB: DGROUP 0xD0B9).
/// Gelesen wird das Byte im Fenster „Saisonende“ (Datei 0x26FBE, Bits 0–6 → Symbole nach Tabelle 0x4B2E; Bit 6 → Symbol 8)
/// und bei 0x55F53 (nur Maske 0x28, also nicht Bit 0x40).
/// Das Remake leitet das Bit ab (<see cref="SeasonModule.HasTopFiveStatus"/>), statt es zu speichern – kein neuer Zustand, keine
/// Schemaänderung (der Schemawächter in <c>SaveGameTests</c> bleibt unverändert).
/// </summary>
public class SeasonEndStatusTests
{
    /// <summary>Spielt bis zum Bildschirm „Saisonende“ (29. April), ohne dass ein Manager entlassen wird.</summary>
    private static void PlayToSeasonEnd(GameState game, bool active = false)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 3000, "Saisonende nicht erreicht");
            foreach (var m in game.Managers)
                m.Money = Math.Max(m.Money, 10_000_000); // keine Entlassung
            if (active)
                GameModeTests.ActiveSecondManager(game);
            game.Seasons.Continue();
        }
        Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
    }

    private static ManagerSeasonResult ResultOf(SeasonRecord record, int club) => record.Managers.Single(r => r.Club == club);

    private static bool HasBit(GameState game, SeasonRecord record, int club) => game.Seasons.HasTopFiveStatus(record, ResultOf(record, club));

    private static List<int> TopFive(SeasonRecord record) => record.FinalTables[League.Bundesliga].Take(5).ToList();

    // ---- Befund und Regressionstest -----------------------------------------------------------------------------

    /// <summary>Modus 4: Der Manager im Verein unter den ersten fünf bekommt das Bit, der andere nicht.</summary>
    [Fact]
    public void Full_ManagerInTopFive_GetsStatusBit_OtherNot()
    {
        // Saat 5: Der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im
        // Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei
        // 0x43A83 nach der Wanderung), und der Ligaspieltag rechnet je Minute alle Paarungen aus dem gemeinsamen Zufall
        // (0x37A62, docs/analyse/live-spieltag.md). Saat 5 erfüllt die Vorbedingung (Verein 2 unter den ersten fünf, Verein 8
        // nicht); bei Saat 4 ist sie verfehlt. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(5, true, true, 8, 2);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        // Verletzungen (0x38B8F) schwächen die Kader: Verein 2 mit Spielerwerten 99 (wie PlayAtTopStrength).
        foreach (var p in game.Clubs[2].Players)
            (p.Condition, p.Technique, p.Form) = (Player.MaxValue, Player.MaxValue, 50);
        PlayToSeasonEnd(game);
        var record = game.Seasons.History[^1];
        Assert.Contains(2, TopFive(record));      // Vorbedingung (wie NationalCoachMode4Tests)
        Assert.DoesNotContain(8, TopFive(record));

        Assert.True(HasBit(game, record, 2));
        Assert.False(HasBit(game, record, 8));
    }

    /// <summary>0xE8:0x93(Manager) gilt je Manager, nicht nur für den höchstplatzierten (der Bundestrainer wird).</summary>
    [Fact]
    public void Full_EveryManagerInTopFive_GetsStatusBit()
    {
        // Saat 122: Der Zufallsverlauf hängt an vielen Quellen im gemeinsamen Strom: Spielstart (Platzwahl Datei 0x29C91 nach dem
        // Pool, Startwerte Datei 0x29DA4), Pokalauslosungen (Datei 0x298B1, 0x43A8C), Werbung, Börse, Zuschauer, Talentsuche, Jugend
        // und Baufirmen (Werbeangebote des Spielstarts Datei 0x2A03B–0x2A061, Börse Datei 0x43AD5), die Spielabrechnung 0x544C0
        // (A093: vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4), Datei 0x548A8–0x548E7), die Jugend vor den
        // Ligaspielen (A384/A670, Datei 0x55003–0x5502C), der Markt-Takt random(0, 3) je Markt-Platz (A829, Datei 0x07215),
        // die Baufirmen im Tagesabschluss (A512/A526: 11 Würfe je Manager, Datei 0x3ED19–0x3ED48; Sommerpause je Manager
        // verschränkt 0x564D2–0x56593), Tagesabschluss 0x3ED01 und Werbebewertung 0x3F833 je Manager verschränkt (Datei
        // 0x55217–0x55251) mit der Talentsuche danach (Datei 0x5528A), die Minutenrechnung aller Liga- und Pokaltermine
        // (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate) und die Stadionschäden je Manager (0x3CFA0, Datei 0x3D330).
        // Alle zusammen ergeben einen anderen Verlauf als jede Quelle allein; bei Saat 116 und 117–121 stehen nicht beide
        // Managervereine (2, 1) unter den ersten fünf (Vorbedingung), bei 122 ja. Die Probe hängt an der Saat.
        // Saat 23 statt 122 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; unter 1–23 stehen nur bei 23 beide Managervereine unter den ersten fünf. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(1, true, true, 2, 1); // Übrige Zugstellen aus rand (anderer Zufallsverlauf): 23 → 1.
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        PlayToSeasonEnd(game);
        var record = game.Seasons.History[^1];
        var top = TopFive(record);
        Assert.Contains(2, top);
        Assert.Contains(1, top);

        Assert.True(HasBit(game, record, 2));
        Assert.True(HasBit(game, record, 1));
        Assert.NotNull(game.National.NationalCoach); // nur einer wird Bundestrainer, das Symbol bekommen beide
    }

    /// <summary>Modus 2 („nur Fahne“): Das Original setzt Bit 0x40 nicht (0x553DB: Vergleich mit 2).</summary>
    [Fact]
    public void ClubOnly_ManagerInTopFive_NoStatusBit()
    {
        // Saat 11: Pokalauslosungen (Datei 0x298B1, 0x43A8C), Pokalspiele und der Markt-Takt (A829, Datei 0x07215) ziehen aus dem
        // gemeinsamen Strom; bei Saat 9 ist Verein 2 nicht unter den ersten fünf, unter 10–59 steht er bei 11, 13, 16, 17, 28 …
        // unter den ersten fünf. Die Probe hängt an der Saat.
        // Saat 3 statt 11 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; unter 1–3 steht Verein 2 erst bei 3 unter den ersten fünf. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(2, true, false, 2); // Vorbedingung: Verein 2 unter den ersten fünf; übrige Zugstellen aus rand (anderer Zufallsverlauf): 3 → 2.
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        // Training mit dem Tendenzwert (Datei 0x065BD): unter den Saaten 1–16 steht Verein 2 bei keiner unter den ersten fünf
        // (bei 1 und 5 ohne Managereintrag am Saisonende). Vorbedingung wie im Modus-4-Test oben: Spielerwerte 99.
        foreach (var p in game.Clubs[2].Players)
            (p.Condition, p.Technique, p.Form) = (Player.MaxValue, Player.MaxValue, 50);
        PlayToSeasonEnd(game);
        var record = game.Seasons.History[^1];
        Assert.Equal(GameMode.ClubOnly, game.National.Mode);
        Assert.Contains(2, TopFive(record));

        Assert.False(HasBit(game, record, 2));
    }

    /// <summary>Außerhalb der Bundesliga zählt der Platz nicht: Tabelle 0x5CCB, Liga 0.</summary>
    [Fact]
    public void Full_TopFiveOfOtherLeague_NoStatusBit()
    {
        var game = GameModeTests.Create(3, true, true, 14, 30);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        PlayToSeasonEnd(game);
        var record = game.Seasons.History[^1];
        foreach (var result in record.Managers)
            Assert.Equal(TopFive(record).Contains(result.Club), game.Seasons.HasTopFiveStatus(record, result));
        Assert.Contains(record.Managers, r => r.League != League.Bundesliga); // Vorbedingung: Verein außerhalb der 1. Liga
    }

    /// <summary>Das Bit bringt keine Prämie und ändert die gespeicherten Ereignisse nicht (es steht nicht in <see cref="ManagerSeasonResult.Events"/>).</summary>
    [Fact]
    public void StatusBit_DoesNotChangeStoredEventsOrPremium()
    {
        // Saat 6: Pokalauslosungen (Datei 0x298B1, 0x43A8C) und Pokalspiele ziehen aus dem gemeinsamen Strom; bei Saat 5 tritt
        // das Bit nicht auf, unter 3–10 bei 3, 6, 8, 9. Die Probe hängt an der Saat (Tageszähler 0x3B7).
        // Saat 1 statt 6 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; bei 6 tritt das Bit nicht auf, bei 1 ja. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(1, true, true, 2, 1); // Vorbedingung: Bit tritt auf
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        PlayToSeasonEnd(game);
        var record = game.Seasons.History[^1];
        foreach (var result in record.Managers)
            Assert.Equal(FinanceModule.SeasonPremium(result.League, result.Rank, SeasonModule.PremiumEvents(record, result.Club, result.Events)), result.Premium);
        Assert.True(HasBit(game, record, 2) || HasBit(game, record, 1)); // Vorbedingung: Bit tritt auf
    }

    // ---- Mehrsaisonprobe ---------------------------------------------------------------------------------------

    /// <summary>
    /// Fünf Saisons (vier Saisonwechsel), passiv und aktiv: In jeder Saison trägt genau der Manager das Bit, dessen
    /// Verein unter den ersten fünf der Abschlusstabelle der 1. Liga steht – in Modus 4 immer, in Modus 2 nie.
    /// </summary>
    [Theory]
    // Saat 2 statt 3 (Weltkugel): Datumswurf random(0, 3) jeder Nachricht (0x4B2F6, Datei 0x4B33E); bei 3 steht Verein 2 in
    // keiner Saison unter den ersten fünf (Vorbedingung), unter 1–16 nur dort.
    [InlineData(true, true, false, 2)]
    [InlineData(true, true, true, 2)]
    [InlineData(true, true, true, 1)] // Spielrechnung (MatchEngine*) und Wanderung 0x9D1B aus den Original-Strömen; bei 11 ohne Saison mit Bit (Vorbedingung)
    [InlineData(true, false, false, 3)]
    [InlineData(true, false, true, 11)]
    public void MultiSeason_StatusBitFollowsTopFive(bool flag, bool globe, bool active, int seed)
    {
        var game = GameModeTests.Create(seed, flag, globe, 2, 30);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        // Wegen der gewürfelten Startwerte (+0x19) stand Verein 2 mit Datenbankstärke bei Seed 3/11 in keiner Saison mehr
        // unter den ersten fünf (60 Seeds, eine Saison: 48 statt 50 von 60, Mittel Platz 4,28 statt 4,18 – Streuung, keine
        // Schwächung). Vorbedingung deshalb wie in den Einzelfällen über Spielerwerte 99 für Manager 0.
        ManagedSquads.PlayAtTopStrength(game, 0);
        var withBit = 0;
        var withoutBit = 0;
        for (var change = 0; change <= 4; change++)
        {
            PlayToSeasonEnd(game, active);
            var record = game.Seasons.History[^1];
            var top = TopFive(record);
            foreach (var result in record.Managers)
            {
                var expected = globe && top.Contains(result.Club);
                Assert.Equal(expected, game.Seasons.HasTopFiveStatus(record, result));
                if (expected) withBit++; else withoutBit++;
                Assert.Equal(FinanceModule.SeasonPremium(result.League, result.Rank, SeasonModule.PremiumEvents(record, result.Club, result.Events)), result.Premium);
            }
            if (change < 4)
                game.Seasons.StartNextSeason();
        }
        Assert.Equal(5, game.Seasons.History.Count);
        Assert.True(withoutBit > 0, "Probe ohne Saison ohne Bit");
        if (globe)
            Assert.True(withBit > 0, "Probe ohne Saison mit Bit – Vorbedingung verfehlt");
    }

    /// <summary>
    /// Spielstand: Das Bit ist abgeleitet und deshalb kein Zustand – nach Sichern und Laden liefert die Ableitung dasselbe,
    /// und die Bytes bleiben gleich. Der Schemawächter (<c>SaveGameTests.SchemaFingerprint_MatchesSchemaVersion</c>) bleibt unverändert.
    /// </summary>
    [Fact]
    public void SaveLoad_StatusBitIsDerivedFromSavedData()
    {
        // Saat 5: Der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im
        // Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei
        // 0x43A83 nach der Wanderung), und der Ligaspieltag rechnet je Minute alle Paarungen aus dem gemeinsamen Zufall
        // (0x37A62, docs/analyse/live-spieltag.md). Saat 5 erfüllt die Vorbedingung (Verein 2 unter den ersten fünf, Verein 8
        // nicht); bei Saat 4 ist sie verfehlt. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(5, true, true, 8, 2);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        // Verletzungen (0x38B8F) schwächen die Kader: Verein 2 mit Spielerwerten 99 (wie PlayAtTopStrength).
        foreach (var p in game.Clubs[2].Players)
            (p.Condition, p.Technique, p.Form) = (Player.MaxValue, Player.MaxValue, 50);
        PlayToSeasonEnd(game);
        Assert.True(HasBit(game, game.Seasons.History[^1], 2));
        Assert.False(HasBit(game, game.Seasons.History[^1], 8));

        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes);
        Assert.True(loaded.Success, loaded.Error);
        var record = loaded.Game!.Seasons.History[^1];
        Assert.True(HasBit(loaded.Game, record, 2));
        Assert.False(HasBit(loaded.Game, record, 8));
        Assert.Equal(bytes, SaveGame.Save(loaded.Game));
    }

    /// <summary>
    /// Mehrsaisonprobe Modus 1 („nur Weltkugel“), vier Saisonwechsel, passiv und aktiv: Es gibt keine Vereinssaison, also
    /// kein Ergebnis je Manager und kein Statusbit; die Bestenliste hat in jeder Saison den Schlüssel 0x7530 (im Original erreichbar,
    /// Datei 0x28A3A) und einen gültigen Eintrag.
    /// </summary>
    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 7)]
    [InlineData(true, 19)]
    public void WorldOnly_MultiSeason_NoStatusBit_HighscoreKeyStays30000(bool active, int seed)
    {
        var game = GameModeTests.Create(seed, false, true, 5);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (0x98F8)
        for (var change = 0; change <= 4; change++)
        {
            Assert.Equal(HighscoreRules.WorldOnlyKey, HighscoreRules.Key(game.Setup));
            game.Seasons.Continue(); // Sprung zum ersten WM-Termin, Ernennung
            if (active)
            {
                game.National.AutoNominate();
                for (var opponent = NationalTeams.First; opponent <= NationalTeams.Last; opponent++)
                    if (opponent != NationalTeams.Germany)
                        game.National.PlayFriendly(opponent, home: opponent % 2 == 0);
            }
            while (game.Seasons.Phase == SeasonPhase.Running)
                game.Seasons.Continue();
            Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
            Assert.Empty(game.Seasons.History[^1].Managers);
            var entry = HighscoreRules.Entry(game, 0, stamp: 1);
            Assert.True(entry.Score >= 1);
            Assert.Equal(game.Clubs[NationalTeams.Germany].Name, entry.Club);
            if (change < 4)
                game.Seasons.StartNextSeason();
        }
        Assert.Equal(5, game.Seasons.History.Count);
        Assert.Equal(HighscoreRules.WorldOnlyKey, HighscoreRules.Key(game.Setup));
    }
}
