using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Testing;
using static EishockeyManager.Tests.Support.ScreenDriverClicks;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Bandenwerbung vom Zeigen über den Klick bis zum Angebot (em.exe Datei 0x2B336–0x2C025): Zeigen auf eine Fläche zeigt ihren Vertrag, der
/// Klick gleich das letzte vorhandene Angebot (0x2B92E–0x2B995, 0x2BE3E), die rechte Taste führt zum Zeigen zurück.
/// </summary>
public class BandenwerbungKlickTests
{
    private const string NoOffer = "Es liegt momentan kein Angebot vor...";
    private const string NoContract = "Diese Werbefläche ist noch unbefleckt.";

    private static (ScreenDriver D, AdvertisingScreen Screen, Sponsoring Ads) Open()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        var game = d.Host.View.Game;
        var stadium = game.Finance(game.ActiveManager).Stadium;
        stadium.SetLevel(StadiumFeature.Ueberdachung, 2);
        stadium.SetLevel(StadiumFeature.Kuehlanlage, 0);
        var ads = game.Finances.Ads(game.ActiveManager);
        ads.WritableContracts.Clear();
        foreach (var offers in ads.Offers.Values)
            offers.Clear();
        d.OpenTile("Werbung");
        return (d, Assert.IsType<AdvertisingScreen>(d.Host.Current), ads);
    }

    private static void Offer(Sponsoring ads, AdSlotKind kind, int sponsor, int boards = 1) =>
        ads.Offers[kind][sponsor] = new SponsorOffer(kind, sponsor, 12, boards, 1_000 + sponsor);

    private static void Point(ScreenDriver d, Rect r) => d.Move(r.X + r.W / 2, r.Y + r.H / 2);

    private static bool Shows(AdvertisingScreen screen, string text) => screen.PanelTexts().Any(t => t.Text == text);

    private static Rect Area(AdSlotKind kind) => kind switch
    {
        AdSlotKind.Bande => AdvertisingScreen.BoardRect(3),
        AdSlotKind.Trikot => AdvertisingScreen.JerseyPanel,
        AdSlotKind.Eisflaeche => AdvertisingScreen.IceBoardRect(0),
        _ => AdvertisingScreen.TvPanel,
    };

    /// <summary>Kein, ein und mehrere Angebote auf jeder Art von Fläche; das Logo steht sofort da, ohne zu rollen.</summary>
    [GameDataTheory]
    [InlineData(AdSlotKind.Bande, new int[0], 0)]
    [InlineData(AdSlotKind.Bande, new[] { 0 }, 0)]
    [InlineData(AdSlotKind.Bande, new[] { 4 }, 4)]
    [InlineData(AdSlotKind.Bande, new[] { 1, 6, 3 }, 6)]
    [InlineData(AdSlotKind.Bande, new[] { 2, 9 }, 9)]
    [InlineData(AdSlotKind.Trikot, new[] { 2, 7 }, 7)]
    [InlineData(AdSlotKind.Eisflaeche, new[] { 1, 5 }, 5)]
    [InlineData(AdSlotKind.Fernsehen, new int[0], 0)]
    [InlineData(AdSlotKind.Fernsehen, new[] { 1, 3 }, 3)]
    [InlineData(AdSlotKind.Fernsehen, new[] { 4 }, 4)]
    public void Klick_ZeigtLetztesVorhandenesAngebot(AdSlotKind kind, int[] partners, int expected)
    {
        var (d, screen, ads) = Open();
        foreach (var p in partners)
            Offer(ads, kind, p);
        var r = Area(kind);
        d.Click(r.X + r.W / 2, r.Y + r.H / 2);

        Assert.Equal(expected, screen.Cursor);
        Assert.False(screen.IsRolling);
        Assert.True(Shows(screen, Sponsor.For(kind)[expected].Name));
        Assert.Equal(partners.Length == 0, Shows(screen, NoOffer));
        Assert.Equal(partners.Length > 0, screen.CurrentOffer() is not null);
        var logos = d.Host.Assets.Image(AdvertisingScreen.Logos);
        var column = kind == AdSlotKind.Fernsehen ? 35 : 0;
        for (var y = 0; y < 25; y++)
            for (var x = 0; x < 35; x++)
                Assert.Equal(logos.Pixels[(25 * expected + y) * logos.Width + column + x], d.Surface.Pixels[(179 + y) * 320 + 100 + x]);
        Assert.Equal(7, BoxBorder(d)); // 0x2B719
    }

    /// <summary>0x2B372–0x2B665: ohne Tastendruck Rahmen und Vertrag der Fläche unter der Maus, daneben ein leeres Feld.</summary>
    [GameDataFact]
    public void Zeigen_ZeigtVertragOhneKlick_DerKlickDasAngebot()
    {
        var (d, screen, ads) = Open();
        ads.WritableContracts.Add(new SponsorContract { Kind = AdSlotKind.Trikot, Sponsor = 2, Boards = [], MonthlyAmount = 5_464, MonthsLeft = 7 });
        Offer(ads, AdSlotKind.Trikot, 5);
        d.Move(170, 110);
        Assert.Null(screen.SelectedSlot);
        Assert.Empty(screen.PanelTexts());

        Point(d, AdvertisingScreen.JerseyPanel);
        Assert.Equal(new AdSlot(AdSlotKind.Trikot), screen.SelectedSlot);
        Assert.True(Shows(screen, Sponsor.Companies[2].Name));
        Assert.True(Shows(screen, "Prämie"));
        Assert.Equal(18, d.Surface.Pixels[86 * 320 + 3]); // Ecke (3 | 86), DGROUP 0x4B82;

        Click(d, AdvertisingScreen.ArrowDown); // Pfeile gibt es erst nach dem Klick auf eine Fläche
        Assert.Null(screen.SelectedSlot);
        Assert.Equal(-1, screen.Cursor);
        Point(d, AdvertisingScreen.BoardRect(0));
        Assert.True(Shows(screen, NoContract));

        // Belegte Fläche: das Angebot steht da, annehmen lässt es sich nicht (0x2BF86–0x2BF9D).
        Click(d, AdvertisingScreen.JerseyPanel);
        Assert.Equal(5, screen.Cursor);
        Assert.True(Shows(screen, "Angebot"));
        Assert.Null(screen.CurrentOffer());
    }

    /// <summary>0x2BA53: In den Angeboten folgt die Auswahl nicht der Maus; die gewählte Fläche ändert nichts, eine andere beginnt neu.</summary>
    [GameDataFact]
    public void Angebote_BleibenStehen_BisEineAndereFlaecheAngeklicktWird()
    {
        var (d, screen, ads) = Open();
        Offer(ads, AdSlotKind.Bande, 6);
        Click(d, AdvertisingScreen.BoardRect(3));
        Click(d, AdvertisingScreen.ArrowUp);
        Assert.Equal(5, screen.Cursor);
        Point(d, AdvertisingScreen.JerseyPanel);
        Click(d, AdvertisingScreen.BoardRect(3));
        Assert.Equal((new AdSlot(AdSlotKind.Bande, 3), 5), (screen.SelectedSlot, screen.Cursor));
        Click(d, AdvertisingScreen.BoardRect(4));
        Assert.Equal((new AdSlot(AdSlotKind.Bande, 4), 6), (screen.SelectedSlot, screen.Cursor));
    }

    /// <summary>0x2C00C–0x2C01E: rechte Taste aus den Angeboten zurück zum Zeigen, erst dort aus dem Bildschirm; Escape immer hinaus.</summary>
    [GameDataFact]
    public void RechteTaste_FuehrtZumZeigenZurueck_DannHinaus()
    {
        var (d, screen, ads) = Open();
        Offer(ads, AdSlotKind.Bande, 6);
        var r = AdvertisingScreen.BoardRect(3);
        Click(d, r);
        d.RightClick(r.X + 5, r.Y + 5);
        Assert.Same(screen, d.Host.Current);
        d.Move(r.X + 6, r.Y + 6);
        Assert.Equal(6, screen.Cursor); // 0x2B40A: gleiche Fläche, das Feld bleibt stehen
        Point(d, AdvertisingScreen.BoardRect(5));
        Assert.True(Shows(screen, NoContract));
        d.RightClick(170, 110);
        Assert.IsType<MainMenuScreen>(d.Host.Current);

        d.OpenTile("Werbung");
        Click(d, r);
        d.Press(Key.Escape);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>0x2BCF6–0x2BD1A: Mit freien Banden geht es nach „Annehmen“ beim nächsten letzten Angebot weiter, sonst beim Zeigen.</summary>
    [GameDataFact]
    public void Annehmen_ZeigtNaechstesAngebot_NurSolangeBandenFreiSind()
    {
        var (d, screen, ads) = Open();
        Offer(ads, AdSlotKind.Bande, 8, boards: 4);
        Offer(ads, AdSlotKind.Bande, 2, boards: 3);
        Offer(ads, AdSlotKind.Bande, 1);
        Offer(ads, AdSlotKind.Trikot, 3);
        Click(d, AdvertisingScreen.BoardRect(0));
        Assert.Equal(8, screen.Cursor);
        Click(d, AdvertisingScreen.AcceptButton);
        Assert.Equal((new AdSlot(AdSlotKind.Bande, 0), 2), (screen.SelectedSlot, screen.Cursor));
        Click(d, AdvertisingScreen.AcceptButton);
        d.Move(170, 110);
        Assert.Null(screen.SelectedSlot);
        Assert.Empty(ads.FreeBoards());

        Click(d, AdvertisingScreen.JerseyPanel);
        Click(d, AdvertisingScreen.AcceptButton);
        Assert.NotNull(ads.ContractAt(new AdSlot(AdSlotKind.Trikot)));
        d.Move(170, 110);
        Assert.Null(screen.SelectedSlot);
    }

    /// <summary>0x2B75F und 0x2B353–0x2B35F: nach der Verhandlung Angebote nur, wenn der Klick aus der Angebotsschleife kam.</summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Verhandlung_DanachAngebote_NurAusDerAngebotsschleife(bool fromOffers)
    {
        var (d, screen, ads) = Open();
        Offer(ads, AdSlotKind.Fernsehen, 2);
        var tv = new SponsorContract { Kind = AdSlotKind.Fernsehen, Sponsor = 1, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = 0 };
        ads.WritableContracts.Add(tv);
        if (fromOffers)
            Click(d, AdvertisingScreen.BoardRect(0));
        Click(d, AdvertisingScreen.TvPanel);
        Assert.Same(tv, screen.RenewalQuestion);
        Assert.True(Shows(screen, "! Option !"));
        Click(d, AdvertisingScreen.YesButton);
        d.Move(170, 110);
        Assert.Equal(12, tv.MonthsLeft);
        Assert.Equal(fromOffers ? new AdSlot(AdSlotKind.Fernsehen) : null, screen.SelectedSlot);
        Assert.Equal(fromOffers ? 2 : -1, screen.Cursor);
    }

    /// <summary>
    /// 0x2B719 färbt die Umrandung des Logokastens vor der Prüfung der Option (0x2B75F) weiß: Sie bleibt es bei Frage und Absage und danach,
    /// bis die Maus auf etwas anderes zeigt (0x2B40A, 0x2B6AD).
    /// </summary>
    [GameDataTheory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 100)]
    [InlineData(true, 100)]
    public void Verhandlung_LogokastenWeiss_BisZumWechselDerFlaeche(bool fromOffers, int rating)
    {
        var (d, screen, ads) = Open();
        ads.WritableContracts.Add(new SponsorContract
        {
            Kind = AdSlotKind.Fernsehen, Sponsor = 1, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = rating,
        });
        if (fromOffers)
            Click(d, AdvertisingScreen.BoardRect(0));
        else
        {
            Point(d, AdvertisingScreen.TvPanel);
            Assert.Equal(24, BoxBorder(d));
        }

        Click(d, AdvertisingScreen.TvPanel);
        Assert.Equal(rating == 0, screen.RenewalQuestion is not null);
        Assert.Equal(rating != 0, screen.MessageLines.Count > 0);
        Assert.Equal(7, BoxBorder(d));

        if (rating == 0)
            Click(d, AdvertisingScreen.YesButton);
        else
            Click(d, AdvertisingScreen.TvPanel);
        Assert.Null(screen.RenewalQuestion);
        Assert.Empty(screen.MessageLines);
        Point(d, AdvertisingScreen.TvPanel);
        Assert.Equal(7, BoxBorder(d));

        if (fromOffers)
            d.RightClick(AdvertisingScreen.TvPanel.X + 5, AdvertisingScreen.TvPanel.Y + 5);
        d.Move(170, 110);
        Assert.Equal(24, BoxBorder(d));
    }

    /// <summary>Linke Kante der Umrandung des Logokastens (99 | 178)–(135 | 204).</summary>
    private static byte BoxBorder(ScreenDriver d) => d.Surface.Pixels[190 * 320 + 99];

    /// <summary>Gesperrte Eistafel aus den Angeboten heraus: kein Angebot, das Zeigen geht weiter, und die rechte Taste verlässt den Bildschirm.</summary>
    [GameDataFact]
    public void GesperrteEistafel_HaeltNichtFest()
    {
        var (d, screen, ads) = Open();
        Offer(ads, AdSlotKind.Bande, 6);
        Click(d, AdvertisingScreen.BoardRect(0));
        Click(d, AdvertisingScreen.IceBoardRect(1));
        Assert.Null(screen.SelectedSlot);
        Assert.Equal(24, BoxBorder(d)); // 0x2B6AD
        Assert.Empty(screen.PanelTexts());
        Point(d, AdvertisingScreen.BoardRect(2));
        Assert.True(Shows(screen, NoContract));
        d.RightClick(170, 110);
        Assert.IsType<MainMenuScreen>(d.Host.Current);
    }

    /// <summary>0x2B470: Auf beiden Eistafeln ist das Zuschauerfeld gerahmt, auch auf der gesperrten; die freie Tafel dazu selbst (0x2B63F).</summary>
    [GameDataTheory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void ZeigenAufEistafel_RahmtDasZuschauerfeld(int board, bool free)
    {
        var (d, _, _) = Open();
        var (panel, frame) = (new Rect(87, 86, 229, 73), AdvertisingScreen.IceBoardRect(board));
        Point(d, frame);
        Assert.Equal(18, d.Surface.Pixels[panel.Y * 320 + panel.X]);
        Assert.Equal(18, d.Surface.Pixels[(panel.Bottom - 1) * 320 + panel.Right - 1]);
        Assert.Equal(free, d.Surface.Pixels[frame.Y * 320 + frame.X + 5] == 18);
        d.Move(170, 110);
        Assert.NotEqual(18, d.Surface.Pixels[panel.Y * 320 + panel.X]);
    }

    /// <summary>
    /// Trefferfläche der Banden beim Zeigen und beim Klick: 0x24 &lt; x &lt; 0x11A, 0x1C &lt; y &lt; 0x36, Feld = (x − 0x25) / 0x23
    /// (0x2B372–0x2B395, 0x2B9C6–0x2B9E6). Das gezeichnete Feld (39 + 35 · i | 34) liegt fünf Zeilen tiefer.
    /// </summary>
    [GameDataTheory]
    [InlineData(37, 29, 0)]
    [InlineData(71, 53, 0)]
    [InlineData(72, 40, 1)]
    [InlineData(281, 53, 6)]
    [InlineData(36, 40, -1)]
    [InlineData(282, 40, -1)]
    [InlineData(100, 28, -1)]
    [InlineData(100, 54, -1)]
    public void Banden_TrefferflaecheWieImOriginal(int x, int y, int board)
    {
        var (d, screen, ads) = Open();
        AdSlot? expected = board < 0 ? null : new AdSlot(AdSlotKind.Bande, board);
        d.Move(x, y);
        Assert.Equal(expected, screen.SelectedSlot);

        // Aus den Angeboten einer anderen Fläche: dieselben Grenzen.
        Offer(ads, AdSlotKind.Trikot, 5);
        Click(d, AdvertisingScreen.JerseyPanel);
        d.Click(x, y);
        Assert.Equal(expected ?? new AdSlot(AdSlotKind.Trikot), screen.SelectedSlot);
    }

    /// <summary>
    /// Trefferfläche von Trikot und Fernseher beim Zeigen und beim Klick: 3 &lt; x &lt; 0x50, y &gt; 0x55, ab y &gt; 0xA1 der Fernseher
    /// (0x2B39C–0x2B3C1, 0x2B9E9–0x2BA0A), lückenlos bis zum unteren Rand.
    /// </summary>
    [GameDataTheory]
    [InlineData(4, 86, AdSlotKind.Trikot)]
    [InlineData(79, 161, AdSlotKind.Trikot)]
    [InlineData(40, 160, AdSlotKind.Trikot)]
    [InlineData(4, 162, AdSlotKind.Fernsehen)]
    [InlineData(79, 239, AdSlotKind.Fernsehen)]
    [InlineData(3, 86, null)]
    [InlineData(3, 162, null)]
    [InlineData(80, 161, null)]
    [InlineData(80, 239, null)]
    [InlineData(4, 85, null)]
    public void TrikotUndFernseher_TrefferflaecheWieImOriginal(int x, int y, AdSlotKind? kind)
    {
        var (d, screen, ads) = Open();
        AdSlot? expected = kind is { } k ? new AdSlot(k) : null;
        d.Move(x, y);
        Assert.Equal(expected, screen.SelectedSlot);

        // Aus den Angeboten einer anderen Fläche: dieselben Grenzen.
        Offer(ads, AdSlotKind.Bande, 5);
        Click(d, AdvertisingScreen.BoardRect(3));
        d.Click(x, y);
        Assert.Equal(expected ?? new AdSlot(AdSlotKind.Bande, 3), screen.SelectedSlot);
    }

    /// <summary>
    /// Bei Frage, Absage und danach bleibt der alte Vertrag im Feld, denn nur ein Wechsel der Fläche zeichnet es neu (0x2B40A–0x2B412,
    /// 0x2B633). Das Logo auf der Fläche und die Summen folgen erst nach der Meldung (0x2B873, dann 0x2B905 und 0x2B91F).
    /// </summary>
    [GameDataTheory]
    [InlineData(100, false)]
    [InlineData(0, false)]
    [InlineData(0, true)]
    public void Verhandlung_AlterVertragBleibtImFeld_BisZumWechselDerFlaeche(int rating, bool yes)
    {
        var (d, screen, ads) = Open();
        ads.WritableContracts.Add(new SponsorContract
        {
            Kind = AdSlotKind.Fernsehen, Sponsor = 1, Boards = [], MonthlyAmount = 9_000, OptionMonths = 12, SignedRating = rating,
        });
        Point(d, AdvertisingScreen.TvPanel);
        var before = screen.PanelTexts().ToList();
        Assert.Contains(before, t => t.Text == "! Option !");
        var logo = Region(d, AdvertisingScreen.LogoArea);
        var onTv = Region(d, new Rect(11, 173, 33, 23));
        var totals = Region(d, new Rect(95, 215, 220, 20));

        Click(d, AdvertisingScreen.TvPanel);
        Assert.Equal(before, screen.PanelTexts());
        if (rating != 0)
        {
            Assert.NotEmpty(screen.MessageLines);
            Assert.Empty(ads.Contracts);
            Assert.Equal(onTv, Region(d, new Rect(11, 173, 33, 23)));
            Assert.Equal(totals, Region(d, new Rect(95, 215, 220, 20)));
            Click(d, AdvertisingScreen.TvPanel); // Meldung schließen, die Maus bleibt auf der Fläche
        }
        else
        {
            // Die Knöpfe der Frage liegen neben der Fläche; die Antwort selbst lässt das Feld stehen.
            Click(d, yes ? AdvertisingScreen.YesButton : AdvertisingScreen.NoButton);
        }
        Assert.Equal(yes, ads.Contracts.Count == 1);
        Assert.NotNull(screen.SelectedSlot);
        Assert.Equal(before, screen.PanelTexts());
        Assert.Equal(logo, Region(d, AdvertisingScreen.LogoArea));
        Assert.Equal(yes, onTv.SequenceEqual(Region(d, new Rect(11, 173, 33, 23))));
        Assert.Equal(yes, totals.SequenceEqual(Region(d, new Rect(95, 215, 220, 20))));

        d.Move(170, 110);
        Assert.Empty(screen.PanelTexts());
        Point(d, AdvertisingScreen.TvPanel);
        Assert.Equal(!yes, Shows(screen, NoContract));
        Assert.Equal(yes, Shows(screen, ": 12 Monate"));
    }

    /// <summary>
    /// „Annehmen“ sortiert die Banden (0x2BB84–0x2BC91). Rückt dabei ein abgelaufener Vertrag mit Option auf das gewählte Feld, folgt gleich
    /// seine Verhandlung (0x2B353–0x2B35F, 0x2B75F); im Feld steht noch das angenommene Angebot, denn die Fläche hat nicht gewechselt (0x2B40D).
    /// </summary>
    [GameDataFact]
    public void Annehmen_RuecktAbgelaufenenVertragAufDasFeld_VerhandeltGleich()
    {
        var (d, screen, ads) = Open();
        var expired = new SponsorContract { Kind = AdSlotKind.Bande, Sponsor = 1, Boards = [6], MonthlyAmount = 100, OptionMonths = 12 };
        ads.WritableContracts.Add(expired);
        Offer(ads, AdSlotKind.Bande, 8, boards: 3);
        Offer(ads, AdSlotKind.Bande, 2);
        Click(d, AdvertisingScreen.BoardRect(3));
        var offer = screen.PanelTexts().ToList();
        Click(d, AdvertisingScreen.AcceptButton);
        Assert.Equal([3], expired.Boards);
        Assert.Same(expired, screen.RenewalQuestion);
        Assert.Equal(offer, screen.PanelTexts());
        Click(d, AdvertisingScreen.YesButton);
        d.Move(170, 110);
        Assert.Equal((new AdSlot(AdSlotKind.Bande, 3), 2), (screen.SelectedSlot, screen.Cursor));
    }

    private static byte[] Region(ScreenDriver d, Rect r) =>
        [.. Enumerable.Range(0, r.H).SelectMany(y => Enumerable.Range(0, r.W).Select(x => d.Surface.Pixels[(r.Y + y) * 320 + r.X + x]))];
}
