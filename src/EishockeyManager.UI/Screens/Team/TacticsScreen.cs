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
/// </remarks>
public sealed class TacticsScreen : Screen
{
    public static readonly Rect GoaliePanel = new(9, 33, 120, 38);
    public static readonly Rect LinePanel = new(9, 84, 120, 133);
    public static readonly Rect BlockPanel = new(145, 21, 168, 190);

    public static readonly Rect GoalieButton = new(71, 43, 40, 16);
    public static readonly Rect LineChangeButton = new(13, 117, 97, 16);
    public static readonly Rect EffortButton = new(152, 81, 44, 16);
    public static readonly Rect AttackButton = new(248, 81, 44, 16);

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
    private readonly Func<Tactics>? _tactics;
    private readonly Func<Screen>? _lineup;
    private readonly AutoLineupSwitch? _auto;
    private bool? _autoAtOpen;
    private int _block;

    public TacticsScreen(ScreenHost host, Screen back) : base(host)
    {
        _back = back;
        _block = Math.Clamp(host.View.GameOrNull?.TacticsBlock(false) ?? 0, 0, Tactics.Blocks - 1); // [ORIGINAL] DGROUP 0xCAE3 + Zug (Datei 0x4832A)
    }

    /// <summary>Taktik eines anderen Teams (Nationalteam) mit eigenem Weg zur Aufstellung.</summary>
    public TacticsScreen(ScreenHost host, Screen back, Func<Tactics> tactics, Func<Screen> lineup, AutoLineupSwitch? auto = null)
        : this(host, back)
    {
        _tactics = tactics;
        _lineup = lineup;
        _auto = auto;
        _block = Math.Clamp(host.View.GameOrNull?.TacticsBlock(true) ?? 0, 0, Tactics.Blocks - 1);
    }

    /// <summary>
    /// Einstellung „automatisch aufstellen“ des gezeigten Teams (Knopf oben links, „AUTOM.“/„MANUELL“). [ORIGINAL] A673/A681/A492:
    /// Knopf 0 des Taktikbildschirms zeigt und schaltet DGROUP 0x375 + 2 · Manager (Datei 0x47CA0–0x47CE5, Lage 71 | 42); wurde sie
    /// im Bildschirm eingeschaltet, folgt beim Verlassen die Neuaufstellung (Datei 0x48E62 Schritt 5). Ohne <c>auto</c> der eigene Verein.
    /// </summary>
    private bool AutoSetting(GameState game) => _auto?.Get() ?? OwnClub(game).AutoLineupEnabled;

    private static Club OwnClub(GameState game) => game.Clubs[game.ActiveManager.ClubIndex];

    private void SetAutoSetting(GameActions actions, bool on)
    {
        _autoAtOpen ??= AutoSetting(actions.View.Game);
        actions.Do(game =>
        {
            if (_auto is { } auto)
                auto.Set(on);
            else
                OwnClub(game).SetAutoLineup(on);
        });
    }

    /// <summary>
    /// Verlassen des Bildschirms: [ORIGINAL] 0x48E62 schreibt zuerst Vereinsfeld 0x26 (Datei 0x4902B–0x4903E, <see cref="Leave"/>),
    /// dann folgt bei eingeschalteter Einstellung die Neuaufstellung (Datei 0x49042–0x49071, Aufruf 0x426BC; A960), dann
    /// <paramref name="show"/>.
    /// </summary>
    private void Close(GameActions actions, Func<Screen?> show)
    {
        // Verlassen und Neuaufstellung als eine Aktion (alles oder nichts).
        if (actions.HasGame)
            actions.Do(game =>
            {
                Leave(game);
                if (_autoAtOpen is { } was)
                {
                    if (_auto is { } auto)
                        auto.Close(was);
                    else
                        OwnClub(game).CloseTactics(was);
                }
            });
        if (show() is { } next)
            Host.Show(next);
    }

    private Tactics TacticsOf(GameState game) => _tactics?.Invoke() ?? OwnClub(game).Tactics;

    /// <summary>Kennwert „im Spiel“ (Eingriff über Kopf/Logo): Kopfzeile 0x40290.</summary>
    public bool InMatch { get; init; }

    /// <summary>
    /// Verlassen (A553): [ORIGINAL] 0x48E62 beim Verlassen (Aufruf Datei
    /// 0x48E19) schreibt ohne Bedingung Vereinsfeld 0x26 des Teams des Managers am Zug (Satz 0x9657 + 0x3D · Team, Datei
    /// 0x47FDA–0x47FFD): Verein <see cref="SquadModule.OnTacticsLeft"/>, Bundestrainer <see cref="SquadModule.OnNationalTacticsLeft"/>
    /// (<see cref="Left"/>), auch ohne Änderung. [APPROX] Im Spiel (Aufruf über 0x48E28 aus 0x5434C) schreibt das Original
    /// denselben Satz; das Remake führt Einsatz und Angriff dort in <see cref="LiveTeam"/>, das Spielende schreibt 0x26 neu (A893).
    /// </summary>
    private void Leave(GameState game)
    {
        if (InMatch)
            return;
        if (Left is { } left)
            left(game);
        else if (_tactics is null)
            game.Squads.OnTacticsLeft(OwnClub(game));
    }

    /// <summary>Kern-Ereignis beim Verlassen für ein anderes Team (Nationalteam: <see cref="SquadModule.OnNationalTacticsLeft"/>).</summary>
    public Action<GameState>? Left { get; init; }

    /// <summary>Gewählter Block (0–3).</summary>
    public int Block => _block;

    public override void Update(InputState input, GameActions actions)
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
                var (national, block) = (_tactics is not null, b);
                if (actions.HasGame)
                    actions.Do(game => game.SetTacticsBlock(national, block)); // [ORIGINAL] DGROUP 0xCAE3 + Zug (Datei 0x48570)
            }

        if (Step(GoalieArrows, x, y) is { } g)
            SetAutoSetting(actions, Math.Clamp((AutoSetting(actions.View.Game) ? 0 : 1) - g, 0, 1) == 0); // zwei Werte „AUTOM.“, „MANUELL“ (DGROUP 0x5306), kein Umlauf

        // Die Felder der Taktik: höchstens ein Pfeilpaar liegt unter der Maus; geändert wird nur bei einem Treffer.
        if (HitsTacticsField(TacticsOf(actions.View.Game), x, y))
        {
            var current = _block;
            actions.Do(game => ApplyClick(TacticsOf(game), current, x, y));
        }
    }

    /// <summary>Trifft der Klick ein Pfeilpaar der Taktikfelder (ohne Torwartwechsel und Blockreiter)?</summary>
    private static bool HitsTacticsField(Tactics t, int x, int y)
    {
        if (LineChangeArrows.Contains(x, y) || EffortArrows.Contains(x, y) || AttackArrows.Contains(x, y))
            return true;
        for (var line = 0; line < Lineup.Blocks; line++)
            foreach (var forwards in new[] { false, true })
                if (t.MinutesActive && MinutesArrows(line, forwards).Contains(x, y))
                    return true;
        foreach (var situation in Enum.GetValues<ScoreSituation>())
            if (SituationArrows(situation, false).Contains(x, y) || SituationArrows(situation, true).Contains(x, y))
                return true;
        return false;
    }

    /// <summary>Klick auf die Pfeile der Taktikfelder anwenden (läuft als Aktion der Session).</summary>
    private static void ApplyClick(Tactics t, int block, int x, int y)
    {
        if (Step(LineChangeArrows, x, y) is { } l)
            t.LineChange = Next(t.LineChange, -l);
        if (Step(EffortArrows, x, y) is { } e)
            t.EffortMode = Next(t.EffortMode, -e);
        if (Step(AttackArrows, x, y) is { } a)
            t.AttackMode = Next(t.AttackMode, -a);

        if (t.MinutesActive)
        {
            for (var line = 0; line < Lineup.Blocks; line++)
            {
                foreach (var forwards in new[] { false, true })
                    if (Step(MinutesArrows(line, forwards), x, y) is { } d)
                        t.SetMinutes(line, forwards, t.Minutes(line, forwards) + d);
            }
        }

        foreach (var situation in Enum.GetValues<ScoreSituation>())
        {
            if (Tactics.Editable(t.EffortMode) && Step(SituationArrows(situation, false), x, y) is { } de)
                t.SetEffort(block, situation, t.Effort(block, situation) + de);
            if (Tactics.Editable(t.AttackMode) && Step(SituationArrows(situation, true), x, y) is { } da)
                t.SetAttack(block, situation, t.Attack(block, situation) + da);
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
        ModeButton(s, GoalieButton, Tactics.ModeText(AutoSetting(game) ? GoalieMode.Auto : GoalieMode.Manual));
        TeamUi.Arrows(s, Assets, GoalieArrows.X, GoalieArrows.Y);

        // Linienwechsel
        Widgets.Frame(s, Assets, LinePanel, FrameStyle.Orange);
        s.Blit(Assets.Image(9), new Rect(57, 0, 57, 24), 41, 90);
        ModeButton(s, LineChangeButton, Tactics.LineChangeText(t.LineChange));
        TeamUi.Arrows(s, Assets, LineChangeArrows.X, LineChangeArrows.Y);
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
        ModeButton(s, EffortButton, Tactics.ModeText(t.EffortMode));
        ModeButton(s, AttackButton, Tactics.ModeText(t.AttackMode));
        TeamUi.Arrows(s, Assets, EffortArrows.X, EffortArrows.Y);
        TeamUi.Arrows(s, Assets, AttackArrows.X, AttackArrows.Y);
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

    private void ModeButton(Surface s, Rect r, string text)
    {
        TeamUi.StretchedButton(s, Assets, r);
        TeamUi.LabelCentered(s, Assets, r.X + r.W / 2 + 1, r.Y + 6, text, TeamUi.ButtonTextColor, TeamUi.ButtonTextShadow);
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
