using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Taktik (Hauptmenü → Mannschaft → Taktik oder aus der Aufstellung unten rechts). Vermessen aus dem UI-Video
/// (ca. 9:20–10:10) per Template-Matching der Grafiken aus kb\2, kb\4 und kb\9:
/// oben links Torwartwechsel, links Linienwechsel mit Minuten je Reihe, rechts Einsatz (Gesicht) und Angriff
/// (Trompete) je Block und Spielstand.
/// </summary>
/// <remarks>
/// Bedienung: Pfeil oben = nächster Wert bzw. Modus, unten = voriger; Reiter 1–4 wählen den Block.
/// Felder sind nur aktiv, wenn der zugehörige Modus es erlaubt (Minuten nur bei „Minuten-Vorgabe“).
/// [ORIGINAL] Einsatz und Angriff sind nur bei „SEMI“ hell und änderbar (Datei 0x47D9B, 0x488F6); bei „AUTOM.“ stehen
/// gedimmt die Werte der Automatik, bei „MANUELL“ gedimmt die eigenen Werte (Grenzen siehe <see cref="Tactics"/>).
/// [APPROX] Richtung der Pfeile bei den Modi.
/// [ORIGINAL] Die vier Modusfelder rollen beim Verstellen (<see cref="ValueRoll"/>, Datei 0x48C02–0x48C88), wenn die Option „Scrolling“ an ist
/// (<see cref="Manager.Scrolling"/>, 0x48C30); aus steht der neue Wert sofort. Zahlenfelder und Reiter rollen nicht, der Aufbau auch nicht
/// (0x482E9 mit Richtung 0). [ABWEICHUNG] Beim Nationalteam gilt die Option des Managers am Zug: Wer das Rollen abschaltet, will es auch
/// dort nicht sehen. Das Original liest dort mit Manager 5 (DGROUP 0xA70E) das Byte 0x125 hinter der Option, das nie 0 ist, und rollt immer.
/// </remarks>
public sealed class TacticsScreen : RollingScreen
{
    public static readonly Rect GoaliePanel = new(9, 33, 120, 38);
    public static readonly Rect LinePanel = new(9, 84, 120, 133);
    public static readonly Rect BlockPanel = new(145, 21, 168, 190);

    /// <summary>
    /// Sichtbarer Ausschnitt der vier Modusfelder. [ORIGINAL] Ecke (71 | 42), (13 | 116), (152 | 80), (248 | 80) (DGROUP 0x52DA, 0x52EA) + 3,
    /// Breite DGROUP 0x530A, Höhe <see cref="ModeHeight"/> (0x48C43–0x48C78).
    /// </summary>
    public static readonly Rect GoalieField = new(74, 45, 37, ModeHeight);
    public static readonly Rect LineChangeField = new(16, 119, 94, ModeHeight);
    public static readonly Rect EffortField = new(155, 83, 41, ModeHeight);
    public static readonly Rect AttackField = new(251, 83, 41, ModeHeight);

    /// <summary>Höhe eines Modusfelds und eines Streifens der Walze (Datei 0x48C6A, 0x47F80).</summary>
    public const int ModeHeight = 13;

    /// <summary>Pfeilpaare (17 hoch) neben den Modus-Knöpfen.</summary>
    public static readonly Rect GoalieArrows = new(115, 43, TeamUi.ArrowWidth, TeamUi.ArrowHeight);
    public static readonly Rect LineChangeArrows = new(114, 117, TeamUi.ArrowWidth, TeamUi.ArrowHeight);
    public static readonly Rect EffortArrows = new(200, 81, TeamUi.ArrowWidth, TeamUi.ArrowHeight);
    public static readonly Rect AttackArrows = new(296, 81, TeamUi.ArrowWidth, TeamUi.ArrowHeight);

    public const int FieldWidth = 23;
    public const int FieldHeight = 12;
    public const int RowPitch = 16;

    /// <summary>Reiter der Blöcke 1–4.</summary>
    public static Rect BlockTab(int block) => new(182 + 25 * block, 36, 21, 12);

    /// <summary>Minutenfeld einer Reihe (0–3), Abwehr links, Sturm rechts.</summary>
    public static Rect MinutesField(int line, bool forwards) => new(forwards ? 88 : 12, 146 + RowPitch * line, FieldWidth, FieldHeight);

    public static Rect MinutesArrows(int line, bool forwards) =>
        new(forwards ? 114 : 38, 145 + RowPitch * line, TeamUi.ArrowWidth, TeamUi.CompactArrowHeight);

    /// <summary>Feld eines Spielstands, Einsatz links, Angriff rechts.</summary>
    public static Rect SituationField(ScoreSituation situation, bool attack) =>
        new(attack ? 271 : 151, 103 + RowPitch * (int)situation, FieldWidth, FieldHeight);

    public static Rect SituationArrows(ScoreSituation situation, bool attack) =>
        new(attack ? 296 : 177, 102 + RowPitch * (int)situation, TeamUi.ArrowWidth, TeamUi.CompactArrowHeight);

    private readonly Screen _back;
    private bool _national;
    private readonly Func<Screen>? _lineup;
    private bool? _autoAtOpen;
    private int _block;

    /// <summary>Feld, das gerade rollt (<see cref="RollingScreen.Roll"/>).</summary>
    private Rect _rolling;

    private static readonly string[] GoalieTexts = Texts<GoalieMode>(Tactics.ModeText);
    private static readonly string[] LineChangeTexts = Texts<LineChangeMode>(Tactics.LineChangeText);
    private static readonly string[] ModeTexts = Texts<TacticMode>(Tactics.ModeText);

    private static string[] Texts<T>(Func<T, string> text) where T : struct, Enum => [.. Enum.GetValues<T>().Select(text)];

    public TacticsScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _block = BlockOfTurn(host, national: false);
    }

    /// <summary>Taktik des eigenen Vereins mit eigenem Weg zur Aufstellung (<see cref="InMatch"/>).</summary>
    public TacticsScreen(ScreenHost host, Screen back, Func<Screen> lineup)
        : this(host, back) => _lineup = lineup;

    /// <summary>Taktik des Bundestrainers mit eigenem Weg zur Aufstellung; nur mit ernanntem Bundestrainer.</summary>
    public static TacticsScreen ForNational(ScreenHost host, Screen back, Func<Screen> lineup, bool inMatch = false) =>
        new(host, back, lineup) { _national = true, _block = BlockOfTurn(host, national: true), InMatch = inMatch };

    /// <summary>
    /// Block beim Öffnen. [ORIGINAL] DGROUP 0xCAE3 + Zug (Datei 0x4832A), auch im Spiel: Zug ist dort der Manager des angeklickten Vereins
    /// bzw. 5 (Datei 0x5434C).
    /// </summary>
    private static int BlockOfTurn(ScreenHost host, bool national) =>
        Math.Clamp(host.View.GameOrNull?.TacticsBlock(national) ?? 0, 0, Tactics.Blocks - 1);

    /// <summary>
    /// Einstellung „automatisch aufstellen“ des gezeigten Teams (Knopf oben links, „AUTOM.“/„MANUELL“). [ORIGINAL] A673/A681/A492:
    /// Knopf 0 des Taktikbildschirms zeigt und schaltet DGROUP 0x375 + 2 · Manager (Datei 0x47CA0–0x47CE5, Lage 71 | 42); wurde sie
    /// im Bildschirm eingeschaltet, folgt beim Verlassen die Neuaufstellung (Datei 0x48E62 Schritt 5). Im Spiel ist der Knopf nicht
    /// anklickbar (Datei 0x486F1).
    /// [ORIGINAL] Beim Nationalteam rechnet auch der Eingriff im Spiel mit Manager 5 (Datei 0x5434C), also mit 0x37F. Vor den Spielen des
    /// Tageslaufs ist das Byte nach 0x380 gesichert und auf 0 gesetzt (Datei 0x54FCE–0x54FE8, WM-Schleife 0x555BF–0x555C5), und im Spiel
    /// schreibt niemand eine 1: Dort steht immer „MANUELL“ da. Freundschaftsspiele startet das Original dagegen aus dem Hauptmenü im offenen
    /// Zug (Datei 0x457D9, 0x3C05E); dort gilt noch die Einstellung des Zugs (0x5559C). Das Remake rechnet sie ohne Live-Bildschirm
    /// (<see cref="NationalModule.PlayFriendly"/>), ein Eingriff ist nicht möglich; mit Live-Bildschirm müsste hier die Einstellung des Zugs stehen.
    /// [ORIGINAL] Ebenso beim Verein: Dieselbe Schleife (Datei 0x54FA1–0x55001) sichert und löscht 0x375 + 2 · Manager für alle Manager.
    /// </summary>
    private bool AutoSetting(GameState game) =>
        !InMatch && (_national ? game.National.NationalCoach!.AutoLineupEnabled : OwnClub(game).AutoLineupEnabled);

    private static Club OwnClub(GameState game) => game.Clubs[game.ActiveManager.ClubIndex];

    private void SetAutoSetting(GameActions actions, bool on)
    {
        _autoAtOpen ??= AutoSetting(actions.View.Game);
        if (_national)
            actions.National.SetAutoLineup(on);
        else
            actions.Squads.SetAutoLineup(on);
    }

    /// <summary>
    /// Verlassen des Bildschirms: [ORIGINAL] 0x48E62 schreibt zuerst Vereinsfeld 0x26 des Teams des Managers am Zug (Satz 0x9657 +
    /// 0x3D · Team, Datei 0x47FDA–0x47FFD, 0x4902B–0x4903E; Aufruf Datei 0x48E19), ohne Bedingung, auch ohne Änderung (A553): Verein
    /// <see cref="SquadModule.OnTacticsLeft"/>, Bundestrainer <see cref="SquadModule.OnNationalTacticsLeft"/>. [ORIGINAL] Im Spiel (Aufruf
    /// über 0x48E28 aus 0x5434C) ist es derselbe Satz, und die Minutenrechnung liest ihn sofort; das Remake führt ihn dort in
    /// <see cref="LiveTeam"/> (<see cref="MatchActions.LeaveScreen"/>). Danach folgt bei hier eingeschalteter Einstellung die Neuaufstellung
    /// (Datei 0x49042–0x49071, Aufruf 0x426BC; A960), dann <paramref name="show"/>. [ORIGINAL] Im Spiel stellt das Verlassen niemanden neu auf:
    /// 0x426BC folgt nur, wenn die Einstellung beim Öffnen aus und beim Verlassen an ist (Datei 0x4905C–0x4906F), und der Knopf ist gesperrt.
    /// </summary>
    private void Close(GameActions actions, Func<Screen?> show)
    {
        // Verlassen und Neuaufstellung als eine Aktion (alles oder nichts).
        if (Live.LiveIntervention.Running(_back) is { } open)
            actions.Matches.LeaveScreen(open.Team, open.Club, InterventionMode.Tactics);
        else if (actions.HasGame && !InMatch)
        {
            if (_national)
                actions.National.LeaveTactics(_autoAtOpen);
            else
                actions.Squads.LeaveTactics(_autoAtOpen);
        }
        if (show() is { } next)
            Host.Show(next);
    }

    private Tactics TacticsOf(GameState game) => _national ? game.National.NationalCoach!.Tactics : OwnClub(game).Tactics;

    /// <summary>Kennwert „im Spiel“ (Eingriff über Kopf/Logo): Kopfzeile 0x40290.</summary>
    public bool InMatch { get; init; }

    /// <summary>Gewählter Block (0–3).</summary>
    public int Block => _block;

    protected override void Handle(InputState input, GameActions actions)
    {
        if (input.Pressed(Key.Escape) || input.RightClick)
        {
            Close(actions, () => _back);
            return;
        }
        if (!input.LeftClick)
            return;

        var x = input.MouseX;
        var y = input.MouseY;

        if (TeamUi.SwitchButton.Contains(x, y))
        {
            Close(actions, () => _lineup is not null ? _lineup()
                : MenuEntries.TryCreate("Aufstellung", Host, _back, out var lineup) ? lineup : null);
            return;
        }

        for (var b = 0; b < Tactics.Blocks; b++)
            if (BlockTab(b).Contains(x, y))
            {
                _block = b;
                if (actions.HasGame)
                    actions.Squads.SetTacticsBlock(_national, b); // [ORIGINAL] DGROUP 0xCAE3 + Zug (Datei 0x48570)
            }

        var before = ModeValues(actions.View.Game);
        // [ORIGINAL] Im Spiel (Aufruf Datei 0x54368–0x54385 mit Kennwert 1, vom Hauptmenü 0x4578D–0x4579C mit 0) beginnt die Suche nach dem
        // geklickten Feld erst bei Feld 1 (0x486F1): Der Knopf zeigt die Einstellung nur, auch beim Nationalteam.
        if (!InMatch && Step(GoalieArrows, x, y) is { } g)
            SetAutoSetting(actions, Math.Clamp((AutoSetting(actions.View.Game) ? 0 : 1) - g, 0, 1) == 0); // zwei Werte „AUTOM.“, „MANUELL“ (DGROUP 0x5306), kein Umlauf

        ClickField(actions, TacticsOf(actions.View.Game), x, y);
        if (Host.View.Game.ActiveManager.Scrolling)
            StartRoll(before, ModeValues(actions.View.Game));
    }

    /// <summary>Die vier Modusfelder mit ihrem Wert (Nummer des Streifens).</summary>
    private (Rect Field, int Value)[] ModeValues(GameState game)
    {
        var t = TacticsOf(game);
        return [(GoalieField, AutoSetting(game) ? 0 : 1), (LineChangeField, (int)t.LineChange), (EffortField, (int)t.EffortMode), (AttackField, (int)t.AttackMode)];
    }

    /// <summary>Lässt das geänderte Modusfeld rollen; ein Klick ändert höchstens eins und dies um einen Wert.</summary>
    private void StartRoll((Rect Field, int Value)[] before, (Rect Field, int Value)[] after)
    {
        foreach (var ((field, from), (_, to)) in before.Zip(after))
            if (from != to)
            {
                Roll = new ValueRoll(from, to - from, ModeHeight);
                _rolling = field;
            }
    }

    /// <summary>
    /// Klick auf die Pfeile der Taktikfelder (ohne Torwartwechsel und Blockreiter): Höchstens ein Pfeilpaar liegt unter der Maus, ein
    /// Treffer ist genau eine Aktion.
    /// </summary>
    private void ClickField(GameActions actions, Tactics t, int x, int y)
    {
        if (Step(LineChangeArrows, x, y) is { } l)
            actions.Squads.SetLineChange(_national, Next(t.LineChange, -l));
        if (Step(EffortArrows, x, y) is { } e)
            actions.Squads.SetEffortMode(_national, Next(t.EffortMode, -e));
        if (Step(AttackArrows, x, y) is { } a)
            actions.Squads.SetAttackMode(_national, Next(t.AttackMode, -a));

        if (t.MinutesActive)
        {
            for (var line = 0; line < Lineup.Blocks; line++)
            {
                foreach (var forwards in new[] { false, true })
                    if (Step(MinutesArrows(line, forwards), x, y) is { } d)
                        actions.Squads.StepMinutes(_national, line, forwards, d);
            }
        }

        foreach (var situation in Enum.GetValues<ScoreSituation>())
        {
            if (Step(SituationArrows(situation, false), x, y) is { } de)
                actions.Squads.StepEffort(_national, _block, situation, de);
            if (Step(SituationArrows(situation, true), x, y) is { } da)
                actions.Squads.StepAttack(_national, _block, situation, da);
        }
    }

    /// <summary>+1 für die obere, −1 für die untere Hälfte eines Pfeilpaars, sonst null.</summary>
    private static int? Step(Rect arrows, int x, int y) =>
        arrows.Contains(x, y) ? (y < arrows.Y + arrows.H / 2 ? 1 : -1) : null;

    /// <summary>
    /// Modusknöpfe: <paramref name="delta"/> = −1 für die obere Hälfte (voriger Wert), +1 für die untere (nächster Wert); an den
    /// Enden bleibt der Wert stehen, kein Umlauf. [ORIGINAL] em.exe Datei 0x487A8–0x487B8 (untere Hälfte), 0x48BD2–0x48C25
    /// (Schritt +1 bzw. −1, Grenzen 0 … Anzahl − 1); DOSBox-Sitzung 2 (A373). Die Zahlenpfeile (Datei
    /// 0x489AB ff.) zählen dagegen mit der oberen Hälfte hoch (flag = 0: +1 bis Maximum) – unverändert.
    /// </summary>
    internal static T Next<T>(T value, int delta) where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        var i = Array.IndexOf(values, value);
        return values[Math.Clamp(i + delta, 0, values.Length - 1)];
    }

    public override void Draw(Surface s, GameView view)
    {
        var game = view.Game;
        var t = TacticsOf(game);
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        if (InMatch)
            Live.LiveIntervention.DrawHeader(s, Assets, game, t); // A455: Nationalteam mit Land und Bundestrainer

        // Torwartwechsel
        Widgets.Frame(s, Assets, GoaliePanel, FrameStyle.Orange);
        s.Blit(Assets.Image(9), new Rect(0, 0, 57, 24), 13, 39);
        var modes = ModeValues(game);
        ModeField(s, modes[0], GoalieTexts, GoalieArrows, InMatch ? Colors.White : ModeTextColor);

        // Linienwechsel
        Widgets.Frame(s, Assets, LinePanel, FrameStyle.Orange);
        s.Blit(Assets.Image(9), new Rect(57, 0, 57, 24), 41, 90);
        ModeField(s, modes[1], LineChangeTexts, LineChangeArrows);
        s.Text(Assets.Mini, 17, 138, "Abwehr", Colors.White); // Video: ohne Schatten
        s.Text(Assets.Mini, 95, 138, "Sturm", Colors.White);
        for (var line = 0; line < Lineup.Blocks; line++)
        {
            TeamUi.LabelCentered(s, Assets, 67, 150 + RowPitch * line, $"REIHE {line + 1}");
            foreach (var forwards in new[] { false, true })
            {
                ValueField(s, MinutesField(line, forwards), t.Minutes(line, forwards), t.MinutesActive);
                var a = MinutesArrows(line, forwards);
                TeamUi.CompactArrows(s, Assets, a.X, a.Y);
            }
        }

        // Einsatz und Angriff je Block
        Widgets.Frame(s, Assets, BlockPanel, FrameStyle.Orange);
        for (var b = 0; b < Tactics.Blocks; b++)
        {
            var r = BlockTab(b);
            // [ORIGINAL] pixel_taktik: Reiter als erhabener Kasten in der Form von 0x43C38 mit Kante und Füllung = Hintergrund 4,
            // (X + 2 | 38)–(X + 23 | 49); Beschriftung des gewählten Reiters Farbe 0x1E, der anderen 0x1D, Schatten 2.
            RaisedBox.Draw(s, r.X + 2, 38, r.X + 23, 49, 4, 4);
            TeamUi.LabelCentered(s, Assets, r.X + r.W / 2 + 2, r.Y + 3, (b + 1).ToString(),
                b == _block ? TeamUi.TabTextColorSelected : TeamUi.TabTextColor, TeamUi.TabTextShadow);
        }
        s.Blit(Assets.Image(9), new Rect(114, 0, 57, 24), 152, 54);
        s.Blit(Assets.Image(9), new Rect(171, 0, 57, 24), 248, 54);
        ModeField(s, modes[2], ModeTexts, EffortArrows);
        ModeField(s, modes[3], ModeTexts, AttackArrows);
        foreach (var situation in Enum.GetValues<ScoreSituation>())
        {
            var row = (int)situation;
            TeamUi.LabelCentered(s, Assets, 228, 107 + RowPitch * row, Tactics.SituationText(situation));
            ValueField(s, SituationField(situation, false), t.ShownEffort(_block, situation), Tactics.Editable(t.EffortMode));
            ValueField(s, SituationField(situation, true), t.ShownAttack(_block, situation), Tactics.Editable(t.AttackMode));
            var e = SituationArrows(situation, false);
            var a = SituationArrows(situation, true);
            TeamUi.CompactArrows(s, Assets, e.X, e.Y);
            TeamUi.CompactArrows(s, Assets, a.X, a.Y);
        }

        TeamUi.DrawSwitch(s, Assets, toTactics: false);
    }

    /// <summary>[ORIGINAL] Schrift der Modusfelder 0x1E (Datei 0x47F5C), im Spiel beim Torwartwechsel 7 (0x47F5E–0x47F6A).</summary>
    private const byte ModeTextColor = 0x1E;

    /// <summary>Hintergrund der Modusfelder und ihrer Streifen (Datei 0x47F6F).</summary>
    private const byte ModeFill = 4;

    /// <summary>
    /// Modusfeld mit Pfeilpaar. [ORIGINAL] Erhabener Kasten 0x43C38 um den Ausschnitt; die Streifen (Datei 0x47BCD) tragen den Text mittig auf
    /// Grundlinie 8, ohne Schatten. Während der Bewegung bleibt der geklickte Pfeil gedrückt (0x487D3–0x4883C, danach 0x48D5E):
    /// kb\4 (20 | 18 + 9 · unten), 10 × 8.
    /// </summary>
    private void ModeField(Surface s, (Rect Field, int Value) mode, string[] texts, Rect arrows, byte color = ModeTextColor)
    {
        var (field, value) = mode;
        RaisedBox.Draw(s, field.X - 1, field.Y, field.Right + 2, field.Bottom + 2, ModeFill, ModeFill);
        TeamUi.Arrows(s, Assets, arrows.X, arrows.Y);
        if (Roll is not { } roll || _rolling != field)
        {
            Strip(s, field.X, field.Y, value);
            return;
        }
        var strips = new Surface();
        strips.Clear(ModeFill);
        for (var i = 0; i < texts.Length; i++)
            Strip(strips, 0, i * ModeHeight, i);
        s.Blit(strips.Pixels, Surface.Width, new Rect(0, roll.SourceY, field.W, field.H), field.X, field.Y);
        var lower = roll.Direction > 0 ? 9 : 0;
        s.Blit(Assets.Image(ArrowPair.Image), new Rect(20, 18 + lower, TeamUi.ArrowWidth, 8), arrows.X, arrows.Y + lower);

        void Strip(Surface target, int x, int y, int i) =>
            CompetitionWidgets.Centered(target, Assets.Mini, x, x + field.W, y + 8, texts[i], color, null);
    }

    private void ValueField(Surface s, Rect r, int value, bool active)
    {
        TeamUi.StretchedButton(s, Assets, r, pressed: true);
        // Video: „0“ steht 3 px rechts der Mitte → rechtsbündig bei Right − 6
        s.TextRight(Assets.Mini, r.Right - 6, r.Y + 4, value.ToString(), active ? TeamUi.ActiveValueColor : TeamUi.InactiveValueColor);
    }
}

/// <summary>Anmeldung im Hauptmenü.</summary>
internal static class TacticsMenuEntries
{
    [MenuEntry("Taktik")]
    private static Screen Open(ScreenHost host, Screen back) => new TacticsScreen(host, back);
}
