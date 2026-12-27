using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;
using static EishockeyManager.Tests.Support.ScreenDriverClicks;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Hinweis vor dem Verfall offener Werbeoptionen: Das Original löscht sie beim Verlassen des Hauptmenüs still (em.exe Datei 0x45996–0x45A4F),
/// das Remake nennt vorher Fläche und Partner und lässt zurückgehen.
/// </summary>
public class OptionsverfallHinweisTests
{
    private static (ScreenDriver D, GameState Game) Start(int managers = 1)
    {
        var d = FlowTests.CreateDriver();
        var setup = new GameSetup();
        int[] clubs = [2, 14];
        for (var i = 0; i < managers; i++)
            setup.Managers.Add(new ManagerSetup { Name = $"M{i}", Head = i, ClubIndex = clubs[i] });
        var game = NewGame.Create(d.Host.Assets.Database, setup, 5);
        d.Host.Start(game);
        d.Host.Show(new MainMenuScreen(d.Host));
        d.Frame();
        return (d, game);
    }

    private static SponsorContract Expired(GameState game, Manager manager, AdSlotKind kind, int sponsor, params int[] boards)
    {
        var contract = new SponsorContract { Kind = kind, Sponsor = sponsor, Boards = boards, MonthlyAmount = 7_000, OptionMonths = 12 };
        game.Finances.Ads(manager).WritableContracts.Add(contract);
        return contract;
    }

    private static MainMenuScreen Menu(ScreenDriver d) => Assert.IsType<MainMenuScreen>(d.Host.Current);

    /// <summary>„Zurück“ ändert nichts; nach der Verhandlung im Werbebildschirm geht es ohne Hinweis weiter, und der Vertrag bleibt.</summary>
    [GameDataFact]
    public void Zurueck_AendertNichts_VerhandelterVertragBleibt()
    {
        var (d, game) = Start(managers: 2);
        var me = game.ActiveManager;
        var tv = Expired(game, me, AdSlotKind.Fernsehen, 1);
        var before = SaveGame.Save(game);

        Click(d, MainMenuScreen.ContinueLogo);
        var question = Menu(d).LapseQuestion!;
        Assert.Equal("M0", question.Title);
        Assert.Equal(["Diese Option verfällt jetzt:", "Fernsehen: 4 SAT", "Trotzdem weiter ?"], question.Lines);
        d.Click(20, 100); // neben den Knöpfen: Die Frage bleibt, und keine Kachel öffnet sich
        Assert.Same(question, Menu(d).LapseQuestion);
        Assert.Equal(-1, Menu(d).SelectedBigTile);

        Click(d, OptionLapseQuestion.BackButton);
        Assert.Null(Menu(d).LapseQuestion);
        Assert.Same(me, game.ActiveManager);
        Assert.Equal(before, SaveGame.Save(game));

        d.OpenTile("Werbung");
        Click(d, AdvertisingScreen.TvPanel);
        Click(d, AdvertisingScreen.YesButton);
        d.RightClick(170, 110);
        d.RightClick(170, 110);
        Click(d, MainMenuScreen.ContinueLogo);
        Assert.Null(Menu(d).LapseQuestion);
        Assert.NotSame(me, game.ActiveManager);
        Assert.Equal(12, tv.MonthsLeft);
        Assert.Equal([tv], game.Finances.Ads(me).Contracts);
    }

    /// <summary>Hot-Seat: Jeder Manager bekommt eine Frage zu seinen Verträgen, auch bei mehreren; „Weiter“ lässt sie verfallen.</summary>
    [GameDataFact]
    public void MehrereManager_JederSeineEineFrage()
    {
        var (d, game) = Start(managers: 2);
        var (first, second) = (game.Managers[0], game.Managers[1]);
        Expired(game, first, AdSlotKind.Bande, 3, 1);
        Expired(game, first, AdSlotKind.Bande, 6, 5, 2);
        Expired(game, first, AdSlotKind.Trikot, 0);
        var other = Expired(game, second, AdSlotKind.Eisflaeche2, 8);

        Click(d, MainMenuScreen.ContinueLogo);
        Assert.Equal(["Diese Optionen verfallen jetzt:", "Bande 2: PC Games", "Banden 3, 6: Herrenhäuser", "Trikot: JWE Service GmbH", "Trotzdem weiter ?"],
            Menu(d).LapseQuestion!.Lines);
        Click(d, OptionLapseQuestion.ContinueButton);
        Assert.Null(Menu(d).LapseQuestion);
        Assert.Same(second, game.ActiveManager);
        Assert.Empty(game.Finances.Ads(first).Contracts);
        Assert.Equal([other], game.Finances.Ads(second).Contracts);

        Click(d, MainMenuScreen.ContinueLogo);
        Assert.Equal(("M1", "Eistafel 2: Software 2000"), (Menu(d).LapseQuestion!.Title, Menu(d).LapseQuestion!.Lines[1]));
        Click(d, OptionLapseQuestion.ContinueButton);
        Assert.IsNotType<MainMenuScreen>(d.Host.Current); // der Tag läuft
        Assert.Empty(game.Finances.Ads(second).Contracts);
    }

    /// <summary>Escape und rechte Maustaste sind „Zurück“; ohne abgelaufenen Vertrag kommt keine Frage.</summary>
    [GameDataFact]
    public void OhneOffeneOption_KeineFrage_EscapeUndRechtsklickSindZurueck()
    {
        var (d, game) = Start(managers: 2);
        var contract = Expired(game, game.ActiveManager, AdSlotKind.Trikot, 0);
        Click(d, MainMenuScreen.ContinueLogo);
        d.Press(Key.Escape);
        Assert.Null(Menu(d).LapseQuestion);
        Click(d, MainMenuScreen.ContinueLogo);
        d.RightClick(150, 140);
        Assert.Null(Menu(d).LapseQuestion);
        Assert.Equal([contract], game.Finances.Ads(game.ActiveManager).Contracts);
        contract.MonthsLeft = 1;
        Click(d, MainMenuScreen.ContinueLogo);
        Assert.Null(Menu(d).LapseQuestion);
        Assert.Equal(1, game.CurrentManager);
    }

    /// <summary>
    /// Ein Vertrag: Fenster des Originals (75 | 107), 168 × 76. Bei elf Flächen wächst es nach oben und bleibt im Bild; jede Zeile passt zwischen die
    /// Rahmenseiten.
    /// </summary>
    [GameDataFact]
    public void Fenster_WaechstNachOben_JedeZeilePasst()
    {
        var (d, game) = Start();
        var me = game.ActiveManager;
        Expired(game, me, AdSlotKind.Trikot, 0);
        Assert.Equal(OriginalDialog.Window, Question(game).Window);
        for (var board = 0; board < Sponsoring.BoardCount; board++)
            Expired(game, me, AdSlotKind.Bande, board, board);
        Expired(game, me, AdSlotKind.Fernsehen, 3);
        Expired(game, me, AdSlotKind.Eisflaeche, 0);
        Expired(game, me, AdSlotKind.Eisflaeche2, 9);
        var all = Question(game);
        Assert.Equal(13, all.Lines.Count);
        Assert.InRange(all.Window.Y, 0, 20);
        Assert.Equal(OriginalDialog.Window.Bottom, all.Window.Bottom);
        Assert.Equal(0, all.Window.H % 19); // ganze Rahmenteile
        for (var sponsor = 0; sponsor < Sponsor.Companies.Count; sponsor++)
        {
            game.Finances.Ads(me).WritableContracts.Clear();
            Expired(game, me, AdSlotKind.Bande, sponsor, 0, 2, 4);
            Assert.All(Question(game).Lines, l => Assert.InRange(d.Host.Assets.Mini.Measure(l), 1, 156));
        }

        static OptionLapseQuestion Question(GameState game) => new("M0", game.Finances.OptionsLapsingThisTurn());
    }
}
