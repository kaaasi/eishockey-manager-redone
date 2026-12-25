using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Datum der Nachricht im Posteingang. [ORIGINAL] 0x4B2F6 datiert jede Nachricht um <c>random(0, 3)</c> Tage zurück (Datei 0x4B33E)
/// und zeigt dieses Datum über dem Text (Datei 0x4B393–0x4B427); der Posteingang zeichnet es mit Farbe 32 über der Nachricht.
/// </summary>
public class PosteingangDatumTests
{
    private const byte DateColor = 32;

    /// <summary>Pixel der Datumszeile der ersten Nachricht (Farbe 32, Zeile ab y = 44).</summary>
    private static HashSet<int> DateInk(Surface s)
    {
        var ink = new HashSet<int>();
        for (var y = 38; y < 51; y++)
            for (var x = 12; x < 240; x++)
                if (s.Pixels[y * Surface.Width + x] == DateColor)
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

    private static HashSet<int> Expected(ScreenDriver d, int day, int season)
    {
        var s = new Surface { Palette = d.Host.Assets.Palette };
        s.Text(d.Host.Assets.Mini, 18, 44, SeasonCalendar.Format(day, season), DateColor);
        return DateInk(s);
    }

    /// <summary>Wurf 3 am 10. September 1993: der Posteingang zeigt den 7. September, nicht den heutigen Tag.</summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(3)]
    public void Posteingang_ZeigtZurueckdatiertesDatum(int back)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Game;
        var me = game.ActiveManager;
        game.Finance(me).WritableInbox.Clear();
        var day = game.Day;
        game.OriginalRandom.Restore(game.OriginalRandom.Capture() with { Rand = StateFor(back) });
        var message = game.Finances.Notify(me, "Ihre Talentsuche war ein Erfolg.", "Ein junger Spieler stößt zu Ihrem Kader.")!;
        Assert.Equal((day, back, day - back), (message.Day, message.DateBack, message.DateDay));

        var s = new Surface();
        new InboxScreen(d.Host, new Screens.MainMenuScreen(d.Host)).Draw(s, d.Host.View);

        Assert.Equal(Expected(d, day - back, game.Season), DateInk(s));
        if (back != 0)
            Assert.NotEqual(Expected(d, day, game.Season), DateInk(s));
    }

    /// <summary>
    /// Meldung der Vorsaison nach dem Saisonwechsel: das Jahr gehört zur Saison der Nachricht, nicht zur laufenden. [ORIGINAL] Das Datum
    /// steht fest im Text (Verlauf FILE84 TAG01, 10.09.1994: „13. April 1994“).
    /// </summary>
    [GameDataFact]
    public void Posteingang_MeldungDerVorsaison_ZeigtIhrJahr()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Game;
        var inbox = game.Finance(game.ActiveManager).WritableInbox;
        inbox.Clear();
        var season = game.Season - 1;
        inbox.Add(new Message { Kind = MessageKind.Info, Day = 216, DateBack = 1, Season = season, Lines = ["Der Stadion-Ausbau (Kino)", "ist abgeschlossen."] });

        var s = new Surface();
        new InboxScreen(d.Host, new Screens.MainMenuScreen(d.Host)).Draw(s, d.Host.View);

        Assert.Equal(Expected(d, 215, season), DateInk(s));
        Assert.NotEqual(Expected(d, 215, game.Season), DateInk(s));
    }
}
