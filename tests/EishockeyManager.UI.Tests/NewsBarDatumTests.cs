using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.ManagerArea;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Datum der Nachricht in der Nachrichtenleiste. [ORIGINAL] 0x4B2F6 datiert jede Nachricht um <c>random(0, 3)</c> Tage zurück
/// (Datei 0x4B33E, 0x4B345–0x4B393) und setzt dieses Datum an den Anfang des Texts (Datei 0x4B393–0x4B427).
/// </summary>
public class NewsBarDatumTests
{
    private static HashSet<int> DateInk(Surface s)
    {
        var ink = new HashSet<int>();
        for (var y = 203; y < 214; y++)
            for (var x = 90; x < 230; x++)
                if (s.Pixels[y * Surface.Width + x] == 0)
                    ink.Add(y * Surface.Width + x);
        return ink;
    }

    /// <summary>Erster rand-Zustand ab 1, dessen nächster Wurf random(0, 3) = <paramref name="back"/> ist.</summary>
    private static uint StateFor(int back)
    {
        for (var state = 1u; state < 10_000; state++)
            if (TransferRules.Random16(OriginalRandom.FromState(state), 0, 3) == back)
                return state;
        throw new InvalidOperationException("kein Zustand gefunden");
    }

    /// <summary>
    /// Regressionstest: Zieht die Nachricht am 10. September 1993 den Wurf 3, zeigt die Leiste „7. Sept. 1993“ – genau die
    /// Pixel des Datums 7. September. Vorher rot: das Remake zog den Wurf, zeigte aber den heutigen Tag („10. Sept. 1993“).
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(3)]
    public void Message_ShowsDateRolledBack(int back)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        game.Finance(me).WritableInbox.Clear();
        var day = game.Day;
        game.OriginalRandom.Restore(game.OriginalRandom.Capture() with { Rand = StateFor(back) });
        var message = game.Finances.Notify(me, "Ihre Talentsuche war ein Erfolg.", "Ein junger Spieler stößt zu Ihrem Kader.")!;
        Assert.Equal((day, back, day - back), (message.Day, message.DateBack, message.DateDay));

        var s = new Surface { Palette = d.Host.Assets.Palette };
        NewsBar.Draw(s, d.Host.Assets, game);
        var expected = new Surface { Palette = d.Host.Assets.Palette };
        Array.Fill(expected.Pixels, (byte)1);
        expected.TextCentered(d.Host.Assets.Mini, 159, 207, SeasonCalendar.FormatShort(day - back, game.Season), 0);
        Assert.Equal(DateInk(expected), DateInk(s));
        Assert.Equal(back == 3 ? "7. Sept. 1993" : "10. Sept. 1993", SeasonCalendar.FormatShort(message.DateDay, message.Season));
    }

    /// <summary>Rundreise: das Datum der Nachricht steht im Spielstand.</summary>
    [GameDataFact]
    public void DateBack_SurvivesSaveGame()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var me = game.ActiveManager;
        game.OriginalRandom.Restore(game.OriginalRandom.Capture() with { Rand = StateFor(2) });
        game.Finances.Notify(me, "Probe");
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        Assert.Equal(game.Finances.Inbox(me).Select(m => (m.Day, m.DateBack)), loaded.Finances.Inbox(loaded.ActiveManager).Select(m => (m.Day, m.DateBack)));
        Assert.Contains(loaded.Finances.Inbox(loaded.ActiveManager), m => m.DateBack == 2);
    }
}
