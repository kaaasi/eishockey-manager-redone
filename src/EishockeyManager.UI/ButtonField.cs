namespace EishockeyManager.UI;

/// <summary>
/// Die grauen Knöpfe eines Bilds und der gerade gehaltene. Ein Knopf meldet sich beim Zeichnen an (<see cref="Add"/>);
/// <see cref="ScreenHost"/> legt die Eingabe vor dem Bildschirm vor (<see cref="Filter"/>). Der Bildschirm sieht einen Klick auf einen
/// Knopf deshalb erst beim Loslassen und braucht dafür nichts zu tun.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Knopf anmelden em.exe Datei 0x4C196 (Stub 0x120:0x75, zehn Plätze, zeichnet zugleich), Knöpfe abfragen 0x4BEBD
///   (0x120:0x6B): Nach dem Drücken der linken Taste (Ereignis 1) auf einem Knopf steht er mit Zustand 1 da (0x4BF31–0x4BF49), bis die
///   Taste losgelassen wird (Ereignis 2, 0x4BF6E) oder die Maus ihn verlässt (0x4BF75–0x4BF95). Danach zählt die Lage der Maus: auf dem
///   Knopf liefert die Funktion seine Nummer, daneben 0 (0x4BFB8–0x4BFDA). Das Ereignis steht in beiden Fällen wieder auf 1 (0x4BFB2).</item>
/// <item>[ORIGINAL] Wer hinauszieht, hat abgebrochen; zurück auf dem Knopf wirkt erst ein neues Drücken (die Schleife ist zu Ende).
///   Das rechte Drücken geht in der Schleife verloren (Ereignis 3, 0x4BF6E prüft nur 2). [REMAKE] Ebenso Tasten, Text und Mausrad: Sonst könnte
///   unter dem gehaltenen Knopf etwas anderes stehen, wenn er wirkt.</item>
/// <item>[ORIGINAL] Die linke Spalte und die oberste Zeile eines Knopfs treffen nicht (<see cref="Hits"/>, 0x4BEF9–0x4BF24, ebenso beim Halten 0x4BF75–0x4BF95
///   und Loslassen 0x4BFB8–0x4BFDA). Ein Klick dorthin wirkt wie Hinausziehen: Die Funktion liefert 0, der Knopf dahinter nichts.</item>
/// <item>[REMAKE] Das Original wartet in der Schleife, hier läuft der Bildschirm weiter. Fenster über einem Bildschirm nehmen dessen Knöpfe
///   aus dem Spiel (<see cref="Cover"/>), im Original bleiben sie angemeldet. Die Schleife fragt die Maus laufend ab, der Bildschirm nur je Bild:
///   Deshalb zählt auch ein Verlassen, das vor dem Bild schon wieder vorbei ist (<see cref="InputState.LeftTrail"/>).</item>
/// <item>[REMAKE] Ein Klick ohne gehaltene Taste (<see cref="InputState.LeftDown"/> aus, etwa aus <c>ScreenDriver.Click</c>) ist Drücken und
///   Loslassen im selben Bild und wirkt sofort.</item>
/// <item>[REMAKE] Ein neuer Bildschirm bekommt schon Eingaben, bevor er gezeichnet ist (Zwischenbild beim Wechsel). Welche Knöpfe er hat, steht dann
///   noch nicht fest: Das Drücken wartet bis zum ersten Bild und gilt dort an seiner Stelle. Ist die Taste vorher schon losgelassen, wirkt es als
///   ganzer Klick. Wird nie gezeichnet (Abläufe nur mit <see cref="ScreenHost.Update"/>), gibt es keine Knöpfe und nichts zu warten.</item>
/// </list>
/// </remarks>
public sealed class ButtonField
{
    private readonly List<Rect> _drawn = [];
    private bool _taken; // die gehaltene linke Taste wurde auf einem Knopf gedrückt
    private bool _draws; // es wurde schon ein Bild gezeichnet
    private bool _waiting; // Bildschirm gewechselt und noch nicht gezeichnet, seine Knöpfe stehen nicht fest
    private (int X, int Y)? _early; // vorher gedrückt und noch gehalten
    private MouseArea? _earlyTrail; // Mausstellen seitdem

    /// <summary>Knöpfe des zuletzt gezeichneten Bilds, die ein Klick erreicht.</summary>
    public IReadOnlyList<Rect> Drawn => _drawn;

    /// <summary>Knopf, auf dem die linke Taste gedrückt wurde und noch gehalten wird.</summary>
    public Rect? Held { get; private set; }

    /// <summary>Meldet einen gezeichneten Knopf an; true, wenn er gedrückt zu zeichnen ist.</summary>
    public bool Add(Rect button)
    {
        _drawn.Add(button);
        return Held == button;
    }

    /// <summary>Ein Fenster wird über den Bildschirm gezeichnet: Die Knöpfe darunter sind nicht mehr zu erreichen.</summary>
    public void Cover() => _drawn.Clear();

    /// <summary>Beginn eines neuen Bilds.</summary>
    internal void BeginDraw()
    {
        _drawn.Clear();
        _draws = true;
        _waiting = false;
    }

    /// <summary>Lässt den gehaltenen Knopf los, ohne dass er wirkt.</summary>
    internal void Cancel()
    {
        Held = null;
        _early = null;
        _earlyTrail = null;
    }

    /// <summary>Anderer Bildschirm: Seine Knöpfe stehen erst nach dem Zeichnen fest.</summary>
    internal void Reset()
    {
        _drawn.Clear();
        _waiting = _draws;
        Cancel();
    }

    /// <summary>
    /// Hält das Drücken auf einem Knopf zurück und meldet es beim Loslassen auf ihm als Klick. Die Taste gehört bis zum Loslassen dem Knopf:
    /// Der Bildschirm sieht sie nicht als gehalten, auch nicht nach dem Hinausziehen (sonst liefe etwa ein Pfeilpaar weiter).
    /// </summary>
    public void Filter(InputState input)
    {
        var down = input.LeftDown;
        if (_waiting && input.LeftClick && down)
        {
            _early = (input.MouseX, input.MouseY);
            _earlyTrail = input.LeftTrail;
            input.LeftClick = input.LeftDown = false;
            return;
        }
        var trail = input.LeftTrail;
        if (_early is { } early)
        {
            if (_earlyTrail is { } before)
                trail = MouseArea.Around(trail, before);
            if (_waiting && down)
            {
                _earlyTrail = MouseArea.Around(trail, (input.MouseX, input.MouseY));
                input.LeftDown = false;
                return;
            }
            _early = null;
            _earlyTrail = null;
            if (ButtonAt(early) is { } button)
            {
                Held = button; // weiter wie ein gehaltener Knopf
            }
            else
            {
                (input.MouseX, input.MouseY) = early;
                input.LeftClick = true;
                Miss(input);
                return;
            }
        }
        if (Held is { } held && !input.LeftClick && _drawn.Contains(held))
        {
            input.RightClick = false;
            input.Wheel = 0;
            input.Keys.Clear();
            input.Text = "";
            input.LeftDown = false;
            if (!Hits(held, input.MouseX, input.MouseY) || Leaves(trail, held))
            {
                Held = null;
                input.LeftButtonLeft = true;
            }
            else if (!down)
            {
                Held = null;
                input.LeftClick = true;
            }
            _taken = down;
            return;
        }
        Held = null;
        _taken &= down && !input.LeftClick;
        if (_taken)
            input.LeftDown = false;
        if (!input.LeftClick || Miss(input) || !down)
            return;
        Held = ButtonAt((input.MouseX, input.MouseY));
        if (Held is null)
            return;
        _taken = true;
        input.LeftClick = input.LeftDown = false;
        if (Leaves(input.LeftTrail, Held.Value))
        {
            Held = null;
            input.LeftButtonLeft = true;
        }
    }

    /// <summary>Lag eine der gemeldeten Mausstellen neben dem Knopf?</summary>
    private static bool Leaves(MouseArea? trail, Rect button) =>
        trail is { } t && !(Hits(button, t.Left, t.Top) && Hits(button, t.Right, t.Bottom));

    /// <summary>[ORIGINAL] Trefferfläche eines Knopfs: ohne seine linke Spalte und oberste Zeile (x &lt; Maus &lt; x + 57, y &lt; Maus &lt; y + 12).</summary>
    public static bool Hits(Rect button, int x, int y) => x > button.X && x < button.Right && y > button.Y && y < button.Bottom;

    /// <summary>Der zuletzt gezeichnete Knopf an dieser Stelle; er liegt oben.</summary>
    private Rect? ButtonAt((int X, int Y) at)
    {
        var hit = _drawn.FindLastIndex(r => Hits(r, at.X, at.Y));
        return hit < 0 ? null : _drawn[hit];
    }

    /// <summary>Nimmt einem Klick auf den nicht treffenden Rand eines Knopfs die Wirkung auf ihn; true, wenn es einer war.</summary>
    private bool Miss(InputState input)
    {
        var (x, y) = (input.MouseX, input.MouseY);
        if (ButtonAt((x, y)) is not null || !_drawn.Any(r => r.Contains(x, y)))
            return false;
        input.LeftClick = false;
        input.LeftButtonLeft = true;
        return true;
    }
}
