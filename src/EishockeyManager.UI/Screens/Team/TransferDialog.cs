using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Dialoge des Transfer-Bildschirms im Stil der Vertragsverhandlung (<see cref="TeamUi.DialogFrame"/>).
/// [APPROX] Lage und Aufbau sind nur für die Talentsuche im Video belegt („LetsShow“, ca. 11:15);
/// Kauf, Leihe, Verkauf und Gebote nutzen die Texte aus em.exe.
/// </summary>
public sealed class TransferDialog
{
    public enum DialogKind { Buy, Loan, Sale, Bid, Talent, Offer, Subsidy, Seller, Unfair }

    public enum Outcome { None, Confirm, Cancel }

    public static readonly Rect Box = new(76, 80, 168, 72);

    /// <summary>Fragefenster (Video „LetsShow“, ca. 11:15): oranger Rahmen, zwei „?“-Felder, Trennlinie über den Knöpfen.</summary>
    public static readonly Rect QuestionBox = OriginalDialog.Window;

    /// <summary>
    /// Kauf- und Leihfenster: Rahmen (2 | 29)–(166 | 71), Schatten bis x 168 / y 73 (äußere Ecken in Füllfarbe), also links über der Kaderliste, nicht mittig.
    /// [ORIGINAL] DOSBox-Sitzung 2, `file40_08` (VALLIERE kaufen), `file40_09` (leihen), `file35_2` (A377).
    /// </summary>
    public static readonly Rect BuyBox = new(2, 29, 165, 43);

    /// <summary>
    /// Beginn der Eingabe unter „Ihr Angebot:“ (Kauf und Leihe). [ORIGINAL] Datei 0x47242–0x47271: Eingabe 0x0BAFB bei (0x0B | Grundlinie
    /// 0x42), höchstens 7 Ziffern, Farbe 1; die Marke steht bei x + 2 … x + 4, y 62 … 66 (Datei 0x0BDB7–0x0BDD0).
    /// </summary>
    public const int AmountX = 11, AmountY = 62;

    /// <summary>Höchstzahl der Ziffern eines Gebots (Datei 0x47257).</summary>
    public const int AmountDigits = 7;

    /// <summary>Fragefenster (Talentsuche, Sponsorzuschuss, Frage an den Verkäufer, unfaires Gebot) statt Verhandlungsdialog?</summary>
    public bool IsQuestion => Kind is DialogKind.Talent or DialogKind.Subsidy or DialogKind.Seller or DialogKind.Unfair;

    /// <summary>Angebotsfenster 0x491F9 (unaufgefordertes Angebot, Argument 1, bzw. Angebot für einen Spieler auf dem Markt, Argument 0)?</summary>
    public bool IsOfferWindow => Kind is DialogKind.Offer or DialogKind.Bid;

    private bool IsBuyOrLoan => Kind is DialogKind.Buy or DialogKind.Loan;

    /// <summary>Kauf und Leihe haben im Original keine Knöpfe (nur Eingabe und Enter bzw. Esc / rechte Maustaste), A377.</summary>
    public Rect ConfirmButton => IsBuyOrLoan ? new Rect(0, 0, 0, 0) : IsOfferWindow ? Widgets.ButtonRect(90, OfferBox.Y + 54)
        : IsQuestion ? OriginalDialog.LeftButton : Widgets.ButtonRect(Box.X + 12, Box.Y + 55);
    public Rect CancelButton => IsBuyOrLoan ? new Rect(0, 0, 0, 0) : IsOfferWindow ? Widgets.ButtonRect(11, OfferBox.Y + 54)
        : IsQuestion ? OriginalDialog.RightButton : Widgets.ButtonRect(Box.X + 99, Box.Y + 55);

    /// <summary>
    /// Angebotsfenster 0x491F9 (unaufgefordertes Angebot). [ORIGINAL] Rahmen über 0x490DE mit y = 0 und Höhe 0x47: x 2 … 0xA8,
    /// y 0x1C … 0x63 (wie die Vertragsverhandlung beim Kauf, <see cref="ContractDialog.Top"/>, nur 4 Pixel höher). Wie
    /// <see cref="BuyBox"/> (gleicher Aufruf 0xB155 mit x 2 … 0xA8, `file40_08`) und das Verhandlungsfenster (`file46_3`) beginnt der
    /// Rahmen bei x 2, Breite 165; der Schatten reicht bis x 0xA8 (vorher x 1, Breite 166). [APPROX] Kein
    /// DOSBox-Bild dieses Fensters.
    /// </summary>
    public static readonly Rect OfferBox = new(2, 29, 165, 71);

    /// <summary>[ORIGINAL] Mitte des Titels aus 0x490DE: zwischen x 6 und 0xA3 (Datei 0x491C4–0x491DA).</summary>
    private const int TitleCenter = (6 + 0xA3) / 2;

    /// <summary>[ORIGINAL] Linie unter dem Titel: (6 | 0x2B)–(0xA3 | 0x2B), Farbe 7 (Datei 0x4917B–0x4919A).</summary>
    private static void TitleLine(Surface s) => s.HLine(6, 0x2B, 0xA3 - 6 + 1, Colors.White);

    private string _edit = "";

    /// <summary>Name des gefragten Managers (nur <see cref="DialogKind.Talent"/>).</summary>
    private string _managerName = "";

    private TransferDialog(DialogKind kind) => Kind = kind;

    public DialogKind Kind { get; }
    public TransferListing? Listing { get; private set; }
    public TransferBid? Bid { get; private set; }
    public Player? Player { get; private set; }

    /// <summary>Gebotener Betrag (Kauf, Leihe): die getippten Ziffern, 0 ohne Eingabe.</summary>
    public long Amount { get; private set; }

    /// <summary>Ablöse bzw. Preis zur Anzeige.</summary>
    public long Price { get; private init; }

    public static TransferDialog ForBuy(TransferListing listing, bool loan) => new(loan ? DialogKind.Loan : DialogKind.Buy)
    {
        Listing = listing,
        Player = listing.Player,
        Price = loan ? listing.LoanFee : listing.Price,
    };

    /// <summary>
    /// [REMAKE] Nur für Altstände: Spieler, der auf dem Transfermarkt steht und noch im Kader geführt wird. Sonst geht ein Spieler ohne Fenster
    /// auf den Markt.
    /// </summary>
    public static TransferDialog ForSale(TransferListing listing) => new(DialogKind.Sale)
    {
        Player = listing.Player,
        Listing = listing,
        Price = listing.Price,
    };

    public static TransferDialog ForBid(TransferBid bid) => new(DialogKind.Bid)
    {
        Bid = bid,
        Listing = bid.Listing,
        Player = bid.Listing.Player,
        Price = bid.Amount,
    };

    /// <summary>Unaufgefordertes Angebot (Bit 0x40) für einen Spieler des eigenen Kaders.</summary>
    public static TransferDialog ForUnsolicited(UnsolicitedOffer offer) => new(DialogKind.Offer)
    {
        Offer = offer,
        Player = offer.Player,
        Price = offer.Amount,
    };

    /// <summary>Unaufgefordertes Angebot im Fenster (nur <see cref="DialogKind.Offer"/>).</summary>
    public UnsolicitedOffer? Offer { get; private set; }

    /// <summary>
    /// Frage nach dem Sponsorzuschuss nach einem Kauf vom Computermarkt. [ORIGINAL] Datei 0x063BE: Frage 0x4C246 mit den Zeilen
    /// „Nehmen Sie einen Sponsor-“ (DGROUP 0x12DD), „zuschuß von“ (0x12E1) und Betrag + „ DM an ?“ (0x14D9), Knöpfe
    /// „Aber immer!“ (0x1311) und „Lieber nicht.“ (0x1315). [APPROX] Fenster wie die Talentsuche, Titel = Name des Managers
    /// (0x4C246 erhält den Manager [0xA70E]); kein Videobeleg.
    /// </summary>
    public static TransferDialog ForSubsidy(SponsorSubsidyOffer offer) => new(DialogKind.Subsidy)
    {
        Subsidy = offer,
        Price = offer.Amount,
    };

    /// <summary>Angebotener Sponsorzuschuss (nur <see cref="DialogKind.Subsidy"/>).</summary>
    public SponsorSubsidyOffer? Subsidy { get; private set; }

    /// <summary>
    /// Frage an den verkaufenden Manager (A258). [ORIGINAL] Datei 0x47655–0x47743: „Nehmen Sie das
    /// Angebot (Betrag DM)“ / „für Name an ?“, Knöpfe „Na gut.“ / „Nein !“. Fragefenster als Baustein 0x4C246 (<see cref="OriginalDialog"/>)
    /// mit dem Namen des gefragten Managers als Überschrift. [APPROX] Kein Videobeleg.
    /// </summary>
    public static TransferDialog ForSeller(SellerQuestion question) => new(DialogKind.Seller)
    {
        Question = question,
        Listing = question.Listing,
        Player = question.Listing.Player,
        Price = question.Offer,
    };

    /// <summary>Offene Frage an den Verkäufer (nur <see cref="DialogKind.Seller"/>).</summary>
    public SellerQuestion? Question { get; private set; }

    /// <summary>
    /// Unfaires Gebot an einen anderen Manager. [ORIGINAL] Datei 0x475DD–0x4764B: Fragefenster 0x4C246 (Modus 1) mit dem Namen des Verkäufers,
    /// „Dieser Betrag ist“ / „nicht erlaubt (unfair) !“ (DGROUP 0xD90/0xD94), Knöpfe „Nie“ (0x12CD) und „Nein“ (0x12D1). Die Antwort wertet
    /// das Original nicht aus (Datei 0x4764E): Beide Knöpfe lehnen das Gebot ab.
    /// </summary>
    public static TransferDialog ForUnfair(TransferListing listing) => new(DialogKind.Unfair)
    {
        Listing = listing,
        Player = listing.Player,
    };

    /// <summary>
    /// Rückfrage zur Talentsuche mit dem Preis (<see cref="FinanceModule.TalentSearchPrice"/>, gewürfelt Datei 0x3EEAB). [ORIGINAL] Überschrift
    /// ist der Name des Managers am Zug: Datei 0x46969–0x46971 übergibt DGROUP 0xA70E an das Fragefenster 0x4C246.
    /// </summary>
    public static TransferDialog ForTalent(Manager manager, long price) =>
        new(DialogKind.Talent) { Price = price, _managerName = manager.Name };

    /// <summary>
    /// [REMAKE] Verweise nach einem Rücksprung der Session im neuen Spielstand auflösen (<see cref="TransferReferences"/>); Betrag und
    /// laufende Eingabe bleiben. False, wenn es Spieler, Markt-Platz oder Angebot dort nicht gibt: Das Fenster ist dann hinfällig.
    /// </summary>
    internal bool Reattach(GameState game)
    {
        var (listing, bid, player, offer, subsidy, question) = (Listing, Bid, Player, Offer, Subsidy, Question);
        Listing = listing is null ? null : game.Find(listing);
        Bid = bid is null ? null : game.Find(bid);
        Player = player is null ? null : game.Squads.FindPlayer(player.Id);
        Offer = offer is null ? null : game.Find(offer);
        Subsidy = subsidy is null ? null : game.Find(subsidy);
        Question = question is null ? null : game.Find(question);
        return (listing is null || Listing is not null) && (bid is null || Bid is not null) && (player is null || Player is not null)
            && (offer is null || Offer is not null) && (subsidy is null || Subsidy is not null) && (question is null || Question is not null);
    }

    private string ConfirmText => Kind switch
    {
        DialogKind.Sale or DialogKind.Offer or DialogKind.Bid => "Verkaufen",
        DialogKind.Talent or DialogKind.Subsidy => "Aber immer!",
        DialogKind.Seller => "Na gut.",
        DialogKind.Unfair => "Nie",
        _ => "Mach' ich!",
    };

    private string CancelText => Kind switch
    {
        DialogKind.Sale or DialogKind.Offer or DialogKind.Bid => "Behalten",
        DialogKind.Talent or DialogKind.Subsidy => "Lieber nicht.",
        DialogKind.Seller => "Nein !",
        DialogKind.Unfair => "Nein",
        _ => "Abbruch",
    };

    public Outcome Update(InputState input, Assets assets)
    {
        if (IsBuyOrLoan)
            return UpdateAmount(input);

        if (input.Pressed(Key.Escape) || input.RightClick || input.Clicked(CancelButton))
            return Outcome.Cancel;
        if (input.Clicked(ConfirmButton) || input.Pressed(Key.Enter))
            return Outcome.Confirm;
        return Outcome.None;
    }

    /// <summary>
    /// Eingabe des Gebots. [ORIGINAL] Die Eingabe 0x0BAFB beginnt sofort und leer; Enter bietet, Esc leert (Datei 0x0BBEF). Ein leeres Gebot
    /// oder 0 beendet den Vorgang ohne Meldung und ohne Sperre (Datei 0x472B3, 0x474EE, 0x47AED). [REMAKE] Vertragslose Spieler kosten
    /// nichts, für sie gilt 0 als Gebot; die rechte Maustaste bricht ab (das Original liest hier nur die Tastatur).
    /// </summary>
    private Outcome UpdateAmount(InputState input)
    {
        foreach (var ch in input.Text)
            if (char.IsAsciiDigit(ch) && _edit.Length < AmountDigits)
                _edit += ch;
        if (input.Pressed(Key.Backspace) && _edit.Length > 0)
            _edit = _edit[..^1];
        Amount = long.TryParse(_edit, out var value) ? value : 0;
        if (input.Pressed(Key.Escape) || input.RightClick)
            return Outcome.Cancel;
        if (!input.Pressed(Key.Enter))
            return Outcome.None;
        return Amount > 0 || Listing!.IsFreeAgent ? Outcome.Confirm : Outcome.Cancel;
    }

    public void Draw(Surface s, Assets a)
    {
        s.Buttons.Cover();
        if (IsQuestion)
        {
            DrawQuestion(s, a);
            return;
        }
        if (IsOfferWindow)
        {
            DrawOffer(s, a);
            return;
        }
        var mini = a.Mini;
        var b = IsBuyOrLoan ? BuyBox : Box;
        var cx = b.X + b.W / 2;
        TeamUi.DialogFrame(s, b);
        // [ORIGINAL] Kauf und Leihe rufen 0x490DE (Datei 0x47205): Titel mittig zwischen x 6 und 0xA3, Linie (6 | 0x2B)–(0xA3 | 0x2B), Farbe 7.
        TeamUi.DialogTitle(s, a, IsBuyOrLoan ? TitleCenter : cx + 1, b.Y + 5, Kind switch
        {
            DialogKind.Buy => Player!.Name + " kaufen",
            DialogKind.Loan => Player!.Name + " leihen",
            DialogKind.Bid => "ANGEBOT von " + Bid!.Buyer.Name,
            _ => "Transfermarkt",
        });
        if (IsBuyOrLoan)
            TitleLine(s);
        else
            s.HLine(b.X + 4, b.Y + 14, b.W - 8, Colors.White);

        switch (Kind)
        {
            case DialogKind.Buy or DialogKind.Loan:
                // [ORIGINAL] Nur Titel, Linie und „Ihr Angebot:“ in der großen Schrift, darunter die Eingabemarke (A377);
                // keine Zeilen „…, n Jahre alt“, „ABLÖSESUMME“/„LEIHGEBÜHR“ und keine Knöpfe.
                s.Text(a.Flow, b.X + 9, b.Y + 19, "Ihr Angebot:", Colors.White);
                var x = s.Text(mini, AmountX, AmountY, _edit, 1);
                s.Fill(new Rect(x + 2, AmountY, 3, 5), 1);
                break;
            case DialogKind.Sale:
                s.TextCentered(mini, cx, b.Y + 18, $"{Player!.Name}, {Player.Age} Jahre alt", Colors.White);
                s.Text(mini, b.X + 6, b.Y + 27, "Ablöse:", Colors.White);
                s.Text(mini, b.X + 84, b.Y + 27, GameState.FormatMoney(Price), Colors.White);
                s.TextCentered(mini, cx, b.Y + 39, "Steht auf dem Transfermarkt.", Colors.White);
                break;
        }

        // Kauf und Leihe haben im Original keine Knöpfe: nichts bei (0 | 0) zeichnen
        if (IsBuyOrLoan) return;
        TeamUi.DialogButton(s, a, ConfirmButton.X, ConfirmButton.Y, ConfirmText);
        TeamUi.DialogButton(s, a, CancelButton.X, CancelButton.Y, CancelText);
    }

    /// <summary>
    /// Angebotsfenster nach em.exe 0x491F9 (Argument 4 = 1, Aufruf 0x46EA5). [ORIGINAL] Titel 0x490DE: „Manager“ (DGROUP 0xC74)
    /// + Name, zentriert 6 … 0xA3, Grundlinie y 0x28, Farbe 0x0A mit Schatten 0x1C, Linie y 0x2B; „ANGEBOT von &lt;Verein&gt; :“
    /// bei (7 | 0x34), Betrag mit „ DM“ zentriert 4 … 0xA6 bei y 0x3C; „ABLÖSESUMME :“ bei (7 | 0x44), darunter „keine“ (y 0x4C);
    /// Knöpfe „Behalten“ (0x0B | 0x53) und „Verkaufen“ (0x5A | 0x53), Textfarbe 7. Bei einem Angebot für einen Spieler auf dem
    /// Markt (Argument 0, Aufruf 0x473FF) steht unter „ABLÖSESUMME :“ statt „keine“ der Rest Angebot − Angebot / 7 · Restlaufzeit
    /// (0x49332–0x49371, <see cref="TransferMarket.TransferFee"/>), der beim Verkauf gutgeschrieben wird. Grundlinien wie beim Verhandlungsfenster
    /// auf die Oberkante der Schrift umgerechnet (Mini 4, Titel 6 Pixel darüber). [APPROX] Kein Videobeleg; Lage nur aus dem Code.
    /// </summary>
    private void DrawOffer(Surface s, Assets a)
    {
        var mini = a.Mini;
        var b = OfferBox;
        TeamUi.DialogFrame(s, b);
        TeamUi.DialogTitle(s, a, TitleCenter, 0x28 - 6, "Manager " + Player!.Name);
        TitleLine(s);
        var buyer = Kind == DialogKind.Bid ? Bid!.Buyer : Offer!.Buyer;
        s.Text(mini, 7, 0x34 - 4, "ANGEBOT von " + buyer.Name + " :", Colors.White);
        s.TextCentered(mini, (4 + 0xA6) / 2, 0x3C - 4, GameState.FormatMoney(Price), Colors.White);
        s.Text(mini, 7, 0x44 - 4, "ABLÖSESUMME :", Colors.White);
        var fee = Kind == DialogKind.Bid ? GameState.FormatMoney(TransferMarket.TransferFee(Bid!)) : "keine";
        s.TextCentered(mini, (4 + 0xA6) / 2, 0x4C - 4, fee, Colors.White);
        TeamUi.DialogButton(s, a, CancelButton.X, CancelButton.Y, CancelText);
        TeamUi.DialogButton(s, a, ConfirmButton.X, ConfirmButton.Y, ConfirmText);
    }

    /// <summary>
    /// Fragefenster der Talentsuche („LetsShow“, Video ca. 11:15), des Sponsorzuschusses und der Frage an den Verkäufer als Baustein
    /// <see cref="OriginalDialog"/> (A376, A378, A379). [ORIGINAL] Aufbau und Lage der Frage
    /// 0x4C246 (<c>re-meldungen.md</c> §C): „?“-Felder bei x 83 und 212, y 112, untere Linie einfarbig, Knöpfe 94/164 | 166.
    /// </summary>
    private void DrawQuestion(Surface s, Assets a) => AsDialog().Draw(s, a);

    private string Title => Kind switch
    {
        DialogKind.Talent => _managerName,
        DialogKind.Subsidy => Subsidy!.Manager.Name,
        DialogKind.Seller => Question!.Seller.Name,
        DialogKind.Unfair => Listing!.Seller!.Name,
        _ => "ANGEBOT von " + Bid!.Buyer.Name,
    };

    /// <summary>Frage als Baustein: Überschrift, drei Zeilen, links Zusage (Zeile 4), rechts Absage (Zeile 5).</summary>
    public OriginalDialog AsDialog()
    {
        string[] lines = Kind switch
        {
            DialogKind.Talent => ["Möchten Sie, daß Ihr 'Spion'", "für Sie auf Talentsuche geht?", "Preis: " + GameState.FormatMoney(Price)],
            DialogKind.Subsidy => ["Nehmen Sie einen Sponsor-", "zuschuß von", GameState.FormatMoney(Price) + " an ?"],
            DialogKind.Seller => [$"Nehmen Sie das Angebot ({GameState.FormatMoney(Price)})", $"für {Player!.Name} an ?"],
            DialogKind.Unfair => TransferMarket.Message(TransferResult.Unfair),
            _ => ["Nehmen Sie das Angebot", $"({GameState.FormatMoney(Price)}) für", Player!.Name + " an ?"],
        };
        return new OriginalDialog(OriginalDialogKind.Question, Title, lines[0], lines[1], lines.Length > 2 ? lines[2] : "",
            ConfirmText, CancelText);
    }
}
