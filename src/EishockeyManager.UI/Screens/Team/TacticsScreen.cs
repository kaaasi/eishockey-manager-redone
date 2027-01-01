using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Taktik (Hauptmenü → Mannschaft → Taktik oder aus der Aufstellung unten rechts). Vermessen aus dem UI-Video
/// (ca. 9:20–10:10) per Template-Matching der Grafiken aus kb\2, kb\4 und kb\9:
/// oben links Torwartwechsel, links Linienwechsel mit Minuten je Reihe, rechts Einsatz (Gesicht) und Angriff
/// (Trompete) je Block und Spielstand.
/// </summary>
/// <remarks>
/// Bedienung: Zahlenpfeil oben = plus, unten = minus; Moduspfeil oben = voriger, unten = nächster Modus (<see cref="Next{T}"/>); Reiter 1–4 wählen
/// den Block.
/// Felder sind nur aktiv, wenn der zugehörige Modus es erlaubt (Minuten nur bei „Minuten-Vorgabe“).
/// [ORIGINAL] Einsatz und Angriff sind nur bei „SEMI“ hell und änderbar (Datei 0x47D9B, 0x488F6); bei „AUTOM.“ stehen
/// gedimmt die Werte der Automatik, bei „MANUELL“ gedimmt die eigenen Werte (Grenzen siehe <see cref="Tactics"/>).
/// [ORIGINAL] Klicks in dieser Reihenfolge (Datei 0x484AF–0x48DDC): Linksklick bei y &lt; 14 und jeder Rechtsklick verlassen, Knopf „Aufstellung“
/// (<see cref="LineupHit"/>), Reiter (<see cref="BlockTabHit"/>), Pfeile (<see cref="Step"/>); Nachbildung <c>r36_funde_mannschaft.py</c>, Abschnitt 5.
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

    /// <summary>[ORIGINAL] Wertfeld ohne Schatten: Fenster 0x0B155 von (x | y) bis (x + 23 | y + 14), y eine Zeile über dem Feld (Datei 0x47DF2–0x47E20).</summary>
    public const int FieldWidth = 22;
    public const int FieldHeight = 12;
    public const int RowPitch = 16;

    /// <summary>Reiter der Blöcke 1–4.</summary>
    public static Rect BlockTab(int block) => new(182 + 25 * block, 36, 21, 12);

    /// <summary>[ORIGINAL] Klickfläche eines Reiters: 24 × 15 ab (182 + 25 · Block | 35) (Datei 0x484EB–0x4853C, DGROUP 0x52FA).</summary>
    public static Rect BlockTabHit(int block) => new(182 + 25 * block, 35, 24, 15);

    /// <summary>[ORIGINAL] Klickfläche des Knopfs „Aufstellung“: x ab 246, y ab 225 bis zum Bildrand (Datei 0x484CF–0x484DA).</summary>
    public static readonly Rect LineupHit = new(246, 225, Surface.Width - 246, Surface.Height - 225);

    /// <summary>[ORIGINAL] Linksklicks mit kleinerem y verlassen den Bildschirm (Datei 0x484AF–0x484B9).</summary>
    public const int LeaveBelowY = 14;

    /// <summary>Minutenfeld einer Reihe (0–3), Abwehr links, Sturm rechts.</summary>
    public static Rect MinutesField(int line, bool forwards) => new(forwards ? 89 : 13, 146 + RowPitch * line, FieldWidth, FieldHeight);

    public static Rect MinutesArrows(int line, bool forwards) =>
        new(forwards ? 114 : 38, 145 + RowPitch * line, TeamUi.ArrowWidth, TeamUi.CompactArrowHeight);

    /// <summary>Feld eines Spielstands, Einsatz links, Angriff rechts.</summary>
    public static Rect SituationField(ScoreSituation situation, bool attack) =>
        new(attack ? 271 : 152, 103 + RowPitch * (int)situation, FieldWidth, FieldHeight);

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
        if (input.Pressed(Key.Escape) || input.RightClick || input.LeftClick && input.MouseY < LeaveBelowY)
        {
            Close(actions, () => _back);
            return;
        }
        if (!input.LeftClick)
        {
            Hold(input, actions);
            return;
        }
        _held = null;

        var x = input.MouseX;
        var y = input.MouseY;

        if (LineupHit.Contains(x, y))
        {
            Close(actions, () => _lineup is not null ? _lineup()
                : MenuEntries.TryCreate("Aufstellung", Host, _back, out var lineup) ? lineup : null);
            return;
        }

        for (var b = 0; b < Tactics.Blocks; b++)
            if (b != _block && BlockTabHit(b).Contains(x, y))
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

    /// <summary>Gehaltener Zahlenpfeil: Pfeilpaar, Richtung, Schritt, Bilder bis zum nächsten Schritt und Pause danach.</summary>
    private sealed class HeldArrow(Rect arrows, int direction, Action<GameActions> step)
    {
        public Rect Arrows { get; } = arrows;
        public int Direction { get; } = direction;
        public Action<GameActions> Step { get; } = step;
        public int Pause { get; set; } = FirstPause;
        public int Frames { get; set; } = ShortMessage.FramesFor(FirstPause);
    }

    /// <summary>[ORIGINAL] Pausen eines gehaltenen Zahlenpfeils: 15, dann je Schritt 3 weniger, mindestens 3 (Datei 0x48712, 0x48B0E–0x48B27; 0x130EE).</summary>
    private const int FirstPause = 15, PauseStep = 3;

    private HeldArrow? _held;

    /// <summary>
    /// Gehaltener Zahlenpfeil. [ORIGINAL] Nach jeder Pause zählt das Feld weiter, solange die Taste unten ist und die Maus auf derselben Hälfte steht
    /// (7 Zeilen, Datei 0x48B2A–0x48D55); daneben endet es bis zum nächsten Klick. Nachbildung <c>r36_funde_mannschaft.py</c>, Abschnitt 3.
    /// [REMAKE] Das Original wartet die Pause auch nach dem Loslassen ab; hier zählt ein neuer Klick sofort.
    /// </summary>
    private void Hold(InputState input, GameActions actions)
    {
        if (_held is not { } held)
            return;
        if (!input.LeftDown)
        {
            _held = null;
            return;
        }
        if (--held.Frames > 0)
            return;
        var top = held.Arrows.Y + 1 + (held.Direction > 0 ? 0 : CompactHalf);
        if (!new Rect(held.Arrows.X, top, held.Arrows.W, CompactHalf).Contains(input.MouseX, input.MouseY))
        {
            _held = null;
            return;
        }
        held.Step(actions);
        held.Pause = Math.Max(PauseStep, held.Pause - PauseStep);
        held.Frames = ShortMessage.FramesFor(held.Pause);
    }

    /// <summary>Zahlenpfeil geklickt: ein Schritt sofort, weitere beim Halten (<see cref="Hold"/>).</summary>
    private void StepAndHold(GameActions actions, Rect arrows, int direction, Action<GameActions> step)
    {
        step(actions);
        _held = new HeldArrow(arrows, direction, step);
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
                    {
                        var row = line;
                        StepAndHold(actions, MinutesArrows(line, forwards), d, a => a.Squads.StepMinutes(_national, row, forwards, d));
                    }
            }
        }

        foreach (var situation in Enum.GetValues<ScoreSituation>())
        {
            if (Tactics.Editable(t.EffortMode) && Step(SituationArrows(situation, false), x, y) is { } de)
                StepAndHold(actions, SituationArrows(situation, false), de, a => a.Squads.StepEffort(_national, _block, situation, de));
            if (Tactics.Editable(t.AttackMode) && Step(SituationArrows(situation, true), x, y) is { } da)
                StepAndHold(actions, SituationArrows(situation, true), da, a => a.Squads.StepAttack(_national, _block, situation, da));
        }
    }

    /// <summary>Höhe einer Hälfte des kompakten Pfeilpaars (Datei 0x487CA).</summary>
    private const int CompactHalf = 7;

    /// <summary>
    /// +1 für die obere, −1 für die untere Hälfte eines Pfeilpaars, sonst null. [ORIGINAL] Datei 0x48716–0x487B8: Moduspfeile 18 Zeilen, untere
    /// Hälfte ab der zehnten; Zahlenpfeile 16 Zeilen ab der zweiten gezeichneten, untere Hälfte ab der achten davon.
    /// </summary>
    public static int? Step(Rect arrows, int x, int y)
    {
        var compact = arrows.H == TeamUi.CompactArrowHeight;
        var row = y - arrows.Y - (compact ? 1 : 0);
        if (x < arrows.X || x >= arrows.Right || row < 0 || row >= (compact ? 16 : 18))
            return null;
        return row < (compact ? CompactHalf : 9) ? 1 : -1;
    }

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
        s.Blit(Assets.Image(9), PictureSource(0), 13, 39);
        var modes = ModeValues(game);
        ModeField(s, modes[0], GoalieTexts, GoalieArrows, InMatch ? Colors.White : ModeTextColor);

        // Linienwechsel
        Widgets.Frame(s, Assets, LinePanel, FrameStyle.Orange);
        s.Blit(Assets.Image(9), PictureSource(1), 41, 90);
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
        s.Blit(Assets.Image(9), PictureSource(2), 152, 54);
        s.Blit(Assets.Image(9), PictureSource(3), 248, 54);
        ModeField(s, modes[2], ModeTexts, EffortArrows);
        ModeField(s, modes[3], ModeTexts, AttackArrows);
        foreach (var situation in Enum.GetValues<ScoreSituation>())
        {
            var row = (int)situation;
            TeamUi.LabelCentered(s, Assets, 228, 107 + RowPitch * row, Tactics.SituationText(situation), TeamUi.SituationLabelColor);
            ValueField(s, SituationField(situation, false), t.ShownEffort(_block, situation), Tactics.Editable(t.EffortMode));
            ValueField(s, SituationField(situation, true), t.ShownAttack(_block, situation), Tactics.Editable(t.AttackMode));
            var e = SituationArrows(situation, false);
            var a = SituationArrows(situation, true);
            TeamUi.CompactArrows(s, Assets, e.X, e.Y);
            TeamUi.CompactArrows(s, Assets, a.X, a.Y);
        }

        if (_held is { } held) // [ORIGINAL] gedrückter Pfeil kb\4 (20 | 19 + 9 · unten), 10 × 6 (Datei 0x487D3–0x4883C)
        {
            var lower = held.Direction > 0 ? 0 : 1;
            s.Blit(Assets.Image(ArrowPair.Image), new Rect(20, 19 + 9 * lower, TeamUi.ArrowWidth, 6), held.Arrows.X, held.Arrows.Y + 1 + CompactHalf * lower);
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

    /// <summary>
    /// Wertfeld. [ORIGINAL] Erhabener Kasten wie bei den Modusfeldern (Datei 0x47DF2–0x47E20); Zahl zweistellig (DGROUP 0x374 = 2, eine einzelne Ziffer
    /// steht rechts) ab x + 7, Grundlinie 8 Zeilen unter der Oberkante (Datei 0x47E96–0x47F0C).
    /// </summary>
    private void ValueField(Surface s, Rect r, int value, bool active)
    {
        RaisedBox.Draw(s, r.X + 2, r.Y + 2, r.Right + 1, r.Bottom + 1, ModeFill, ModeFill);
        CompetitionWidgets.Left(s, Assets.Mini, r.X + 7, r.Y + 8, CompetitionWidgets.Number(value, 2),
            active ? TeamUi.ActiveValueColor : TeamUi.InactiveValueColor);
    }

    /// <summary>[ORIGINAL] Bild über einem Modusfeld: kb\9, 57 × 25 (Datei 0x480E0–0x4811D).</summary>
    private static Rect PictureSource(int field) => new(57 * field, 0, 57, 25);
}

/// <summary>Anmeldung im Hauptmenü.</summary>
internal static class TacticsMenuEntries
{
    [MenuEntry("Taktik")]
    private static Screen Open(ScreenHost host, Screen back) => new TacticsScreen(host, back);
}
