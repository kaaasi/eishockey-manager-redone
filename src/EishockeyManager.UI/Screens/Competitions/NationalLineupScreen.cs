using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Screens.Competitions;

/// <summary>
/// Aufstellung des Nationalteams (Menü des Bundestrainers → Mannschaft → Aufstellung).
/// </summary>
/// <remarks>
/// [ORIGINAL] Derselbe Bildschirm wie beim Verein (em.exe 0x108:0x2a, Datei 0x40364, Aufruf aus dem Menü mit
/// Kennwert 0), nur mit dem WM-Kader des „Managers 5“: Maße und Bausteine daher aus <see cref="LineupScreen"/>.
/// Unterschiede, die das Video `bundestrainer_00056` zeigt: NR ist die Zeile im Kader (1–29) und steht nur bei
/// eingesetzten Spielern, sonst bleiben NR und STATUS leer; „Eingesetzt“ zählt die Eingesetzten (höchstens 22).
/// Regeln: <see cref="NationalCoach"/> (Datei <c>CupsNational.Lineup.cs</c>).
/// <para>
/// Bedienung wie im Original (A010; Regeln <see cref="NationalCoach.ClickPlayer"/>): Klick auf
/// einen Block bzw. den Torhüterkasten wählt die Reihe (Nummer in Farbe 0x10), Klick auf einen Spieler der Liste setzt ihn
/// auf den ersten freien Platz seiner Art in dieser Reihe oder nimmt einen Aufgestellten heraus; Linksklick auf einen belegten
/// Platzknopf leert ihn (der Spieler ist danach nicht mehr eingesetzt), Rechtsklick außerhalb der Listenzeilen – auch auf
/// einen Platz – verlässt den Bildschirm. Tasten A und C wie beim
/// Verein. [ORIGINAL] B13 (A757): Rechtsklick auf einen Namen öffnet die Spielerinfo des WM-Kaderplatzes (Datei
/// 0x4084E–0x40872, 0x041AC); Escape führt wie der Rechtsklick außerhalb der Liste zurück.
/// </para>
/// </remarks>
public sealed class NationalLineupScreen : Screen
{
    /// <summary>Farbe der Zeile „Eingesetzt: n“. [ORIGINAL] Datei 0x41D84 (Farbe 0x10).</summary>
    public const byte DressedColor = 16;

    /// <summary>Spalte E bei Belastung über 130. [ORIGINAL] Datei 0x4233F (<c>mov byte [bp-0x6], 0x10</c>).</summary>
    public const byte ExhaustionColor = 0x10;

    private readonly Screen _back;
    private readonly MessageBox _message;
    /// <summary>[ORIGINAL] Farbe der Nummer der gewählten Reihe (Datei 0x4090A, sonst 2 Datei 0x408D3).</summary>
    public const byte SelectedLineColor = 0x10;

    private int? _selectedLine;
    private int _mouseX = -1, _mouseY = -1;

    public NationalLineupScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _message = new(() => host.View.GameOrNull?.ActiveManager.Name ?? "");
    }

    /// <summary>Aufstellung mit eigenem Weg zur Taktik (Eingriff im Spiel, <see cref="Live.LiveIntervention.OpenNational"/>).</summary>
    public NationalLineupScreen(ScreenHost host, Screen back, Func<Screen> tactics) : this(host, back) => _tactics = tactics;

    private readonly Func<Screen>? _tactics;

    /// <summary>
    /// Kennwert „im Spiel“ (Eingriff über Kopf/Logo, A455): Regeln von
    /// <see cref="NationalCoach.ClickPlayerInMatch"/> und <see cref="NationalCoach.ClearSlotInMatch"/>, Kopfzeile 0x40290 mit Land
    /// und Bundestrainer. [ORIGINAL] Derselbe Bildschirm 0x40364 wie beim Verein (<see cref="LineupScreen.InMatch"/>).
    /// </summary>
    public bool InMatch { get; init; }

    private static NationalCoach? CoachOf(GameView view) => view.GameOrNull?.National.NationalCoach;

    private NationalCoach? Coach => CoachOf(Host.View);

    /// <summary>Gewählte Reihe 0–3 bzw. <see cref="NationalCoach.GoalkeeperLine"/>, null = keine (DGROUP [bp−9] = 0xFF).</summary>
    public int? SelectedLine => _selectedLine;

    /// <summary>Meldungsfenster bzw. Kurzmeldung des Bildschirms.</summary>
    public MessageBox Message => _message;

    private readonly PlayerInfoPopup _info = new();

    /// <summary>Spielerdaten-Fenster (rechte Maustaste auf einen Namen, B13).</summary>
    public PlayerInfoPopup Info => _info;

    public override void Update(InputState input, GameActions actions)
    {
        _mouseX = input.MouseX;
        _mouseY = input.MouseY;
        if (_message.Update(input))
            return;
        if (_info.Update(input))
            return;
        if (CoachOf(actions.View) is not { } coach || input.Pressed(Key.Escape))
        {
            Leave(_back, actions);
            return;
        }

        var rows = coach.Rows;
        // B13 (A757): [ORIGINAL] Derselbe Bildschirm 0x40364 wie beim Verein: rechte Maustaste über der Namensspalte (0x22 < x <
        // 0x60) einer Zeile der Hinweiszeilen-Rechnung 0x41683 öffnet das Spielerdaten-Fenster 0x041AC (Abfrage Datei
        // 0x4084E–0x40872 ohne Sonderfall für Manager 5; Beleg `b13_nationalaufstellung_rechtsklick.py`); 0x041AC liest den
        // Kaderplatz des Managers am Zug (DGROUP 0xA70E, Datei 0x041B4–0x041CD), hier den WM-Kaderplatz.
        if (input.RightClick && input.MouseX is > 0x22 and < 0x60 && actions.View.GameOrNull is { } game
            && PlayerHintLine.Row(PlayerListLayout.Lineup(rows.Count), input.MouseY) is var hit and >= 0 && hit < rows.Count)
        {
            ShowPlayerData(game, coach, rows[hit]);
            return;
        }
        // [REMAKE] Wie beim Verein (LineupScreen) gibt es die Remake-Tasten A und C im Spiel nicht.
        switch (InMatch ? "" : input.Text.ToUpperInvariant())
        {
            case "C":
                actions.National.ClearFormation();
                return;
        }

        if (input.LeftClick && TeamUi.SwitchButton.Contains(input.MouseX, input.MouseY))
        {
            Leave(_tactics?.Invoke() ?? Tactics(Host, _back), actions);
            return;
        }

        // [ORIGINAL] Datei 0x40951–0x4095B: Ein Linksklick oberhalb von y 14 verlässt den Bildschirm, auch im Spiel.
        if (input.LeftClick && input.MouseY < LineupScreen.LeaveBelowY)
        {
            Leave(_back, actions);
            return;
        }

        var row = LineupScreen.RowAt(input.MouseX, input.MouseY, rows.Count);
        var player = row >= 0 ? rows[row] : null;
        if (!input.LeftClick && !input.RightClick)
            return;
        if (player is null)
        {
            // [ORIGINAL] Datei 0x40886–0x4088D: nur die linke Taste (DGROUP 0x5A16 = 1) erreicht Blöcke und Plätze; die rechte
            // (3) außerhalb der Listenzeilen – auch auf einem Platz – verlässt den Bildschirm (Datei 0x40D6B–0x40D78, Zeile 0x7F
            // aus 0x41683).
            if (input.RightClick)
                Leave(_back, actions);
            else
                ClickLines(actions, coach, input.MouseX, input.MouseY);
            return;
        }
        var (result, line) = InMatch
            ? actions.National.ClickPlayerInMatch(player, _selectedLine, input.RightClick, NationClub(coach))
            : actions.National.ClickPlayer(player, _selectedLine, input.RightClick);
        _selectedLine = line;
        Report(result);
    }

    /// <summary>
    /// Linksklick neben der Liste. [ORIGINAL] Datei 0x40890–0x40943: ein Block bzw. der Torhüterkasten wählt die Reihe. Datei
    /// 0x40AA3–0x40D0D: Klick auf einen belegten Platz schaltet „automatisch aufstellen“ ab und meldet das (Datei 0x40ACF–0x40AF3,
    /// „Auto-Aufstellung / ist deaktiviert !“, DGROUP 0x1249/0x124D); ein Verletzter oder Gesperrter mit Restdauer (+0x0D ≠ 0,
    /// +0x09 &amp; 3 ≠ 0) bleibt mit „Spieler ist“ / „noch gesperrt !“ stehen (Datei 0x40B37–0x40B5D), sonst wird der Platz leer
    /// und der Spieler ist nicht mehr eingesetzt (Datei 0x40CF8–0x40D0D). Ein leerer Platz ändert nichts (Datei 0x40AC4).
    /// </summary>
    private void ClickLines(GameActions actions, NationalCoach coach, int x, int y)
    {
        if (LineAt(x, y) is { } line)
            _selectedLine = line;
        if (!OnSlot(coach, x, y, out var slot) || LineupGrid.Shown(coach.Formation[slot]) is not { } placed)
            return;
        var wasAuto = coach.AutoLineupEnabled;
        if (placed.InjuredGames > 0 || placed.SuspendedGames > 0 || PenaltyMinutes(coach, placed) > 0) // K2: Strafbank im Spiel
        {
            actions.National.SwitchOffAutoLineup();
            _message.ShowShort("Spieler ist", "noch gesperrt !"); // ersetzt die Kurzmeldung davor
            return;
        }
        if (InMatch)
            actions.National.ClearSlotInMatch(slot); // [ORIGINAL] Datei 0x40CFD: im Spiel bleibt der Spieler eingesetzt
        else
            actions.National.ClearSlot(slot);
        if (wasAuto)
            _message.ShowShort("Auto-Aufstellung", "ist deaktiviert !");
    }

    /// <summary>Taktik des Nationalteams (gleicher Bildschirm wie beim Verein), Umschalter zurück zur Aufstellung.</summary>
    public static Screen Tactics(ScreenHost host, Screen back) =>
        TacticsScreen.ForNational(host, back, () => new NationalLineupScreen(host, back));

    /// <summary>
    /// Verlassen (Datei 0x41506–0x4151A): [ORIGINAL] 0x952C schreibt die Länderwerte aus der Aufstellung ohne Bedingung
    /// (<see cref="NationalModule.OnNationalLineupLeft"/>) – auch ohne Änderung und im Spiel.
    /// </summary>
    private void Leave(Screen next, GameActions actions)
    {
        if (Live.LiveIntervention.Running(_back) is { } open)
            actions.Matches.LeaveScreen(open.Team, open.Club, InterventionMode.Lineup);
        else if (actions.HasGame)
            actions.National.LeaveLineup();
        Host.Show(next);
    }

    /// <summary>
    /// Meldungen wie beim Verein (gleicher Bildschirm 0x40364, Kurzmeldung 0x0C0B8; <see cref="LineupScreen"/>): „Spieler ist“ /
    /// „Verletzt.“ bzw. „Gesperrt.“ (Datei 0x40E01–0x40E27), „Schon 22 Mann / im Team !“ (DGROUP 0x11D5), „Keine Reihe /
    /// ausgewählt !“ (DGROUP 0x1221), „Der darf da / nicht rein !“ (DGROUP 0x1229), „Kein / Platz mehr !“ (Datei 0x414C6).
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
            case LineupResult.SixSkaters: // [ORIGINAL] Datei 0x40EF7 (A875)
                _message.ShowShort(ShortMessageTexts.SixSkaters.Line1, ShortMessageTexts.SixSkaters.Line2);
                break;
        }
    }

    /// <summary>Reihe unter der Maus: Block 0–3 oder Torhüterkasten (<see cref="NationalCoach.GoalkeeperLine"/>).</summary>
    public static int? LineAt(int x, int y)
    {
        for (var b = 0; b < Lineup.Blocks; b++)
            if (LineupScreen.BlockBox(b).Contains(x, y))
                return b;
        return LineupScreen.GoalieBox.Contains(x, y) ? NationalCoach.GoalkeeperLine : null;
    }

    private static bool OnSlot(NationalCoach coach, int x, int y, out LineupSlot slot)
    {
        foreach (var s in LineupSlot.All)
        {
            if (LineupScreen.SlotButton(s, coach.Formation.SixthSkaterOpen).Contains(x, y))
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
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        if (InMatch && view.GameOrNull is { } game)
            Live.LiveIntervention.DrawHeader(s, Assets, game, national: true);
        Widgets.Frame(s, Assets, LineupScreen.Window, FrameStyle.Orange);
        if (CoachOf(view) is not { } coach)
            return;

        const byte h = TeamUi.HeaderColor;
        const int y0 = LineupScreen.HeaderY;
        s.Text(mini, 6, y0, "NR", h);
        s.Text(mini, 18, y0, "ART", h);
        s.Text(mini, 38, y0, "NAME", h);
        s.Text(mini, 95, y0, "SP", h);
        s.Text(mini, 109, y0, "STÄRKEN", h);
        s.Text(mini, 146, y0, "TO", h);
        s.Text(mini, 159, y0, "2m", h);
        s.Text(mini, 172, y0, "5m", h);
        s.Text(mini, 186, y0, "STATUS", h);
        s.Text(mini, 227, y0, "E", h);
        s.HLine(6, 25, 227, TeamUi.LineColor);
        s.HLine(6, 210, 227, TeamUi.LineColor);

        var rows = coach.Rows;
        var hoverRow = _info.Visible || _message.Visible ? -1 : LineupScreen.RowAt(_mouseX, _mouseY, rows.Count); // siehe TeamUi.HoverRow
        for (var i = 0; i < rows.Count; i++)
        {
            var p = rows[i];
            var y = LineupScreen.FirstRowY + i * LineupScreen.RowPitch;
            var c = TeamUi.RoleColor(p.Role);
            if (i == hoverRow)
                TeamUi.HoverRow(s, PlayerListLayout.Lineup(rows.Count), i);
            var penalty = PenaltyMinutes(coach, p); // auf der Strafbank nicht eingesetzt (+0x0A = 0), siehe LineupScreen
            if (penalty == 0 && coach.NumberOf(p) is { } number)
                s.TextRight(mini, 17, y, number.ToString(), c);
            // [ORIGINAL] ART in 0x13 bei Kaderplatz +0x0C ≠ 0 (Datei 0x42054–0x4205E). Im Satz 5 steht dort der Verein des Spielers (0x80 + Satz), also
            // jede Zeile in 0x13 (DOSBox `file19_06`, `file19_07`).
            s.Text(mini, 18, y, p.RoleShort, LineupScreen.LoanColor);
            s.Text(mini, 36, y, p.Name, c);
            s.TextRight(mini, 102, y, p.Games.ToString(), c);
            s.TextRight(mini, 116, y, p.Condition.ToString(), c);
            s.TextRight(mini, 128, y, p.Technique.ToString(), c);
            s.TextRight(mini, 140, y, p.Form.ToString(), c);
            s.TextRight(mini, 152, y, p.Role == PlayerRole.Goalkeeper ? "-" : p.Goals.ToString(), c);
            s.TextRight(mini, 165, y, p.Penalties2.ToString(), c);
            s.TextRight(mini, 178, y, p.Penalties5.ToString(), c);
            if (penalty > 0)
                s.Text(mini, 185, y, TeamUi.PenaltyText(penalty), TeamUi.PenaltyColor);
            else if (coach.StatusOf(p) is { } status)
                s.Text(mini, 185, y, TeamUi.StatusText(status), TeamUi.StatusColor(status, c));
            // [ORIGINAL] Spalte E = Belastung · 10 / 15, Farbe 0x10 über 130 (Datei 0x42335–0x4236D; A184).
            s.TextRight(mini, 231, y, TrainingRules.ExhaustionDisplay(p).ToString(), TrainingRules.ExhaustionWarning(p) ? ExhaustionColor : c);
        }
        TeamUi.StatusLine(s, Assets, 131, LineupScreen.StatusY, HoverText(coach, rows));

        for (var b = 0; b < Lineup.Blocks; b++)
        {
            Widgets.Frame(s, Assets, LineupScreen.BlockBox(b), FrameStyle.Orange);
            TeamUi.BlockLabel(s, Assets, b, b == _selectedLine ? SelectedLineColor : TeamUi.BlockLabelColor);
        }
        Widgets.Frame(s, Assets, LineupScreen.GoalieBox, FrameStyle.Orange);
        // [ORIGINAL] Zahl der eingesetzten Spieler (0x120:0x66 Modus 3, Datei 0x41D20) in Farbe 16 (Datei 0x41D84,
        // Video: dunkles Weinrot); die Vereinsaufstellung nimmt 17.
        s.TextCentered(mini, 282, 189, $"Eingesetzt: {rows.Count(p => coach.IsDressed(p) && PenaltyMinutes(coach, p) == 0)}", DressedColor);
        TeamUi.BlockLabel(s, Assets, Lineup.Blocks, _selectedLine == NationalCoach.GoalkeeperLine ? SelectedLineColor : TeamUi.BlockLabelColor);

        foreach (var slot in LineupSlot.All)
        {
            var r = LineupScreen.SlotButton(slot, coach.Formation.SixthSkaterOpen); // A875: wie beim Verein
            if (r.W == 0)
                continue;
            var number = LineupGrid.Shown(coach.Formation[slot]) is { } player ? coach.NumberOf(player) : null;
            TeamUi.SmallButton(s, Assets, r.X, r.Y, number);
        }

        TeamUi.DrawSwitch(s, Assets, toTactics: true);
        _message.Draw(s, Assets);
        _info.Draw(s, Assets);
    }

    /// <summary>
    /// Spielerdaten des WM-Kaderplatzes (B13). [ORIGINAL] 0x041AC vergleicht Manager +0x14 (beim Bundestrainer das Land) mit dem
    /// Verein des Spielers (Pool +0x1D, Adressen 0x7D6–0x801): ein Nationalspieler gehört nie zum Land, Gehalt also „-“, Marktwert
    /// nach Level (<see cref="PlayerDataContext.Create"/>).
    /// </summary>
    private void ShowPlayerData(GameState game, NationalCoach coach, Player row)
    {
        var player = coach.SlotOf(row);
        var source = coach.SourceOf(row);
        var playerClub = game.Clubs.FirstOrDefault(c => c.Players.Contains(source));
        var level = coach.Manager < game.Managers.Count ? game.Managers[coach.Manager].Level : 0;
        _info.Show(player, PlayerDataWindow.PurchasePrice(player),
            PlayerDataContext.Create(game, player, playerClub, game.Clubs[coach.Nation], level));
    }

    /// <summary>
    /// Text der Statuszeile wie beim Verein; NR ist hier die Platznummer im WM-Kader. [ORIGINAL] Listenzeilen über die
    /// Hinweiszeile em.exe 0x41683 (<see cref="PlayerHintLine"/>): Der Bildschirm ist derselbe wie beim Verein (Datei
    /// 0x40364, siehe Klasse), also auch der Aufruf 0x40845 mit Ursprung 7 | 29, Maske 0xF0C7, Rand 0xE9. Das
    /// Spielerdaten-Fenster (0x041AC) öffnet die rechte Maustaste auf einen Namen (B13, <see cref="ShowPlayerData"/>).
    /// </summary>
    private string? HoverText(NationalCoach coach, IReadOnlyList<Player> rows)
    {
        if (OnSlot(coach, _mouseX, _mouseY, out var slot))
            return LineupGrid.Shown(coach.Formation[slot]) is { } sp ? $"Name: {sp.Name} ({sp.Age} Jahre)" : null;
        var layout = PlayerListLayout.Lineup(rows.Count);
        var row = PlayerHintLine.Row(layout, _mouseY);
        var column = PlayerHintLine.Column(layout, _mouseX);
        if (row < 0 || column < 0)
            return null;
        var p = rows[row];
        return PlayerHintLine.Text(p, column,
            new PlayerHintInfo(coach.IsDressed(p), LineOf(coach, p), PenaltyMinutes(coach, p)), showExhaustion: true);
    }

    /// <summary>
    /// Spielpartner des Landes in der laufenden Paarung (Strafbank-Abfrage, Aufräumkonzept K2; Länderspiele rechnen mit einem
    /// eigenen Vereinsplatz ohne Kader, <c>NationalModule.RatedNation</c>), außerhalb des Spiels null.
    /// </summary>
    private Club? NationClub(NationalCoach coach) =>
        InMatch && _back is Live.LiveMatchScreen live
            ? live.Session.Shown.Select(m => m.Home.Index == coach.Nation ? m.Home : m.Away.Index == coach.Nation ? m.Away : null)
                .FirstOrDefault(c => c is not null)
            : null;

    /// <summary>
    /// Aufräumkonzept K2: Strafbank-Stand im Spiel wie beim Verein (<see cref="MatchEngine.PenaltyBoxMinutes"/>; derselbe Bildschirm
    /// 0x40364, Status +0x09 des Kaderplatzes des Managers am Zug); außerhalb des Spiels 0. Nur Abfrage.
    /// </summary>
    private int PenaltyMinutes(NationalCoach coach, Player p) =>
        NationClub(coach) is { } club ? MatchEngine.PenaltyBoxMinutes(club, coach.SlotOf(p)) : 0;

    /// <summary>Reihe (1–4), in der der Spieler im Nationalteam aufgestellt ist, sonst 0 (Kaderplatz +0x15 &amp; 0x7F).</summary>
    private static int LineOf(NationalCoach coach, Player p)
    {
        foreach (var slot in LineupSlot.All)
            if (coach.Formation[slot] == p)
                return slot.Block + 1;
        return 0;
    }
}
