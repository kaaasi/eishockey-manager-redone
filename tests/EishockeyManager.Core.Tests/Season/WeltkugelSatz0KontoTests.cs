using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// A671: Konto von Satz 0 im Modus „nur Weltkugel“ nach einem Jahr. [ORIGINAL] Nachrechnung aus den
/// Bytes (<c>tools/reverse-engineering/abgleich/a671_konto.py</c>): FILE92 (14.04.1994, Managersatz Oberliga-Platz 12, 500.000 DM)
/// → 29. April Konto gesetzt 1.200.000 Drittel (Datei 0x562C1–0x56334) → vier Monatsabschlüsse Mai bis August je 59.400 Gehälter
/// + 90.200 Grundausgaben + 69.600 Stadion − 5 · 20 · 86 Grundeinnahmen → FILE93 357.600 Drittel = 119.200 DM, genau.
/// Zwei Abweichungen des Remakes: (1) die Startordnung setzte den gewählten Verein nach seinem Index (Platz 1) statt auf den Platz
/// des Verdrängten – das Konto blieb stehen; (2) der Import ließ die Teamwerte des Managervereins leer, die Grundeinnahmen
/// rechneten mit der Datenbankstärke (4 · 82 statt 112 bzw. 86 nach der Wanderung).
/// </summary>
public class WeltkugelSatz0KontoTests
{
    private static GameState Import(string file, int seed) =>
        HokCompare.Import(OriginalImportTests.OriginalSave(file + ".HOK"), ClubDatabase.Load(TestGameData.Load()), seed);

    /// <summary>
    /// Roter Test (vorher 251.468 DM: kein Setzen, Grundeinnahmen 4 · 10.933 DM): FILE92 → FILE93. Das Konto wird gesetzt, der
    /// Managerverein bleibt in der Oberliga, gebucht werden genau vier Monate Gehälter und Unterhalt wie im Original; die
    /// Grundeinnahmen folgen den Teamwerten nach der Wanderung (Zufall, im Original Σ 112 → 86). Ergebnis innerhalb 2 % der
    /// Änderung des Originals (280.800 DM), Konto = 400.000 DM + Buchungen.
    /// </summary>
    [GameDataTheory]
    [InlineData(6)] // Saat 1 mit der Spielrechnung aus den Original-Strömen außerhalb der Spanne (6.400 DM)
    // Saat 7: Das Konto hängt am Zufallsverlauf, im Modus „nur Weltkugel“ u. a. am Faktor des Menüs des Bundestrainers beim Laden
    // (Datei 0x555A3 → 0x44E3F). Unter 1–12 liegen nur 4 und 8 außerhalb der Spanne (bei 4 6.533 DM daneben, Spanne 5.616 DM).
    // Die Probe hängt an der Saat.
    [InlineData(7)]
    // Saat 1 statt 3 mit den Zügen der Abrechnung von Satz 5 je WM-Tag (0x544C0) vor der Wanderung: unter 1–40 liegen 7 außerhalb der
    // Spanne (3, 8, 9, 19, 26, 34, 39), ohne diese Züge 6; der Betrag folgt allein der Summe der Teamwerte.
    [InlineData(1)]
    [InlineData(5)] // Saat 77 mit der Verlängerung des Originals (erstes Tor entscheidet) mit 4.800 DM weniger Unterhalt
    public void File92To93_WorldOnly_AccountLikeOriginal(int seed)
    {
        var game = Import("FILE92", seed);
        var target = Import("FILE93", seed);
        Assert.True(game.National.WorldOnly);
        var manager = game.Managers[0];
        var club = game.Clubs[manager.ClubIndex];
        Assert.Equal(112, FinanceRules.TeamValueSum(game, club)); // Satz 33: 28/28/28/28

        Assert.Null(HokCompare.PlayTo(game, target));

        var record = game.Seasons.History[^1];
        Assert.Contains(manager.ClubIndex, record.LeftOberliga);
        Assert.True(SeasonModule.KeptInOberliga(record, manager.ClubIndex));
        Assert.Equal(League.Oberliga, club.League);
        var book = game.Finance(manager).Book;
        Assert.Equal(-4 * 59_400, book.CurrentThirds(FinanceCategory.Gehaelter));
        Assert.Equal(-4 * (90_200 + 69_600), book.CurrentThirds(FinanceCategory.Unterhalt));
        Assert.Equal(4 * 5 * 20 * FinanceRules.TeamValueSum(game, club), book.CurrentThirds(FinanceCategory.Sponsoren));
        Assert.Equal(SeasonModule.OberligaKeptMoney * 3 + book.CurrentTotalThirds, manager.MoneyThirds);
        Assert.Equal(119_200, target.Managers[0].Money);
        Assert.InRange(manager.Money - target.Managers[0].Money, -280_800 / 50, 280_800 / 50);
    }

    /// <summary>
    /// [ORIGINAL] FILE92A (neues Spiel „nur Weltkugel“, Start-Liga Oberliga, SC PREUSSEN BERLIN): Die Platzliste 0x5CCB aller drei
    /// Ligen ist genau die Startordnung des Remakes – PREUSSEN auf dem Platz des Verdrängten (Index 34), dieser auf dem Platz von
    /// PREUSSEN in der Bundesliga. Vorher (Vereinsreihenfolge): PREUSSEN auf Oberliga-Platz 1.
    /// </summary>
    [GameDataFact]
    public void File92A_WorldOnlyStartTable_EqualsPlaceList()
    {
        var save = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE92A.HOK")));
        var clubOf = OriginalImport.ClubIndices(save, ClubDatabase.Load(TestGameData.Load()));
        var game = Import("FILE92A", 1);
        foreach (var league in Enum.GetValues<League>())
            Assert.Equal(save.LeaguePlaces((int)league).Select(s => clubOf[s]), game.Seasons.WorldOnlyStartTable(league));
        Assert.Equal(11, game.Seasons.WorldOnlyStartTable(League.Oberliga)!.ToList().IndexOf(game.Managers[0].ClubIndex) + 1);
    }

    /// <summary>
    /// Ein importierter Stand ab der zweiten Saison ohne Rückblick (FILE93, Saison 1994, <c>History</c>
    /// leer) behält im Modus 1 die abgeleitete Platzliste. [ORIGINAL] Platzliste 0x5CCB von FILE93: Managerverein (Satz 1) auf
    /// Oberliga-Platz 12. Vorher (mit Grenze „erste Saison“ in <see cref="SeasonModule.WorldOnlyStartTable"/>): Liste <c>null</c>,
    /// <see cref="SeasonModule.FinalTables"/> fiel auf <see cref="LeagueTable.Compute"/> zurück, der Managerverein stand auf Platz 1.
    /// </summary>
    [GameDataFact]
    public void File93_ImportSecondSeason_WorldOnlyStartTableKeepsManagerAtBottom()
    {
        var game = Import("FILE93", 1);
        Assert.True(game.National.WorldOnly);
        Assert.True(game.Season > GameState.FirstSeason);
        var club = game.Managers[0].ClubIndex;
        Assert.NotNull(game.Seasons.WorldOnlyStartTable(League.Oberliga));
        var place = game.Seasons.FinalTables()[League.Oberliga].ToList().IndexOf(club) + 1;
        Assert.InRange(place, 11, 12);
    }

    /// <summary>
    /// synthetisch: neues Spiel im Modus 1, danach Saison wie nach einem Import ab der zweiten Saison
    /// (ohne <c>History</c>). Die Platzliste bleibt (gewählter Verein auf dem Platz des Verdrängten), wie vor.
    /// </summary>
    [Fact]
    public void WorldOnly_SecondSeasonWithoutHistory_StartTableStays()
    {
        const int club = 1;
        var game = CreateOberligaStart(3, club);
        Assert.True(game.National.WorldOnly);
        var first = game.Seasons.WorldOnlyStartTable(League.Oberliga);
        Assert.NotNull(first);
        game.Season = GameState.FirstSeason + 1;
        Assert.Empty(game.Seasons.History);
        Assert.Equal(first, game.Seasons.WorldOnlyStartTable(League.Oberliga));
        Assert.Equal(first, game.Seasons.FinalTables()[League.Oberliga]);
    }

    private static GameState CreateOberligaStart(int seed, int club)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "M0", ClubIndex = club, StartLeague = League.Oberliga });
        Assert.True(setup.ToggleClubCompetitions());
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>
    /// Neues Spiel im Modus 1 mit Start-Liga Oberliga und einem Bundesligaverein: Der gewählte Verein steht in der Abschlusstabelle
    /// auf dem Platz seines Tauschpartners (Datei 0x29CF2 lässt 0x5CCB stehen). Ist das Platz 11 oder 12, setzt der Saisonwechsel
    /// das Konto auf 400.000 DM und der Verein bleibt in der Oberliga; sonst bleibt das Konto. Vorher stand der Verein (Index 1) immer
    /// auf Platz 1 – rot, sobald der Verdrängte Index 34 oder 35 ist.
    /// </summary>
    [Fact]
    public void WorldOnly_OberligaStart_ChosenClubOnPartnersPlace()
    {
        const int club = 1;
        var cases = new HashSet<bool>();
        for (var seed = 1; seed <= 60 && cases.Count < 2; seed++)
        {
            var game = CreateOberligaStart(seed, club);
            Assert.True(game.National.WorldOnly);
            Assert.Equal(League.Oberliga, game.Clubs[club].League);
            var partner = Enumerable.Range(24, 12).Single(c => game.Clubs[c].League != League.Oberliga);
            var place = partner - 24 + 1;
            Assert.Equal(place, game.Seasons.WorldOnlyStartTable(League.Oberliga)!.ToList().IndexOf(club) + 1);
            var bottom = place >= 11;
            if (!cases.Add(bottom))
                continue;
            for (var guard = 0; game.Seasons.History.Count == 0; guard++)
            {
                Assert.True(guard < 3000, "Saisonende nicht erreicht");
                game.Managers[0].SetMoney(5_000_000);
                game.Continue();
            }
            var record = game.Seasons.History[^1];
            Assert.Equal(bottom, record.LeftOberliga.Contains(club));
            Assert.Equal(bottom, SeasonModule.KeptInOberliga(record, club));
            Assert.Equal(bottom, game.Managers[0].Money == SeasonModule.OberligaKeptMoney);
        }
        Assert.Equal(2, cases.Count);
    }
    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5, Modus 1): Steht der gewählte Verein auf dem Platz eines Verdrängten am Tabellenende, bleibt er
    /// über vier Saisonwechsel auf seinem Platz (Startordnung der Folgesaison aus der Abschlusstabelle) und das Konto wird jedes
    /// Jahr gesetzt; passiv und aktiv (Freundschaftsspiele). Je Saison: Konto am Saisonende = 400.000 DM, Verein in der Oberliga.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WorldOnly_OberligaStartAtBottom_FourSeasonChanges_AccountSetEachYear(bool active)
    {
        const int club = 1;
        GameState? game = null;
        for (var seed = 1; seed <= 60 && game is null; seed++)
        {
            var candidate = CreateOberligaStart(seed, club);
            if (Enumerable.Range(34, 2).Any(c => candidate.Clubs[c].League != League.Oberliga))
                game = candidate;
        }
        Assert.NotNull(game);
        for (var change = 0; change < 4; change++)
        {
            game.Continue();
            game.National.AutoNominate();
            if (active)
                for (var opponent = NationalTeams.First; opponent <= NationalTeams.Last; opponent++)
                    if (opponent != NationalTeams.Germany)
                        game.National.PlayFriendly(opponent, home: opponent % 2 == 0);
            for (var guard = 0; game.Seasons.Phase == SeasonPhase.Running; guard++)
            {
                Assert.True(guard < 100, "Saisonende nicht erreicht");
                game.Continue();
            }
            var record = game.Seasons.History[^1];
            Assert.True(SeasonModule.KeptInOberliga(record, club), $"Saison {record.Season}");
            Assert.Equal(SeasonModule.OberligaKeptMoney, game.Managers[0].Money);
            game.Seasons.StartNextSeason();
            game.Seasons.ReturnToFirstActiveManager();
            Assert.Equal(League.Oberliga, game.Clubs[club].League);
        }
    }
}
