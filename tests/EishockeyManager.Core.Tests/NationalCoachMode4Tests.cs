using EishockeyManager.Core;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Bundestrainer im Spielmodus 4 (Liga + Weltkugel).
/// Befund vorher: Im Modus 4 gab es nie einen Bundestrainer; Deutschland spielte die WM immer mit ausgewürfelten Werten.
/// [ORIGINAL] em.exe: Am Tag mit Markierung 255 (13. April) bestimmt das Original ohne Bundestrainer den Manager,
/// dessen Verein unter den ersten fünf der 1. Liga am höchsten steht (Datei 0x553A6 → 0x34769, Tabelle DGROUP 0x5CCB),
/// und ernennt ihn samt Etat (0x55436 ff.); Modus 2 ernennt nie (0x55436). An WM-Tagen folgt ein eigener Zug
/// „Manager 5“ mit dem Menü des Bundestrainers (0x55587–0x555D6).
/// </summary>
public class NationalCoachMode4Tests
{
    /// <summary>Spielt bis nach dem 13. April (Halt am 14. April, Vereinssaison vorbei).</summary>
    internal static void PlayToClubSeasonEnd(GameState game)
    {
        for (var guard = 0; game.CurrentDay <= SeasonCalendar.ClubSeasonEnd; guard++)
        {
            Assert.True(guard < 3000, "13. April nicht erreicht");
            game.Continue();
        }
        Assert.Equal(SeasonCalendar.ClubSeasonEnd + 1, game.CurrentDay);
    }

    /// <summary>Erwarteter Bundestrainer: Manager des höchsten Vereins unter den ersten fünf der 1. Liga.</summary>
    private static int? ExpectedCoach(GameState game)
    {
        foreach (var club in game.Seasons.FinalTables()[League.Bundesliga].Take(5))
            for (var i = 0; i < game.Managers.Count; i++)
                if (!game.Managers[i].Dismissed && game.Managers[i].ClubIndex == club)
                    return i;
        return null;
    }

    [Fact]
    public void Mode4_ManagerInTopFive_BecomesNationalCoach_OnClubSeasonEnd()
    {
        var game = GameModeTests.Create(3, true, true, 8, 2);
        // Vorbedingung Tabellenplatz; Verletzungen (0x38B8F) schwächen den Kader; Penaltyschießen: nur Verein 2
        // (Manager 1) stark, sonst kann Verein 8 vor ihm landen.
        ManagedSquads.PlayAtTopStrength(game, 1);
        PlayToClubSeasonEnd(game);

        Assert.Equal(1, ExpectedCoach(game)); // Vorbedingung: Verein 2 unter den ersten fünf, Verein 8 nicht
        var coach = Assert.IsType<NationalCoach>(game.National.NationalCoach);
        Assert.Equal(1, coach.Manager);
        Assert.Equal(NationalTeams.Germany, coach.Nation);
        Assert.Empty(coach.Squad);
        // Etat aufs Nationalkonto, nicht aufs Vereinskonto (Datei 0x554A6)
        Assert.Equal(NationalCoach.FirstBudget, game.National.NationalAccount);
        Assert.Equal([new NationalBooking(game.Season, NationalBookingKind.Budget, NationalCoach.FirstBudget)], game.National.NationalBookings);
        Assert.Equal(GameMode.Full, game.National.Mode);
        Assert.False(game.National.WorldOnly);
    }

    [Fact]
    public void Mode4_TwoManagersInTopFive_HigherPlacedBecomesCoach()
    {
        // Saat 69 statt 24 – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4), anderer Zufallsverlauf; unter 24–90 stehen nur bei 69, 83 und 86 beide Managervereine unter den ersten fünf. Die Probe hängt an der Saat.
        // Saat 72 statt 69 – Pokalauslosungen (Datei 0x298B1, 0x43A8C) und Pokalspiele ziehen aus dem gemeinsamen Strom statt aus CupRandom, anderer Zufallsverlauf ab dem Spielstart; unter 60–72 stehen nur bei 72 beide Managervereine unter den ersten fünf. Die Probe hängt an der Saat.
        // Saat 77 statt 72 – Werbung, Börse, Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom statt aus FinanceRandom (Werbeangebote des Spielstarts Datei 0x2A03B–0x2A061, Börse Datei 0x43AD5), anderer Zufallsverlauf ab dem Spielstart; unter 60–77 stehen nur bei 77 beide Managervereine unter den ersten fünf.
        // A093: Saat 81 statt 77 – die Spielabrechnung 0x544C0 würfelt vor jedem Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7) aus dem gemeinsamen Strom, anderer Zufallsverlauf ab dem ersten Managerspiel; unter 77–81 stehen nur bei 81 beide Managervereine unter den ersten fünf (weiter 88, 92).
        // Rückschaltprobe: der alte Code mit Saat 81 ebenfalls grün – die Probe hängt an der Saat.
        // Saat 88 statt 81 – die Jugend läuft nach den Menüs vor den
        // Ligaspielen (A384/A670, Datei 0x55003–0x5502C), andere Lage der Würfe ab dem ersten Ligaspieltag; unter 81–92 stehen nur bei
        // 88 und 92 beide Managervereine unter den ersten fünf. Rückschaltprobe: alter Code mit Saat 88 ebenfalls grün.
        // Saat 92 statt 88 – bei 88 (und 89–91, 93–96) stehen nicht beide
        // Managervereine unter den ersten fünf. Rückschaltprobe: der alte Code mit Saat 92 ebenfalls grün – die Probe hängt an der Saat.
        // Saat 101 statt 92 – Markt-Takt random(0, 3) je Markt-Platz (A829, Datei
        // 0x07215), Oberliga-Zug und Wanderung am 29. April ändern den Zufallsverlauf ab dem ersten Takttag; unter 92–159 stehen nur
        // bei 101, 116, 117, 125, 128, 133 beide Managervereine unter den ersten fünf. Die Probe hängt an der Saat (Vorbedingung
        // ausdrücklich geprüft).
        // F08, A512/A526: Saat 122 statt 101 – die Baufirmen ziehen im
        // Tagesabschluss 11 Würfe je Manager (Datei 0x3ED19–0x3ED48), die Sommerpause läuft je Manager verschränkt (0x564D2–0x56593);
        // unter 101–140 stehen nur bei 122, 125, 128, 133 beide Managervereine unter den ersten fünf. Die Probe hängt an der Saat.
        // Saat 125 statt 122 – Tagesabschluss 0x3ED01 und
        // Werbebewertung 0x3F833 je Manager verschränkt (Datei 0x55217–0x55251), Talentsuche danach (Datei 0x5528A); unter 122–140
        // stehen nur bei 125, 128, 133 beide Managervereine unter den ersten fünf. Rückschaltprobe: der alte Code mit Saat 125
        // ebenfalls grün – die Probe hängt an der Saat.
        // Saat 101 statt 122 – der Ligaspieltag rechnet je
        // Minute alle Paarungen aus dem gemeinsamen Zufall (0x37A62, docs/analyse/live-spieltag.md), anderer Zufallsverlauf ab dem
        // ersten Ligaspieltag; mit 122 ist die Vorbedingung verfehlt. Die Probe hängt an der Saat.
        // Saat 116 statt 101 – Pokal-, Play-off- und WM-Termine
        // rechnen je Minute alle Paarungen des Termins (0x37A62 Datei 0x380D0–0x3853E, MatchEngine.PlayDate), anderer Zufallsverlauf ab
        // dem ersten Pokaltermin; unter 95–159 stehen nur bei 116, 117, 125, 128, 133, 156 beide Managervereine unter den ersten fünf.
        // Die Probe hängt an der Saat.
        // Saat 122 statt 116 – verschränkte
        // Liga- und Pokaltermine (0x37A62) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330) zusammen ergeben
        // einen anderen Zufallsverlauf als jede Änderung allein; bei 116 stehen nicht beide Managervereine (2, 1) unter den ersten
        // fünf (0, 3, 6, 5, 4; Vorbedingung), 117–121 ebenfalls nicht, 122 ja. Rückschaltprobe: der alte
        // Code mit Saat 122 ist rot (Vorbedingung). Die Probe hängt an der Saat.
        // Saat 23 statt 122 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; unter 1–23 stehen nur bei 23 beide Managervereine unter den ersten fünf. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(1, true, true, 2, 1); // U15-a/R-K5 (L13): Saat 3 → 17 (Tageszähler 0x3B7, anderer Zufallsverlauf): 17 → 56 (Tagestakt 0x07169): 56 → 71 (Gast nach dem Heimverein, Saaten 71–83 ohne Vorbedingung): 71 → 84, Vorbedingung beide unter den ersten fünf; Lader beim Spielstart (Datei 0x439BB, anderer Zufallsverlauf): 84 → 24 Übrige Zugstellen aus rand (anderer Zufallsverlauf): 23 → 1.
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (Managerteil der Spielberechnung, 0x98F8)
        PlayToClubSeasonEnd(game);
        var top = game.Seasons.FinalTables()[League.Bundesliga].Take(5).ToList();
        // Vorbedingung ausdrücklich – beide Managervereine (1 und 2) unter den ersten fünf.
        Assert.True(top.Contains(1) && top.Contains(2), $"Vorbedingung verletzt: erste fünf {string.Join(", ", top)}");
        var expected = top.IndexOf(1) < top.IndexOf(2) ? 1 : 0;
        Assert.Equal(expected, game.National.NationalCoach?.Manager);
    }

    [Fact]
    public void Mode4_NoManagerInTopFive_NoCoach()
    {
        var game = GameModeTests.Create(1, true, true, 8, 20); // Saat wieder 3 – die Änderung 3 → 4 (L13) war nicht nötig; übrige Zugstellen aus rand (anderer Zufallsverlauf): 3 → 1.
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (Managerteil der Spielberechnung, 0x98F8)
        PlayToClubSeasonEnd(game);
        Assert.Null(ExpectedCoach(game));
        Assert.Null(game.National.NationalCoach);
        Assert.Empty(game.National.NationalBookings);
    }

    [Fact]
    public void Mode2_ManagerInTopFive_NeverCoach()
    {
        // Saat 10 statt 9 – Pokalauslosungen (Datei 0x298B1, 0x43A8C) und Pokalspiele ziehen aus dem gemeinsamen Strom statt aus CupRandom, anderer Zufallsverlauf ab dem Spielstart; bei Saat 9 ist Verein 2 nicht unter den ersten fünf, unter 7–16 bei 10, 11, 16. Die Probe hängt an der Saat.
        // Saat 11 statt 10 – anderer Zufallsverlauf ab dem ersten Takttag
        // (A829, Datei 0x07215); unter 10–59 steht Verein 2 bei 11, 13, 16, 17, 28 … unter den ersten fünf. Die Probe hängt an der Saat.
        // Saat 3 statt 11 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; unter 1–3 steht Verein 2 erst bei 3 unter den ersten fünf. Die Probe hängt an der Saat.
        // Saat 1 statt 2 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Spielverlauf; unter 1–4 erfüllen 1, 3, 4 die Vorbedingung. Die Probe hängt an der Saat.
        // Saat 4 statt 2 – die Werbebewertung am Anfang des ersten Tageslaufs und die Platzwahl ohne Meisterplatz ziehen beim Spielstart (Datei 0x54CC2, 0x29CCC), anderer Verlauf; unter 1–12 erfüllen 4, 5, 7 und 12 die Vorbedingung. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(4, true, false, 1); // U15-a/R-K5 (L13): Saat 3 → 22, Vorbedingung nach dem Starttausch (Teamwerte bleiben am Platz); Lader beim Spielstart (Datei 0x439BB, anderer Zufallsverlauf): 22 → 9 Übrige Zugstellen aus rand (anderer Zufallsverlauf): 3 → 2.
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (Managerteil der Spielberechnung, 0x98F8)
        PlayToClubSeasonEnd(game);
        Assert.NotNull(ExpectedCoach(game));
        Assert.Null(game.National.NationalCoach);
    }

    [Fact]
    public void Mode4_Appointment_BeforeReroll_GermanyKeepsBaseRatings()
    {
        // [ORIGINAL] Datei 0x554CF: Ausgewürfelt wird nur, wenn nach der Ernennung kein Bundestrainer da ist.
        // Saat 11 statt 9 – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83 nach der Wanderung), anderer Zufallsverlauf; bei Saat 9 steht Verein 2 nicht unter den ersten fünf (kein Bundestrainer); 11 und 14 erfüllen die Vorbedingung, 10, 12, 13 nicht. Die Probe hängt an der Saat.
        // Saat 3 statt 11 – Länder- und Ligamischung des Programmstarts ziehen aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17), anderer Zufallsverlauf ab dem Spielstart; unter 1–3 erfüllt erst 3 die Vorbedingung (Verein 2 unter den ersten fünf). Die Probe hängt an der Saat.
        // Saat 1 statt 2 – Training mit dem Tendenzwert (Datei 0x065BD), anderer Spielverlauf; unter 1–4 erfüllen 1, 3, 4 die Vorbedingung. Die Probe hängt an der Saat.
        // Saat 4 statt 2 – die Werbebewertung am Anfang des ersten Tageslaufs und die Platzwahl ohne Meisterplatz ziehen beim Spielstart (Datei 0x54CC2, 0x29CCC), anderer Verlauf; unter 1–12 erfüllen 4, 5, 7 und 12 die Vorbedingung. Die Probe hängt an der Saat.
        var game = GameModeTests.Create(4, true, true, 1); // U15-a/R-K5 (L13): Saat 3 → 2 (Tageszähler 0x3B7, anderer Zufallsverlauf): 2 → 22, Vorbedingung Verein 2 unter den ersten fünf; Lader beim Spielstart (Datei 0x439BB, anderer Zufallsverlauf): 22 → 9 Übrige Zugstellen aus rand (anderer Zufallsverlauf): 3 → 2.
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (Managerteil der Spielberechnung, 0x98F8)
        PlayToClubSeasonEnd(game);
        Assert.NotNull(game.National.NationalCoach);
        Assert.Equal(NationalTeamRatings.Of(NationalTeams.Germany), game.National.NationalRatings(NationalTeams.Germany));

        var without = GameModeTests.Create(3, true, true, 20);

        ManagedSquads.PlayAtDatabaseStrength(without); // Vorbedingung Tabellenplatz (Managerteil der Spielberechnung, 0x98F8)
        PlayToClubSeasonEnd(without);
        Assert.Null(without.National.NationalCoach);
        Assert.NotEqual(NationalTeamRatings.Of(NationalTeams.Germany), without.National.NationalRatings(NationalTeams.Germany));
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x55587–0x555D6: An WM-Tagen folgt nach den Zügen der Vereinsmanager der Zug „Manager 5“
    /// (DGROUP 0xA70E = 5) mit dem Menü des Bundestrainers; erst danach wird der Tag gespielt.
    /// </summary>
    [Fact]
    public void Mode4_WorldCupDay_CoachTurnAfterClubManagers()
    {
        var game = GameModeTests.Create(3, true, true, 8, 2);
        // Vorbedingung Tabellenplatz; Verletzungen (0x38B8F) schwächen den Kader; Penaltyschießen: nur Verein 2
        // (Manager 1) stark, sonst kann Verein 8 vor ihm landen.
        ManagedSquads.PlayAtTopStrength(game, 1);
        PlayToClubSeasonEnd(game);
        var day = game.CurrentDay;
        Assert.True(SeasonCalendar.Events(day).HasFlag(DayEvents.WorldCup));
        Assert.False(game.National.NationalTurn);
        Assert.False(game.National.NationalCoachMenu);

        Assert.Equal(0, game.CurrentManager);
        game.Continue(); // M0 → M1
        Assert.Equal(1, game.CurrentManager);
        Assert.False(game.National.NationalTurn);
        game.Continue(); // M1 bereit → Zug des Bundestrainers, Tag noch nicht gespielt
        Assert.Equal(day, game.CurrentDay);
        Assert.True(game.National.NationalTurn);
        Assert.True(game.National.NationalCoachMenu);
        Assert.Equal(1, game.CurrentManager); // Manager 5 übernimmt den Namen des ernannten Managers (0x55475)
        // Infoleiste des Bundestrainers: WM-Gegner wie im Modus 1 (Video bundestrainer_00026 „SCHWEIZ“), nicht „Saisonende“.
        var next = Assert.NotNull(game.Seasons.UpcomingMatch(NationalTeams.Germany));
        Assert.Equal(Competition.WorldCup, next.Competition);
        Assert.Null(game.Seasons.UpcomingMatch(game.ActiveManager.ClubIndex));
        Assert.DoesNotContain(game.Cups.WorldCup!.Matches, m => m.Day == day);

        game.Continue(); // Bundestrainer bereit → Tag spielen
        Assert.True(game.CurrentDay > day);
        // [ORIGINAL] Ab dem zweiten WM-Tag springt die Schleife (Datei 0x55731) direkt zum Menü des Bundestrainers; die Vereinsmanager
        // haben ihr letztes Menü vor dem ersten WM-Tag.
        for (var turns = 0; game.Seasons.Phase == SeasonPhase.ClubSeasonOver; turns++)
        {
            Assert.True(turns < 60, "Saisonende nicht erreicht");
            Assert.True(game.National.NationalTurn);
            Assert.True(game.National.NationalCoachMenu);
            game.Continue();
        }
    }

    [Fact]
    public void Mode4_NationalTurn_CanNominateAndPlayFriendly()
    {
        var game = GameModeTests.Create(3, true, true, 8, 2);
        // Vorbedingung Tabellenplatz; Verletzungen (0x38B8F) schwächen den Kader; Penaltyschießen: nur Verein 2
        // (Manager 1) stark, sonst kann Verein 8 vor ihm landen.
        ManagedSquads.PlayAtTopStrength(game, 1);
        PlayToClubSeasonEnd(game);
        game.Continue();
        game.Continue();
        Assert.True(game.National.NationalTurn);
        var clubMoney = game.Managers[1].Money;
        game.National.AutoNominate();
        Assert.Equal(29, game.National.NationalCoach!.Squad.Count);
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(52, home: true));
        Assert.Equal(clubMoney, game.Managers[1].Money);
        Assert.Equal(game.National.NationalAccount, game.National.NationalBookings.Sum(b => b.Amount));
    }

    [Fact]
    public void Mode4_NewSeason_CoachEnds_AndIsChosenAgain()
    {
        var game = GameModeTests.Create(3, true, true, 8, 2);
        // Vorbedingung Tabellenplatz; Verletzungen (0x38B8F) schwächen den Kader; Penaltyschießen: nur Verein 2
        // (Manager 1) stark, sonst kann Verein 8 vor ihm landen.
        ManagedSquads.PlayAtTopStrength(game, 1);
        while (game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
            game.Continue();
        Assert.NotNull(game.National.NationalCoach);
        game.Seasons.StartNextSeason();
        Assert.Null(game.National.NationalCoach);
        Assert.False(game.National.NationalTurn);
        PlayToClubSeasonEnd(game);
        Assert.Equal(ExpectedCoach(game), game.National.NationalCoach?.Manager);
    }

    // ---- Mehrsaisonprobe Modus 4 (4 Saisonwechsel, passiv/aktiv) -------------------------------------------

    /// <summary>
    /// Abnahme (3): Modus 4 über 4 Saisonwechsel. Jede Saison wird am 13. April der Manager des höchsten Vereins unter
    /// den ersten fünf der 1. Liga ernannt (oder niemand); das Amt endet zum Saisonwechsel. Der Etat folgt dem WM-Platz
    /// der Vorsaison (0x31293), das Nationalkonto ist die Summe seiner Buchungen und berührt nie das Vereinskonto.
    /// Aktiv: Der Bundestrainer nominiert in seinem Zug („auto“) und bestreitet ein Freundschaftsspiel.
    /// </summary>
    [Theory]
    // Saat 2 statt 3: Datumswurf random(0, 3) jeder Nachricht (0x4B2F6, Datei 0x4B33E); bei 3 steht Verein 2 trotz Spielerwerten
    // 99 in keiner Saison unter den ersten fünf (Saison 1 Platz 6), unter 1–16 nur dort.
    [InlineData(false, 2)]
    [InlineData(true, 2)]
    [InlineData(true, 1)] // Spielrechnung (MatchEngine*) und Wanderung 0x9D1B aus den Original-Strömen; bei 11 ohne Bundestrainer (Vorbedingung)
    public void Mode4_MultiSeason_PassiveAndActive(bool active, int seed)
    {
        var game = GameModeTests.Create(seed, true, true, 2, 30);
        ManagedSquads.PlayAtDatabaseStrength(game); // Vorbedingung Tabellenplatz (Managerteil der Spielberechnung, 0x98F8)
        // Kaderplatz +0x19 gewürfelt (A185, A186): Mit Datenbankstärke stand Verein 2 bei Seed 3/11 in keiner Saison mehr
        // unter den ersten fünf (60 Seeds, eine Saison: 48 statt 50 von 60, Mittel Platz 4,28 statt 4,18 – Streuung, keine
        // Schwächung). Vorbedingung deshalb wie in den Einzelfällen über Spielerwerte 99 für Manager 0.
        ManagedSquads.PlayAtTopStrength(game, 0);
        var expectedBudget = NationalCoach.FirstBudget;
        var coached = 0;
        for (var change = 0; change <= 4; change++)
        {
            var bookingsBefore = game.National.NationalBookings.Count;
            var nationalTurns = 0;
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                foreach (var m in game.Managers)
                    m.SetMoney(Math.Max(m.Money, 10_000_000)); // keine Entlassung
                if (game.National.NationalTurn)
                {
                    nationalTurns++;
                    Assert.Equal(game.National.NationalCoach!.Manager, game.CurrentManager);
                    Assert.True(SeasonCalendar.Events(game.CurrentDay).HasFlag(DayEvents.WorldCup));
                    if (active && game.National.NationalCoach.Squad.Count == 0)
                    {
                        var money = game.Managers.Select(m => m.Money).ToList();
                        game.National.AutoNominate();
                        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(53, home: false));
                        Assert.Equal(money, game.Managers.Select(m => m.Money));
                    }
                }
                if (active)
                    GameModeTests.ActiveSecondManager(game);
                game.Continue();
                if (game.CurrentDay == SeasonCalendar.ClubSeasonEnd + 1 && game.Seasons.Phase == SeasonPhase.ClubSeasonOver
                    && game.National.NationalBookings.Count == bookingsBefore + 1)
                {
                    // Ernennung am 13. April mit dem Etat aus der Vorsaison
                    Assert.Equal(new NationalBooking(game.Season, NationalBookingKind.Budget, expectedBudget), game.National.NationalBookings[^1]);
                }
            }
            Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
            var expectedCoach = ExpectedCoachAtSeasonEnd(game);
            Assert.Equal(expectedCoach, game.National.NationalCoach?.Manager);
            if (expectedCoach is not null)
            {
                coached++;
                Assert.True(nationalTurns > 0, "Bundestrainer ohne eigenen Zug");
            }
            else
                Assert.Equal(0, nationalTurns);
            Assert.Equal(game.National.NationalAccount, game.National.NationalBookings.Sum(b => b.Amount));
            expectedBudget = NationalCoach.BudgetFor(game.Cups.WorldCup!.Ranking.ToList().IndexOf(NationalTeams.Germany) + 1);
            if (change < 4)
            {
                game.Seasons.StartNextSeason();
                Assert.Null(game.National.NationalCoach);
                Assert.False(game.National.NationalTurn);
            }
        }
        Assert.Equal(5, game.Seasons.History.Count);
        Assert.True(coached > 0, "Probe ohne Bundestrainer – Vorbedingung verfehlt");
        if (active)
            Assert.Contains(game.National.NationalBookings, b => b.Kind == NationalBookingKind.Friendly);
        else
            Assert.DoesNotContain(game.National.NationalBookings, b => b.Kind == NationalBookingKind.Friendly);
    }

    /// <summary>Wie <see cref="ExpectedCoach"/>, aber aus der Abschlusstabelle der gerade beendeten Saison.</summary>
    private static int? ExpectedCoachAtSeasonEnd(GameState game)
    {
        foreach (var club in game.Seasons.History[^1].FinalTables[League.Bundesliga].Take(5))
            for (var i = 0; i < game.Managers.Count; i++)
                if (!game.Managers[i].Dismissed && game.Managers[i].ClubIndex == club)
                    return i;
        return null;
    }

    // ---- Spielstand ------------------------------------------------------------------------------------------

    [Fact]
    public void SaveLoad_DuringNationalTurn_KeepsTurnAndCoach()
    {
        var game = GameModeTests.Create(3, true, true, 8, 2);
        // Vorbedingung Tabellenplatz; Verletzungen (0x38B8F) schwächen den Kader; Penaltyschießen: nur Verein 2
        // (Manager 1) stark, sonst kann Verein 8 vor ihm landen.
        ManagedSquads.PlayAtTopStrength(game, 1);
        PlayToClubSeasonEnd(game);
        game.Continue();
        game.Continue();
        Assert.True(game.National.NationalTurn);
        var bytes = SaveGame.Save(game);
        var loaded = SaveGame.Load(bytes).Game!;
        Assert.True(loaded.National.NationalTurn);
        Assert.True(loaded.National.NationalCoachMenu);
        Assert.Equal(1, loaded.CurrentManager);
        Assert.Equal(game.National.NationalBookings, loaded.National.NationalBookings);
        Assert.Equal(bytes, SaveGame.Save(loaded));

        // Beide spielen denselben Tag gleich weiter.
        game.Continue();
        loaded.Continue();
        Assert.True(loaded.National.NationalTurn); // nächster WM-Tag: wieder gleich der Bundestrainer
        Assert.Equal(game.CurrentDay, loaded.CurrentDay);
        Assert.Equal(SaveGame.Save(game), SaveGame.Save(loaded));
    }
}
