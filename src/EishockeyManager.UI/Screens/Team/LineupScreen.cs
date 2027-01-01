using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Aufstellung (Hauptmenü → Mannschaft → Aufstellung). Vermessen aus dem UI-Video (ca. 9:00):
/// links die Kaderliste NR ART NAME SP STÄRKEN TO 2m 5m STATUS E, rechts vier Blöcke mit je drei Stürmern
/// und zwei Verteidigern (Rückennummern auf kleinen Knöpfen aus kb\2) und der Torhüter (TW).
/// </summary>
/// <remarks>
/// [ORIGINAL] Bedienung wie beim Nationalteam (derselbe Code, Datei 0x40364; A010):
/// Linksklick in einen Block bzw. den Torhüterkasten wählt die Reihe (Nummer in Farbe 0x10, Datei 0x40890–0x40943); ein
/// Linksklick auf einen belegten Platz leert ihn zusätzlich (Datei 0x40AA3–0x40D0D, danach nicht eingesetzt). Klick auf einen
/// Spieler der Liste: <see cref="Club.ClickPlayer"/> (Linksklick in die gewählte Reihe oder Aufgestellten heraus, Rechtsklick
/// einsetzen/herausnehmen). Rechtsklick außerhalb der Listenzeilen – auch auf einen Platz – verlässt den Bildschirm (Datei
/// 0x40D6B–0x40D78, Zeile 0x7F aus 0x41683). Höchstens 22 Eingesetzte („Schon 22 Mann / im Team !“), „Eingesetzt: n“ in
/// Farbe 16 (Datei 0x41D84).
/// [ORIGINAL] A364: NR (Kaderplatz + 1) und STATUS stehen nur bei Eingesetzten (Datei 0x42027–0x42031 bzw. 0x42281–0x422A7;
/// DOSBox <c>file34_3</c>: J.SCHULZ, DOBRYZINSKI, SANDNER ohne Nummer); Verletzte und Gesperrte zeigen den Status immer (A012).
/// [APPROX] Tasten A (Auto-Aufstellung) und C (leeren) – im Video nicht zu sehen. Unten rechts geht es zur Taktik.
/// </remarks>
public sealed class LineupScreen : Screen
{
    public static readonly Rect Window = new(1, 14, 240, 209);
    /// <summary>
    /// Grundlinie der Kopfzeile; die Linie liegt zwei Zeilen tiefer. [ORIGINAL] em.exe Datei 0x424DF–0x42525 (Text
    /// 0x30:0x831 auf der Grundlinie, Linie 0x30:0x995 bei Grundlinie + 2); Vorlage folge01_00528 (PV-02).
    /// </summary>
    public const int HeaderBaseline = 23;

    /// <summary>Oberkante der Kopfzeile in Mini (Großbuchstaben fünf Zeilen hoch, 19–23).</summary>
    public const int HeaderY = HeaderBaseline - 4;
    public const int FirstRowY = 29;
    public const int RowPitch = 6;
    public const int ListLeft = 3;
    public const int ListWidth = 235;
    public const int StatusY = 213;

    /// <summary>[ORIGINAL] Farbe von „Eingesetzt: n“ (Datei 0x41D84: 0x10), wie beim Nationalteam.</summary>
    public const byte DressedColor = 16;

    public static Rect BlockBox(int block) => new(246, 15 + 42 * block, 72, 38);
    public static readonly Rect GoalieBox = new(246, 183, 72, 38);

    /// <summary>Knopf eines Aufstellungsplatzes bei geschlossenem sechsten Feldspielerplatz (dessen Knopf ist dann leer).</summary>
    public static Rect SlotButton(LineupSlot slot) => SlotButton(slot, sixthOpen: false);

    /// <summary>
    /// Knopf eines Aufstellungsplatzes. [ORIGINAL] (A937): Mit offenem sechsten Feldspielerplatz (<see cref="LineupGrid.SixthOpen"/>)
    /// hat die Abwehrhälfte der Reihe 1 drei Knöpfe auf den x-Werten des Sturms (Original x 0x102 + 0x12 · i statt 0x10B, Datei
    /// 0x40681–0x4068D und 0x413E8–0x414B4); geschlossen ist der sechste Platz unsichtbar (<see cref="Rect"/> der Breite 0).
    /// </summary>
    public static Rect SlotButton(LineupSlot slot, bool sixthOpen)
    {
        if (slot.IsSixthSkater && !sixthOpen)
            return default;
        return slot.Role switch
        {
            PlayerRole.Goalkeeper => new Rect(276, 203, TeamUi.SmallButtonWidth, TeamUi.SmallButtonHeight),
            PlayerRole.Defender when sixthOpen && slot.Block == 0 =>
                new Rect(258 + 18 * slot.Index, 35, TeamUi.SmallButtonWidth, TeamUi.SmallButtonHeight),
            PlayerRole.Defender => new Rect(267 + 18 * slot.Index, 35 + 42 * slot.Block, TeamUi.SmallButtonWidth, TeamUi.SmallButtonHeight),
            _ => new Rect(258 + 18 * slot.Index, 22 + 42 * slot.Block, TeamUi.SmallButtonWidth, TeamUi.SmallButtonHeight),
        };
    }

    /// <summary>[ORIGINAL] Spalte ART eines Ausgeliehenen in 0x13 (Kaderplatz +0x0C ≠ 0, Datei 0x42054–0x4205E), sonst die Farbe der Zeile.</summary>
    public static byte RoleTextColor(Player player, byte rowColor) => player.OnLoan ? LoanColor : rowColor;

    /// <summary>[ORIGINAL] Farbe der Spalte ART bei Kaderplatz +0x0C ≠ 0 (Datei 0x4205E).</summary>
    public const byte LoanColor = 0x13;

    private readonly Screen _back;
    private readonly MessageBox _message;
    private (string Line1, string Line2)? _queued;
    /// <summary>[ORIGINAL] Farbe der Nummer der gewählten Reihe (Datei 0x4090A, sonst 2 Datei 0x408D3), wie beim Nationalteam.</summary>
    public const byte SelectedLineColor = 0x10;

    private int? _selectedLine;
    private int _mouseX = -1, _mouseY = -1;
    private readonly PlayerInfoPopup _info = new();

    /// <summary>Spielerdaten-Fenster (rechte Maustaste auf einen Namen).</summary>
    public PlayerInfoPopup Info => _info;

    public LineupScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    /// <summary>Aufstellung mit eigenem Weg zur Taktik (Eingriff im Spiel, <see cref="Live.LiveIntervention"/>).</summary>
    public LineupScreen(ScreenHost host, Screen back, Func<Screen> tactics) : this(host, back) => _tactics = tactics;

    private readonly Func<Screen>? _tactics;

    /// <summary>
    /// Kennwert „im Spiel“ (DGROUP 0x2D6 + Manager über 0x48E28): Regeln aus
    /// <see cref="Club.ClickPlayerInMatch"/> und <see cref="Club.ClearLineupSlotInMatch"/>, Kopfzeile 0x40290.
    /// </summary>
    public bool InMatch { get; init; }

    /// <summary>Eigener Verein für Eingaben und Abfragen außerhalb von <see cref="Draw(Surface, GameView)"/> (nur lesen).</summary>
    private Club Club => TeamUi.OwnClub(Host.View);

    private LineupGrid? _grid;

    /// <summary>
    /// Gitter des Bildschirms (K07, A971/A972): Kennzeichen „sechster Platz offen“ und Anzeige des sechsten in einer Sturmzelle.
    /// [ORIGINAL] Bildschirmzustand der Aufstellung 0x40364 (<c>[bp−0x0E]</c>, <c>[bp−0x46]</c>), gesetzt beim Aufbau (Datei
    /// 0x403DB–0x404FD, <see cref="Enter"/>); nur lesend aus dem Spielzustand, AGENTS.md §4.
    /// </summary>
    public LineupGrid Grid => _grid ??= LineupGrid.Build(Club.Lineup);

    /// <summary>Aufbau: Gitter neu aus der Aufstellung (Datei 0x403DB–0x404FD).</summary>
    public override void Enter() => _grid = LineupGrid.Build(Club.Lineup);

    /// <summary>Gewählte Reihe 0–3 bzw. <see cref="Lineup.GoalkeeperLine"/>, null = keine (DGROUP [bp−9] = 0xFF beim Aufbau).</summary>
    public int? SelectedLine => _selectedLine;

    /// <summary>Zeilen der offenen Meldung (leer, wenn keine offen ist).</summary>
    public IReadOnlyList<string> MessageLines => _message.Lines;

    /// <summary>Ist die offene Meldung eine Kurzmeldung (0x0C0B8)?</summary>
    public bool MessageIsShort => _message.Short is not null;

    /// <summary>Linksklicks mit kleinerem y verlassen die Aufstellung (Datei 0x40951).</summary>
    public const int LeaveBelowY = 14;

    /// <summary>
    /// Zeile der Kaderliste unter der Maus oder −1. [ORIGINAL] Klick, Markierung und Hinweiszeile nehmen dieselbe Rechnung 0x41683 (Aufruf Datei 0x40845):
    /// (y − 29) / 6 zur Null hin, also zählt y 24 bis 34 zur ersten Zeile, und x bis 0xE9. Nachbildung <c>r36_funde_mannschaft.py</c>, Abschnitt 6.
    /// </summary>
    public static int RowAt(int x, int y, int rows)
    {
        var layout = PlayerListLayout.Lineup(rows);
        return x >= 0 && x <= layout.RightEdge ? PlayerHintLine.Row(layout, y) : -1;
    }

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        if (_message.Update(input))
            return;
        // [ORIGINAL] Die zweite Meldung folgt, sobald die erste weg ist (em.exe Datei 0x40ACF–0x40B55: erst „ist deaktiviert !“, dann die Sperre).
        if (_queued is { } next && !_message.Visible)
        {
            _queued = null;
            _message.ShowShort(next.Line1, next.Line2);
            return;
        }
        if (_info.Update(input))
            return;

        var wasAuto = Club.AutoLineupEnabled;
        HandleInput(input, actions);
        // [ORIGINAL] em.exe Datei 0x40ADE: Ein Eingriff von Hand schaltet die
        // Einstellung „automatisch aufstellen“ ab und meldet „Auto-Aufstellung / ist deaktiviert !“ (DGROUP 0x124D; Texte
        // Datei 0x1AE4B/0x1AE5C). [ORIGINAL] Kommt eine zweite Meldung hinzu (Datei 0x40B55, 0x40EB9), steht „ist deaktiviert !“
        // vorn, die zweite danach – auch wenn der Klick nichts ändert (A807, Beleg `k07_meldung.py`, Datei 0x40ACF–0x40B55). Im Spiel
        // fehlt sie: Dort ist die Einstellung aus und bleibt unberührt (Datei 0x54FCE–0x54FE8, <see cref="Club.ClickPlayerInMatch"/>).
        if (wasAuto && !Club.AutoLineupEnabled)
        {
            if (_message.Short is { } second)
                _queued = (second.Line1, second.Line2);
            _message.ShowShort("Auto-Aufstellung", "ist deaktiviert !");
        }
    }

    private void HandleInput(InputState input, GameActions actions)
    {
        var rows = TeamUi.Rows(Club);
        // [ORIGINAL] em.exe 0x400E9–0x4010D bzw. 0x4084E–0x40872: rechte Maustaste (Ereignis 3) über der Namensspalte
        // (34 < x < 96) einer Zeile der Hinweiszeilen-Rechnung 0x41683 öffnet das Spielerdaten-Fenster 0x041AC
        // (Sichtbarkeit über PlayerDataContext.Create).
        if (input.RightClick && input.MouseX is > 0x22 and < 0x60 && actions.View.GameOrNull is { } game
            && PlayerHintLine.Row(PlayerListLayout.Lineup(rows.Count), input.MouseY) is var hit and >= 0 && hit < rows.Count
            && Statistics.PlayerStatisticsScreen.OpenPlayerData(_info, game, rows[hit]))
            return;
        if (input.Pressed(Key.Escape))
        {
            Leave(actions, _back);
            return;
        }

        // [REMAKE] Die Remake-Taste C gibt es im Spiel nicht (sie würde die Regeln „im Spiel“ umgehen). [ORIGINAL] A681: Eine Taste
        // „A“ gibt es nicht; „automatisch aufstellen“ schaltet der Knopf im Taktikbildschirm (Datei 0x47CA0).
        switch (InMatch ? "" : input.Text.ToUpperInvariant())
        {
            case "C":
                actions.Squads.ClearLineup();
                return;
        }

        if (input.LeftClick && TeamUi.SwitchButton.Contains(input.MouseX, input.MouseY))
        {
            if (_tactics is not null)
                Leave(actions, _tactics());
            else if (MenuEntries.TryCreate("Taktik", Host, _back, out var tactics))
                Leave(actions, tactics!);
            return;
        }

        // [ORIGINAL] Datei 0x40951–0x4095B: Ein Linksklick oberhalb von y 14 verlässt den Bildschirm, auch im Spiel.
        if (input.LeftClick && input.MouseY < LeaveBelowY)
        {
            Leave(actions, _back);
            return;
        }

        var listRow = RowAt(input.MouseX, input.MouseY, rows.Count);
        var player = listRow >= 0 ? rows[listRow] : null;
        if (player is null)
        {
            // [ORIGINAL] Datei 0x40D6B–0x40D78: Rechtsklick außerhalb der Listenzeilen verlässt den Bildschirm.
            if (input.RightClick)
                Leave(actions, _back);
            else if (input.LeftClick)
                ClickLines(actions, input.MouseX, input.MouseY);
            return;
        }
        if (!input.LeftClick && !input.RightClick)
            return;
        var (result, line) = InMatch
            ? actions.Squads.ClickPlayerInMatch(player, _selectedLine, input.RightClick, Grid)
            : actions.Squads.ClickPlayer(player, _selectedLine, input.RightClick, Grid);
        _selectedLine = line;
        Report(result);
    }

    /// <summary>
    /// Linksklick rechts neben der Liste. [ORIGINAL] Datei 0x40890–0x40943: ein Block bzw. der Torhüterkasten wählt die Reihe.
    /// Datei 0x4095E–0x40D0D: Klick auf einen belegten Platz – Verletzter oder Gesperrter mit Restdauer (+0x0D ≠ 0, +0x09 &amp; 3 ≠ 0):
    /// Kurzmeldung „Spieler ist“ / „noch gesperrt !“ (Datei 0x40B37–0x40B55, auch für Verletzte); sonst Platz leeren, der Spieler
    /// ist nicht mehr eingesetzt (Datei 0x40CF8–0x40D0D). Beides schaltet außerhalb des Spiels „automatisch aufstellen“ ab (Datei 0x40ACF–0x40ADE); ein
    /// leerer Platz ändert nichts (Datei 0x40AC4); leer ist auch der Platz eines Verletzten (<see cref="LineupGrid.PlayerAt"/>). Im Remake
    /// nimmt die Sperre den Spieler schon aus der Aufstellung – die Meldung tritt nur auf, wenn sie nach dem Aufstellen entsteht.
    /// </summary>
    private void ClickLines(GameActions actions, int x, int y)
    {
        if (LineAt(x, y) is { } line)
            _selectedLine = line;
        if (!OnSlot(x, y, out var slot) || Grid.PlayerAt(Club.Lineup, slot) is not { } placed)
            return;
        if (placed.InjuredGames > 0 || placed.SuspendedGames > 0 || PenaltyMinutes(Club, placed) > 0) // A808: Strafbank im Spiel
        {
            if (!InMatch) // im Spiel ist die Einstellung schon aus (Datei 0x54FE8)
                actions.Squads.SwitchOffAutoLineup();
            _message.ShowShort("Spieler ist", "noch gesperrt !");
            return;
        }
        if (InMatch)
            actions.Squads.ClearLineupSlotInMatch(slot, Grid);
        else
            actions.Squads.ClearLineupSlot(slot, Grid);
    }

    /// <summary>Reihe unter der Maus: Block 0–3 oder Torhüterkasten (<see cref="Lineup.GoalkeeperLine"/>).</summary>
    public static int? LineAt(int x, int y)
    {
        for (var b = 0; b < Lineup.Blocks; b++)
            if (BlockBox(b).Contains(x, y))
                return b;
        return GoalieBox.Contains(x, y) ? Lineup.GoalkeeperLine : null;
    }

    /// <summary>
    /// Verlassen (Datei 0x41506–0x4151A): [ORIGINAL] 0x952C schreibt die Felder des Managervereins aus der Aufstellung ohne
    /// Bedingung (<see cref="GameState.OnLineupLeft"/>, A858) – auch ohne Änderung und im Spiel
    /// (dieselbe Funktion 0x40364; dort aus dem laufenden Spiel, <see cref="MatchActions.LeaveScreen"/>). Das bloße Öffnen ändert nichts (AGENTS.md §4).
    /// </summary>
    private void Leave(GameActions actions, Screen next)
    {
        if (Live.LiveIntervention.Running(_back) is { } open)
            actions.Matches.LeaveScreen(open.Team, open.Club, InterventionMode.Lineup);
        else if (actions.HasGame)
            actions.Squads.LeaveLineup();
        Host.Show(next);
    }

    /// <summary>
    /// Meldungen (Texte aus em.exe); „Schon 22 Mann / im Team !“ aus DGROUP 0x11D5. [ORIGINAL] Die Aufstellung ruft für alle Fälle die
    /// Kurzmeldung 0x0C0B8 – ohne Knopf, schließt von selbst. E2 (docs/archiv/analyse/re-runde-12.md):
    /// Ein Gesperrter oder Verletzter aus der Kaderliste ergibt „Spieler ist“ / „Gesperrt.“ bzw. „Verletzt.“ (Datei 0x40E01–0x40E27,
    /// Zeile 2 aus DGROUP 0xB88/0xB84, gemeinsamer Aufruf 0x40EB9); Zeile 1 ist fester Text, kein Name. „noch gesperrt !“ gehört zum
    /// Klick auf den Platz (siehe <see cref="ClickLines"/>, Datei 0x40B55). „Keine Reihe / ausgewählt !“ (DGROUP 0x1221),
    /// „Der darf da / nicht rein !“ (DGROUP 0x1229, Datei 0x40E77–0x40EB9) und „Kein / Platz mehr !“ (Datei 0x414C6) wie beim
    /// Nationalteam (A010).
    /// </summary>
    private void Report(LineupResult result)
    {
        switch (result)
        {
            case LineupResult.Injured:
                _message.ShowShort("Spieler ist", "Verletzt.");
                break;
            case LineupResult.Suspended:
                _message.ShowShort("Spieler ist", "Gesperrt.");
                break;
            case LineupResult.WrongRole:
                _message.ShowShort("Der darf da", "nicht rein !");
                break;
            case LineupResult.RosterFull:
                _message.ShowShort("Schon 22 Mann", "im Team !");
                break;
            case LineupResult.NoLineSelected:
                _message.ShowShort("Keine Reihe", "ausgewählt !");
                break;
            case LineupResult.NoRoom:
                _message.ShowShort(ShortMessageTexts.NoRoom.Line1, ShortMessageTexts.NoRoom.Line2);
                break;
            case LineupResult.SixSkaters:
                _message.ShowShort(ShortMessageTexts.SixSkaters.Line1, ShortMessageTexts.SixSkaters.Line2);
                break;
        }
    }

    private bool OnSlot(int x, int y, out LineupSlot slot)
    {
        foreach (var s in LineupSlot.All)
        {
            if (SlotButton(s, Grid.SixthOpen).Contains(x, y))
            {
                slot = s;
                return true;
            }
        }
        slot = default;
        return false;
    }

    public override void Draw(Surface s, GameView view)
    {
        var mini = Assets.Mini;
        var game = view.Game;
        var club = TeamUi.OwnClub(view);
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        if (InMatch)
            Live.LiveIntervention.DrawHeader(s, Assets, game);
        Widgets.Frame(s, Assets, Window, FrameStyle.Orange);

        const byte h = TeamUi.HeaderColor;
        // [ORIGINAL] Kopfzeile und Linien vermessen an DOSBox `pixel_aufstellung` (Linien x 7–232, y 25 und 209).
        s.Text(mini, 7, HeaderY, "NR", h);
        s.Text(mini, 19, HeaderY, "ART", h);
        s.Text(mini, 39, HeaderY, "NAME", h);
        s.Text(mini, 95, HeaderY, "SP", h);
        s.Text(mini, 109, HeaderY, "STÄRKEN", h);
        s.Text(mini, 146, HeaderY, "TO", h);
        s.Text(mini, 159, HeaderY, "2m", h);
        s.Text(mini, 172, HeaderY, "5m", h);
        s.Text(mini, 187, HeaderY, "STATUS", h);
        s.Text(mini, 227, HeaderY, "E", h);
        s.HLine(7, HeaderBaseline + 2, 226, TeamUi.LineColor);
        s.HLine(7, 209, 226, TeamUi.LineColor);

        var rows = TeamUi.Rows(club);
        // [ORIGINAL] Eingesetzt ist +0x0A ≠ 0. Verletzung (Datei 0x5C50) und Strafe (Datei 0x35BFD) löschen es: im Spiel ohne NR und nicht in
        // „Eingesetzt: n“ (Datei 0x4BE99; DOSBox `file36_1`: 22 vor dem Spiel, ein Verletzter, ein Bestrafter → 20).
        var dressed = club.Dressed.Where(p => PenaltyMinutes(club, p) == 0).ToHashSet();
        var hoverRow = _info.Visible || _message.Visible ? -1 : RowAt(_mouseX, _mouseY, rows.Count); // siehe TeamUi.HoverRow
        for (var i = 0; i < rows.Count; i++)
        {
            var p = rows[i];
            var y = FirstRowY + i * RowPitch;
            var c = TeamUi.RoleColor(p.Role);
            if (i == hoverRow)
                TeamUi.HoverRow(s, PlayerListLayout.Lineup(rows.Count), i);
            // [ORIGINAL] A364: NR (Kaderplatz + 1) nur bei Eingesetzten (Datei 0x42027–0x42031: +0x0A = 0 → leer; DOSBox file34_3).
            if (dressed.Contains(p))
                s.TextRight(mini, 17, y, p.Number.ToString(), c);
            s.Text(mini, 18, y, p.RoleShort, RoleTextColor(p, c));
            s.Text(mini, 36, y, p.Name, c);
            // [ORIGINAL] Rechte Kanten der Zahlenspalten vermessen an DOSBox `pixel_aufstellung`; „-“ der Torhüter steht
            // 1 Pixel links der Ziffernkante.
            s.TextRight(mini, 103, y, p.Games.ToString(), c);
            s.TextRight(mini, 117, y, p.Condition.ToString(), c);
            s.TextRight(mini, 129, y, p.Technique.ToString(), c);
            s.TextRight(mini, 141, y, p.Form.ToString(), c);
            if (p.Role == PlayerRole.Goalkeeper)
                s.TextRight(mini, 152, y, "-", c);
            else
                s.TextRight(mini, 153, y, p.Goals.ToString(), c);
            s.TextRight(mini, 166, y, p.Penalties2.ToString(), c);
            s.TextRight(mini, 178, y, p.Penalties5.ToString(), c);
            if (PenaltyMinutes(club, p) is > 0 and var minutes)
                s.Text(mini, 185, y, TeamUi.PenaltyText(minutes), TeamUi.PenaltyColor);
            else if (dressed.Contains(p) || p.InjuredGames > 0 || p.SuspendedGames > 0)
                s.Text(mini, 185, y, TeamUi.StatusText(club.StatusOf(p)), TeamUi.StatusColor(club.StatusOf(p), c));
            // [ORIGINAL] Spalte E = Belastung · 10 / 15, Farbe 0x10 über 130 wie in der Nationalaufstellung (Datei 0x42335–0x4236D;
            // A184).
            s.TextRight(mini, 232, y, TrainingRules.ExhaustionDisplay(p).ToString(),
                TrainingRules.ExhaustionWarning(p) ? Competitions.NationalLineupScreen.ExhaustionColor : c);
        }
        TeamUi.StatusLine(s, Assets, 131, StatusY, HoverText(club, rows));

        for (var b = 0; b < Lineup.Blocks; b++)
        {
            Widgets.Frame(s, Assets, BlockBox(b), FrameStyle.Orange);
            TeamUi.BlockLabel(s, Assets, b, b == _selectedLine ? SelectedLineColor : TeamUi.BlockLabelColor);
        }
        Widgets.Frame(s, Assets, GoalieBox, FrameStyle.Orange);
        s.TextCentered(mini, 282, 189, $"Eingesetzt: {dressed.Count}", DressedColor);
        TeamUi.BlockLabel(s, Assets, Lineup.Blocks, _selectedLine == Lineup.GoalkeeperLine ? SelectedLineColor : TeamUi.BlockLabelColor);

        foreach (var slot in LineupSlot.All)
        {
            var r = SlotButton(slot, Grid.SixthOpen);
            if (r.W == 0)
                continue;
            var player = Grid.PlayerAt(club.Lineup, slot); // A972: der sechste in der geleerten Sturmzelle
            TeamUi.SmallButton(s, Assets, r.X, r.Y, player?.Number);
        }

        TeamUi.DrawSwitch(s, Assets, toTactics: true);
        _message.Draw(s, Assets);
        _info.Draw(s, Assets);
    }

    /// <summary>
    /// Text der Statuszeile für die Spalte bzw. den Platz unter der Maus. [ORIGINAL] Listenzeilen: Hinweiszeile
    /// em.exe 0x41683, siehe <see cref="PlayerHintLine"/> (Aufruf 0x40845: Ursprung 7 | 29, Maske 0xF0C7, Rand 0xE9).
    /// </summary>
    private string? HoverText(Club club, IReadOnlyList<Player> rows)
    {
        if (OnSlot(_mouseX, _mouseY, out var slot))
            return Grid.PlayerAt(club.Lineup, slot) is { } sp ? $"Name: {sp.Name} ({sp.Age} Jahre)" : null;
        var layout = PlayerListLayout.Lineup(rows.Count);
        var row = PlayerHintLine.Row(layout, _mouseY);
        var column = PlayerHintLine.Column(layout, _mouseX);
        if (row < 0 || column < 0)
            return null;
        var p = rows[row];
        return PlayerHintLine.Text(p, column, new PlayerHintInfo(club.IsDressed(p), LineOf(club, p), PenaltyMinutes(club, p)),
            showExhaustion: true);
    }

    /// <summary>
    /// A808 (Dateigrenze erweitert): Strafbank-Stand im Spiel aus dem Spielkern
    /// (<see cref="MatchEngine.PenaltyBoxMinutes"/>); außerhalb des Spiels 0. Nur Abfrage, keine Änderung am Spielzustand.
    /// </summary>
    private int PenaltyMinutes(Club club, Player p) => InMatch ? MatchEngine.PenaltyBoxMinutes(club, p) : 0;

    /// <summary>Reihe (1–4), in der der Spieler aufgestellt ist, sonst 0 (Kaderplatz +0x15 &amp; 0x7F).</summary>
    private static int LineOf(Club club, Player p)
    {
        foreach (var slot in LineupSlot.All)
            if (club.Lineup[slot] == p)
                return slot.Block + 1;
        return 0;
    }
}

/// <summary>Anmeldung im Hauptmenü.</summary>
internal static class LineupMenuEntries
{
    [MenuEntry("Aufstellung")]
    private static Screen Open(ScreenHost host, Screen back) => new LineupScreen(host, back);
}
