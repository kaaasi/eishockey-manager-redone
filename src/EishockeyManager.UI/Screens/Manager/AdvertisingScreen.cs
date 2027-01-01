using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.ManagerArea;

/// <summary>
/// Bildschirm Werbung (kb\151 mit eigener Palette, Logos aus kb\11). Vermessen am UI-Video (6:20–7:40):
/// <list type="bullet">
/// <item>Oben sieben Bandenfelder, links der Spieler (Trikot), Mitte die Zuschauer mit zwei Tafeln (Eisfläche, je
///   eine eigene Fläche: oben nur mit Überdachung HALLE, unten nur mit Kühlanlage 'MEGAFROST', em.exe 0x2B56A),
///   links unten der Fernseher. [ORIGINAL] Zwei Schleifen: Zeigen auf eine Fläche rahmt sie rot und zeigt ihren
///   Vertrag, ohne Tastendruck (0x2B336–0x2C025); ein Klick zeigt gleich das letzte vorhandene Angebot, erst dann lässt sich blättern
///   (0x2B92E–0x2C009). Die rechte Taste führt aus den Angeboten zum Zeigen zurück und von dort aus dem Bildschirm (0x2C00C–0x2C01E).
///   [REMAKE] Escape verlässt ihn immer.</item>
/// <item>Klick auf einen abgelaufenen Vertrag mit Option startet die Verhandlung (0x2B75F): Frage
///   „Möchten Sie den Vertrag mit … verlängern ?“ oder Absage „Die Firma … wird den Vertrag nicht verlängern.“</item>
/// <item>Unten: Logo mit ▲▼ zum Blättern durch die Firmen bzw. Sender, Angebot (Dauer, Banden, Betrag pro Monat),
///   Knöpfe „Info“ (Firmen-Info) und „Annehmen“, darunter Einnahmen, Ausgaben und Saldo pro Monat.</item>
/// </list>
/// </summary>
public sealed class AdvertisingScreen : RollingScreen
{
    public const int Background = 151;
    public const int Logos = 11;

    // ---- Vermessung ------------------------------------------------------------------------

    /// <summary>Bandenfeld 0–6 (roter Rahmen), Logo bei (+1, +1).</summary>
    public static Rect BoardRect(int i) => new(39 + 35 * i, 34, 35, 25);

    /// <summary>
    /// Trefferfläche des Bandenfelds 0–6. [ORIGINAL] 0x2B372–0x2B395 (und 0x2B9C6–0x2B9E6 beim Blättern): 0x24 &lt; x &lt; 0x11A,
    /// 0x1C &lt; y &lt; 0x36, Feld (x − 0x25) / 0x23 – fünf Zeilen über und zwei Spalten links von <see cref="BoardRect"/>.
    /// </summary>
    public static Rect BoardHit(int i) => new(37 + 35 * i, 29, 35, 25);

    /// <summary>
    /// Trefferflächen von Trikot und Fernseher. [ORIGINAL] 0x2B39C–0x2B3C1 (und 0x2B9E9–0x2BA0A beim Blättern): 3 &lt; x &lt; 0x50, y &gt; 0x55, ab
    /// y &gt; 0xA1 der Fernseher; sie stoßen aneinander, unten endet erst der Bildschirm. Gezeichnet sind <see cref="JerseyFrame"/>
    /// und <see cref="TvFrame"/>.
    /// </summary>
    public static readonly Rect JerseyPanel = new(4, 86, 76, 76);
    /// <inheritdoc cref="JerseyPanel"/>
    public static readonly Rect TvPanel = new(4, 162, 76, 78);

    /// <summary>[ORIGINAL] Auswahlrahmen 0x2B470–0x2B4B8, Ecken DGROUP 0x4B82/0x4B8E: Trikot, Zuschauerfeld (beide Eistafeln), Fernsehen.</summary>
    public static readonly Rect JerseyFrame = new(3, 86, 76, 72);
    public static readonly Rect IceFrame = new(87, 86, 229, 73);
    public static readonly Rect TvFrame = new(3, 164, 76, 72);

    private static readonly (int X, int Y)[] IceBoards = [(268, 92), (268, 128)];

    /// <summary>Eistafel 0/1 als Fläche 9/10. [ORIGINAL] 0x2B5DB: Rahmen bei x = 0x10B, y = 0x5B + 0x24 · i, 35 × 25.</summary>
    public static Rect IceBoardRect(int i) => new(267, 91 + 36 * i, 35, 25);

    /// <summary>
    /// Trefferfläche der Eistafel 0/1. [ORIGINAL] 0x2B3C9–0x2B3F3 (und 0x2BA17 beim Blättern): 0x10C &lt; x &lt; 0x130,
    /// 0x5A + 0x23 · i &lt; y &lt; 0x7E + 0x23 · i – nur die Tafel, nicht die Zuschauer in der Mitte.
    /// </summary>
    public static Rect IceBoardHit(int i) => new(269, 91 + 35 * i, 35, 35);

    /// <summary>
    /// Ja/Nein der Verlängerungsfrage. [ORIGINAL] Lage der Knöpfe der Frage 0x4C246 (A304, A308);
    /// [APPROX] Beschriftung „Ja“/„Nein“ (die Texte, die der Aufrufer als Zeile 4/5 übergibt, sind nicht belegt).
    /// </summary>
    public static Rect YesButton => OriginalDialog.LeftButton;
    public static Rect NoButton => OriginalDialog.RightButton;
    // [ORIGINAL] em.exe Datei 0x2A6A2 Bit 1 (R-K4): belegtes Trikot 31 × 26 nach (30 | 120).
    private static readonly (int X, int Y) JerseyLogo = (30, 120);
    private static readonly (int X, int Y) TvLogo = (11, 173);

    /// <summary>[ORIGINAL] 0x2B268: Umrandung (99|178)–(135|204), Farbe 24 bzw. 7 beim Blättern.</summary>
    public static readonly Rect LogoBox = new(99, 178, 37, 27);

    /// <summary>[ORIGINAL] 0x2A9AD: Logo bzw. schwarze leere Fläche (0x30:0x800) innerhalb der Umrandung, 35 × 25.</summary>
    public static readonly Rect LogoArea = new(100, 179, 35, 25);

    /// <summary>
    /// [ORIGINAL] Trefferflächen der Pfeile 8 × 9: Aufruf 0x2BA72 (und 0x2BFF7) von 0x120:0x3E mit (138 | 183, 138 | 192, Halten 0),
    /// Fläche 1 liefert −1 (zurück), Fläche 2 +1 (weiter), Baustein <see cref="UI.ArrowPair"/>.
    /// </summary>
    public static readonly Rect ArrowUp = new(138, 183, ArrowPair.HitWidth, ArrowPair.HitHeight);
    public static readonly Rect ArrowDown = new(138, 192, ArrowPair.HitWidth, ArrowPair.HitHeight);

    /// <summary>
    /// Pause nach jedem Schritt ohne die Option „Scrolling“, in Bildern. [ORIGINAL] Datei 0x2AE6F–0x2AE7F: 0x130EE(10) = 3 Takte der BIOS-Uhr.
    /// Mit der Option bremst die Bewegung (26 Bilder), die Pause danach ist 0 (0x2AE55–0x2AE62: 0x130EE(1)).
    /// </summary>
    public static readonly int StepPauseFrames = ShortMessage.FramesFor(10);

    /// <summary>Höhe eines Logos auf der Walze kb\11 (Datei 0x2AA5D).</summary>
    public const int LogoStrip = 25;

    /// <summary>[ORIGINAL] 0x2B2CE: Pfeilpaar kb\4 (20|0) 10 × 17 bei (138|183), Rahmen (137|182)–(148|200) Farbe 24 (0x2B300).</summary>
    public static readonly Rect ArrowFrame = new(137, 182, 12, 19);
    public static readonly Rect InfoButton = new(257, 170, Widgets.ButtonWidth, Widgets.ButtonHeight);
    public static readonly Rect AcceptButton = new(257, 186, Widgets.ButtonWidth, Widgets.ButtonHeight);

    /// <summary>[ORIGINAL] 0x2A9AD: Bezeichnung bei x = 0x9C, Wert („: …“) bei 0xBF, Hinweis bei 0x113.</summary>
    public const int LabelX = 156;
    public const int ValueX = 191;
    public const int NoteX = 275;

    /// <summary>[ORIGINAL] 0x2A9AD: Grundlinien Name 0xB3, Dauer 0xBD, Banden 0xC5, Angebot/Prämie 0xCD.</summary>
    public const int NameLine = 179, DurationLine = 189, BoardsLine = 197, AmountLine = 205;

    /// <summary>Firmen-Info: schwarzes Fenster über der Mitte, ohne den Schatten (zwei Pixel rechts und unten).</summary>
    public static readonly Rect InfoWindow = new(30, 91, 259, 58);

    // ---- Farben (Palette von kb\151) -------------------------------------------------------

    /// <summary>[ORIGINAL] 0x30:0x885 in 0x2A9AD mit Farbe 0, ohne Schatten (0xFF).</summary>
    private const byte PanelTextColor = 0;

    /// <summary>[ORIGINAL] Auswahlrahmen 0x2B63F (Farbe 0x12).</summary>
    private const byte FrameRed = 18;

    /// <summary>[ORIGINAL] Umrandungen von Logo- und Pfeilkasten 0x2B268/0x2B300 (Farbe 0x18).</summary>
    private const byte BoxBorder = 24;

    /// <summary>[ORIGINAL] Umrandung des Logokastens ab dem Klick auf eine Fläche (0x2B719, Farbe 7).</summary>
    private const byte BrowseBorder = 7;

    /// <summary>[ORIGINAL] Trennlinie 0x2B28B: 0x30:0x995 (90|213)–(310|213), Farbe 0x1C.</summary>
    private const byte LineColor = 28;
    /// <summary>[ORIGINAL] Firmen-Info: Titel Farbe 7, die vier Zeilen Farbe 1, alle mit Schatten 5 (Datei 0x2BD8F–0x2BDA4: 7 − 6 · (Zeile ≠ 0)).</summary>
    private const byte InfoTitle = 7;
    private const byte InfoText = 1;
    private const byte InfoShadow = 5;
    private const byte ButtonText = 32;

    // ---- Zustand ---------------------------------------------------------------------------

    private readonly Screen _back;
    private AdSlot? _slot;
    private int _cursor = -1;

    /// <summary>Zeigt die Auswahl auf eine Eistafel, auch eine gesperrte (Feldnummer [bp−0x2F] = 2)?</summary>
    private bool _iceArea;

    /// <summary>Läuft die Angebotsschleife (Datei 0x2B99F–0x2C009)? Sonst folgt die Auswahl der Maus.</summary>
    private bool _browsing;

    /// <summary>Nach der Verhandlung gleich die Angebote zeigen (Klick kam aus der Angebotsschleife, siehe <see cref="Enter"/>).</summary>
    private bool _browseAfterRenewal;

    /// <summary>Umrandung des Logokastens weiß? Vom Klick (<see cref="Enter"/>) bis zum Wechsel der Fläche.</summary>
    private bool _boxMarked;

    /// <summary>
    /// Stehengebliebener Inhalt des Feldes seit einer Verhandlung. [ORIGINAL] Nur ein Wechsel der Fläche (0x2B40A–0x2B412) oder die Angebote
    /// (0x2BE95) zeichnen das Feld neu; Frage (0x2B816), Absage (0x2B873) und Antwort (0x2B87B–0x2B925) lassen den alten Vertrag stehen.
    /// </summary>
    private PanelContent? _keptPanel;

    /// <summary>
    /// Logo und Felder des abgesagten Vertrags und die Einnahmen davor. [ORIGINAL] Gelöscht wird erst nach der Meldung (0x2B87E), danach folgen Summen (0x2B905) und
    /// Fläche (0x2B91F); im Kern ist der Vertrag schon mit der Absage weg.
    /// </summary>
    private DeclinedAd? _declined;
    private int? _infoFor;
    private readonly ArrowPair _arrows = new(ArrowUp.X, ArrowUp.Y, ArrowDown.X, ArrowDown.Y);
    /// <summary>Fläche des Vertrags, zu dem die Verlängerungsfrage offen ist (der Vertrag selbst wird je Zugriff aufgelöst).</summary>
    private AdSlot? _renewal;
    private readonly EishockeyManager.UI.Screens.Team.MessageBox _message;

    public AdvertisingScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    public AdSlot? SelectedSlot => _slot;

    /// <summary>Gezeigter Partner (−1 = keiner).</summary>
    public int Cursor => _cursor;

    /// <summary>Werden die Angebote der gewählten Fläche geblättert (nach einem Klick)?</summary>
    public bool Browsing => _browsing;

    public bool ShowsInfo => _infoFor is not null;

    /// <summary>Vertrag, zu dem die Verlängerungsfrage offen ist.</summary>
    public SponsorContract? RenewalQuestion => RenewalContract(Game);

    private SponsorContract? RenewalContract(GameState game) =>
        _renewal is { } slot ? game.Finances.Ads(game.ActiveManager).ContractAt(slot) : null;

    /// <summary>Offene Meldung (Absage), sonst leer.</summary>
    public IReadOnlyList<string> MessageLines => _message.Lines;

    /// <summary>Spielstand für Eingaben und Abfragen außerhalb von <see cref="Draw(Surface, GameView)"/> (nur lesen).</summary>
    private GameState Game => Host.View.Game;
    private Core.Manager Me => Game.ActiveManager;
    private Sponsoring Ads => Game.Finances.Ads(Me);

    protected override void Handle(InputState input, GameActions actions)
    {
        if (_message.Update(input))
            return;
        if (_renewal is { } pending)
        {
            if (!input.LeftClick)
                return;
            if (YesButton.Contains(input.MouseX, input.MouseY) || NoButton.Contains(input.MouseX, input.MouseY))
            {
                actions.Finances.AnswerRenewal(pending, YesButton.Contains(input.MouseX, input.MouseY));
                _renewal = null;
            }
            return;
        }
        if (_infoFor is not null)
        {
            if (input.LeftClick || input.RightClick || input.Keys.Count > 0)
                _infoFor = null;
            return;
        }
        if (input.Pressed(Key.Escape))
        {
            Host.Show(_back);
            return;
        }
        if (_browseAfterRenewal)
        {
            _browseAfterRenewal = false;
            StartBrowsing();
        }
        if (!_browsing)
        {
            Point(input, actions);
            return;
        }
        if (input.RightClick)
        {
            _browsing = false; // [ORIGINAL] 0x2C00C–0x2C018: zurück zum Zeigen; das Feld bleibt, bis die Maus auf etwas anderes zeigt (0x2B40A)
            return;
        }
        var step = _arrows.Update(input);
        if (step != 0)
        {
            Browse(step); // [ORIGINAL] 0x2BE0A: Schritt −1/+1 bei jedem Durchlauf mit Rückgabe ≠ 0, auch bei gehaltener Taste
            return;
        }
        if (!input.LeftClick)
            return;

        var (x, y) = (input.MouseX, input.MouseY);
        if (SlotAt(x, y) is { } clicked)
        {
            // [ORIGINAL] 0x2BA53–0x2BA5C: nur eine andere Fläche beendet die Angebotsschleife, die gewählte selbst ändert nichts.
            if (clicked == _slot)
                return;
            Select(Available(clicked));
            _iceArea = IsIce(clicked);
            // [ABWEICHUNG] Gesperrte Eistafel: Das Original hält sie danach fest (0x2B359, die rechte Taste wirkt nicht), bis die Maus eine
            // andere Fläche berührt, und wertet das als Klick. Hier geht es zurück zum Zeigen.
            if (_slot is null)
                _browsing = false;
            else
                Enter(actions, clicked, fromOffers: true);
            return;
        }

        if (InfoButton.Contains(x, y) && CanShowInfo())
            _infoFor = Cursor;
        else if (AcceptButton.Contains(x, y) && CurrentOffer() is { } offer)
        {
            var slot = _slot!.Value;
            var boardsLeft = slot.Kind == AdSlotKind.Bande ? Ads.FreeBoards().Count() - offer.Boards : 0;
            var shown = CurrentPanel(Game);
            actions.Finances.AcceptOffer(slot, Cursor);
            // [ORIGINAL] 0x2BCF6–0x2BD1A: Bleiben Banden frei, beginnt die Fläche wie nach einem Klick neu, sonst wieder das Zeigen.
            if (boardsLeft >= 1)
                Enter(actions, slot, fromOffers: true, shown);
            else
                _browsing = false;
        }
    }

    /// <summary>
    /// Zeigen (äußere Schleife). [ORIGINAL] 0x2B372–0x2B3FD ohne Prüfung der Taste: Wechselt die Fläche unter der Maus, folgen Rahmen und
    /// Vertrag (0x2B40A, 0x2B633), neben den Flächen ist das Feld leer (0x2B665). Erst die linke Taste führt weiter (0x2B6F7).
    /// </summary>
    private void Point(InputState input, GameActions actions)
    {
        if (input.RightClick)
        {
            Host.Show(_back);
            return;
        }
        // [ORIGINAL] 0x2B56A–0x2B5D3 / 0x2B6D6–0x2B70E: eine gesperrte Eistafel (Stadionstufe DGROUP 0x9771 + 0x1AF · Manager,
        // Überdachung bzw. Kühlanlage ≠ 2) bekommt selbst keinen Rahmen, das Feld wird geleert, und ein Klick bewirkt nichts.
        var hit = SlotAt(input.MouseX, input.MouseY);
        var pointed = hit is { } area ? Available(area) : null;
        _iceArea = hit is { } board && IsIce(board);
        if (pointed != _slot)
            Select(pointed);
        if (input.LeftClick && _slot is { } slot)
            Enter(actions, slot, fromOffers: false);
    }

    /// <summary>Wechsel der gezeigten Fläche: Feld und Umrandung beginnen neu ([ORIGINAL] 0x2B40A–0x2B6D3).</summary>
    private void Select(AdSlot? slot)
    {
        _slot = slot;
        _cursor = -1;
        _boxMarked = false;
        _keptPanel = null;
    }

    /// <summary>
    /// Klick auf eine Fläche. [ORIGINAL] 0x2B75C–0x2B92B: Ein abgelaufener Vertrag mit Option wird verhandelt, danach geht es mit dem Zeigen
    /// weiter; kam der Klick aus der Angebotsschleife, folgen die Angebote doch noch (0x2B353–0x2B35F). Sonst gleich die Angebote.
    /// <paramref name="shown"/>: Inhalt des Feldes vor dem „Annehmen“, das hierher führt (sonst der gerade gezeigte).
    /// </summary>
    private void Enter(GameActions actions, AdSlot slot, bool fromOffers, PanelContent? shown = null)
    {
        _boxMarked = true;
        if (Ads.ContractAt(slot) is { } contract && Game.Finances.AwaitsRenewal(contract))
        {
            _browsing = false;
            _browseAfterRenewal = fromOffers;
            _keptPanel = shown ?? CurrentPanel(Game);
            _cursor = -1;
            Negotiate(actions, slot, contract);
            return;
        }
        StartBrowsing();
    }

    /// <summary>
    /// Zeigt das letzte vorhandene Angebot für die gewählte Fläche. [ORIGINAL] 0x2B92E–0x2B995: vom letzten Partner (9, Sender 4) abwärts der
    /// erste mit Betrag ≠ 0, ohne Angebot Partner 0; der erste Durchlauf zeigt ihn ohne Bewegung (0x2BE0A–0x2BE95, Merker [bp−0x35]).
    /// </summary>
    private void StartBrowsing()
    {
        if (_slot is not { } slot)
            return;
        _browsing = true;
        _keptPanel = null;
        _cursor = Sponsor.For(slot.Kind).Count - 1;
        while (_cursor > 0 && Ads.OfferFrom(slot.Kind, _cursor) is null)
            _cursor--;
    }

    private AdSlot? Available(AdSlot slot) => Game.Finances.IsAdSlotAvailable(Me, slot) ? slot : null;

    private static bool IsIce(AdSlot slot) => slot.Kind is AdSlotKind.Eisflaeche or AdSlotKind.Eisflaeche2;

    /// <summary>Fläche unter der Maus, auch eine gesperrte.</summary>
    private static AdSlot? SlotAt(int x, int y)
    {
        for (var i = 0; i < Sponsoring.BoardCount; i++)
            if (BoardHit(i).Contains(x, y))
                return new AdSlot(AdSlotKind.Bande, i);
        if (JerseyPanel.Contains(x, y))
            return new AdSlot(AdSlotKind.Trikot);
        if (IceBoardHit(0).Contains(x, y))
            return new AdSlot(AdSlotKind.Eisflaeche);
        if (IceBoardHit(1).Contains(x, y))
            return new AdSlot(AdSlotKind.Eisflaeche2);
        return TvPanel.Contains(x, y) ? new AdSlot(AdSlotKind.Fernsehen) : null;
    }

    /// <summary>Verhandlung über einen abgelaufenen Vertrag mit Option (Texte em.exe DGROUP 0x3D3D–0x3D81).</summary>
    private void Negotiate(GameActions actions, AdSlot slot, SponsorContract contract)
    {
        var income = Game.MonthlyIncome(Me);
        switch (actions.Finances.OpenRenewal(slot))
        {
            case RenewalOutcome.Question:
                _renewal = slot;
                break;
            case RenewalOutcome.Declined:
                // [APPROX] Zeilenaufteilung: die vier Texte der Meldung 0x120:0x4D je eine Zeile.
                _declined = new DeclinedAd(new(contract.Kind, contract.Sponsor, [.. contract.Boards]), income);
                _message.Show("Die Firma", contract.Partner.Name, "wird den Vertrag", "nicht verlängern.");
                break;
        }
    }

    /// <summary>
    /// Ein Schritt durch die Angebote. [ORIGINAL] 0x2A9AD mit Richtung: Mit der Option „Scrolling“ (<see cref="Core.Manager.Scrolling"/>, 0x2AA0F) rollt
    /// das Logo (<see cref="ValueRoll"/>, 0x2AA6B), sonst steht es sofort da und <see cref="StepPauseFrames"/> folgen. Am Anschlag geschieht nichts.
    /// </summary>
    private void Browse(int delta)
    {
        if (_slot is not { } slot)
            return;
        var count = Sponsor.For(slot.Kind).Count;
        // [ORIGINAL] 0x2BE0A–0x2BE3C: der Index klemmt bei 0 und 9 (Sender 4), kein Umbruch.
        var next = Math.Clamp(_cursor + delta, 0, count - 1);
        if (next == _cursor)
            return;
        _cursor = next;
        Roll = Me.Scrolling ? new ValueRoll(next - delta, delta, LogoStrip) : ValueRoll.Pause(StepPauseFrames);
    }

    /// <summary>Logofeld während der Bewegung.</summary>
    private void DrawRollingLogo(Surface s, ValueRoll roll, AdSlotKind kind)
    {
        s.Blit(Assets.Image(Logos), new Rect(LogoColumn(kind), roll.SourceY, LogoArea.W, LogoStrip), LogoArea.X, LogoArea.Y);
    }

    private static int LogoColumn(AdSlotKind kind) => kind == AdSlotKind.Fernsehen ? 35 : 0;

    private bool CanShowInfo() => _slot is { } slot && slot.Kind != AdSlotKind.Fernsehen && Cursor >= 0;

    /// <summary>
    /// Angebot des gezeigten Partners für die gewählte (freie) Fläche. [ORIGINAL] F06/A888 (Datei 0x2BF86–0x2BFD2): bei Banden zählt
    /// nur die Zahl der freien oder kündbaren Felder, nicht das angeklickte Feld (<see cref="FinanceModule.AcceptOffer"/>).
    /// </summary>
    public SponsorOffer? CurrentOffer() => CurrentOffer(Game);

    private SponsorOffer? CurrentOffer(GameState game)
    {
        var ads = game.Finances.Ads(game.ActiveManager);
        if (_slot is not { } slot || Cursor < 0 || slot.Kind != AdSlotKind.Bande && !ads.IsFree(slot)
            || !game.Finances.IsAdSlotAvailable(game.ActiveManager, slot))
            return null;
        var offer = ads.OfferFrom(slot.Kind, Cursor);
        if (offer is null || (slot.Kind == AdSlotKind.Bande && ads.FreeBoards().Count() < offer.Boards))
            return null;
        return offer;
    }

    // ---- Zeichnen --------------------------------------------------------------------------

    public override void Draw(Surface s, GameView view)
    {
        var game = view.Game;
        var background = Assets.Image(Background);
        s.Palette = background.Palette ?? Assets.Palette;
        s.Blit(background, 0, 0);
        DrawStadiumParts(s, game.Finance(game.ActiveManager).Stadium);
        DrawContracts(s, game);
        DrawSelection(s);
        DrawOfferPanel(s, game);
        DrawTotals(s, game);
        if (_infoFor is { } company)
            DrawInfo(s, Sponsor.Companies[company]);
        if (_renewal is not null)
            RenewalDialogOf(game)?.Draw(s, Assets);
        _message.Draw(s, Assets);
    }

    /// <summary>
    /// Verlängerungsfrage als Baustein <see cref="OriginalDialog"/> (Frage 0x4C246, Überschrift = Name des Managers am Zug).
    /// [APPROX] Zeilenaufteilung und Knopftexte aus den Texten DGROUP 0x3D3D ff., Reihenfolge nicht aus dem Video.
    /// </summary>
    public OriginalDialog? RenewalDialog => RenewalDialogOf(Game);

    private OriginalDialog? RenewalDialogOf(GameState game) =>
        RenewalContract(game) is { } contract
            ? new OriginalDialog(OriginalDialogKind.Question, game.ActiveManager.Name, "Möchten Sie den Vertrag mit",
                contract.Partner.Name, "verlängern ?", "Ja", "Nein")
            : null;

    /// <summary>Kachel in kb\11: Spalte 0 Firmen, Spalte 1 Sender (oben) und Trikots 8–9, Spalte 2 Trikots 0–7.</summary>
    public static Rect LogoTile(AdSlotKind kind, int sponsor) => kind switch
    {
        AdSlotKind.Fernsehen => new Rect(36, 1 + 25 * sponsor, 33, 23),
        // [ORIGINAL] Datei 0x2A6A2 Bit 1: Trikotbild ≤ 7 aus (70 | 26 · Bild), sonst (39 | 130 + 26 · (Bild − 8)), 31 × 26.
        AdSlotKind.Trikot when sponsor >= 8 => new Rect(39, 130 + 26 * (sponsor - 8), 31, 26),
        AdSlotKind.Trikot => new Rect(70, 26 * sponsor, 31, 26),
        _ => new Rect(1, 1 + 25 * sponsor, 33, 23),
    };

    private void DrawLogo(Surface s, AdSlotKind kind, int sponsor, int x, int y) =>
        s.Blit(Assets.Image(Logos), LogoTile(kind, sponsor), x, y);

    /// <summary>Absage, deren Meldung noch offen ist.</summary>
    private DeclinedAd? OpenDecline => _message.Visible ? _declined : null;

    /// <summary>[ORIGINAL] kb\24 (Datei 0x2B138): Videowürfel und Schriftzug der Höchststufen.</summary>
    public const int StadiumParts = 24;

    /// <summary>[ORIGINAL] Videowürfel bei Überdachung Stufe 2 (HALLE): (0 | 0) 24 × 30 nach (152 | 87) (Datei 0x2B14C–0x2B17B).</summary>
    public static readonly StadiumScreen.PartEntry VideoCube = new(new Rect(0, 0, 24, 30), 152, 87);

    /// <summary>[ORIGINAL] Schriftzug auf dem Eis bei Kühlanlage Stufe 2 (MEGAFROST): (24 | 0) 56 × 10 nach (136 | 145) (Datei 0x2B186–0x2B1BC).</summary>
    public static readonly StadiumScreen.PartEntry IceLettering = new(new Rect(24, 0, 56, 10), 136, 145);

    /// <summary>[ORIGINAL] Beide Teile liegen unter allen Logos und Rahmen; Maske 0xC0 wie im Stadionbild.</summary>
    private void DrawStadiumParts(Surface s, Stadium stadium)
    {
        if (stadium.Level(StadiumFeature.Ueberdachung) == 2)
            Part(VideoCube);
        if (stadium.Level(StadiumFeature.Kuehlanlage) == 2)
            Part(IceLettering);

        void Part(StadiumScreen.PartEntry e) => s.Blit(Assets.Image(StadiumParts), e.Source, e.DestX, e.DestY, transparent: StadiumScreen.PartMask);
    }

    private void DrawContracts(Surface s, GameState game)
    {
        var contracts = game.Finances.Ads(game.ActiveManager).Contracts.Select(c => new PlacedAd(c.Kind, c.Sponsor, c.Boards));
        if (OpenDecline is { } declined)
            contracts = contracts.Append(declined.Ad);
        foreach (var contract in contracts)
        {
            switch (contract.Kind)
            {
                case AdSlotKind.Bande:
                    foreach (var b in contract.Boards)
                        DrawLogo(s, AdSlotKind.Bande, contract.Sponsor, BoardRect(b).X + 1, BoardRect(b).Y + 1);
                    break;
                case AdSlotKind.Eisflaeche or AdSlotKind.Eisflaeche2:
                    // [ORIGINAL] Logo der Firma auf der eigenen Tafel (Datei 0x2A6A2 Bit 3: 33 × 23 nach (268 | 92 + 36 · i), re-rest.md §D).
                    var (x, y) = IceBoards[contract.Kind == AdSlotKind.Eisflaeche ? 0 : 1];
                    DrawLogo(s, AdSlotKind.Bande, contract.Sponsor, x, y);
                    break;
                case AdSlotKind.Trikot:
                    DrawLogo(s, AdSlotKind.Trikot, contract.Sponsor, JerseyLogo.X, JerseyLogo.Y);
                    break;
                case AdSlotKind.Fernsehen:
                    DrawLogo(s, AdSlotKind.Fernsehen, contract.Sponsor, TvLogo.X, TvLogo.Y);
                    break;
            }
        }
    }

    private void DrawSelection(Surface s)
    {
        // [ORIGINAL] 0x2B3FD, 0x2B470: Bei beiden Eistafeln, auch gesperrt, ist das ganze Zuschauerfeld gerahmt.
        if (_iceArea)
            s.Outline(IceFrame, FrameRed);
        if (_slot is not { } slot)
            return;
        var frame = slot.Kind switch
        {
            AdSlotKind.Bande => BoardRect(slot.Index),
            AdSlotKind.Trikot => JerseyFrame,
            AdSlotKind.Eisflaeche => IceBoardRect(0),
            AdSlotKind.Eisflaeche2 => IceBoardRect(1),
            _ => TvFrame,
        };
        s.Outline(frame, FrameRed);
    }

    /// <summary>Text im Angebots-/Vertragsfeld: x links, Grundlinie wie im Aufruf 0x30:0x885.</summary>
    public readonly record struct PanelText(int X, int Baseline, string Text);

    /// <summary>Logo eines Partners auf seinen Flächen.</summary>
    private sealed record PlacedAd(AdSlotKind Kind, int Sponsor, IReadOnlyList<int> Boards);

    private sealed record DeclinedAd(PlacedAd Ad, long Income);

    /// <summary>Texte und Logo im Feld.</summary>
    private sealed record PanelContent(IReadOnlyList<PanelText> Texts, (AdSlotKind Kind, int Sponsor)? Logo);

    private PanelContent CurrentPanel(GameState game) => _keptPanel ?? new([.. PanelTextsOf(game)], PanelLogoOf(game));

    /// <summary>
    /// Inhalt des Feldes unten nach em.exe 0x2A9AD. Modus 0 (Zeigen auf eine Fläche, 0x2B633): Vertrag der Fläche, sonst
    /// „Diese Werbefläche ist noch unbefleckt.“ Modus 1 (nach dem Klick, 0x2BE95): Angebotssatz des Partners – auch wenn die
    /// Fläche belegt ist oder Banden fehlen (dann nur ohne „Annehmen“, 0x2BF86) –, sonst „Es liegt momentan kein
    /// Angebot vor...“. Gesperrte Eistafeln (0x2B589) bleiben leer. Nach einer Verhandlung steht der alte Inhalt (<see cref="_keptPanel"/>).
    /// </summary>
    public IEnumerable<PanelText> PanelTexts() => CurrentPanel(Game).Texts;

    private IEnumerable<PanelText> PanelTextsOf(GameState game)
    {
        var ads = game.Finances.Ads(game.ActiveManager);
        if (_slot is not { } slot || !game.Finances.IsAdSlotAvailable(game.ActiveManager, slot))
            yield break;
        var offerMode = Cursor >= 0;
        string name;
        var cancellable = false;
        int months, option, boards;
        long amount;
        if (offerMode)
        {
            name = Sponsor.For(slot.Kind)[Cursor].Name;
            if (ads.OfferFrom(slot.Kind, Cursor) is not { } offer)
            {
                yield return new(LabelX, NameLine, name);
                yield return new(LabelX, DurationLine, "Es liegt momentan kein Angebot vor...");
                yield break;
            }
            (months, option, boards, amount) = (offer.Months, offer.OptionMonths, offer.Boards, offer.MonthlyAmount);
        }
        else
        {
            if (ads.ContractAt(slot) is not { } contract)
            {
                yield return new(LabelX, DurationLine, "Diese Werbefläche ist noch unbefleckt.");
                yield break;
            }
            name = contract.Partner.Name;
            // [ORIGINAL] 0x2AD15: im Vertrag die Zahl der Banden desselben Partners.
            (months, option, boards, amount) = (contract.MonthsLeft, contract.OptionMonths, contract.Boards.Count, contract.MonthlyAmount);
            cancellable = contract.Cancellable;
        }

        yield return new(LabelX, NameLine, name);
        yield return new(LabelX, DurationLine, "Dauer");
        // [ORIGINAL] 0x2AB6F–0x2AC27: „: n“, mit Option „ - n+Option“, „ Monat“ und „e“ bei n > 1 oder Option.
        var duration = $": {months}" + (option > 0 ? $" - {months + option}" : "") + " Monat" + (months > 1 || option > 0 ? "e" : "");
        yield return new(ValueX, DurationLine, duration);
        // [ORIGINAL] 0x2AC5A–0x2AC82: im Vertrag „! Option !“, wenn die Laufzeit abgelaufen ist (+0x05 = 0) und eine Option besteht
        // (+0x06 & 0x7F ≠ 0); dann entfällt der Kündbar-Zweig (jmp 0x2ACAE). Erst danach (0x2AC84) „Kündbar.“ (Bit 0x80 der Option,
        // gesetzt beim Aufstieg 0x2713F) bei x 275.
        if (!offerMode && option > 0 && months == 0)
            yield return new(NoteX, DurationLine, "! Option !");
        else if (!offerMode && cancellable)
            yield return new(NoteX, DurationLine, "Kündbar.");
        if (slot.Kind == AdSlotKind.Bande)
        {
            yield return new(LabelX, BoardsLine, "Banden");
            yield return new(ValueX, BoardsLine, $": {boards}");
        }
        yield return new(LabelX, AmountLine, offerMode ? "Angebot" : "Prämie");
        var money = GameState.FormatMoney(amount);
        if (money.EndsWith(" DM", StringComparison.Ordinal))
            money = money[..^3];
        yield return new(ValueX, AmountLine, $": {money} DM  pro Monat");
    }

    /// <summary>Logo im Feld: Modus 1 immer der geblätterte Partner, Modus 0 der Vertragspartner (0x2AA03).</summary>
    private (AdSlotKind Kind, int Sponsor)? PanelLogoOf(GameState game)
    {
        if (_slot is not { } slot || !game.Finances.IsAdSlotAvailable(game.ActiveManager, slot))
            return null;
        if (Cursor >= 0)
            return (slot.Kind, Cursor);
        return game.Finances.Ads(game.ActiveManager).ContractAt(slot) is { } contract ? (contract.Kind, contract.Sponsor) : null;
    }

    private void DrawOfferPanel(Surface s, GameState game)
    {
        var me = game.ActiveManager;
        // [ORIGINAL] 0x2B6AD setzt die Umrandung bei jedem Wechsel der Fläche auf Farbe 0x18, 0x2B719 färbt sie nach dem Klick
        // (Zustand [0x5A16] = 1) weiß (7), noch vor der Prüfung der Option (0x2B75F): auch bei Verlängerungsfrage und Absage und danach
        // bis zum nächsten Wechsel (0x2B40A). Video 6:40/6:44 hell, 6:20/6:24 gelb.
        s.Outline(LogoBox, _boxMarked ? BrowseBorder : BoxBorder);
        if (Roll is { Moves: true } roll && _slot is { } rolling)
        {
            // [ORIGINAL] 0x2A9BD–0x2A9E6 löscht Texte und Knöpfe, bevor das Logo rollt; sie erscheinen erst danach.
            DrawRollingLogo(s, roll, rolling.Kind);
            // [ORIGINAL] Ein Drücken während der Bewegung wertet 0x4BEBD erst danach aus und wartet dann auf das Loslassen (0x2BA93–0x2BAA6).
            // Die Knöpfe sind deshalb schon angemeldet, obwohl sie noch nicht zu sehen sind.
            if (CurrentOffer(game) is not null)
                s.Buttons.Add(AcceptButton);
            if (CanShowInfo())
                s.Buttons.Add(InfoButton);
            DrawArrows(s);
            return;
        }
        var panel = CurrentPanel(game);
        if (panel.Logo is { } logo)
            // [ORIGINAL] 0x2AA6B: 35 × 25 aus kb\11, Spalte 0 (Firmen) bzw. 35 (Sender), Zeile 25 · Logo, nach (100|179).
            s.Blit(Assets.Image(Logos), new Rect(LogoColumn(logo.Kind), LogoStrip * logo.Sponsor, LogoArea.W, LogoStrip), LogoArea.X, LogoArea.Y);
        else if (_slot is { } slot && game.Finances.IsAdSlotAvailable(me, slot) && Cursor < 0)
            s.Fill(LogoArea, Colors.Black); // [ORIGINAL] 0x2AB1F: leere Fläche
        DrawArrows(s);

        foreach (var text in panel.Texts)
            CompetitionWidgets.Centered(s, Assets.Mini, text.X, text.X, text.Baseline, text.Text, PanelTextColor, null, left: true);

        if (CurrentOffer(game) is not null)
            Button(s, AcceptButton, "Annehmen");
        if (CanShowInfo())
            Button(s, InfoButton, "Info");
    }

    /// <summary>Knopf aus kb\2 mit heller Schrift wie im Video.</summary>
    private void Button(Surface s, Rect r, string text)
    {
        Widgets.ButtonFace(s, Assets, r, transparent: null);
        s.TextCentered(Assets.Mini, r.X + r.W / 2, r.Y + 4, text, ButtonText);
    }

    /// <summary>
    /// Pfeilpaar aus kb\4 mit Rahmen (0x2B2CE/0x2B300); der gedrückte Pfeil kommt aus <see cref="UI.ArrowPair"/> (0x120:0x3E).
    /// </summary>
    private void DrawArrows(Surface s)
    {
        s.Blit(Assets.Image(4), new Rect(20, 0, 10, 17), ArrowFrame.X + 1, ArrowFrame.Y + 1);
        s.Outline(ArrowFrame, BoxBorder);
        _arrows.Draw(s, Assets.Image(ArrowPair.Image));
    }

    private void DrawTotals(Surface s, GameState game)
    {
        var mini = Assets.Mini;
        s.HLine(90, 213, 221, LineColor);
        var income = OpenDecline?.Income ?? game.MonthlyIncome(game.ActiveManager);
        var expenses = game.MonthlyExpenses(game.ActiveManager);
        // [ORIGINAL] Datei 0x2AED2–0x2AFF7, alle Texte Farbe 0 ohne Schatten: „Einnahmen“/„Ausgaben“ ab x 95 (Grundlinie 223/231),
        // Hilfsfunktion Datei 0x2A5F5: „:“ ab x 0x89, Betrag + „ DM“ rechtsbündig bis x 0xC6; „Saldo  :“ ab x 0xDB und der Saldo
        // linksbündig ab x 0xFE (Grundlinie 227). [APPROX] Die Mindestbreite DGROUP 0x374 = 7 der Geldausgabe (Datei 0x2AEFC)
        // ist nicht nachgebaut; sie verschiebt nur kurze linksbündige Saldi.
        Line(95, 223, "Einnahmen", income);
        Line(95, 231, "Ausgaben", expenses);
        CompetitionWidgets.Left(s, mini, 0xDB, 227, "Saldo  :", PanelTextColor);
        CompetitionWidgets.Left(s, mini, 0xFE, 227, GameState.FormatMoney(income - expenses), PanelTextColor);

        void Line(int x, int baseline, string label, long amount)
        {
            CompetitionWidgets.Left(s, mini, x, baseline, label, PanelTextColor);
            CompetitionWidgets.Left(s, mini, 0x89, baseline, ":", PanelTextColor);
            var text = GameState.FormatMoney(amount);
            CompetitionWidgets.Left(s, mini, 0xC6 - mini.Measure(text), baseline, text, PanelTextColor);
        }
    }

    private void DrawInfo(Surface s, Sponsor company)
    {
        var mini = Assets.Mini;
        s.Buttons.Cover();
        // [ORIGINAL] Fenster 0x0B155 mit (30, 90, 290, 150), Farbe 0, ohne Kacheln (Datei 0x2BD26–0x2BD44): erhabener Kasten ab (x + 2 | y + 3), die Ecken
        // in der Farbe des Bildpunkts (x + 5 | y + 5) darunter (Datei 0x0B403–0x0B436).
        RaisedBox.Draw(s, InfoWindow.X + 2, InfoWindow.Y + 2, InfoWindow.Right + 1, InfoWindow.Bottom + 1,
            s.Pixels[(InfoWindow.Y + 4) * Surface.Width + InfoWindow.X + 5], Colors.Black);
        // [ORIGINAL] Datei 0x2BD67–0x2BDE0: zentriert in x 30–290, Grundlinie 100, die Zeilen k = 1 … 4 auf 105 + 8 · k.
        CompetitionWidgets.Centered(s, mini, 30, 290, 100, "Firmen-Info: " + company.InfoTitle, InfoTitle, InfoShadow);
        for (var i = 0; i < company.Info.Count; i++)
            CompetitionWidgets.Centered(s, mini, 30, 290, 113 + 8 * i, company.Info[i], InfoText, InfoShadow);
    }
}

/// <summary>Anmeldung im Hauptmenü (Manager → Werbung).</summary>
internal static class AdvertisingMenuEntries
{
    [MenuEntry("Werbung")]
    private static Screen Open(ScreenHost host, Screen back) => new AdvertisingScreen(host, back);
}
