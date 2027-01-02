using EishockeyManager.Core;

namespace EishockeyManager.UI;

public enum Key
{
    Enter,
    Escape,
    Backspace,
    Space,
    Up,
    Down,
    Left,
    Right,
    PageUp,
    PageDown,
}

/// <summary>Eingaben eines Frames, bereits auf das 320×240-Raster umgerechnet.</summary>
public sealed class InputState
{
    public int MouseX { get; set; } = -1;
    public int MouseY { get; set; } = -1;

    /// <summary>
    /// Linke Maustaste wurde in diesem Frame gedrückt. Auf einem Knopf (<see cref="ButtonField"/>) sieht der Bildschirm das erst in dem Frame,
    /// in dem sie auf ihm losgelassen wird.
    /// </summary>
    public bool LeftClick { get; set; }

    /// <summary>Linke Maustaste ist gedrückt (auch gehalten), z. B. zum Überstreichen im Training.</summary>
    public bool LeftDown { get; set; }

    /// <summary>
    /// Die Maus hat in diesem Frame den Knopf verlassen, auf dem die linke Taste gedrückt wurde: Der Knopf wirkt nicht (<see cref="ButtonField"/>).
    /// </summary>
    public bool LeftButtonLeft { get; set; }

    /// <summary>
    /// Alle Stellen, die seit dem vorigen Frame bei gehaltener linker Taste gemeldet wurden; null, wenn nur <see cref="MouseX"/> und
    /// <see cref="MouseY"/> bekannt sind. Für Knöpfe (<see cref="ButtonField"/>): Die Maus kann zwischendurch draußen gewesen sein.
    /// </summary>
    public MouseArea? LeftTrail { get; set; }

    /// <summary>
    /// Dieselben Stellen in ihrer Reihenfolge, ohne die des Drückens; beim Loslassen ist die letzte die Loslassstelle. Leer, wenn nur
    /// <see cref="MouseX"/> und <see cref="MouseY"/> bekannt sind.
    /// </summary>
    public IReadOnlyList<(int X, int Y)> LeftPath { get; set; } = [];

    /// <summary>Rechte Maustaste wurde in diesem Frame gedrückt.</summary>
    public bool RightClick { get; set; }

    /// <summary>Rechte Maustaste ist gedrückt (auch gehalten), z. B. für die Spielstand-Info des Speichern-Dialogs (em.exe 0x5B661).</summary>
    public bool RightDown { get; set; }

    /// <summary>Mausrad: positiv = nach oben.</summary>
    public int Wheel { get; set; }

    public List<Key> Keys { get; } = [];

    /// <summary>Getippte Zeichen (Texteingabe).</summary>
    public string Text { get; set; } = "";

    public bool Pressed(Key key) => Keys.Contains(key);

    public bool Clicked(Rect r) => LeftClick && r.Contains(MouseX, MouseY);

    public bool RightClicked(Rect r) => RightClick && r.Contains(MouseX, MouseY);

    public bool Hover(Rect r) => r.Contains(MouseX, MouseY);

    public void Reset()
    {
        LeftClick = LeftDown = LeftButtonLeft = RightClick = RightDown = false;
        LeftTrail = null;
        LeftPath = [];
        Wheel = 0;
        Keys.Clear();
        Text = "";
    }

    /// <summary>Übernimmt alle Eingaben von <paramref name="other"/>.</summary>
    internal void CopyFrom(InputState other)
    {
        Reset();
        (MouseX, MouseY, Wheel, Text) = (other.MouseX, other.MouseY, other.Wheel, other.Text);
        (LeftClick, LeftDown, LeftButtonLeft, RightClick, RightDown) =
            (other.LeftClick, other.LeftDown, other.LeftButtonLeft, other.RightClick, other.RightDown);
        (LeftTrail, LeftPath) = (other.LeftTrail, other.LeftPath);
        Keys.AddRange(other.Keys);
    }
}

/// <summary>
/// Ein Bildschirm. [REMAKE] Signaturen nach <c>docs/analyse/p8-session.md</c> F3 B: <see cref="Update(InputState, GameActions)"/> bekommt
/// die Aktionen auf den Spielstand als Parameter, <see cref="Draw(Surface, GameView)"/> nur die Lesesicht. Der Host übergibt
/// <see cref="ScreenHost.Actions"/> bzw. <see cref="ScreenHost.View"/>; den Spielstand selbst hält nur die Session.
/// </summary>
public abstract class Screen
{
    protected Screen(ScreenHost host) => Host = host;

    protected ScreenHost Host { get; }
    protected Assets Assets => Host.Assets;

    /// <summary>Wird aufgerufen, wenn der Bildschirm sichtbar wird.</summary>
    public virtual void Enter() { }

    /// <summary>Verarbeitet die Eingaben eines Frames; Änderungen am Spielstand nur über <paramref name="actions"/>.</summary>
    public virtual void Update(InputState input, GameActions actions) { }

    /// <summary>Zeichnet den Bildschirm komplett neu; liest den Spielstand nur über <paramref name="view"/>.</summary>
    public virtual void Draw(Surface surface, GameView view) { }
}

/// <summary>Verwaltet den aktiven Bildschirm und die Session des Spielstands.</summary>
public sealed class ScreenHost
{
    public ScreenHost(Assets assets) => Assets = assets;

    public Assets Assets { get; }

    public Screen? Current { get; private set; }

    /// <summary>
    /// [REMAKE] Session über dem laufenden Spielstand (<see cref="GameSession"/>); <c>null</c> vor dem ersten Spiel. Tageswechsel und
    /// Aktionen der Oberfläche laufen über sie (<see cref="Actions"/>).
    /// </summary>
    public GameSession? Session { get; set; }

    /// <summary>
    /// Setzt <paramref name="game"/> als laufenden Spielstand (neues Spiel, Laden, Import; <c>docs/analyse/p8-session.md</c> F4 A):
    /// ohne Session wird eine angelegt, sonst ihr Stand ersetzt. Liefert die Aktionen der Session. [REMAKE] Das Original kennt keine
    /// Session; es lädt bzw. erzeugt den Spielstand direkt im Speicher.
    /// </summary>
    public GameActions Start(GameState game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Session is not { } session)
            Session = new GameSession(game);
        else if (session.Ended || !ReferenceEquals(session.Game, game))
            session.Replace(game);
        return Actions;
    }

    /// <summary>Spielende: Der Host hat danach keinen laufenden Spielstand mehr (<see cref="GameSession.End"/>).</summary>
    public void EndGame()
    {
        if (Session is { Ended: false } session)
            session.End();
    }

    /// <summary>Lesesicht auf den laufenden Spielstand (ohne Spiel: <see cref="GameView.HasGame"/> = false).</summary>
    public GameView View => Session?.View ?? default;

    /// <summary>Aktionen auf den laufenden Spielstand über die <see cref="Session"/>.</summary>
    public GameActions Actions => Session?.Actions ?? default;

    /// <summary>Gesetzt, wenn das Programm beendet werden soll.</summary>
    public bool ExitRequested { get; private set; }

    /// <summary>Zufallsquelle für neue Spiele (fester Startwert für reproduzierbare Abläufe möglich).</summary>
    public int? Seed { get; set; }

    /// <summary>[REMAKE] Meldet jeden Bildschirm, unmittelbar bevor er sichtbar wird (vor <see cref="Screen.Enter"/>).</summary>
    internal event Action<Screen>? Showing;

    /// <summary>Knöpfe des gezeigten Bilds und der gerade gehaltene.</summary>
    public ButtonField Buttons { get; } = new();

    /// <summary>
    /// [REMAKE] Lässt einen gehaltenen Knopf los, ohne dass er wirkt: Das Loslassen kommt nicht mehr an (Berichtsfenster geöffnet, anderes
    /// Programm im Vordergrund).
    /// </summary>
    public void CancelButton() => Buttons.Cancel();

    public void Show(Screen screen)
    {
        Showing?.Invoke(screen);
        Buttons.Reset();
        Current = screen;
        screen.Enter();
    }

    public void Exit() => ExitRequested = true;

    /// <summary>
    /// [REMAKE] Vergleichsschlüssel des laufenden Spiels: gleich, solange dieselbe Session denselben Spielstand weiterführt – auch nach
    /// einem Rücksprung (neues Objekt, gleicher Stand); anders nach Laden, Import und neuem Spiel (<see cref="GameSession.Replacements"/>).
    /// </summary>
    internal (GameSession? Session, int Replacements) GameKey => (Session, Session?.Replacements ?? 0);

    /// <summary>
    /// Eingaben eines Frames an den aktiven Bildschirm. [REMAKE] Wirft der Bildschirm, während ein Live-Tag an einem Halt wartet (etwa
    /// eine Aktion eines Eingriffsbildschirms ohne <c>LiveIntervention.Act</c>), bricht der Host den Tag ab
    /// (<see cref="LiveRun.Abort"/>: Stand vor dem Tag) und wirft weiter; sonst bliebe ein Teilzustand in der offenen Transaktion stehen.
    /// </summary>
    public void Update(InputState input)
    {
        try
        {
            Buttons.Filter(input);
            Current?.Update(input, Actions);
        }
        catch
        {
            AbortLiveDay();
            throw;
        }
    }

    /// <summary>
    /// Zeichnet den aktiven Bildschirm. [REMAKE] Wirft er, während ein Live-Tag an einem Halt wartet, endet der Tag wie in
    /// <see cref="Update"/>.
    /// </summary>
    public void Draw(Surface surface)
    {
        try
        {
            surface.Buttons = Buttons;
            Buttons.BeginDraw();
            Current?.Draw(surface, View);
        }
        catch
        {
            AbortLiveDay();
            throw;
        }
    }

    private void AbortLiveDay()
    {
        if (Session?.CurrentLive is { Completed: false } run)
            run.Abort();
    }
}
