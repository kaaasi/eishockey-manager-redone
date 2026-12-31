using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Verletzung im Spiel mit Live-Anzeige: Das Original öffnet die Aufstellung (0x5434C) und zählt danach die Feldspieler neu
/// (0x38A36, Datei 0x543D8), noch vor den Torchancen derselben Minute.
/// </summary>
public sealed class InjuryLiveDisplayTests
{
    /// <summary>
    /// [ORIGINAL] Datei 0x5416D: mit Live-Anzeige (DGROUP 0x5A56 ≠ 0) fehlt der Verletzte schon in dieser Minute, ohne sie bleibt die
    /// Zählung vom Anfang der Minute stehen (Datei 0x54197–0x5419D). Vorher zählte das Remake nie neu.
    /// </summary>
    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 5)]
    public void Verletzung_ZaehltFeldspielerNurMitLiveAnzeigeNeu(bool liveDisplay, int skaters)
    {
        var injuries = 0;
        for (var seed = 0; seed < 5000 && injuries == 0; seed++)
        {
            var team = new LiveTeam
            {
                Squad = Squad(), Managed = true, InjuryManager = 0, ManagerValue = 25, TurnManager = new TurnManagerRegister(_ => 25, liveDisplay),
            };
            var report = new MatchReport();
            OriginalMinutes.Injuries(team, new LiveTeam(), 5, report, OriginalRandom.FromSeed(seed));
            if (report.Events.Count == 0 || report.Events[0].Player!.Role == PlayerRole.Goalkeeper)
                continue;
            injuries++;
            Assert.Equal(skaters, team.Box.Skaters);
        }
        Assert.Equal(1, injuries);
    }

    /// <summary>
    /// [ORIGINAL] Verlauf FILE84 TAG02 mit den Startuhren 12:00:00, 16:37:00 und 18:26:00 (srand 2 s später), je eine Verletzung bei
    /// Live-Anzeige: Ergebnisse, Kurse und Strafbankfelder aller Ligavereine wie im gesicherten Stand. Vorher liefen die Züge nach der
    /// Verletzung auseinander (12:00:00 und 16:37:00), und Vereinssatz 0 behielt um 12:00:00 seine Strafe (4/0D statt 5/0, Datei
    /// 0x377F7–0x37831). Ausgenommen sind die Felder 0x32/0x33 des Vereins mit dem Verletzten: Das Original setzt ihn am Tagesende
    /// über den stehengebliebenen Strafbankeintrag wieder ein, das Remake nicht.
    /// </summary>
    [GameDataTheory]
    [InlineData("120000", 12, 0, 8)]
    [InlineData("163700", 16, 37, 8)]
    [InlineData("182600", 18, 26, 14)]
    public void Tag_MitVerletzung_WieImOriginal(string run, int hour, int minute, int injuredClub)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = Read($"verlauf/file84/strafbank/{run}/tag.HOK");
        var exported = OriginalSaveGame.Read(OriginalExport.Export(PlayDay(new DateTime(1993, 9, 10, hour, minute, 2)), raw));
        foreach (var block in new[] { "A0CB", "D0F4", "A891", "A895" })
            Assert.Equal(Convert.ToHexString(original.Block(block)), Convert.ToHexString(exported.Block(block)));
        for (var club = 0; club < 36; club++)
            if (club != injuredClub)
                Assert.Equal((club, BoxFields(original, club)), (club, BoxFields(exported, club)));
    }

    private static string BoxFields(OriginalSaveGame save, int club) =>
        Convert.ToHexString(save.Block("far:9657").AsSpan(club * 0x3D + 0x32, 2));

    private static GameState PlayDay(DateTime clock)
    {
        using var stockDay = FinanceModule.StockDayPerManager();
        using var listRounds = TransferMarket.OriginalListRounds();
        var game = GameState.ImportOriginal(Read("verlauf/file84/TAG02.HOK"), ClubDatabase.Parse(OriginalExportTests.RawDatabase()),
            OriginalClock.Seed(clock), originalValue: true);
        var date = game.DateText;
        for (var steps = 0; game.DateText == date; steps++)
        {
            Assert.True(steps < 4, $"Tag nach {steps} „Tag weiter“ nicht beendet");
            game.Continue();
        }
        return game;
    }

    private static OriginalSaveGame Read(string file) => OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));

    /// <summary>Torhüter, zwei Verteidiger und drei Stürmer in Reihe 1, zwei Stürmer in Reihe 2.</summary>
    private static LiveSquad Squad()
    {
        var squad = new LiveSquad();
        (PlayerRole Role, int Position)[] slots =
        [
            (PlayerRole.Goalkeeper, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1), (PlayerRole.Forward, 0x81),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x82), (PlayerRole.Forward, 0x82),
        ];
        foreach (var (role, position) in slots)
        {
            var number = squad.Players.Count + 1;
            squad.Players.Add(new LivePlayer
            {
                Player = new Player { Name = $"P{number}", Role = role }.With(number: number, condition: 60, technique: 50, form: 50, energy: 100),
                Position = position, Dressed = true, Energy = 90,
            });
        }
        return squad;
    }
}
