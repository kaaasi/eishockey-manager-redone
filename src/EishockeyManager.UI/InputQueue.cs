using System.Text;

namespace EishockeyManager.UI;

/// <summary>Maustasten, die das Spiel auswertet.</summary>
public enum MouseButton
{
    Left,
    Right,
}

/// <summary>
/// Kleinstes Rechteck um gemeldete Mausstellen, Ränder eingeschlossen. Ob alle Stellen in einem Knopf liegen, lässt sich daran genau
/// entscheiden, weil auch er ein Rechteck ist; der Aufwand hängt nicht von der Zahl der Stellen ab.
/// </summary>
public readonly record struct MouseArea(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Rechteck um <paramref name="area"/> (null: leer) und die Stelle <paramref name="at"/>.</summary>
    public static MouseArea Around(MouseArea? area, (int X, int Y) at) => Around(area, new MouseArea(at.X, at.Y, at.X, at.Y));

    public static MouseArea Around(MouseArea? area, MouseArea other) => area is not { } a ? other : new MouseArea(
        Math.Min(a.Left, other.Left), Math.Min(a.Top, other.Top), Math.Max(a.Right, other.Right), Math.Max(a.Bottom, other.Bottom));
}

/// <summary>Eingaben eines Bilds aus <see cref="InputQueue{TKey}"/>; Mausstelle in Fensterpixeln.</summary>
/// <param name="ClickAt">Stelle des Klicks in diesem Bild, null ohne Klick. Die Maus kann inzwischen weiter sein.</param>
/// <param name="Keys">In diesem Bild gedrückte Tasten (ohne Tastenwiederholung).</param>
/// <param name="ControlKeys">Davon die mit Strg gedrückten.</param>
/// <param name="AnyKey">Irgendeine Taste ist gedrückt oder war es seit dem vorigen Bild.</param>
public sealed record InputFrame<TKey>(
    bool LeftClick, bool LeftDown, bool RightClick, bool RightDown, (int X, int Y)? ClickAt,
    IReadOnlySet<TKey> Keys, IReadOnlySet<TKey> ControlKeys, bool AnyKey, string Text)
{
    /// <summary>
    /// Stelle, an der die linke Maustaste in diesem Bild losgelassen wurde; null ohne Loslassen oder ohne Angabe. Die rechte zählt nicht: Nur
    /// das linke Loslassen löst etwas aus.
    /// </summary>
    public (int X, int Y)? ReleaseAt { get; init; }

    /// <summary>Stelle der Maus nach den Ereignissen dieses Bilds, solange die linke Taste gehalten wird; null ohne Ereignis.</summary>
    public (int X, int Y)? HeldAt { get; init; }

    /// <summary>
    /// Alle Stellen, die in diesem Bild bei gehaltener linker Taste gemeldet wurden, einschließlich des Loslassens; null ohne Meldung. Die Maus kann
    /// einen Knopf verlassen haben und bis zum Bild zurückgekehrt sein.
    /// </summary>
    public MouseArea? LeftTrail { get; init; }

    /// <summary>
    /// Dieselben Stellen in ihrer Reihenfolge, ohne die des Drückens (<see cref="ClickAt"/>); die letzte ist die des Loslassens, wenn die Taste in
    /// diesem Bild losgelassen wurde. Leer ohne Meldung.
    /// </summary>
    public IReadOnlyList<(int X, int Y)> LeftPath { get; init; } = [];

    /// <summary>
    /// Mausstelle dieses Bilds. Gehalten zählen die gemeldeten Bewegungen und nicht <paramref name="polled"/>: Die Abfrage ist bei Taste und
    /// Stelle neuer als die Ereignisse und kann schon die Stelle nach einem Loslassen zeigen, das erst im nächsten Bild ankommt.
    /// </summary>
    public (int X, int Y) Position((int X, int Y) polled) => ClickAt ?? ReleaseAt ?? HeldAt ?? polled;

    /// <summary>Überträgt Maustasten und Mausstelle dieses Bilds auf die Eingabe der Bildschirme.</summary>
    /// <param name="polled">Jetzt abgefragte Mausstelle in Fensterpixeln.</param>
    /// <param name="toScreen">Rechnet Fensterpixel in das Raster des Spiels um; null ohne Zeichenfläche, dann bleibt die Mausstelle.</param>
    public void CopyMouseTo(InputState input, (int X, int Y) polled, Func<(int X, int Y), (int X, int Y)>? toScreen)
    {
        if (toScreen is not null)
            (input.MouseX, input.MouseY) = toScreen(Position(polled));
        input.LeftTrail = null;
        if (toScreen is not null && LeftTrail is { } trail)
        {
            var (left, top) = toScreen((trail.Left, trail.Top));
            var (right, bottom) = toScreen((trail.Right, trail.Bottom));
            input.LeftTrail = new MouseArea(left, top, right, bottom);
        }
        input.LeftPath = toScreen is null ? [] : [.. LeftPath.Select(toScreen)];
        input.LeftClick = LeftClick;
        input.LeftDown = LeftDown;
        input.RightClick = RightClick;
        input.RightDown = RightDown;
    }

    public bool Pressed(TKey key) => Keys.Contains(key);

    public bool PressedWithControl(TKey key) => ControlKeys.Contains(key);
}

/// <summary>
/// [REMAKE] Sammelt Drücken und Loslassen zwischen zwei Bildern. Wer nur je Bild den Zustand abfragt, verliert alles, was zwischen zwei
/// Abfragen beginnt und endet (kurze Klicks, Touchpad, Fernsteuerung, langes Rechnen).
/// </summary>
/// <remarks>
/// Für die Bildschirme sieht es aus wie bei der Abfrage je Bild: Jede Maustaste ändert ihren Zustand höchstens einmal je Bild, es gibt
/// höchstens einen Klick je Bild, nie zusammen mit dem Loslassen der linken Taste (beide brauchen ihre eigene Mausstelle), und jede Taste zählt
/// höchstens einmal. Ein rechtes Drücken steht nicht hinter einer Bewegung mit gehaltener linker Taste im selben Bild: Es gilt nur, wenn die
/// Maus den gehaltenen Knopf vorher verlassen hat (<see cref="ButtonField"/>). Was darüber hinausgeht, wartet in der Reihenfolge der Meldung auf
/// das nächste Bild. Der Reihenfolge der Eingabe entspricht sie nur je Gerät: SDL meldet Maustasten schon beim Einsammeln der Ereignisse, MonoGame die Tasten erst beim Abholen danach. Ein Klick kann so
/// vor einer Taste wirken, die im selben Bild früher gedrückt wurde.
/// Jedes Drücken wirkt genau einmal. Nicht für mehrere Threads.
/// </remarks>
/// <typeparam name="TKey">Tastentyp der Plattform.</typeparam>
public sealed class InputQueue<TKey> where TKey : notnull
{
    private enum Kind
    {
        ButtonDown,
        ButtonUp,
        Move,
        KeyDown,
        KeyUp,
        Text,
    }

    private readonly record struct Entry(Kind Kind, MouseButton Button = default, (int X, int Y)? At = null, TKey? Key = default,
        bool Control = false, char Character = default, MouseArea? Trail = null, List<(int X, int Y)>? Path = null);

    /// <summary>So viele Stellen merkt eine Folge von Bewegungen; darüber fällt jede zweite weg, damit eine Stockung den Speicher nicht füllt.</summary>
    private const int MaxPath = 512;

    private readonly LinkedList<Entry> _pending = [];
    private readonly HashSet<TKey> _keysDown = [];
    private readonly bool[] _held = new bool[2];
    private readonly int[] _missing = new int[2]; // Bilder in Folge, in denen die Abfrage „los“ sagt und kein Loslassen gemeldet ist
    private readonly bool[] _polled = new bool[2]; // Zustand beim vorigen Poll
    private (int X, int Y)? _position; // nach dem letzten entnommenen Ereignis der Maus

    public void ButtonDown(MouseButton button, int x, int y) => _pending.AddLast(new Entry(Kind.ButtonDown, button, (x, y)));

    /// <param name="at">Stelle des Loslassens: Ein Knopf wirkt nur, wenn es auf ihm geschieht, und die Maus kann beim nächsten Bild weiter sein.</param>
    public void ButtonUp(MouseButton button, (int X, int Y)? at = null) => _pending.AddLast(new Entry(Kind.ButtonUp, button, at));

    /// <summary>
    /// Maus bewegt. Mehrere Bewegungen hintereinander werden zu einer mit dem Weg (höchstens <see cref="MaxPath"/> Stellen) und dem Rechteck um alle
    /// Stellen, damit viele Bewegungen je Bild weder warten noch die Warteschlange füllen.
    /// </summary>
    public void Move(int x, int y)
    {
        MouseArea? trail = null;
        List<(int X, int Y)> path = [];
        if (_pending.Last is { Value: { Kind: Kind.Move } last })
        {
            trail = last.Trail;
            path = last.Path!;
            _pending.RemoveLast();
        }
        if (path.Count == 0 || path[^1] != (x, y))
            path.Add((x, y));
        if (path.Count > MaxPath)
            path = [.. path.Where((_, i) => i % 2 == 0)]; // die Zahl ist ungerade: Die letzte Stelle bleibt
        _pending.AddLast(new Entry(Kind.Move, At: (x, y), Trail: MouseArea.Around(trail, (x, y)), Path: path));
    }

    /// <summary>
    /// Ersatz ohne Ereignisse der Maus: einmal je Bild den abgefragten Zustand melden. Drücken und Loslassen ergeben sich aus dem Vergleich mit
    /// dem vorigen Aufruf; sehr kurze Klicks gehen dabei verloren.
    /// </summary>
    public void Poll(int x, int y, bool leftDown, bool rightDown)
    {
        Move(x, y);
        Report(MouseButton.Left, leftDown);
        Report(MouseButton.Right, rightDown);

        void Report(MouseButton button, bool down)
        {
            if (down == _polled[(int)button])
                return;
            _polled[(int)button] = down;
            if (down)
                ButtonDown(button, x, y);
            else
                ButtonUp(button, (x, y));
        }
    }

    /// <summary>Taste gedrückt; die Tastenwiederholung des Systems meldet dieselbe Taste erneut und zählt nicht.</summary>
    public void KeyDown(TKey key, bool control = false)
    {
        if (_keysDown.Add(key))
            _pending.AddLast(new Entry(Kind.KeyDown, Key: key, Control: control));
    }

    public void KeyUp(TKey key)
    {
        if (_keysDown.Remove(key))
            _pending.AddLast(new Entry(Kind.KeyUp, Key: key));
    }

    /// <summary>Ist die Taste nach dem letzten gemeldeten Ereignis gedrückt?</summary>
    public bool IsDown(TKey key) => _keysDown.Contains(key);

    public void Type(char character) => _pending.AddLast(new Entry(Kind.Text, Character: character));

    /// <summary>
    /// So viele Bilder darf ein Loslassen, das die Abfrage schon zeigt, auf seine Meldung warten. MonoGame holt nach einer Stockung bis zu
    /// 0,5 s in einem Zug nach, ohne dazwischen Ereignisse einzusammeln: 30 Bilder zu 1/60 s.
    /// </summary>
    public const int ReleaseGrace = 30;

    /// <summary>Entnimmt die Eingaben des nächsten Bilds.</summary>
    /// <param name="active">Das Fenster hat den Eingabefokus; sonst gelten Mausklicks nicht.</param>
    /// <param name="leftDown">Die linke Maustaste ist jetzt gedrückt. Löst eine Taste, deren Loslassen nie gemeldet wurde, aber erst nach
    /// <see cref="ReleaseGrace"/> Bildern: Die Abfrage ist neuer als die Ereignisse, meist folgt die Meldung im nächsten Bild.</param>
    /// <param name="rightDown">Ebenso für die rechte.</param>
    public InputFrame<TKey> Next(bool active, bool leftDown, bool rightDown)
    {
        var changed = new bool[2];
        var clicked = new bool[2];
        var leftReleased = false;
        var moved = false; // bei gehaltener linker Taste
        (int X, int Y)? clickAt = null, releaseAt = null;
        MouseArea? trail = null;
        List<(int X, int Y)> path = [];
        HashSet<TKey> keys = [], controlKeys = [];
        var text = new StringBuilder();
        while (_pending.First is { Value: var e } && Take(e))
            _pending.RemoveFirst();

        var frame = new InputFrame<TKey>(clicked[0], active && _held[0], clicked[1], active && _held[1], clickAt, keys, controlKeys,
            _keysDown.Count > 0 || keys.Count > 0, text.ToString())
        {
            ReleaseAt = releaseAt, HeldAt = active && _held[0] ? _position : null, LeftTrail = trail, LeftPath = path,
        };
        if (_pending.Count == 0)
        {
            Settle(0, leftDown);
            Settle(1, rightDown);
        }
        return frame;

        void Settle(int button, bool down)
        {
            _missing[button] = _held[button] && !down ? _missing[button] + 1 : 0;
            if (_missing[button] > ReleaseGrace)
                _held[button] = false;
        }

        // false: Das Ereignis und alles danach gehört ins nächste Bild.
        bool Take(Entry e)
        {
            var button = (int)e.Button;
            switch (e.Kind)
            {
                case Kind.ButtonDown when active:
                    if (clickAt is not null || leftReleased || changed[button])
                        return false;
                    if (moved && e.Button == MouseButton.Right)
                        return false; // ob die Maus den gehaltenen Knopf vor diesem Drücken verlassen hat, zeigt nur ein eigenes Bild
                    clickAt = e.At;
                    if (e.Button == MouseButton.Left)
                    {
                        trail = null; // zählt ab diesem Drücken
                        path.Clear();
                    }
                    MovedTo(e);
                    clicked[button] = changed[button] = _held[button] = true;
                    break;
                case Kind.ButtonUp when _held[button]:
                    var left = e.Button == MouseButton.Left;
                    if (changed[button] || (left && clickAt is not null))
                        return false;
                    MovedTo(e);
                    changed[button] = true;
                    _held[button] = false;
                    if (left)
                        (leftReleased, releaseAt) = (true, e.At);
                    break;
                case Kind.Move:
                    MovedTo(e);
                    break;
                case Kind.KeyDown:
                    if (!keys.Add(e.Key!))
                        return false;
                    if (e.Control)
                        controlKeys.Add(e.Key!);
                    break;
                case Kind.Text:
                    text.Append(e.Character);
                    break;
            }
            return true;
        }

        void MovedTo(Entry e)
        {
            if (e.At is not { } at)
                return;
            var area = e.Trail ?? MouseArea.Around(null, at);
            if (_held[0])
            {
                moved |= _position is not { } before || area != MouseArea.Around(null, before);
                trail = MouseArea.Around(trail, area);
                path.AddRange(e.Path ?? [at]);
            }
            _position = at;
        }
    }

    /// <summary>
    /// Verwirft Klicks und Tasten, die schon wieder losgelassen sind; wann das nötig ist, entscheidet <see cref="InputExpiry"/>. Gehaltene
    /// Tasten und getippter Text bleiben.
    /// </summary>
    public void DropCompleted()
    {
        for (var node = _pending.First; node is not null;)
        {
            var next = node.Next;
            var up = node.Value.Kind switch
            {
                Kind.ButtonDown => Find(next, e => e.Kind == Kind.ButtonUp && e.Button == node.Value.Button),
                Kind.KeyDown => Find(next, e => e.Kind == Kind.KeyUp && Equals(e.Key, node.Value.Key)),
                _ => null,
            };
            if (up is not null)
            {
                if (ReferenceEquals(up, next))
                    next = next.Next;
                _pending.Remove(up);
                _pending.Remove(node);
            }
            node = next;
        }

        static LinkedListNode<Entry>? Find(LinkedListNode<Entry>? node, Func<Entry, bool> match)
        {
            while (node is not null && !match(node.Value))
                node = node.Next;
            return node;
        }
    }
}
