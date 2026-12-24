using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Transfer (Hauptmenü → Mannschaft → Transfer). Vermessen aus dem UI-Video (ca. 10:57–11:20):
/// links der eigene Kader (ART NAME SP STÄRKEN TO E), rechts die Transferliste mit Kaufpreis (K) und Leihgebühr (L),
/// unten Kontostand, Schulden, Anlagen, Saldo und der Knopf „Talent“.
/// </summary>
/// <remarks>
/// Bedienung: Name in der Transferliste = Spielerinfo; Preis (K) = kaufen, (L) = leihen; eigener Spieler = verkaufen
/// bzw. vom Markt nehmen. [APPROX] Kauf-, Verkaufs- und Gebotsdialoge sind im Video nicht zu sehen; sie folgen
/// der Vertragsverhandlung und nutzen die Texte aus em.exe.
/// </remarks>
public sealed class TransferScreen : Screen
{
    public static readonly Rect SquadWindow = new(1, 14, 168, 209);
    public static readonly Rect ListWindow = new(175, 14, 144, 209);
    public const int HeaderY = 19; // [ORIGINAL] vermessen an DOSBox `pixel_transfer`
    public const int FirstRowY = 29;
    public const int RowPitch = 6;
    public const int StatusY = 213;

    public const int ListHeaderY = 30;
    public const int FirstEntryY = 40;
    public const int EntryPitch = 16;
    public const int ListLeft = 181;
    public const int ListRight = 313;

    public static readonly Rect TalentButton = new(261, 226, Widgets.ButtonWidth, Widgets.ButtonHeight);

    /// <summary>Zeile „Name“ eines Eintrags der Transferliste.</summary>
    public static Rect EntryNameRow(int i) => new(ListLeft - 2, FirstEntryY - 1 + EntryPitch * i, ListRight - ListLeft + 4, RowPitch);

    /// <summary>Kaufpreis (K) eines Eintrags.</summary>
    public static Rect EntryBuy(int i) => new(ListLeft - 2, FirstEntryY + 5 + EntryPitch * i, 70, RowPitch + 1);

    /// <summary>Leihgebühr (L) eines Eintrags.</summary>
    public static Rect EntryLoan(int i) => new(ListLeft + 68, FirstEntryY + 5 + EntryPitch * i, ListRight - ListLeft - 66, RowPitch + 1);

    public static int SquadRowAt(int y) => y < FirstRowY - 1 ? -1 : (y - FirstRowY + 1) / RowPitch;

    private readonly Screen _back;
    private readonly MessageBox _message;
    private readonly PlayerInfoPopup _info = new();
    private TransferDialog? _dialog;
    private readonly Queue<string[]> _messages = new();
    // Kauf nach der Annahme: Vertragsverhandlung 0x4A1DB (Aufruf 0x4786A), dann Abschluss oder „findet nicht statt“.
    private TransferPurchase? _purchase;
    private ContractDialog? _contract;
    private int _mouseX = -1, _mouseY = -1;
    private int _version; // Stand der Session, zu dem Fenster und Kauf gehören

    public TransferScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _version = host.View.Version;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    /// <summary>Spielstand für Eingaben und Abfragen außerhalb von <see cref="Draw(Surface, GameView)"/> (nur lesen).</summary>
    private GameState Game => Host.View.Game;
    private Manager Manager => Game.ActiveManager;
    private Club Club => TeamUi.OwnClub(Host.View);
    private TransferMarket Market => Game.Transfers.TransferMarket;

    /// <summary>Offener Dialog (Kauf, Leihe, Verkauf, Gebot, Talentsuche) oder null.</summary>
    public TransferDialog? Dialog => _dialog;

    public PlayerInfoPopup Info => _info;

    /// <summary>Verhandlungsfenster nach einem angenommenen Kauf (oder null).</summary>
    public ContractDialog? Contract => _contract;

    /// <summary>Text der Statuszeile unter der Maus (Herkunft eines Markt-Spielers bzw. Hinweiszeile 0x41683 des Kaders).</summary>
    public string? Status => StatusText(Club, TeamUi.Rows(Club), Market.Listings);

    /// <summary>Offene Meldung (z. B. „Der Transfer findet nicht statt.“).</summary>
    public MessageBox Message => _message;

    /// <summary>
    /// [REMAKE] Offenes Fenster und laufenden Kauf nach einem Wechsel des Spielstandobjekts (Rücksprung der Session) neu auflösen; was
    /// es im neuen Stand nicht gibt, schließt. Vor jeder Eingabe und jedem Bild; ändert nur den Bildschirm.
    /// </summary>
    private void Reattach(GameView view)
    {
        if (view.Version == _version)
            return;
        _version = view.Version;
        if (_dialog is { } dialog && (view.GameOrNull is not { } game || !dialog.Reattach(game)))
            _dialog = null;
        if (_purchase is { } purchase && (_purchase = view.GameOrNull?.Find(purchase)) is null)
            _contract = null;
    }

    // A731: Öffnen ändert keinen Zustand; das Angebotsfenster erscheint erst beim Anklicken (OpenBid, Datei 0x47347).
    private void OpenBid(GameActions actions, TransferBid bid)
    {
        actions.Do(game => game.Transfers.TransferMarket.RollBid(game, bid)); // [ORIGINAL] Wurf der Höhe beim Anklicken (Datei 0x47347–0x47379)
        _dialog = TransferDialog.ForBid(bid);
    }

    /// <summary>
    /// Texte der Transferliste, die das Original über die Kurzmeldung 0x0C0B8 zeigt (ohne Knopf, schließt von selbst):
    /// [ORIGINAL] Datei 0x46A4D „genug Geld“, 0x47106 „Schon 3 Spieler auf“, 0x472EC und 0x47AAE „wurde abgelehnt“, 0x47A80 „findet nicht
    /// statt“, 0x47B11 „bereits abgelehnt“ (die sieben Aufrufe im Bereich 0x465F1) und 0x42CE3 „Schon 11 Mann auf“.
    /// [APPROX] Alle übrigen Meldungen (angenommen, Kader voll, unfair, ausgeliehen, Vertrag) gehen im Original
    /// nicht über 0x0C0B8; sie bleiben Meldungsfenster mit Klick. Der Aufruf 0x46DEF („Dieser Spieler hört am Saisonende auf.“) hat im Remake
    /// keine Entsprechung.
    /// </summary>
    private static readonly TransferResult[] ShortResults =
    [
        TransferResult.NotEnoughMoney, TransferResult.TooManyOwnListings, TransferResult.MarketFull, TransferResult.Rejected,
        TransferResult.AlreadyRejected, TransferResult.Impossible,
    ];

    private static readonly string[][] ShortTexts = ShortResults.Select(TransferMarket.Message).ToArray();

    /// <summary>Meldet die Transferliste dieses Ergebnis als Kurzmeldung (0x0C0B8)?</summary>
    public static bool IsShortMessage(TransferResult result) =>
        ShortTexts.Any(t => t.AsSpan().SequenceEqual(TransferMarket.Message(result)));

    private void Say(params string[] lines)
    {
        if (ShortTexts.Any(t => t.AsSpan().SequenceEqual(lines)))
            _message.ShowShort(lines[0], lines[1]);
        else
            _message.Show(lines);
    }

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        Reattach(actions.View);
        TrackHoverEntry();
        if (_message.Update(input))
        {
            if (!_message.Visible && _messages.TryDequeue(out var lines))
                Say(lines);
            return;
        }
        if (_info.Update(input))
            return;
        if (_contract is not null)
        {
            UpdateContract(input, actions);
            return;
        }
        if (_dialog is not null)
        {
            switch (_dialog.Update(input, Assets))
            {
                case TransferDialog.Outcome.Confirm:
                    Confirm(actions, _dialog);
                    break;
                case TransferDialog.Outcome.Cancel:
                    Cancel(actions, _dialog);
                    break;
            }
            return;
        }

        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Leave(actions);
            return;
        }
        if (!input.LeftClick)
            return;

        var x = input.MouseX;
        var y = input.MouseY;
        // [ORIGINAL] em.exe Datei 0x468C1: Der Knopf „Talent“ wertet nur aus, solange keine Suche läuft (Zähler 0);
        // sonst fällt der Klick durch.
        if (TalentButton.Contains(x, y) && Game.Finance(Manager).TalentSearch is null)
        {
            _dialog = TransferDialog.ForTalent(Game.Finances.TalentSearchPrice(Manager));
            return;
        }

        var listings = Market.Listings;
        for (var i = 0; i < listings.Count; i++)
        {
            var l = listings[i];
            if (EntryNameRow(i).Contains(x, y))
            {
                // Spielerdaten-Fenster 0x041AC mit Sichtbarkeit nach Verein: Marktspieler gehören nicht zum eigenen
                // Verein, vertragslose zu keinem.
                _info.Show(l.Player, l.Price,
                    PlayerDataContext.Create(Game, l.Player, l.IsFreeAgent ? null : l.From, Club, Manager.Level));
                return;
            }
            if (l.Seller == Manager)
            {
                // A380: Der eigene Markt-Platz steht außerhalb des Kaders. [ORIGINAL] Datei 0x47331: mit offenem Gebot (+0x09 Bit
                // 0x80) das Angebotsfenster, sonst zurück in den Kader (0x474E4 → 0x477A9, Transfermarket.Withdraw).
                // [APPROX] Klickfläche wie Kauf/Leihe der fremden Plätze.
                if (EntryBuy(i).Contains(x, y) || EntryLoan(i).Contains(x, y))
                {
                    if (Market.Bids.FirstOrDefault(b => b.Listing == l) is { } bid)
                        OpenBid(actions, bid);
                    else if (actions.Do(game => game.Transfers.TransferMarket.Withdraw(l, game)) is var back && back != TransferResult.Accepted)
                        Say(TransferMarket.Message(back));
                    return;
                }
                continue;
            }
            if (EntryBuy(i).Contains(x, y) || EntryLoan(i).Contains(x, y))
            {
                // [ORIGINAL] Sperre nach abgelehntem Gebot wird beim Anklicken geprüft (Datei 0x47140, Meldung 0x47B01).
                if (TransferMarket.IsLocked(Game, Manager, l))
                    Say(TransferMarket.Message(TransferResult.AlreadyRejected));
                else
                    _dialog = TransferDialog.ForBuy(l, loan: EntryLoan(i).Contains(x, y));
                return;
            }
        }

        if (SquadWindow.Contains(x, y))
        {
            var rows = TeamUi.Rows(Club);
            var row = SquadRowAt(y);
            if (row >= 0 && row < rows.Count)
            {
                var p = rows[row];
                // [ORIGINAL] Datei 0x46DEF: Ruhestand angekündigt (Kaderplatz +0x18 Bit 0x80) → nur die Kurzmeldung, kein Angebot
                // und kein Verkauf; sonst weiter ab 0x46DFA (UM-4).
                if (ShortMessageTexts.AnnouncedRetirement(p))
                {
                    var text = ShortMessageTexts.PlayerRetires;
                    _message.ShowShort(text.Line1, text.Line2);
                    return;
                }
                // [ORIGINAL] Datei 0x46E04: Spieler mit unaufgefordertem Angebot (+0x09 Bit 0x40) öffnen das Angebotsfenster.
                if (actions.Do(game => game.Transfers.OpenUnsolicitedOffer(game.ActiveManager, p)) is { } offer)
                    _dialog = TransferDialog.ForUnsolicited(offer);
                else if (p.OnLoan)
                    Say("Dieser Spieler ist", "nur ausgeliehen.");
                else
                    _dialog = TransferDialog.ForSale(p, Market.ListingOf(p), TransferMarket.Price(p));
            }
            return;
        }
        if (!ListWindow.Contains(x, y))
            Leave(actions);
    }

    /// <summary>
    /// [ORIGINAL] Ende der Transferliste Datei 0x465F1 (Datei 0x47BB5): vor der Rückkehr Neuaufstellung 0x426BC (Stub
    /// 0x108:0x4D) mit der Einstellung „automatisch aufstellen“ (<see cref="Club.ApplyAutoLineup"/>).
    /// </summary>
    private void Leave(GameActions actions)
    {
        actions.Do(game => game.Clubs[game.ActiveManager.ClubIndex].ApplyAutoLineup());
        Host.Show(_back);
    }

    private void Confirm(GameActions actions, TransferDialog d)
    {
        _dialog = null;
        switch (d.Kind)
        {
            case TransferDialog.DialogKind.Buy or TransferDialog.DialogKind.Loan:
                var (listing, amount, loan) = (d.Listing!, d.Amount, d.Kind == TransferDialog.DialogKind.Loan);
                var (bid, purchase, subsidy, question) = actions.Do(game =>
                {
                    var result = game.Transfers.TransferMarket.Bid(game, game.ActiveManager, listing, amount, loan, out var purchase,
                        out var subsidy, out var question);
                    return (result, purchase, subsidy, question);
                });
                if (question is not null)
                    _dialog = TransferDialog.ForSeller(question); // [ORIGINAL] 0x47655: Frage an den verkaufenden Manager
                else
                    ShowBidResult(bid, purchase, subsidy);
                break;
            case TransferDialog.DialogKind.Seller:
                var sellerQuestion = d.Question!;
                var (answer, sold, soldSubsidy) = actions.Do(game =>
                {
                    var result = game.Transfers.TransferMarket.AnswerSeller(game, sellerQuestion, accept: true, out var sold, out var soldSubsidy);
                    return (result, sold, soldSubsidy);
                });
                ShowBidResult(answer, sold, soldSubsidy);
                break;
            case TransferDialog.DialogKind.Sale when d.Listing is null:
                var player = d.Player!;
                var result = actions.Do(game => game.Transfers.TransferMarket.Offer(game, game.ActiveManager, player));
                if (result != TransferResult.Accepted)
                    Say(TransferMarket.Message(result));
                break;
            case TransferDialog.DialogKind.Sale:
                break; // „Verkaufen“ bei einem Spieler auf dem Markt: bleibt auf dem Markt
            case TransferDialog.DialogKind.Bid:
                var openBid = d.Bid!;
                var accepted = actions.Do(game => game.Transfers.TransferMarket.Accept(game, openBid));
                if (accepted != TransferResult.Accepted)
                    Say(TransferMarket.Message(accepted)); // „Der Transfer findet nicht statt.“
                break;
            case TransferDialog.DialogKind.Talent:
                Say(TalentScout.Message(actions.Do(game => TalentScout.Search(game, game.ActiveManager))));
                break;
            case TransferDialog.DialogKind.Offer:
                var offer = d.Offer!;
                if (actions.Do(game => game.Transfers.AcceptUnsolicitedOffer(offer)) != TransferResult.Accepted)
                    Say(TransferMarket.Message(TransferResult.Impossible));
                break;
            case TransferDialog.DialogKind.Subsidy:
                AnswerSubsidy(actions, d.Subsidy!, accept: true);
                break;
        }
    }

    /// <summary>Ergebnis eines Gebots: Verhandlung beim Kauf, Abschluss der Leihe oder Meldung.</summary>
    private void ShowBidResult(TransferResult bid, TransferPurchase? purchase, SponsorSubsidyOffer? subsidy)
    {
        if (purchase is not null)
            OpenContract(purchase);
        else if (bid == TransferResult.Accepted)
            ShowAccepted(subsidy); // Leihe
        else
            Say(TransferMarket.Message(bid));
    }

    /// <summary>
    /// Abschluss eines Kaufs bzw. einer Leihe: zuerst die Frage nach dem Sponsorzuschuss, falls gewürfelt (Datei 0x47A34),
    /// dann die Meldung. [APPROX] Die Meldung „Ihr Angebot wurde angenommen !“ zeigt das Remake zusätzlich (siehe
    /// <see cref="TransferMarket.Message"/>). Der Zuschuss lebt nur im Fenster (kein Spielstandsfeld).
    /// </summary>
    private void ShowAccepted(SponsorSubsidyOffer? subsidy)
    {
        if (subsidy is not null)
            _dialog = TransferDialog.ForSubsidy(subsidy);
        else
            Say(TransferMarket.Message(TransferResult.Accepted));
    }

    private void AnswerSubsidy(GameActions actions, SponsorSubsidyOffer subsidy, bool accept)
    {
        if (accept)
            actions.Do(game => game.Transfers.AcceptSponsorSubsidy(subsidy));
        Say(TransferMarket.Message(TransferResult.Accepted));
    }

    /// <summary>
    /// Verhandlungsfenster nach der Annahme. [ORIGINAL] Datei 0x4785D: Aufruf mit y = 0 (oben); der neue Kaderplatz ist frisch,
    /// Laufzeit und Gehalt sind die des Wechsels (<see cref="TransferPurchase"/>).
    /// </summary>
    private void OpenContract(TransferPurchase purchase)
    {
        _purchase = purchase;
        // Die Abfragen des Dialogs lesen Spielstand und Kauf bei jedem Aufruf neu (nur lesen, keine Aktion).
        _contract = new ContractDialog(purchase.Player, ContractDialog.Top, purchase.Years, purchase.Salary, insurance: 0,
            () => Contracts.InsuranceOffer(Host.View.Game, _purchase!), years => Contracts.DemandAfterYears(Host.View.Game, _purchase!, years),
            () => null);
    }

    private void UpdateContract(InputState input, GameActions actions)
    {
        var d = _contract!;
        var outcome = d.Update(input);
        if (outcome == ContractDialog.Outcome.None)
            return;
        var purchase = _purchase!;
        _contract = null;
        _purchase = null;
        if (outcome == ContractDialog.Outcome.Cancel)
        {
            Say(TransferMarket.NotTakingPlace); // 0x47874 → 0x47A3E
            return;
        }
        var (years, salary, insured, demandFilled) = (d.Years, d.Salary, d.Insured, d.DemandFilled);
        var (result, subsidy) = actions.Do(game =>
        {
            var result = game.Transfers.TransferMarket.Sign(game, purchase, years, salary, insured, demandFilled, out var subsidy);
            return (result, subsidy);
        });
        if (result == NegotiationResult.Accepted)
        {
            ShowAccepted(subsidy);
            return;
        }
        Say(Contracts.Message(result, purchase.Player));
        _messages.Enqueue(TransferMarket.NotTakingPlace);
    }

    private void Cancel(GameActions actions, TransferDialog d)
    {
        _dialog = null;
        if (d.Kind == TransferDialog.DialogKind.Sale && d.Listing is { } listing)
            actions.Do(game => game.Transfers.TransferMarket.Withdraw(listing, game)); // „Behalten“
        else if (d.Kind == TransferDialog.DialogKind.Bid)
        {
            var bid = d.Bid!;
            actions.Do(game => game.Transfers.TransferMarket.Decline(game, bid));
        }
        else if (d.Kind == TransferDialog.DialogKind.Subsidy)
            AnswerSubsidy(actions, d.Subsidy!, accept: false);
        else if (d.Kind == TransferDialog.DialogKind.Seller) // „Nein !“: abgelehnt und gesperrt (0x47AC8)
        {
            var question = d.Question!;
            Say(TransferMarket.Message(actions.Do(game => game.Transfers.TransferMarket.AnswerSeller(game, question, accept: false, out _, out _))));
        }
    }

    public override void Draw(Surface s, GameView view)
    {
        Reattach(view);
        var mini = Assets.Mini;
        var game = view.Game;
        var club = TeamUi.OwnClub(view);
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);

        // Eigener Kader
        Widgets.Frame(s, Assets, SquadWindow, FrameStyle.Orange);
        const byte h = TeamUi.HeaderColor;
        s.Text(mini, 7, HeaderY, "ART", h);
        s.Text(mini, 27, HeaderY, "NAME", h);
        s.Text(mini, 83, HeaderY, "SP", h);
        s.Text(mini, 97, HeaderY, "STÄRKEN", h);
        s.Text(mini, 134, HeaderY, "TO", h);
        s.Text(mini, 147, HeaderY, "E", h);
        s.HLine(7, 25, 146, TeamUi.LineColor); // [ORIGINAL] x 7–152 (`pixel_transfer`)
        s.HLine(7, 209, 146, TeamUi.LineColor);

        var rows = TeamUi.Rows(club);
        var hover = _dialog is null && !_info.Visible && SquadWindow.Contains(_mouseX, _mouseY) ? SquadRowAt(_mouseY) : -1;
        for (var i = 0; i < rows.Count; i++)
        {
            var p = rows[i];
            var y = FirstRowY + i * RowPitch;
            var c = TeamUi.RoleColor(p.Role);
            if (i == hover || (_dialog?.Player == p))
                TeamUi.HoverRow(s, 6, y, 158, RowPitch);
            s.Text(mini, 7, y, p.RoleShort, c);
            s.Text(mini, 25, y, p.Name, c); // A380: Spieler auf der Transferliste stehen nicht im Kader (kein „*“)
            // [ORIGINAL] Rechte Kanten der Zahlenspalten vermessen an DOSBox `pixel_transfer`; „-“ der Torhüter steht 1 Pixel
            // links der Ziffernkante.
            s.TextRight(mini, 92, y, p.Games.ToString(), c);
            s.TextRight(mini, 106, y, p.Condition.ToString(), c);
            s.TextRight(mini, 118, y, p.Technique.ToString(), c);
            s.TextRight(mini, 130, y, p.Form.ToString(), c);
            if (p.Role == PlayerRole.Goalkeeper)
                s.TextRight(mini, 141, y, "-", c);
            else
                s.TextRight(mini, 142, y, p.Goals.ToString(), c);
            // [ORIGINAL] Spalte E = Belastung · 10 / 15, Farbe 0x10 über 130 wie in der Nationalaufstellung (Datei 0x42335–0x4236D;
            // A184).
            s.TextRight(mini, 154, y, TrainingRules.ExhaustionDisplay(p).ToString(),
                TrainingRules.ExhaustionWarning(p) ? Competitions.NationalLineupScreen.ExhaustionColor : c);
        }

        // Transferliste
        Widgets.Frame(s, Assets, ListWindow, FrameStyle.Orange);
        TeamUi.DialogTitle(s, Assets, 246, 19, "Transferliste"); // Pixelvergleich oberflaeche_1102: (−1 | +2)
        const byte lh = TeamUi.DimColor; // Video: Kopfzeile der Transferliste gedämpft
        s.Text(mini, ListLeft, ListHeaderY, "ART", lh);
        s.Text(mini, 201, ListHeaderY, "NAME", lh);
        s.Text(mini, 251, ListHeaderY, "STÄRKEN", lh);
        s.Text(mini, 292, ListHeaderY, "ALTER", lh);
        // [ORIGINAL] Datei 0x46693: Kopflinie getrennt von den Eintragslinien, Linie 0x0B7B5 mit (0xB4 | 0x24)–(0x139 | 0x24), Farbe
        // 0x1F, also x 180–313 (`file40_03`–`05`); nach Markierung von Eintrag 0 wie dessen Linien 180–314 (Datei 0x46AFE).
        if (_repaintedLines.Contains(36))
            EntryLine(s, 36, repainted: true);
        else
            s.HLine(ListLeft - 1, 36, ListRight - ListLeft + 2, SeparatorColor);

        var listings = game.Transfers.TransferMarket.Listings;
        var hoverEntry = HoveredEntry(listings);
        for (var i = 0; i < listings.Count; i++)
        {
            var l = listings[i];
            var p = l.Player;
            var y = FirstEntryY + EntryPitch * i;
            var c = TeamUi.RoleColor(p.Role);
            s.Text(mini, ListLeft, y, p.RoleLetter.ToString(), c);
            s.Text(mini, 189, y, p.Name, c);
            // Pixelvergleich oberflaeche_1102: rechtsbündige Spalten 3 Pixel weiter rechts
            s.TextRight(mini, 262, y, p.Condition.ToString(), c);
            s.TextRight(mini, 274, y, p.Technique.ToString(), c);
            s.TextRight(mini, 286, y, p.Form.ToString(), c);
            s.TextRight(mini, 313, y, p.Age + " J.", c);
            s.Text(mini, ListLeft, y + 6, GameState.FormatMoney(l.Price) + " (K)", TeamUi.DimColor);
            s.TextRight(mini, 315, y + 6, GameState.FormatMoney(l.LoanFee) + " (L)", TeamUi.DimColor);
            EntryLine(s, y + 12, _repaintedLines.Contains(y + 12));
        }
        for (var i = 0; i < listings.Count; i++)
            if (i == hoverEntry || _dialog?.Listing == listings[i])
                HoverEntry(s, FirstEntryY + EntryPitch * i);

        if (StatusText(club, rows, listings) is { } status)
            TeamUi.LabelCentered(s, Assets, 86, StatusY, status, 196, 5); // Video: hell mit Schatten
        DrawAccountBar(s, game);

        _dialog?.Draw(s, Assets);
        _contract?.Draw(s, Assets);
        _info.Draw(s, Assets);
        _message.Draw(s, Assets);
    }

    private string? StatusText(Club club, IReadOnlyList<Player> rows, IReadOnlyList<TransferListing> listings)
    {
        if (_dialog is not null || _info.Visible)
            return null;
        for (var i = 0; i < listings.Count; i++)
            if (new Rect(ListLeft - 2, FirstEntryY - 1 + EntryPitch * i, ListRight - ListLeft + 4, 13).Contains(_mouseX, _mouseY))
                return listings[i].OriginText;
        if (SquadWindow.Contains(_mouseX, _mouseY))
        {
            // [ORIGINAL] Hinweiszeile 0x41683, Aufruf 0x46A83: Ursprung 7 | 29, Maske 0x90C6, Rand 155.
            var layout = PlayerListLayout.TransferList(rows.Count);
            var row = PlayerHintLine.Row(layout, _mouseY);
            var column = PlayerHintLine.Column(layout, _mouseX);
            if (row >= 0 && row < rows.Count && column >= 0)
                return PlayerHintLine.Text(rows[row], column, new PlayerHintInfo(club.IsDressed(rows[row]), LineOf(club, rows[row])),
                    showExhaustion: false);
        }
        return null;
    }

    /// <summary>Reihe (1–4), in der der Spieler aufgestellt ist, sonst 0 (Kaderplatz +0x15 &amp; 0x7F).</summary>
    private static int LineOf(Club club, Player p)
    {
        foreach (var slot in LineupSlot.All)
            if (club.Lineup[slot] == p)
                return slot.Block + 1;
        return 0;
    }

    /// <summary>Kontoleiste unten (ohne Schatten), siehe <see cref="DrawAccountBar"/>.</summary>
    public static readonly Rect AccountBar = new(0, 223, 318, 15);

    /// <summary>Schrift „Saldo:“ und Betrag in der Kontoleiste. [ORIGINAL] (6 | 9 | 18) = Index 240, `file40_04`.</summary>
    public const byte SaldoColor = 240;

    /// <summary>
    /// Leiste unten: Kontostand, Schulden, Anlagen, Saldo. [ORIGINAL] Werte nach Datei 0x463CC
    /// (<see cref="TransferModule.TransferAccount"/>, A381). [ORIGINAL] Beschriftung bei
    /// x = 3 + 65 · k, Grundlinie 0xE5 = 229 (Datei 0x46533–0x4657A; oberste Zeile y 225, `file40_03`/`file40_04`),
    /// Betrag Grundlinie 0xEC = 236 (Datei 0x465B3–0x465CA). [APPROX] Das Original zeichnet den Betrag bei derselben x wie die
    /// Beschriftung; im Bild `file40_04` beginnt er 1 (Kontostand, Saldo) bzw. 5 Pixel (Schulden, Anlagen) weiter rechts – die
    /// Einrückung kommt aus der Zahlformatierung (Datei 0x46582–0x465AB, nicht gelesen). Das Remake rückt wie bisher fest ein.
    /// </summary>
    private void DrawAccountBar(Surface s, GameState game)
    {
        var account = game.Transfers.TransferAccount(game.ActiveManager);
        // [ORIGINAL] Leiste wie ein Dialogfenster (0 | 223)–(317 | 237): Füllung 4, oben und links hell (Index 1), unten und rechts
        // dunkel (Index 29), Ecke rechts unten schwarz, Schatten Index 6 in x 318–319 und y 238–239. DOSBox-Sitzung 2, `file40_03`,
        // `file40_04`, `file35_1`; vorher eine Zeile tiefer und unten 6/29/6.
        // [APPROX] Die drei äußeren Schattenecken (319 | 225), (2 | 239), (319 | 239) zeigen in den Bildern wechselnde Farben
        // ((60 | 60 | 60) bzw. (16 | 25 | 29)), nicht die Füllfarbe der Dialoge; das Remake lässt dort den Hintergrund stehen.
        var bar = AccountBar;
        var corners = new[] { (bar.X + bar.W + 1, bar.Y + 2), (bar.X + 2, bar.Y + bar.H + 1), (bar.X + bar.W + 1, bar.Y + bar.H + 1) }
            .Select(c => (c.Item1, c.Item2, s.Pixels[c.Item2 * Surface.Width + c.Item1])).ToArray();
        TeamUi.DialogFrame(s, bar);
        foreach (var (x0, y0, c0) in corners)
            s.Set(x0, y0, c0);
        (string Label, long Value, int X)[] fields =
        [
            ("Kontostand:", account.Money, 3),
            ("Schulden:", account.Debts, 68),
            ("Anlagen:", account.Assets, 133),
            ("Saldo:", account.Balance, 198),
        ];
        foreach (var (label, value, x) in fields)
        {
            var saldo = x == 198; // Video: Saldo dunkel und ohne Einrückung
            if (saldo)
            {
                // [ORIGINAL] „Saldo:“ und Betrag (6 | 9 | 18) = Index 240, `file40_04` (vorher Index 29).
                s.Text(Assets.Mini, x, 225, label, SaldoColor);
                s.Text(Assets.Mini, x, 232, GameState.FormatMoney(value), SaldoColor);
            }
            else
            {
                TeamUi.Label(s, Assets, x, 225, label, Colors.White, TeamUi.DialogShadow);
                s.Text(Assets.Mini, x + 5, 232, GameState.FormatMoney(value), Colors.White);
            }
        }
        // [ORIGINAL] em.exe Datei 0x46704: Knopf „Talent“ nur bei Zähler 0 (keine laufende Suche).
        if (game.Finance(game.ActiveManager).TalentSearch is null)
            TeamUi.DialogButton(s, Assets, TalentButton.X, TalentButton.Y, "Talent");
    }

    /// <summary>
    /// Markierung des Eintrags unter der Maus: Die beiden Trennlinien über und unter dem Eintrag werden Index 16. [ORIGINAL]
    /// DOSBox-Sitzung 2, `file40_05` (Eintrag 6: Zeilen 132 und 148, x 180–314) und `file40_06` (Zeilen 164 und 180); Index 16
    /// (97 | 0 | 16), A382 widerlegte das frühere geschätzte Index 201.
    /// </summary>
    private static void HoverEntry(Surface s, int y)
    {
        s.HLine(ListLeft - 1, y - 4, ListRight - ListLeft + 3, HoverEntryColor);
        s.HLine(ListLeft - 1, y + 12, ListRight - ListLeft + 3, HoverEntryColor);
    }

    /// <summary>Farbe der Trennlinien um den markierten Eintrag der Transferliste (siehe <see cref="HoverEntry"/>).</summary>
    public const byte HoverEntryColor = 16;

    /// <summary>
    /// Normale Trennlinie: **eine** Zeile Index 31 (243 | 195 | 113), darunter Hintergrund 4. [ORIGINAL] DOSBox-Sitzung 2,
    /// `file40_04`: Zeilen 52 + 16 · k (A382; vorher 93 mit 198 darunter).
    /// </summary>
    public const byte SeparatorColor = 31;

    /// <summary>
    /// Trennlinie zeichnen. [ORIGINAL] Der Aufbau der Liste zieht sie von x 181 bis 313 (Datei 0x46386–0x463AB, Linie 0x0B7B5 mit
    /// (0xB5 | 16 · k + 0x34)–(0x139 | …), Farbe 0x1F); die Markierung (Datei 0x46B58–0x46BAF, Farbe 0x10) und ihr Zurücksetzen
    /// beim Verlassen des Eintrags (Datei 0x46AFE–0x46B55, Farbe 0x1F) ziehen sie von x 180 bis 314. Nach einer Markierung bleibt die
    /// Linie also zwei Pixel länger, bis die Liste neu aufgebaut wird (`file40_04`: 181–313; `file40_05`–`07`: einzelne Linien
    /// 180–314).
    /// </summary>
    private static void EntryLine(Surface s, int y, bool repainted)
    {
        if (repainted)
            s.HLine(ListLeft - 1, y, ListRight - ListLeft + 3, SeparatorColor);
        else
            s.HLine(ListLeft, y, ListRight - ListLeft + 1, SeparatorColor);
    }

    /// <summary>Eintrag der Transferliste unter der Maus, −1 ohne (auch bei offenem Fenster).</summary>
    private int HoveredEntry(IReadOnlyList<TransferListing> listings)
    {
        if (_dialog is not null || _info.Visible)
            return -1;
        for (var i = 0; i < listings.Count; i++)
            if (new Rect(ListLeft - 2, FirstEntryY - 1 + EntryPitch * i, ListRight - ListLeft + 4, 13).Contains(_mouseX, _mouseY))
                return i;
        return -1;
    }

    /// <summary>
    /// Merkt die Trennlinien, die eine Markierung schon einmal überzeichnet hat (siehe <see cref="EntryLine"/>).
    /// [APPROX] Das Original baut die Liste nach Kauf, Leihe oder Angebot neu auf; das Remake vergisst die Linien, sobald sich die
    /// Einträge der Liste ändern.
    /// </summary>
    private void TrackHoverEntry()
    {
        var listings = Market.Listings;
        if (!listings.SequenceEqual(_drawnListings))
        {
            _drawnListings = [.. listings];
            _repaintedLines.Clear();
            _lastHoverEntry = -1;
        }
        var hover = HoveredEntry(listings);
        if (hover == _lastHoverEntry)
            return;
        foreach (var entry in new[] { _lastHoverEntry, hover })
            if (entry >= 0)
            {
                _repaintedLines.Add(FirstEntryY + EntryPitch * entry - 4);
                _repaintedLines.Add(FirstEntryY + EntryPitch * entry + 12);
            }
        _lastHoverEntry = hover;
    }

    private readonly HashSet<int> _repaintedLines = [];
    private TransferListing[] _drawnListings = [];
    private int _lastHoverEntry = -1;
}

/// <summary>Anmeldung im Hauptmenü.</summary>
internal static class TransferMenuEntries
{
    [MenuEntry("Transfer")]
    private static Screen Open(ScreenHost host, Screen back) => new TransferScreen(host, back);
}
