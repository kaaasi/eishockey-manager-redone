using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Verträge (Hauptmenü → Mannschaft → Verträge) mit Vertragsverhandlung. Vermessen aus dem UI-Video
/// (ca. 10:20–10:55): Fenster (1,14,264,209), Spalten ART NAME SP ST TO STATUS E V.DAUER WERT,
/// Klick auf einen Spieler öffnet die Verhandlung (grauer Rahmen 166 × 67, unter bzw. über der Zeile).
/// [ORIGINAL] Bildschirm em.exe 0x3FFE0 (Ov 0x108), Verhandlung 0x4A1DB (Aufruf 0x40208, Lage nach Zeile &lt; 12): Regeln in
/// <see cref="SquadActions.NegotiateContract"/>; Prüfung beim Anklicken von Laufzeit und Gehalt (<see cref="Contracts.Availability"/>);
/// Eingabe der Laufzeit füllt das Gehalt mit der Forderung (<see cref="ContractFields"/>).
/// Bedienung (Datei 0x40090–0x40134): Linksklick auf eine Zeile verhandelt, oberhalb von y 14 verlässt er; Rechtsklick auf einen Namen zeigt die
/// Spielerdaten, sonst verlässt er.
/// </summary>
public sealed class ContractsScreen : Screen
{
    public static readonly Rect Window = new(1, 14, 264, 209);

    /// <summary>
    /// Oberkante der Spaltenköpfe. [ORIGINAL] DOSBox-Bilder <c>file40_11</c> (Verträge) und <c>file46_3</c> (Saisonende): Schrift
    /// y 19–23, Linien y 25 und y 209 jeweils x 7–251 (A362).
    /// </summary>
    public const int HeaderY = 19;
    public const int FirstRowY = 29;
    public const int RowPitch = 6;
    public const int StatusY = 213;

    /// <summary>
    /// Lage der Verhandlung: Zeilen im oberen Teil → darunter (y = 109), sonst darüber (y = 29). [ORIGINAL] Rahmen hell ab
    /// (2 | 29), dunkel bis (166 | 95), Schatten 167–168 bzw. 96–97: DOSBox-Bild <c>file46_3</c> (KJELLBERG, Zeile 25 → oben; A362).
    /// </summary>
    public static Rect DialogRect(int row) => new(2, FirstRowY + row * RowPitch < 100 ? 109 : 29, 165, 67);

    // [ORIGINAL] Klickflächen Datei 0x4A63D–0x4A68A: ganze Zeile samt Beschriftung, 2 < x < 158; y ab Argument + 0x35 Laufzeit, ab + 0x40
    // Gehalt, + 0x48 bis + 0x4D Versicherung (Rahmen bei Argument + 29).
    public static Rect YearsField(Rect dialog) => new(3, dialog.Y + 24, 155, 11);
    public static Rect SalaryField(Rect dialog) => new(3, dialog.Y + 35, 155, 8);
    public static Rect InsuranceField(Rect dialog) => new(3, dialog.Y + 43, 155, 6);
    public static Rect AcceptButton(Rect dialog) => Widgets.ButtonRect(11, dialog.Y + 51);
    public static Rect CancelButton(Rect dialog) => Widgets.ButtonRect(90, dialog.Y + 51);

    private readonly Screen? _back;
    private readonly MessageBox _message;
    private readonly Queue<IReadOnlyList<string>> _messages = new();
    private readonly PlayerInfoPopup _info = new();
    private ContractDialog? _dialog;
    private int _row;
    private int _mouseX = -1, _mouseY = -1;
    private string? _status;

    // Saisonende (0x26F20): offene Verhandlungen je Manager, danach der nächste Bildschirm.
    private readonly Queue<(int Manager, Player Player)>? _renewals;
    private readonly Func<Screen>? _next;
    private (int Manager, Player Player)? _renewal;

    // A362: Abbild der Liste hinter den Saisonende-Verhandlungen (Spieler, V.DAUER, WERT, Farbe der Zeile) und für welchen Manager es gilt.
    private IReadOnlyList<(Player Player, string Contract, int Salary, byte Color)>? _picture;
    private int _pictureManager = -1;
    private bool _departed;

    public ContractsScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    private ContractsScreen(ScreenHost host, Queue<(int, Player)> renewals, Func<Screen> next) : base(host)
    {
        _renewals = renewals;
        _next = next;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    /// <summary>
    /// Verhandlungen am Saisonende (em.exe 0x26F20, Datei 0x27CE5–0x27F49): je Manager und Spieler mit ausgelaufenem Vertrag
    /// das Verhandlungsfenster (Lage nach der Zeile wie im Bildschirm „Verträge“, 0x27D74), danach „… bleibt Ihnen auch die
    /// nächste Saison erhalten“ bzw. „… kehrt Ihrem Verein den Rücken...“ mit der Ablöse. Ohne offene Verhandlung: <paramref name="next"/>.
    /// [ORIGINAL] A362 (re-runde-14 Sitzung 4, R14RD2): Die Liste dahinter ist die Spielerliste 0x108:0x43 (Datei 0x41DCD) mit den
    /// Spalten von „Verträge“, gezeichnet einmal vor der Schleife (Datei 0x27C9F) und erst nach einem Abgang neu (Datei 0x27F31);
    /// Laufzeit +0x0B = 1 und das neue Gehalt +0x28 schreibt die Schleife erst danach (Datei 0x27D15–0x27D70). Deshalb zeigt die Liste
    /// bei einem offenen Vertrag „kein V.“ und das alte Gehalt (<c>file46_3</c>: KJELLBERG 18.800 DM, im Fenster 19.152 DM). Das
    /// Remake hält dieses Abbild im Bildschirm (<see cref="SeasonEndRows"/>; altes Gehalt aus <see cref="TransferModule.SalaryBeforeRenewal"/>)
    /// und baut es nach einem Abgang und je Manager neu auf.
    /// Hintergrund: <see cref="DrawSeasonEndBackground"/> (Vereinsname oben, Kachel mit Symbol 10 rechts unten).
    /// </summary>
    public static Screen ForSeasonEnd(ScreenHost host, Func<Screen> next)
    {
        var game = host.View.Game;
        var queue = new Queue<(int, Player)>();
        for (var i = 0; i < game.Managers.Count; i++)
            if (!game.Managers[i].Dismissed)
                foreach (var p in game.Transfers.PendingRenewals(game.Managers[i]))
                    queue.Enqueue((i, p));
        if (queue.Count == 0)
            return next();
        // Die erste Verhandlung wird hier geöffnet (Aufruf aus der Eingabe des Fensters davor), nicht in Enter.
        var screen = new ContractsScreen(host, queue, next);
        // Der Aufrufer (Eingabe des Fensters davor) gibt keine Aktionen weiter; der Wechsel des Managers läuft über die des Hosts.
        screen.OpenNextRenewal(host.Actions);
        return screen._dialog is null ? next() : screen;
    }

    /// <summary>Am Saisonende: Verhandlung mit diesem Spieler läuft bzw. steht als Nächstes an.</summary>
    public bool SeasonEnd => _renewals is not null;

    /// <summary>Eigener Verein für Eingaben und Abfragen außerhalb von <see cref="Draw(Surface, GameView)"/> (nur lesen).</summary>
    private Club Club => TeamUi.OwnClub(Host.View);

    /// <summary>
    /// Der Spieler im angegebenen Spielstand: über die ID neu aufgelöst, denn Dialog und Warteschlange halten den Spieler über
    /// mehrere Bilder, und nach einem Rücksprung der Session ist der Spielstand ein neues Objekt.
    /// </summary>
    private static Player Resolve(GameState game, Player p) => game.Squads.FindPlayer(p.Id) ?? p;

    /// <summary>Offene Meldung (z. B. „… ist im Moment nicht verhandlungsbereit.“).</summary>
    public MessageBox Message => _message;

    /// <summary>Text der Statuszeile (Hinweiszeile 0x41683) nach dem letzten Bild.</summary>
    public string? Status => _status;

    /// <summary>Abbild der Liste am Saisonende (Spieler, Spalte V.DAUER, Spalte WERT in DM, Farbe der Zeile), sonst null (A362).</summary>
    public IReadOnlyList<(Player Player, string Contract, int Salary, byte Color)>? SeasonEndRows => _picture;

    /// <summary>Spieler, mit dem gerade verhandelt wird (oder null).</summary>
    public Player? Negotiating => _dialog?.Player;

    /// <summary>Offenes Verhandlungsfenster (oder null).</summary>
    public ContractDialog? Dialog => _dialog;

    /// <summary>Fenster „Spielerdaten“ (Rechtsklick auf den Namen).</summary>
    public PlayerInfoPopup Info => _info;

    /// <summary>Linksklicks mit kleinerem y verlassen den Bildschirm. [ORIGINAL] Datei 0x400AD–0x400BA.</summary>
    public const int LeaveBelowY = 14;

    /// <summary>
    /// Zeile an der Stelle oder −1. [ORIGINAL] Rückgabe der Hinweiszeile 0x41683 (Aufruf Datei 0x400E0): x bis 255, die Teilung läuft zur Null
    /// hin, y 24 bis 34 ist also Zeile 0.
    /// </summary>
    public static int RowAt(int x, int y, int count)
    {
        var layout = Layout(count);
        return PlayerHintLine.Column(layout, x) < 0 ? -1 : PlayerHintLine.Row(layout, y);
    }

    /// <summary>Spalte, in der ein Rechtsklick die Spielerdaten zeigt. [ORIGINAL] Datei 0x400F0–0x400F8: 34 &lt; x &lt; 96.</summary>
    private static bool IsNameColumn(int x) => x is > 34 and < 96;

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        // Im Video bleibt der letzte Text stehen, solange die Maus im Dialog nichts Erklärbares trifft
        // („Status: RESERVE“ über „keine“).
        var status = HoverText(TeamUi.Rows(Club));
        if (!_info.Visible && (status is not null || _dialog is null))
            _status = status;
        if (_message.Update(input))
        {
            if (!_message.Visible && _messages.TryDequeue(out var lines))
                _message.Show([.. lines]);
            if (!_message.Visible && _renewals is not null)
                NextRenewal(actions);
            return;
        }
        if (_info.Update(input))
            return;
        if (_dialog is not null)
        {
            UpdateDialog(input, actions);
            return;
        }
        if (_renewals is not null)
        {
            NextRenewal(actions);
            return;
        }

        var rows = TeamUi.Rows(Club);
        var row = RowAt(input.MouseX, input.MouseY, rows.Count);
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            if (input.Pressed(Key.Escape) || row < 0 || !IsNameColumn(input.MouseX)
                || !Statistics.PlayerStatisticsScreen.OpenPlayerData(_info, Host.View.Game, rows[row]))
                Host.Show(_back!);
            return;
        }
        if (!input.LeftClick)
            return;
        if (input.MouseY < LeaveBelowY)
        {
            Host.Show(_back!);
            return;
        }
        if (row < 0)
            return;
        // [ORIGINAL] Bildschirm 0x3FFE0 (Datei 0x4015D–0x401D3): nur ausgeliehen (+0x0C) bzw. Ruhestand angekündigt (+0x18 Bit 0x80)
        // → Meldung statt Verhandlung; sonst öffnet 0x4A1DB (Aufruf 0x40208). Die Sperre und die Absage (Refused, nur alte
        // Spielstände; das Original kennt außer Bit 0x80 keine) meldet erst der Dialog beim Anklicken der Felder (0x4A692–0x4A770,
        // A363).
        var p = rows[row];
        if (p.OnLoan || p.Notice is ContractNotice.Retiring)
        {
            _message.Show(Contracts.Message(Contracts.Availability(actions.View.Game, p)!.Value, p));
            return;
        }
        Open(p, row);
    }

    private void Open(Player p, int row)
    {
        _row = row;
        // Die Abfragen des Dialogs lesen den Spielstand bei jedem Aufruf neu (nur lesen, keine Aktion).
        GameState Game() => Host.View.Game;
        _dialog = new ContractDialog(p, DialogRect(row), Contracts.OpenFields(p), p.InsurancePremium,
            () => Contracts.InsuranceOffer(Game(), Game().ActiveManager, Resolve(Game(), p)),
            (fields, years) => Contracts.EnterYears(Game(), Game().ActiveManager, Resolve(Game(), p), fields, years),
            () => Contracts.Availability(Game(), Resolve(Game(), p)));
    }

    /// <summary>Nächste Verhandlung am Saisonende öffnen, sonst zum nächsten Bildschirm.</summary>
    private void NextRenewal(GameActions actions)
    {
        OpenNextRenewal(actions);
        if (_dialog is null && !_message.Visible && _renewals!.Count == 0)
            Host.Show(_next!());
    }

    private void OpenNextRenewal(GameActions actions)
    {
        while (_dialog is null && !_message.Visible && _renewals!.TryDequeue(out var next))
        {
            // Der Spieler der Warteschlange kann zu einem Stand vor einem Rücksprung gehören.
            var player = Resolve(Host.View.Game, next.Player);
            if (!TransferModule.IsRenewalPending(player))
                continue;
            actions.Seasons.SwitchToRenewalManager(next.Manager); // Ablauf der Verhandlungen, nicht Öffnen
            if (_picture is null || _departed || _pictureManager != next.Manager)
                TakePicture(next.Manager);
            var row = _picture!.Select(r => r.Player.Id).ToList().IndexOf(player.Id);
            if (row < 0)
                continue;
            _renewal = (next.Manager, player);
            Open(player, row);
        }
    }

    /// <summary>Liste neu zeichnen (Datei 0x27C9F bzw. nach einem Abgang 0x27F31): offene Verträge mit „kein V.“ und altem Gehalt.</summary>
    private void TakePicture(int manager)
    {
        var game = Host.View.Game;
        _picture = TeamUi.Rows(Club).Select(p => (p, ContractText(p), game.Transfers.SalaryBeforeRenewal(p), TeamUi.ContractRowColor(p))).ToList();
        _pictureManager = manager;
        _departed = false;
    }

    private void UpdateDialog(InputState input, GameActions actions)
    {
        var d = _dialog!;
        switch (d.Update(input))
        {
            case ContractDialog.Outcome.Offer:
                Offer(d, actions);
                break;
            case ContractDialog.Outcome.Cancel:
                _dialog = null;
                if (_renewal is { } r)
                {
                    _departed = true; // „Abbruch“: der Spieler geht immer
                    Show(actions.Transfers.CancelRenewal(r.Manager, r.Player)?.Messages ?? [], actions);
                }
                else if (Resolve(Host.View.Game, d.Player).Notice == ContractNotice.Offered)
                    actions.Squads.NegotiateContract(d.Player, null, insured: false); // das Verlängerungsangebot ist verbraucht
                _renewal = null;
                break;
            default:
                if (d.Refusal is { } refusal)
                    _message.Show(Contracts.Message(refusal, d.Player));
                break;
        }
    }

    /// <summary>„Mach' ich!“: Verhandlung nach 0x4AB66; der Dialog schließt in jedem Fall, Absagen mit Meldung.</summary>
    private void Offer(ContractDialog d, GameActions actions)
    {
        var p = d.Player;
        _dialog = null;
        if (_renewal is { } r)
        {
            _renewal = null;
            if (actions.Transfers.NegotiateRenewal(r.Manager, p, d.Fields, d.Insured) is not var (result, outcome))
                return;
            _departed |= !outcome.Stays;
            var lines = new List<IReadOnlyList<string>>();
            if (result != NegotiationResult.Accepted)
                lines.Add(Contracts.Message(result, p));
            lines.AddRange(outcome.Messages);
            Show(lines, actions);
            return;
        }
        var answer = actions.Squads.NegotiateContract(p, d.Fields, d.Insured);
        if (answer is { } refusal and not NegotiationResult.Accepted)
            _message.Show(Contracts.Message(refusal, p));
    }

    private void Show(IReadOnlyList<IReadOnlyList<string>> messages, GameActions actions)
    {
        foreach (var lines in messages)
            _messages.Enqueue(lines);
        if (!_message.Visible && _messages.TryDequeue(out var first))
            _message.Show([.. first]);
        else if (_renewals is not null)
            NextRenewal(actions);
    }

    public override void Draw(Surface s, GameView view)
    {
        var mini = Assets.Mini;
        var club = TeamUi.OwnClub(view);
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        if (SeasonEnd)
            DrawSeasonEndBackground(s, club);
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange);

        const byte h = TeamUi.HeaderColor;
        // [ORIGINAL] Lage der Köpfe und Linien aus file40_11/file46_3 (siehe HeaderY).
        s.Text(mini, 7, HeaderY, "ART", h);
        s.Text(mini, 27, HeaderY, "NAME", h);
        s.Text(mini, 83, HeaderY, "SP", h);
        s.Text(mini, 97, HeaderY, "ST", h);
        s.Text(mini, 110, HeaderY, "TO", h);
        s.Text(mini, 123, HeaderY, "STATUS", h);
        s.Text(mini, 163, HeaderY, "E", h);
        s.Text(mini, 171, HeaderY, "V.DAUER", h);
        s.Text(mini, 217, HeaderY, "WERT", h);
        s.HLine(7, 25, 245, TeamUi.LineColor);
        s.HLine(7, 209, 245, TeamUi.LineColor);

        var rows = _picture?.Select(r => r.Player).ToList() ?? TeamUi.Rows(club);
        var hoverRow = _dialog is null && !_info.Visible && !_message.Visible ? RowAt(_mouseX, _mouseY, rows.Count) : -1;
        for (var i = 0; i < rows.Count; i++)
        {
            var p = rows[i];
            var y = FirstRowY + i * RowPitch;
            var c = _picture?[i].Color ?? TeamUi.ContractRowColor(p);
            if (i == hoverRow)
                TeamUi.HoverRow(s, Layout(rows.Count), i);
            s.Text(mini, 7, y, p.RoleShort, TeamUi.KindColor(p, c));
            s.Text(mini, 25, y, p.Name, c);
            // [ORIGINAL] Rechte Kanten der Zahlenspalten vermessen an DOSBox `pixel_vertraege`; „-“ der Torhüter steht 1 Pixel
            // links der Ziffernkante.
            s.TextRight(mini, 92, y, p.Games.ToString(), c);
            s.TextRight(mini, 106, y, p.Strength.ToString(), c);
            if (p.Role == PlayerRole.Goalkeeper)
                s.TextRight(mini, 117, y, "-", c);
            else
                s.TextRight(mini, 118, y, p.Goals.ToString(), c);
            // [ORIGINAL] STATUS bleibt bei einem gesunden, nicht eingesetzten Spieler leer (+0x0A = 0, Datei 0x422A4–0x422C3); „RESERVE“ ist, wer
            // ohne Reihe eingesetzt ist (Datei 0x42281–0x4229B).
            if (club.IsDressed(p) || p.InjuredGames > 0 || p.SuspendedGames > 0)
                s.Text(mini, 123, y, TeamUi.StatusText(club.StatusOf(p)), TeamUi.StatusColor(club.StatusOf(p), c));
            // [ORIGINAL] Spalte E = Belastung · 10 / 15, Farbe 0x10 über 130 wie in der Nationalaufstellung (Datei 0x42335–0x4236D;
            // A184).
            s.TextRight(mini, 170, y, TrainingRules.ExhaustionDisplay(p).ToString(),
                TrainingRules.ExhaustionWarning(p) ? Competitions.NationalLineupScreen.ExhaustionColor : c);
            s.Text(mini, 177, y, _picture?[i].Contract ?? ContractText(p), c);
            s.TextRight(mini, 260, y, $"{_picture?[i].Salary ?? p.MonthlySalary} DM", c);
        }

        _dialog?.Draw(s, Assets);
        TeamUi.StatusLine(s, Assets, 131, StatusY, _status);
        _info.Draw(s, Assets);
        _message.Draw(s, Assets);
    }

    /// <summary>Kachel rechts unten hinter den Verhandlungen am Saisonende (Fenster 2 × 2 Teile).</summary>
    public static readonly Rect SeasonEndTile = new(265, 195, 48, 38);

    /// <summary>Lage des Symbols 10 samt Rahmen in der Kachel <see cref="SeasonEndTile"/>.</summary>
    public const int SeasonEndSymbolX = 274, SeasonEndSymbolY = 200;

    /// <summary>
    /// Hintergrund der Verhandlungen am Saisonende (vor der Liste, Datei 0x27BDB–0x27CBD).
    /// [ORIGINAL] Hintergrund kb\22 (0x110:0x7A = Datei 0x45D46), Schrift 2 (0x0BECD), Vereinsname des Managers zentriert
    /// zwischen x 0 und 319 auf der Grundlinie 10, Farbe 0x1E, Schatten 0 (0x0B6A5, Datei 0x27BF3–0x27C2D); Fenster der Liste
    /// 0x0B155 bei (1 | 14) mit 11 × 11 Teilen (Datei 0x27C35–0x27C50) und Kachel 0x0B155 bei (265 | 195) mit 2 × 2 Teilen
    /// (Datei 0x27C58–0x27C73); nach der Liste Symbol 10 (Vertrag) mit Rahmen bei (274 | 200) (0x06CDF, Datei 0x27CA7–0x27CB8).
    /// DOSBox-Bild <c>file46_3</c> (KÖLNER EC): Zeile y 0–12 und Kachel (265 | 195)–(319 | 239) pixelgleich.
    /// </summary>
    private void DrawSeasonEndBackground(Surface s, Club club)
    {
        CompetitionWidgets.Centered(s, Assets.Flow, 0, 319, 10, club.Name, 0x1E, 0);
        Widgets.Frame(s, Assets, SeasonEndTile, FrameStyle.Orange);
        EventSymbols.Draw(s, Assets, EventSymbols.Source(EventSymbols.Contract), SeasonEndSymbolX, SeasonEndSymbolY);
    }

    /// <summary>„kein V.“ (DGROUP 0x510E).</summary>
    public const string NoContractText = "kein V.";

    /// <summary>
    /// Spalte V.DAUER: <see cref="Player.ContractText"/>, ohne Vertrag (Laufzeit 0, nur während der Verhandlung am Saisonende)
    /// „kein V.“. [ORIGINAL] Spielerliste Datei 0x423A2–0x423B0: +0x0B = 0 → DGROUP 0x510E ohne „(v)“; Bild <c>file46_3</c>
    /// (KJELLBERG, letzte Zeile), Pixel gleich.
    /// </summary>
    public static string ContractText(Player p) => p.ContractYears == 0 ? NoContractText : p.ContractText;

    private string? HoverText(IReadOnlyList<Player> rows)
    {
        if (_dialog is not null)
        {
            var d = _dialog.Rect;
            if (YearsField(d).Inflate(0).Contains(_mouseX, _mouseY) || new Rect(6, d.Y + 26, 70, 7).Contains(_mouseX, _mouseY))
                return "Dauer des Vertrages mit dem Spieler (in Saisons)";
            if (SalaryField(d).Contains(_mouseX, _mouseY) || new Rect(6, d.Y + 34, 70, 7).Contains(_mouseX, _mouseY))
                return "Monatliches Gehalt des Spielers";
            return null;
        }
        var layout = Layout(rows.Count);
        var row = PlayerHintLine.Row(layout, _mouseY);
        var column = PlayerHintLine.Column(layout, _mouseX);
        if (row < 0 || row >= rows.Count || column < 0)
            return null;
        var p = rows[row];
        return PlayerHintLine.Text(p, column, new PlayerHintInfo(Club.IsDressed(p), LineOf(p)), showExhaustion: false);
    }

    /// <summary>
    /// Maße der Liste für die Hinweiszeile. [ORIGINAL] em.exe Datei 0x400B4–0x400E0 (in 0x3FFE0): Ursprung 7 | 29, Rand 0xFF,
    /// Spaltenmaske 0x3D146 (Art, Name, Spiele, Durchschnittsstärke, Tore, Status, Tendenz, Vertragsdauer, Gehalt).
    /// </summary>
    public static PlayerListLayout Layout(int rows) => new(7, 29, rows - 1, 0xFF, 0x3D146);

    /// <summary>Reihe (1–4), in der der Spieler aufgestellt ist, sonst 0 (Kaderplatz +0x15 &amp; 0x7F).</summary>
    private int LineOf(Player p)
    {
        foreach (var slot in LineupSlot.All)
            if (Club.Lineup[slot] == p)
                return slot.Block + 1;
        return 0;
    }
}

/// <summary>Anmeldung im Hauptmenü.</summary>
internal static class ContractsMenuEntries
{
    [MenuEntry("Verträge")]
    private static Screen Open(ScreenHost host, Screen back) => new ContractsScreen(host, back);
}
