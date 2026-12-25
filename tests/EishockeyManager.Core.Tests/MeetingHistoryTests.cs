using System.Text.Json.Nodes;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// bisherige Begegnungen der Infoleiste nach em.exe 0x4F5A8 (Eintrag) und 0x43E21 (Anzeige).
/// Vorher las das Remake nur die Ligaergebnisse der laufenden Saison, chronologisch, und mischte Heim- und Auswärtsspiele.
/// </summary>
public class MeetingHistoryTests
{
    private static int[] Table() => Enumerable.Repeat(MeetingHistory.Empty, MeetingHistory.TableSize).ToArray();

    [Fact]
    public void Entries_ShowAwayGamesFirst_NewestFirst_TwoPerSide()
    {
        // Reihenfolge der Spiele: H 4:0, A 5:0, H 8:4, A 2:1, A 5:0 → Bild folge06_00459 zeigt „A 5:0,A 5:0,H 4:0,H 8:4“
        // genau in dieser Form (Auswärts zuerst, je Seite zwei).
        var t = Table();
        MeetingHistory.Record(t, 7, home: true, 8, 4);
        MeetingHistory.Record(t, 7, home: false, 5, 0);
        MeetingHistory.Record(t, 7, home: true, 4, 0);
        MeetingHistory.Record(t, 7, home: false, 2, 1);
        MeetingHistory.Record(t, 7, home: false, 5, 0);

        Assert.Equal(["A 5:0", "A 2:1", "H 4:0", "H 8:4"], MeetingHistory.Entries(t, 7));
        Assert.Empty(MeetingHistory.Entries(t, 8));
    }

    [Fact]
    public void Record_FullSide_ShiftsAndKeepsNewestFive()
    {
        var t = Table();
        for (var g = 1; g <= 7; g++)
            MeetingHistory.Record(t, 3, home: true, g, 0);

        // Plätze 0–4 = Spiele 3–7; angezeigt die beiden neuesten.
        Assert.Equal(["H 7:0", "H 6:0"], MeetingHistory.Entries(t, 3));
        Assert.Equal(3, t[3 * 10 + 0 * 2 + 0] & 0xF);
        Assert.All(Enumerable.Range(0, 5), slot => Assert.Equal(MeetingHistory.Empty, t[3 * 10 + slot * 2 + 1]));
    }

    [Fact]
    public void Record_NationalTeams_UseOneListOfTen_WithoutHomeAwayPrefix()
    {
        var t = Table();
        var nation = MeetingHistory.FirstNation + 2;
        for (var g = 1; g <= 11; g++)
            MeetingHistory.Record(t, nation, home: g % 2 == 0, g % 16, 1);

        // Zehn Plätze am Stück (Seite 0, dann Seite 1); das elfte Spiel schiebt das erste hinaus.
        Assert.Equal(2, t[nation * 10] & 0xF);
        Assert.Equal(11, t[nation * 10 + 4 * 2 + 1] & 0xF);
        Assert.Equal(["11:1", "10:1", "6:1", "5:1"], MeetingHistory.Entries(t, nation));
    }

    [Fact]
    public void Record_StoresFourBitsPerNumber_LikeTheOriginal()
    {
        var t = Table();
        MeetingHistory.Record(t, 1, home: true, 16, 2); // 16 + 2 · 16 = 0x30 → „0:3“
        Assert.Equal(["H 0:3"], MeetingHistory.Entries(t, 1));
    }

    [Fact]
    public void RecordMeeting_WritesBothManagedClubs_FromTheirOwnView()
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Eins", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "Zwei", Head = 1, ClubIndex = 5 });
        var game = NewGame.Create(TestGames.CreateDatabase(), setup, 3);

        game.Cups.RecordMeeting(2, 5, 3, 1);
        game.Cups.RecordMeeting(9, 10, 3, 1); // ohne Manager: nichts

        Assert.Equal(["H 3:1"], MeetingHistory.Entries(game.Cups.MeetingTable(0), 5));
        Assert.Equal(["A 1:3"], MeetingHistory.Entries(game.Cups.MeetingTable(1), 2));
        Assert.All(game.Managers, m => Assert.Empty(MeetingHistory.Entries(game.Cups.MeetingTable(m), 9)));
        Assert.All(game.Managers, m => Assert.Empty(MeetingHistory.Entries(game.Cups.MeetingTable(m), 10)));
    }

    /// <summary>
    /// Regressionstest: Die Begegnungen gelten über alle Saisons (Original-Tabelle wird nie geleert; folge06_00459 zeigt am
    /// 41. Spieltag vier Begegnungen). Vorher: <c>GameState.Meetings</c> las nur <c>Results</c>, das zum Saisonstart geleert
    /// wird. Mehrsaisonprobe über vier Saisonwechsel; Speichern/Laden trägt die Tabelle weiter.
    /// </summary>
    [Fact]
    public void Meetings_SurviveFourSeasonChanges_AndSaveGame()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var counts = new List<int>();
        for (var change = 0; change < 4; change++)
        {
            PlayToSeasonEnd(game);
            counts.Add(ClubEntries(game, manager));
            game.Seasons.StartNextSeason();
            Assert.Equal(counts[^1], ClubEntries(game, manager));
        }

        Assert.True(counts[0] > 0);
        Assert.True(counts[1] > counts[0], string.Join(",", counts)); // 2. Saison kommt dazu, nichts wird gelöscht
        Assert.All(Enumerable.Range(0, MeetingHistory.Opponents), o => Assert.InRange(MeetingHistory.Entries(game.Cups.MeetingTable(manager), o).Count, 0, 4));
        Assert.Empty(MeetingHistory.Entries(game.Cups.MeetingTable(manager), manager.ClubIndex));

        var loaded = SaveGame.Load(SaveGame.Save(game));
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(game.Cups.MeetingTable(manager), loaded.Game!.Cups.MeetingTable(loaded.Game.ActiveManager));
    }

    /// <summary>
    /// Begegnungstabelle (Infoleiste) und Kopf-an-Kopf-Liste (Gegner-Fenster)
    /// sind im Original dieselbe Tabelle DGROUP 0xAB7B mit einem Schreiber 0x4F5A8. Ligaspiele und
    /// Länderspiele landen deshalb im selben Speicher und sind in beiden Ansichten sichtbar.
    /// </summary>
    [Fact]
    public void MeetingTable_And_HeadToHead_AreOneTable()
    {
        var game = TestGames.Create();
        var own = game.Managers[0].ClubIndex;
        var other = own == 3 ? 4 : 3;

        game.Cups.RecordMeeting(own, other, 3, 1);
        game.National.EnterNationalResult(NationalTeams.Germany, NationalTeams.Germany + 1, 2, 0, NationalMatchKind.Friendly);

        Assert.Equal(game.Cups.MeetingTable(0).Skip(other * 10).Take(10), game.National.HeadToHead(0, other));
        Assert.Equal(0x13, game.National.HeadToHead(0, other)[0]);
        Assert.Equal(["H 3:1"], game.Cups.MeetingEntries(other));
        Assert.Equal(0x02, game.Cups.MeetingTable(0)[(NationalTeams.Germany + 1) * 10]);
    }

    /// <summary>
    /// Der Ligaspieltag schreibt die Begegnung (em.exe 0x50283 → 0x4F5A8) – in Infoleiste und Gegner-Fenster
    /// dieselbe. Über den echten Spieltag, nicht über <see cref="CompetitionModule.RecordMeeting"/> direkt.
    /// </summary>
    [Fact]
    public void LeagueMatchDay_WritesMeeting_SeenByInfoBarAndOpponentWindow()
    {
        var game = TestGames.Create();
        var manager = game.ActiveManager;
        var played = game.Cups.PlayedMatchDays;
        TestSeason.PlayMatchDay(game);

        var result = game.Cups.Results.Single(r => r.MatchDay > played && r.Involves(manager.ClubIndex));
        var home = result.Home == manager.ClubIndex;
        var opponent = home ? result.Away : result.Home;
        var (own, against) = home ? (result.HomeGoals, result.AwayGoals) : (result.AwayGoals, result.HomeGoals);
        Assert.Equal([$"{(home ? "H" : "A")} {own}:{against}"], game.Cups.MeetingEntries(opponent));
        Assert.Contains(own + (against << 4), game.National.HeadToHead(0, opponent));
    }

    /// <summary>Belegte Plätze gegen Vereine (ohne Länder, die über <see cref="NationalModule.EnterNationalResult"/> kommen).</summary>
    private static int ClubEntries(GameState game, Manager manager) =>
        game.Cups.MeetingTable(manager).Take(MeetingHistory.FirstNation * MeetingHistory.Slots * 2).Count(v => v != MeetingHistory.Empty);

    private static void PlayToSeasonEnd(GameState game)
    {
        for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
        {
            Assert.True(guard < 1000, "Saisonende nicht erreicht");
            foreach (var m in game.Managers)
                m.SetMoney(10_000_000); // keine Entlassung im passiven Testlauf
            game.Continue();
        }
    }
}
