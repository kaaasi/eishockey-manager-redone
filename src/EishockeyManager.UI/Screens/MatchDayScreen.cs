using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Live;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// „Tag weiter“ (Klick aufs Vereinslogo, früher „und tschüß…“) ohne Live-Spiel, wie im Original:
/// <see cref="GameState.Continue"/> spielt bis zum nächsten eigenen Spiel; angezeigt werden der Reihe nach
/// 1. Banner („Ligaspiel“, „Play-Off / Aufstiegsrunden“ …), wenn ein Manager-Verein spielt,
/// 2. „Spiele laufen“ mit der Spieluhr des Originals (<see cref="LiveWidgets.Clock"/>: drei Balken zu 4 Pixel je Minute, Minute),
/// 3. nach einem Ligaspieltag die Tabellen der Ligen mit Schalter „Tabelle“ (<see cref="LeagueTablesStep"/>),
/// 4. Banner und Meisterfotos der übrigen Tage (z. B. „Deutscher Meister“), die DEB-Pokal-Auslosung nach dem dritten
///    Termin einer Runde (<see cref="Competitions.DebCupDrawFlow"/>), nach einem Gruppentermin der WM die Tabellen beider Gruppen
///    (<see cref="MatchesStep.GroupTables"/>),
/// 5. zurück ins Hauptmenü – oder am 29. April der Bildschirm „Saisonende“.
/// Klick, Enter oder die Vorspultaste oben rechts überspringen; die Leertaste tut es nicht.
/// <para>
/// Live-Spiel: Mit einer <see cref="LiveSession"/> läuft „Tag weiter“ als <see cref="LiveSession"/>. Hält der
/// Spielkern an einer Managerpaarung mit Anzeigereihe, zeigt der Bildschirm das Banner ihres Wettbewerbs und dann den
/// Live-Bildschirm (<see cref="LiveMatchScreen"/>), der die Minuten treibt; danach geht es mit dem nächsten Halt bzw. den
/// übrigen Schritten weiter. „Spiele laufen“ und das Banner entfallen für die live gezeigten Spiele ([ORIGINAL] §1 Schritt 1/2:
/// mit Anzeige baut die Minutenschleife den Live-Bildschirm statt „Spiele laufen“).
/// </para>
/// </summary>
public sealed class MatchDayScreen : Screen
{
    /// <summary>
    /// [ORIGINAL] Datei 0x35D5D/0x35E1D: Argument 0x3C = 60 an die Wartefunktion Datei 0x130EE, die zuerst durch 3 teilt
    /// (0x130F1–0x130FE) → 20 Takte zu 18,2 Hz ≈ 1,1 s = 66 Bilder. Video `bundestrainer_00120`,
    /// `_00157`, `_00246`: Banner auf genau einem Bild (1 Bild/s).
    /// </summary>
    public static readonly int BannerFrames = ShortMessage.FramesFor(60);
    /// <summary>
    /// Bilder je Spielminute bei „Spiele laufen“. [ORIGINAL] Ohne Live-Anzeige wartet die Minutenschleife Datei
    /// 0x37A62–0x3858C nicht: die einzige Pause 0x50:0x19E (Datei 0x37CB7) liegt im Zweig mit Anzeige, die Spieluhr 0x51E90
    /// wartet ebenfalls nicht. Die Dauer ist also die Rechenzeit aller Spiele des Tages je Minute. [APPROX] Das Remake setzt
    /// sie fest auf 1/3 s (20 Bilder bei 60 Hz, ≈ 6 BIOS-Takte), ein Spieltag damit ≈ 20 s. Messwert DOSBox `runde-19`
    /// (Sitzung 2, DOSBox 0.74-3, `cycles=fixed 3000`, FILE05, Spieltag ohne Pause von Minute 1 bis 60 handgestoppt): 15,9 s
    /// bei Geschwindigkeit 70 (acht Pinguine), 20 s mit der Lampe „Schnelldurchlauf“ (ebenfalls 70), also 0,27–0,33 s je Minute
    /// (<c>docs/archiv/analyse/abgleich-dosbox.md</c> §5). Im Original hängt der Wert von der Rechenleistung (Zyklen) ab; 1/3 s
    /// entspricht der gemessenen Obergrenze. Klick, Enter oder Esc überspringen.
    /// </summary>
    public const int FramesPerMinute = 20;

    /// <summary>Dauer von „Spiele laufen“ in Sekunden bei <see cref="ShortMessage.FramesPerSecond"/>.</summary>
    public static double RunningSeconds => (Minutes * FramesPerMinute + 21) / (double)ShortMessage.FramesPerSecond;
    public const int Minutes = 60;

    public static Rect Banner => SeasonInfo.Banner;
    public static readonly Rect ProgressBox = new(3, 183, 121, 36);
    public static readonly Rect FastForward = new(249, 12, 58, 58);

    private abstract record Item;
    private sealed record BannerItem(string Text) : Item;
    private sealed record RunningItem : Item;
    private sealed record ScreenItem(Func<Screen> Create) : Item;
    private sealed record LiveItem : Item;

    private readonly MainMenuScreen _menu;
    private readonly Queue<Item> _items = new();
    private Item? _current;
    private int _frame;
    private bool _started;

    /// <summary>
    /// Der Saisonwechsel folgt ohne Fenster. [ORIGINAL] Im Modus „nur Weltkugel“ kehrt das Titelfenster 0x4C747 sofort zurück (Datei
    /// 0x4C757–0x4C760), und die Managerschleife mit dem Fenster „Ereignisse“ läuft nie (0x26F20, Datei 0x26F2F–0x26F4C).
    /// </summary>
    private bool _seasonChange;
    private readonly LiveSession? _session;
    private readonly IReadOnlyList<SeasonStep> _steps;
    private bool _expanded;
    private (int Day, string Text)? _lastBanner;
    private int _enqueuedSteps; // mit Live-Spiel schon eingereihte Schritte von Continue

    /// <summary>
    /// <paramref name="steps"/> sind die Ergebnisse von <see cref="GameState.Continue"/>, das der Aufrufer (Eingabe „Tag weiter“ im
    /// Hauptmenü) bereits ausgeführt hat: Der Bildschirm zeigt nur an und lässt beim Öffnen keine Zeit vergehen
    /// (AGENTS.md §4).
    /// </summary>
    public MatchDayScreen(ScreenHost host, MainMenuScreen menu, IReadOnlyList<SeasonStep>? steps = null) : base(host)
    {
        _menu = menu;
        _steps = steps ?? [];
    }

    /// <summary>
    /// „Tag weiter“ mit Live-Spiel: <paramref name="session"/> ist das schon gestartete <see cref="GameState.Continue"/>
    /// (<see cref="LiveSession.Start"/> in der Eingabe des Hauptmenüs); die Zeit vergeht dort und in den Minuten, die der
    /// Live-Bildschirm anstößt – nicht beim Öffnen dieses Bildschirms.
    /// </summary>
    public MatchDayScreen(ScreenHost host, MainMenuScreen menu, LiveSession session) : base(host)
    {
        _menu = menu;
        _session = session;
        _steps = [];
    }

    /// <summary>Die Schritte des letzten „Tag weiter“ (für Tests); mit Live-Spiel erst, wenn der Tag fertig ist.</summary>
    public IReadOnlyList<SeasonStep> Steps => _session?.Steps ?? _steps;

    /// <summary>Sitzung des Live-Spiels oder null.</summary>
    public LiveSession? Session => _session;

    /// <summary>
    /// Wettbewerb des Banners zu einer Paarung ([APPROX] Länder-Freundschaftsspiel ohne Banner: <see cref="SeasonInfo.BannerText"/>
    /// kennt keines).
    /// </summary>
    public static Competition? BannerCompetition(MatchCompetition competition) => competition switch
    {
        MatchCompetition.League => Competition.League,
        MatchCompetition.Playoff => Competition.Playoffs,
        MatchCompetition.Relegation => Competition.Relegation,
        MatchCompetition.DebCup => Competition.DebCup,
        MatchCompetition.EuropeanCup => Competition.EuropeanCup,
        MatchCompetition.WorldCup => Competition.WorldCup,
        _ => null,
    };

    /// <summary>Text des gerade gezeigten Banners oder null.</summary>
    public string? CurrentBanner => (_current as BannerItem)?.Text;

    private GameState Game => Host.View.Game;

    public override void Enter()
    {
        if (_started)
            return;
        _started = true;
        if (_session is null)
            Enqueue(_steps);
        else
            EnqueueSession();
        Next();
    }

    /// <summary>
    /// Nächster Halt der Live-Sitzung: die Schritte, die in der Liste von <see cref="GameState.Continue"/> davor stehen
    /// (Reihenfolge wie ohne Live-Spiel), dann Banner und Live-Bildschirm; ist der Tag fertig, die übrigen Schritte.
    /// </summary>
    private bool EnqueueSession()
    {
        if (_session is null)
            return false;
        if (_session.Day is { } day)
        {
            EnqueueFrom(_session.StepsBeforeDay);
            // [ORIGINAL] Ein Banner je Spieltagsablauf (0x35D5D vor 0x36B5D). Play-offs und Aufstiegsgruppen bzw. beide Europapokalgruppen
            // sind dort ein Ablauf; das Remake hält je Teil, der zweite und dritte kommt ohne eigene Reihe ohne neues Banner.
            if (BannerCompetition(day.Matches[0].Competition) is { } competition)
            {
                var banner = (Game.Day, SeasonInfo.BannerText(competition));
                if (day.LiveDisplay || banner != _lastBanner)
                    _items.Enqueue(new BannerItem(banner.Item2));
                _lastBanner = banner;
            }
            _items.Enqueue(new LiveItem());
            return true;
        }
        if (_expanded || _session.Steps is not { } steps)
            return false;
        _expanded = true;
        EnqueueFrom(steps);
        return true;
    }

    /// <summary>Reiht die Schritte ab dem ersten noch nicht eingereihten ein (Liste wächst nur, Continue hängt an).</summary>
    private void EnqueueFrom(IReadOnlyList<SeasonStep> steps)
    {
        if (steps.Count <= _enqueuedSteps)
            return;
        Enqueue(steps.Skip(_enqueuedSteps).ToList());
        _enqueuedSteps = steps.Count;
    }

    private void Enqueue(IReadOnlyList<SeasonStep> steps)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case MatchesStep { ManagerInvolved: true } m when LiveShown(m):
                    break;
                case MatchesStep { ManagerInvolved: true } m:
                    _items.Enqueue(new BannerItem(SeasonInfo.BannerText(m.Competition)));
                    _items.Enqueue(new RunningItem());
                    break;
                // [ORIGINAL] WM, Europapokal und DEB-Pokal melden sich an jedem Termin mit dem Banner, auch ohne eigenes Spiel (Datei
                // 0x30E8E–0x30E9C, 0x313AD–0x313BB, 0x35E4C–0x35E68). Beim DEB-Pokal fällt es nur am zweiten und dritten Termin einer Runde aus,
                // wenn alle Paarungen entschieden sind (DGROUP 0xD0E4 = 0); dann meldet der Spielkern kein MatchesStep.
                case MatchesStep { Competition: Competition.WorldCup or Competition.EuropeanCup or Competition.DebCup } m:
                    _items.Enqueue(new BannerItem(SeasonInfo.BannerText(m.Competition)));
                    break;
                case BannerStep b:
                    _items.Enqueue(new BannerItem(b.Text));
                    break;
                case TrophyStep t:
                    _items.Enqueue(new ScreenItem(() => new SeasonEndTrophyScreen(Host, t, this)));
                    break;
                case CupDrawStep { Competition: Competition.DebCup } c: // (0x34F64 → 0x3489D)
                    _items.Enqueue(new ScreenItem(() => Competitions.DebCupDrawFlow.Create(Host, c.Round, c.Slots, this)));
                    break;
                case DismissalStep d:
                    _items.Enqueue(new ScreenItem(() => new SeasonEndGameOverScreen(Host, d.Manager, this)));
                    break;
                case LeagueTablesStep tables: // [ORIGINAL] 0x37841–0x378A4, nach den Ergebnisseiten (MatchDayTables)
                    foreach (var league in tables.Leagues)
                        _items.Enqueue(new ScreenItem(() => new TableScreen(Host, league, this, tables.MatchDay)));
                    break;
            }
            if (step is MatchesStep { GroupTables: { } groups })
                for (var g = 0; g < groups.Count; g++)
                {
                    var group = g;
                    _items.Enqueue(new ScreenItem(() => new Competitions.WorldCupScreen(Host, this, group, groups[group])));
                }
        }
    }

    private bool LiveShown(MatchesStep step) =>
        _session is not null && _session.LiveDays.Any(l => l.Day == step.Day && BannerCompetition(l.Competition) == step.Competition);

    private void Next()
    {
        _frame = 0;
        if (_items.Count == 0)
            EnqueueSession();
        if (_items.TryDequeue(out var item))
        {
            _current = item;
            if (item is ScreenItem screen)
                Host.Show(screen.Create());
            else if (item is LiveItem)
                Host.Show(new LiveMatchScreen(Host, _session!, this));
            return;
        }

        _current = null;
        if (Steps.OfType<SeasonEndStep>().Any() && Game.National.WorldOnly && !Game.Seasons.IsGameOver)
            _seasonChange = true; // der Saisonwechsel selbst läuft in Update
        else if (Steps.OfType<SeasonEndStep>().Any() && !Game.National.WorldOnly)
            Host.Show(new SeasonEndScreen(Host, _menu, [.. Steps.OfType<SeasonEndMessageStep>()]));
        else if (Game.Seasons.IsGameOver)
            Host.Show(new SeasonEndGameOverScreen(Host, null, null));
        else
            Host.Show(_menu);
    }

    private int Minute => Math.Clamp(_frame / FramesPerMinute, 0, Minutes);

    public override void Update(InputState input, GameActions actions)
    {
        if (_seasonChange)
        {
            _seasonChange = false;
            SeasonEndSummaryScreen.StartNextSeason(Host, _menu);
            return;
        }
        switch (_current)
        {
            case ScreenItem or LiveItem:
                // zurück vom Meisterfoto, Live-Bildschirm o. Ä.
                Next();
                return;
            case null:
                Next();
                return;
        }

        var skip = input.LeftClick || input.Pressed(Key.Enter) || input.Pressed(Key.Escape);
        var done = _current switch
        {
            BannerItem => _frame >= BannerFrames,
            _ => _frame > Minutes * FramesPerMinute + 20,
        };
        if (skip || done)
        {
            Next();
            return;
        }
        _frame++;
    }

    public override void Draw(Surface s, GameView view)
    {
        if (_current is RunningItem)
        {
            DrawRunningScreen(s, Assets, Minute);
            return;
        }
        s.Palette = Assets.Palette;
        s.Blit(Assets.Image(MainMenuScreen.Background), 0, 0);
        if (_current is BannerItem banner)
            SeasonInfo.DrawBanner(s, Assets, banner.Text);
    }

    /// <summary>Ganzes Bild „Spiele laufen“ mit Hintergrund und Vorspultaste (auch im Minutenschritt ohne Live-Anzeige).</summary>
    public static void DrawRunningScreen(Surface s, Assets assets, int minute)
    {
        s.Palette = assets.Palette;
        s.Blit(assets.Image(MainMenuScreen.Background), 0, 0);
        DrawFastForward(s);
        DrawRunning(s, assets, minute);
    }

    /// <summary>[ORIGINAL] Datei 0x37BAA–0x37BCB: Text zentriert x 0–319 (0x13F), Grundlinie 80, Farbe 30, Schatten 0.</summary>
    public const int RunningBaseline = 80;
    public const byte RunningTextColor = 30;
    public const byte RunningShadow = 0;

    /// <summary>[ORIGINAL] Datei 0x37BD3–0x37C16: Rahmen 0x0B5A7 Farbe 0, Füllung (4 | 184)–(122 | 217) 0x0B620 Farbe 3.</summary>
    public const byte ProgressFrameColor = 0;
    public const byte ProgressFill = 3;

    /// <summary>
    /// „Spiele laufen“ ohne Live-Anzeige (em.exe Datei 0x37B82–0x37C5C, <c>docs/archiv/analyse/re-livespiel.md</c> §1 Schritt 2): Text,
    /// Kasten (3 | 183)–(123 | 218) und die Spieluhr 0x51E90 mit Stil 1 (Datei 0x37C44–0x37C56: Stil 1 ohne Anzeige); am
    /// Minutenende zeichnet 0x52BD6 ohne Anzeige nur die Uhr neu (§1 Schritt 5).
    /// </summary>
    public static void DrawRunning(Surface s, Assets assets, int minute)
    {
        CompetitionWidgets.Centered(s, assets.Bold, 0, 0x13F, RunningBaseline, "Spiele laufen", RunningTextColor,
            RunningShadow);
        var box = ProgressBox;
        s.Outline(box, ProgressFrameColor);
        s.Fill(box.Inflate(-1), ProgressFill);
        LiveWidgets.Clock(s, assets, 1, minute);
    }

    /// <summary>Vorspultaste: zwei schwarze Dreiecke.</summary>
    private static void DrawFastForward(Surface s)
    {
        for (var tri = 0; tri < 2; tri++)
        {
            var x0 = FastForward.X + tri * 28;
            for (var dy = 0; dy < FastForward.H; dy++)
            {
                var half = FastForward.H / 2;
                var w = (half - Math.Abs(dy - half)) * 28 / half;
                s.HLine(x0, FastForward.Y + dy, w, Colors.Black);
            }
        }
    }
}
