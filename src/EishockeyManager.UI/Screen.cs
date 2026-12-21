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

    /// <summary>Linke Maustaste wurde in diesem Frame gedrückt.</summary>
    public bool LeftClick { get; set; }

    /// <summary>Linke Maustaste ist gedrückt (auch gehalten), z. B. zum Überstreichen im Training.</summary>
    public bool LeftDown { get; set; }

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
        LeftClick = LeftDown = RightClick = RightDown = false;
        Wheel = 0;
        Keys.Clear();
        Text = "";
    }
}

/// <summary>
/// Ein Bildschirm. [REMAKE] Signaturen nach <c>docs/analyse/p8-session.md</c> F3 B: <see cref="Update(InputState, GameActions)"/> bekommt
/// die Aktionen auf den Spielstand als Parameter, <see cref="Draw(Surface, GameView)"/> nur die Lesesicht. Übergangsweg: Der Host ruft
/// weiter <see cref="Update(InputState)"/> und <see cref="Draw(Surface)"/>; deren Grundfassung ruft die neue Signatur mit
/// <see cref="ScreenHost.Actions"/> bzw. <see cref="ScreenHost.View"/>. Ein umgestellter Bildschirm überschreibt nur die neue
/// Signatur, ein noch nicht umgestellter weiter die alte.
/// </summary>
public abstract class Screen
{
    protected Screen(ScreenHost host) => Host = host;

    protected ScreenHost Host { get; }
    protected Assets Assets => Host.Assets;

    /// <summary>Wird aufgerufen, wenn der Bildschirm sichtbar wird.</summary>
    public virtual void Enter() { }

    /// <summary>Verarbeitet die Eingaben eines Frames (Übergangsweg: ruft <see cref="Update(InputState, GameActions)"/>).</summary>
    public virtual void Update(InputState input) => Update(input, Host.Actions);

    /// <summary>Verarbeitet die Eingaben eines Frames; Änderungen am Spielstand nur über <paramref name="actions"/>.</summary>
    public virtual void Update(InputState input, GameActions actions) { }

    /// <summary>Zeichnet den Bildschirm komplett neu (Übergangsweg: ruft <see cref="Draw(Surface, GameView)"/>).</summary>
    public virtual void Draw(Surface surface) => Draw(surface, Host.View);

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
    /// Der laufende Spielstand der <see cref="Session"/> (folgt Ersetzen und Rücksprung); <c>null</c> ohne Spiel oder nach dem
    /// Spielende. [REMAKE] Übergangsweg neben <see cref="Session"/>: Setzen ersetzt den Stand der Session (neu, laden,
    /// importieren) bzw. legt sie an; <c>null</c> beendet das Spiel (<see cref="GameSession.End"/>).
    /// </summary>
    public GameState? Game
    {
        get => Session is { Ended: false } session ? session.Game : null;
        set
        {
            if (value is null)
            {
                if (Session is { Ended: false } running)
                    running.End();
            }
            else if (Session is null)
                Session = new GameSession(value);
            else if (Session.Ended || !ReferenceEquals(Session.Game, value))
                Session.Replace(value);
        }
    }

    /// <summary>Lesesicht auf den laufenden Spielstand (ohne Spiel: <see cref="GameView.HasGame"/> = false).</summary>
    public GameView View => Session?.View ?? GameView.Of(null);

    /// <summary>Aktionen auf den laufenden Spielstand über die <see cref="Session"/>.</summary>
    public GameActions Actions => Session?.Actions ?? default;

    /// <summary>Gesetzt, wenn das Programm beendet werden soll.</summary>
    public bool ExitRequested { get; private set; }

    /// <summary>Zufallsquelle für neue Spiele (fester Startwert für reproduzierbare Abläufe möglich).</summary>
    public int? Seed { get; set; }

    public void Show(Screen screen)
    {
        Current = screen;
        screen.Enter();
    }

    public void Exit() => ExitRequested = true;

    public void Update(InputState input) => Current?.Update(input);

    public void Draw(Surface surface) => Current?.Draw(surface);
}
