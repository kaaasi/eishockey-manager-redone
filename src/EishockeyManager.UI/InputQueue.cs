using System.Text;

namespace EishockeyManager.UI;

/// <summary>Maustasten, die das Spiel auswertet.</summary>
public enum MouseButton
{
    Left,
    Right,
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
    /// <summary>Stelle, an der eine Maustaste in diesem Bild losgelassen wurde; null ohne Loslassen oder ohne Angabe.</summary>
    public (int X, int Y)? ReleaseAt { get; init; }

    /// <summary>Stelle der Maus nach den Ereignissen dieses Bilds, solange die linke Taste gehalten wird; null ohne Ereignis.</summary>
    public (int X, int Y)? HeldAt { get; init; }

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
/// höchstens einen Klick je Bild, und jede Taste zählt höchstens einmal. Was darüber hinausgeht, wartet in der Reihenfolge der Meldung auf
/// das nächste Bild. Der Reihenfolge der Eingabe entspricht sie nur je Gerät: SDL meldet Maustasten schon beim Einsammeln der Ereignisse,
/// MonoGame die Tasten erst beim Abholen danach. Ein Klick kann so vor einer Taste wirken, die im selben Bild früher gedrückt wurde.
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
        bool Control = false, char Character = default);

    private readonly LinkedList<Entry> _pending = [];
    private readonly HashSet<TKey> _keysDown = [];
    private readonly bool[] _held = new bool[2];
    private readonly int[] _missing = new int[2]; // Bilder in Folge, in denen die Abfrage „los“ sagt und kein Loslassen gemeldet ist
    private readonly bool[] _polled = new bool[2]; // Zustand beim vorigen Poll
    private (int X, int Y)? _position; // nach dem letzten entnommenen Ereignis der Maus

    public void ButtonDown(MouseButton button, int x, int y) => _pending.AddLast(new Entry(Kind.ButtonDown, button, (x, y)));

    /// <param name="at">Stelle des Loslassens: Ein Knopf wirkt nur, wenn es auf ihm geschieht, und die Maus kann beim nächsten Bild weiter sein.</param>
    public void ButtonUp(MouseButton button, (int X, int Y)? at = null) => _pending.AddLast(new Entry(Kind.ButtonUp, button, at));

    /// <summary>Maus bewegt. Von mehreren Bewegungen hintereinander bleibt die letzte.</summary>
    public void Move(int x, int y)
    {
        if (_pending.Last is { Value.Kind: Kind.Move })
            _pending.RemoveLast();
        _pending.AddLast(new Entry(Kind.Move, At: (x, y)));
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
        (int, int)? clickAt = null, releaseAt = null;
        HashSet<TKey> keys = [], controlKeys = [];
        var text = new StringBuilder();
        while (_pending.First is { Value: var e } && Take(e))
            _pending.RemoveFirst();

        var frame = new InputFrame<TKey>(clicked[0], active && _held[0], clicked[1], active && _held[1], clickAt, keys, controlKeys,
            _keysDown.Count > 0 || keys.Count > 0, text.ToString())
        {
            ReleaseAt = releaseAt, HeldAt = active && _held[0] ? _position : null,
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
                    if (clickAt is not null || changed[button])
                        return false;
                    clickAt = _position = e.At;
                    clicked[button] = changed[button] = _held[button] = true;
                    break;
                case Kind.ButtonUp when _held[button]:
                    if (changed[button])
                        return false;
                    changed[button] = true;
                    _held[button] = false;
                    releaseAt = e.At;
                    break;
                case Kind.Move:
                    _position = e.At;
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
