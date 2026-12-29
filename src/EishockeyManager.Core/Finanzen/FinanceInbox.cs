namespace EishockeyManager.Core;

/// <summary>Art einer Nachricht im Posteingang („Neuer“).</summary>
public enum MessageKind
{
    /// <summary>Reine Meldung.</summary>
    Info,

    /// <summary>
    /// „Möchten Sie den Vertrag mit … verlängern ?“ – Ja/Nein. Nur noch in Spielständen vor Schema 7: kommt die
    /// Frage im Werbebildschirm (<see cref="FinanceModule.OpenRenewal"/>), der Posteingang meldet nur den Verhandlungstisch.
    /// </summary>
    SponsorRenewal,

    /// <summary>Kreditangebot eines anderen Managers – Annehmen/Ablehnen, verfällt nach einer Woche.</summary>
    LoanRequest,
}

/// <summary>Nachricht an einen Manager. Texte nach em.exe, je Zeile höchstens eine Zeile der Nachrichtenleiste.</summary>
public sealed class Message
{
    public required MessageKind Kind { get; init; }
    public required int Day { get; init; }
    /// <summary>Saison der Erstellung; zusammen mit Day ein Zeitpunkt auf der fortlaufenden Zeitleiste.</summary>
    public int Season { get; internal set; }
    public required IReadOnlyList<string> Lines
    {
        get => _lines;
        init => _lines = value as string[] ?? [.. value];
    }

    [StateName(nameof(Lines))]
    private readonly string[] _lines = [];

    /// <summary>
    /// Tage, um die das Datum der Nachricht vor dem Tag ihrer Erstellung liegt (0–3). [ORIGINAL] 0x4B2F6 zieht <c>random(0, 3)</c>
    /// (Datei 0x4B33E), zieht den Wert vom Monatstag DGROUP 0x5A20 ab und geht bei einem Tag unter 1 in den Vormonat (Monatslängen
    /// DGROUP 0x393, Februar 28; Datei 0x4B345–0x4B393); der Text beginnt mit diesem Datum (Datei 0x4B393–0x4B427). Der
    /// Sortierschlüssel bleibt der Tageszähler (<see cref="Day"/>). Größer als 3 nur nach dem Import, wenn der Schlüssel im Satz bei
    /// 255 abgeschnitten ist und das Datum Anfang September liegt (<see cref="OriginalImport.ReadMessage"/>).
    /// </summary>
    public int DateBack { get; internal set; }

    /// <summary>Saisontag des angezeigten Datums (<see cref="Day"/> − <see cref="DateBack"/>; vor dem 10. September negativ).</summary>
    public int DateDay => Day - DateBack;

    /// <summary>
    /// [ORIGINAL] Nachrichten ohne Spieler (Art Bit 3, Datei 0x4B56A) tragen im oberen Halbbyte von <c>+0</c> eine Restlaufzeit,
    /// die der Tageslauf herunterzählt (Datei 0x54F07–0x54F87): bei 0 ist der Platz frei. Anfangswert 3 (<c>or 0x30</c>).
    /// Fragen (<see cref="IsQuestion"/>) und Nachrichten zu einem Spieler (<see cref="Player"/>) altern nicht.
    /// Das Feld „gelesen“ je Nachricht gibt es im Original nicht.
    /// </summary>
    public int DaysLeft { get; internal set; } = FinanceModule.MessageLifetimeDays;

    /// <summary>Setzt die Restlaufzeit einer eben angelegten Meldung.</summary>
    internal void LimitDays(int days) => DaysLeft = days;

    /// <summary>
    /// [ORIGINAL] Poolspieler der Nachricht (Satz <c>+2</c>, Pool <c>+0x1E</c> = „offene Meldung“, Datei 0x4B2F6): Angebote
    /// („bietet Ihnen an“, „ist an … interessiert“). Solche Nachrichten bleiben, bis das Angebot erledigt ist
    /// (<see cref="FinanceModule.RemoveMessagesOf"/>, Datei 0x4B270).
    /// </summary>
    public Player? Player { get; internal set; }

    /// <summary>Erledigt (beantwortet oder verfallen); erledigte Fragen bleiben als Meldung stehen.</summary>
    public bool Done { get; internal set; }

    /// <summary>Verlängerung (nur Spielstände vor Schema 7): der abgelaufene Vertrag.</summary>
    public SponsorContract? Contract { get; init; }

    /// <summary>Kreditwunsch: wer leihen möchte und wie viel.</summary>
    public int Borrower { get; init; }
    public long Amount { get; init; }

    public bool IsQuestion => Kind != MessageKind.Info && !Done;
}

public sealed partial class ManagerFinance
{
    /// <summary>
    /// Posteingang in umgekehrter Satzfolge des Originals (DGROUP 0xD294): Die zuerst gezeigte Nachricht – der erste Satz des Managers,
    /// Datei 0x4B69A → 0x4B9CD – steht zuletzt, eine neue Nachricht (<see cref="FinanceModule.Notify"/>) am Anfang.
    /// </summary>
    public IReadOnlyList<Message> Inbox => WritableInbox;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Inbox"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Inbox))]
    internal List<Message> WritableInbox { get; } = [];
}

public sealed partial class FinanceModule
{
    /// <summary>Tage, nach denen eine unbeantwortete Kreditanfrage verfällt.</summary>
    public const int LoanRequestDays = 7;

    /// <summary>
    /// Plätze des gemeinsamen Nachrichtenspeichers aller Manager. Ist er voll, entfällt die neue Nachricht, der Datumswurf nicht ([ORIGINAL]
    /// Datei 0x4B544: Rückgabe 0, kein Kennzeichen).
    /// [ABWEICHUNG] Das Original hat 24 Plätze (Datei 0x4B101, <see cref="OriginalImport.MessageSlots"/>); mit mehreren Managern gehen dort
    /// Meldungen verloren, auch zu Angeboten. Solange höchstens 24 Nachrichten liegen, läuft alles wie im Original.
    /// </summary>
    public const int MessageCapacity = 40;

    /// <summary>[ORIGINAL] Tage, die eine Nachricht ohne Spieler liegen bleibt (Anfangswert des oberen Halbbytes 3, Datei 0x4B56A).</summary>
    public const int MessageLifetimeDays = 3;

    public IReadOnlyList<Message> Inbox(Manager manager) => _game.Finance(manager).Inbox;

    /// <summary>Belegte Plätze des gemeinsamen Nachrichtenspeichers.</summary>
    public int MessagesStored => _game.Managers.Sum(m => _game.Finance(m).Inbox.Count);

    /// <summary>
    /// Legt eine Meldung ab (Nachricht anlegen 0x4B2F6 mit Datumswurf, <see cref="RollMessageDate"/>); null, wenn der
    /// Nachrichtenspeicher voll ist (<see cref="MessageCapacity"/>).
    /// </summary>
    internal Message? Notify(Manager manager, params string[] lines) =>
        Notify(manager, showNow: false, lines);

    /// <summary>Meldung zu einem Poolspieler (Angebot): bleibt, bis <see cref="RemoveMessagesOf"/> sie löscht.</summary>
    internal Message? NotifyAbout(Manager manager, Player player, params string[] lines) =>
        Post(manager, new Message { Kind = MessageKind.Info, Day = MessageDay, Lines = lines, Player = player }, dated: true);

    /// <summary>
    /// Meldung, die im Original nicht über 0x4B2F6 entsteht und deshalb keinen Datumswurf zieht (z. B. „nicht spielfähig“,
    /// Datei 0x54462 → 0x4BCCC).
    /// </summary>
    internal Message? NotifyUndated(Manager manager, params string[] lines) =>
        Post(manager, new Message { Kind = MessageKind.Info, Day = MessageDay, Lines = lines }, dated: false);

    /// <summary>
    /// Meldung der Poolschleife am Saisonende. [ORIGINAL] 0x4B2F6 mit „sofort zeigen“ (Aufruf Datei 0x2790B): Datumswurf und freier Satz wie
    /// sonst, dann gleich die Nachrichtenleiste (Datei 0x4B5C7–0x4B5D7) statt des Kennzeichens „neue Nachricht“; danach löscht der Aufrufer den
    /// Satz (0x4B270, Datei 0x2791D). Die Oberfläche bekommt sie als Schritt des laufenden Tages (<see cref="SeasonEndMessageStep"/>).
    /// </summary>
    internal void ShowAtSeasonEnd(Manager manager, params string[] lines) => Notify(manager, showNow: true, lines);

    /// <summary><see cref="ShowAtSeasonEnd"/> oder <see cref="Notify(Manager, string[])"/>.</summary>
    internal Message? Notify(Manager manager, bool showNow, string[] lines) =>
        Post(manager, new Message { Kind = MessageKind.Info, Day = MessageDay, Lines = lines }, dated: true, showNow);

    /// <summary>
    /// Tag einer neuen Nachricht. [ORIGINAL] Datum (DGROUP 0x5A20 aus 0x367B1) und Sortierschlüssel (Datei 0x4B57D) kommen aus dem
    /// Tageszähler, nach dem Laden am Markierungstag also mit dessen Versatz (<see cref="GameState.LoadCounterOffset"/>). In Schritt (c)
    /// der WM-Schleife steht der Zähler noch auf dem Tag der Spiele (<see cref="DatePreviousDay"/>). Verlauf FILE84 Tag 1: Zähler 231
    /// (28. April), Datumswurf 2, „26. April 1994“.
    /// </summary>
    private int MessageDay => _game.Day + _game.LoadCounterOffset - s_messageDaysBack;

    [ThreadStatic]
    private static int s_messageDaysBack;

    /// <summary>
    /// Tagesteil, den das Original vor dem Weiterzählen rechnet, das Remake am Anfang des Folgetags (Schritt (c) der WM-Schleife, Datei
    /// 0x5565C vor 0x55670): Neue Nachrichten tragen den Vortag.
    /// </summary>
    internal static void DatePreviousDay(Action run)
    {
        s_messageDaysBack = 1;
        try
        {
            run();
        }
        finally
        {
            s_messageDaysBack = 0;
        }
    }

    /// <summary>
    /// [ORIGINAL] Datumswurf beim Anlegen einer Nachricht: 0x4B2F6 zieht als Erstes <c>random(0, 3)</c> (Datei 0x4B33E, Zugkarte
    /// „immer“, auch wenn der Speicher danach voll ist, Datei 0x4B544) und datiert die Nachricht um so viele Tage zurück
    /// (Datei 0x4B345–0x4B393, <see cref="Message.DateBack"/>). Aufrufer: Tagesablauf 0x07169, Saisonende 0x26F20 und über 0x4B2BA
    /// Talentsuche 0x06FA5, Versicherung 0x07089, Stadionschäden 0x3CFA0, Stadionbau 0x3D316, Tagesabschluss 0x3ED01.
    /// </summary>
    private int RollMessageDate() => TransferRules.Random16(_game.OriginalRandom, 0, 3);

    private Message? Post(Manager manager, Message message, bool dated, bool showNow = false)
    {
        if (dated)
            message.DateBack = RollMessageDate();
        if (MessagesStored >= MessageCapacity)
            return null;
        message.Season = _game.Season;
        if (showNow)
        {
            MatchModule.runningSteps?.Add(new SeasonEndMessageStep(message.Day, IndexOf(manager), message));
            StoreChanged(shown: message);
            return message;
        }
        // [ORIGINAL] Erster freier Satz (0x4B101), hier hinter allen belegten; vor dem nächsten Menü ordnet SortMessages.
        _game.Finance(manager).WritableInbox.Insert(0, message);
        StoreChanged();
        manager.MarkNewMessage(); // [ORIGINAL] Kennzeichen „neue Nachricht“ DGROUP 0x5A50 + Manager (0x4B5E6)
        return message;
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x4B270 (Aufrufer 0x07169, 0x26F20, 0x425B6, 0x465F1, 0x4A1DB): löscht die offene Meldung eines
    /// Spielers (Verkauf, Vertrag, Saisonende, Verfall des Angebots).
    /// </summary>
    internal void RemoveMessagesOf(Player player)
    {
        foreach (var inbox in Inboxes())
            inbox.RemoveAll(m => ReferenceEquals(m.Player, player));
        StoreChanged();
    }

    /// <summary>Der Export führt die Sätze eines importierten Stands bei jeder Änderung mit (<see cref="FollowMessageStore"/>).</summary>
    private void StoreChanged(bool sorted = false, Message? shown = null) => FollowMessageStore(sorted, shown);

    private IEnumerable<List<Message>> Inboxes() => _game.Managers.Select(m => _game.Finance(m).WritableInbox);

    /// <summary>Liegt eine Nachricht zu diesem Spieler vor? [ORIGINAL] Pool +0x1E ≠ 0 (Nummer der offenen Meldung, 0x4B2F6).</summary>
    public bool HasMessageAbout(Player player) =>
        _game.Managers.Any(m => _game.Finance(m).Inbox.Any(x => ReferenceEquals(x.Player, player)));

    /// <summary>
    /// Kreditanfrage an einen Mitmanager: er bekommt sie in den Posteingang (verfällt nach einer Woche).
    /// Nur für den späteren Netzwerkmodus (docs/archiv/analyse/re-geld.md); im lokalen Spiel holt der
    /// Bildschirm Finanzen das Geld wie im Original sofort (<see cref="BorrowFromManager"/>, em.exe Datei 0x59269 ff.).
    /// </summary>
    internal Message? RequestLoan(int borrower, int lender, long amount)
    {
        if (amount <= 0 || borrower == lender)
            return null;
        // [REMAKE] Erweiterung für den Netzwerkmodus, im Original gibt es keine Anfrage; Wortlaut aus „Geld an … verleihen (2.5%).“ gebildet.
        return Post(_game.Managers[lender], new Message
        {
            Kind = MessageKind.LoanRequest,
            Day = _game.Day,
            Lines = [$"{_game.Managers[borrower].Name} möchte sich {GameState.FormatMoney(amount)} leihen.", "Geld verleihen (2.5%) ?"],
            Borrower = borrower,
            Amount = amount,
        }, dated: false);
    }

    /// <summary>Beantwortet eine Frage im Posteingang. Liefert false, wenn es nichts (mehr) zu beantworten gibt.</summary>
    internal bool Answer(Manager manager, Message message, bool yes)
    {
        if (!_game.Managers.Contains(manager) || !_game.Finance(manager).Inbox.Contains(message) || !message.IsQuestion)
            return false;
        if (MessageExpired(message, Math.Max(_game.Day, FinanceDay)))
        {
            message.Done = true;
            return false;
        }
        message.Done = true;
        if (!yes)
            return true;
        switch (message.Kind)
        {
            case MessageKind.SponsorRenewal when message.Contract is { } old:
                var ads = _game.Finance(manager).Sponsoring;
                var free = old.Kind != AdSlotKind.Bande || old.Boards.All(b => ads.ContractAt(new AdSlot(AdSlotKind.Bande, b)) is null);
                if (free && !ads.Contracts.Any(c => c.Kind == old.Kind && old.Kind != AdSlotKind.Bande))
                    ads.WritableContracts.Add(new SponsorContract
                    {
                        Kind = old.Kind, Sponsor = old.Sponsor, Boards = old.Boards,
                        MonthlyAmountThirds = old.MonthlyAmountThirds, MonthsLeft = old.OptionMonths > 0 ? old.OptionMonths : 12, // Verlängerungsoption des Vertrags
                    });
                break;
            case MessageKind.LoanRequest:
                LendBetweenManagers(IndexOf(manager), message.Borrower, message.Amount);
                break;
        }
        return true;
    }

    /// <summary>Nächster Finanztag: weiterzählen und die Posteingänge aufräumen (<see cref="ExpireMessages"/>).</summary>
    internal int BeginFinanceDay()
    {
        FinanceDay++;
        ExpireMessages();
        return FinanceDay;
    }

    /// <summary>Täglich: unbeantwortete Kreditanfragen verfallen nach einer Woche.</summary>
    internal void ExpireMessages()
    {
        foreach (var inbox in Inboxes())
        {
            foreach (var m in inbox)
                if (!m.Done && MessageExpired(m, FinanceDay))
                    m.Done = true;
            // [APPROX] Das Original löscht die offene Meldung an den Stellen, die das Angebot beenden (Verkauf, Verfall, Saisonende,
            // Datei 0x4B270); das Remake setzt Angebote an mehreren Stellen zurück und räumt hier täglich nach.
            // Offen bleibt auch die Meldung zu einem Gebot für einen eigenen Spieler auf dem Markt (Pool +0x1E, Datei 0x073C2).
            inbox.RemoveAll(m => m.Player is { } p && p.UnsolicitedOffer is null && p.Notice != ContractNotice.Offered
                && !_game.Transfers.TransferMarket.Bids.Any(b => b.Listing.Player == p));
        }
        StoreChanged();
    }

    /// <summary>
    /// Restlaufzeit der Meldungen ohne Spieler an einem Tag mit Ereignis im Hauptweg (<see cref="GameState.IsListChangeDay"/>). [ORIGINAL]
    /// Datei 0x54EF7–0x54F94: nach der Schleife der Managerzüge (0x54E3F–0x54EF4) zählt das obere Halbbyte jedes Satzes mit Bit 3 (ohne
    /// Spieler) einmal herunter, bei 0 wird der Platz frei (+0 bis +2 = 0) – auch wenn an dem Tag kein Manager spielt und kein Menü
    /// erscheint (Datei 0x54EA0 → 0x54EB8). Tage ohne Ereignis (Datei 0x54D5C), der Markierungstag (Datei 0x54E8C → 0x55374) und die
    /// WM-Schleife zählen nicht. Beleg Verlauf FILE84: TAG01 (16.04. → 10.09., WM-Schleife und Saisonwechsel) behält die
    /// Restlaufzeiten 3 und 2 der Stadion-Meldungen, TAG02 (10.09. → 13.09., Menüs nur am 10.09.) zählt sie einmal auf 2 und 1.
    /// </summary>
    internal void AgeMessagesAfterMenus()
    {
        foreach (var inbox in Inboxes())
        {
            foreach (var m in inbox.Where(m => m.Player is null && !m.IsQuestion))
                m.DaysLeft--;
            inbox.RemoveAll(m => m.Player is null && !m.IsQuestion && m.DaysLeft <= 0);
        }
        StoreChanged();
    }

    /// <summary>
    /// Ordnet die Posteingänge vor dem Menü des ersten Managers (<see cref="SortInbox"/>). [ORIGINAL] Einziger Aufruf Datei 0x54EA9:
    /// nach dem Tageswechsel, also mit den Meldungen des Tages, und nur an Tagen mit Menüs (Aufrufer <c>GameState.OnDayOpen</c>). Die
    /// WM-Schleife und die Sommerpause ordnen nicht: Dort stehen neue Meldungen hinter den alten (FILE20: Schlüssel 217 vor 221).
    /// </summary>
    internal void SortMessages()
    {
        foreach (var inbox in Inboxes())
            SortInbox(inbox);
        StoreChanged(sorted: true);
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x4B127: für i = 0 … 23 und j = i + 1 … 23 Tausch der Sätze i und j, wenn der Schlüssel <c>+1</c> von j größer
    /// ist (Datei 0x4B184–0x4B191, nur das untere Byte: min(Tageszähler DGROUP 0x3B7, 255)). Der Tausch ist nicht stabil: Rückt eine
    /// neue Meldung nach vorn, wandert die verdrängte hinter ihre Nachbarn mit gleichem Schlüssel. Die Saison gehört nicht zum
    /// Schlüssel: Nach dem Saisonwechsel steht eine Meldung vom April (Schlüssel 217) weiter vor denen vom September (Schlüssel 4;
    /// Verlauf FILE84 TAG02, Satz 0 und Satz 2 ff.).
    /// [APPROX] Das Remake tauscht je Posteingang ohne freie Sätze. Das Original tauscht im gemeinsamen Speicher; Sätze anderer Manager
    /// und Lücken gelöschter Meldungen können die Folge gleicher Schlüssel dort anders ausgehen lassen. Wo nicht geordnet wird (WM-Schleife,
    /// Sommerpause), kann eine neue Meldung im Original auch in einer Lücke vor älteren stehen (0x4B101: erster freier Satz); das
    /// Remake stellt sie immer dahinter.
    /// </summary>
    internal static void SortInbox(List<Message> inbox)
    {
        // Satz k steht an Stelle Count − 1 − k.
        for (var i = inbox.Count - 1; i >= 0; i--)
            for (var j = i - 1; j >= 0; j--)
                if (Key(inbox[j]) > Key(inbox[i]))
                    (inbox[i], inbox[j]) = (inbox[j], inbox[i]);

        static int Key(Message m) => Math.Min(m.Day + 1, 255);
    }

    private bool MessageExpired(Message message, int day) => message.Kind == MessageKind.LoanRequest
        && (long)(_game.Season - message.Season) * SeasonCalendar.Length + day - message.Day >= LoanRequestDays;

    internal void ConstructionCompleted(Manager manager, StadiumConstruction construction) =>
        Notify(manager, $"Der Stadion-Ausbau ({construction.Label})", "ist abgeschlossen.");
}
