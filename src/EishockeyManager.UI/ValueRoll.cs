using EishockeyManager.Core;

namespace EishockeyManager.UI;

/// <summary>
/// Ein Wert rollt vom alten zum neuen: Die Streifen aller Werte stehen untereinander wie auf einer Walze, das Feld zeigt einen Ausschnitt, der je
/// Bild eine Zeile weiterwandert.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] em.exe Datei 0x0AF8D mit Richtung ±1: Streifenhöhe h + 1 Kopien, Quellzeile h · Streifen + Richtung · n für n = 0 … h, vor
///   jeder ein Strahlrücklauf (0x10AA5). Die Bildwiederholrate ist 60 Hz (320 × 240, Takt 0xE3 an Port 0x3C2, Datei 0x10282), eine Kopie
///   dauert also ein Bild des Remakes. Aufrufer: Spielvorbereitung (0x28987, <c>SetupRoll</c>), Taktik (0x48C88), Bandenwerbung (0x2AA6B).</item>
/// <item>[ORIGINAL] Die Bewegung fragt keine Eingabe ab. Ein Klick währenddessen bleibt als Merker stehen (0x0FECF, je Taste einer) und
///   wirkt danach an der Stelle, an der die Maus dann steht. Ausnahme sind die Pfeilpaare der Bandenwerbung (0x4BA58): Dort liefert er im
///   Original noch einmal die alte Richtung, siehe das [APPROX] in <see cref="ArrowPair"/>.</item>
/// </list>
/// </remarks>
public class ValueRoll(int fromStrip, int direction, int stripHeight)
{
    private readonly InputState _held = new();

    /// <summary>Nur warten, ohne Bewegung; Klicks bleiben ebenso als Merker stehen.</summary>
    public static ValueRoll Pause(int frames) => new(0, 0, frames);

    /// <summary>Bewegt sich etwas (sonst <see cref="Pause"/>)?</summary>
    public bool Moves => direction != 0;

    /// <summary>Richtung der Streifen: +1 zum nächsten, −1 zum vorigen Wert, 0 bei <see cref="Pause"/>.</summary>
    public int Direction => direction;

    /// <summary>
    /// [REMAKE] Text, der nach dem gemerkten Linksklick getippt wurde. Er gehört in das Bild nach <see cref="Release"/>, weil erst der Klick
    /// die Namenseingabe öffnet; Text vor dem Klick hat wie ohne Bewegung keine Wirkung.
    /// </summary>
    public string TextAfterClick { get; private set; } = "";

    /// <summary>Zeilen, die das Feld schon gerollt ist (0 … Streifenhöhe).</summary>
    public int Step { get; private set; }

    /// <summary>Oberste gezeigte Zeile der Walze.</summary>
    public int SourceY => fromStrip * stripHeight + direction * Step;

    /// <summary>Ein Bild weiter; merkt die Eingabe. Liefert false, wenn die Bewegung schon zu Ende war.</summary>
    public bool Advance(InputState input)
    {
        Remember(input);
        if (Step == stripHeight)
            return false;
        Step++;
        return true;
    }

    /// <summary>Merkt die Eingabe eines Bilds, bis die Bewegung zu Ende ist (<see cref="Release"/>).</summary>
    public void Remember(InputState input)
    {
        if (_held.LeftClick)
            TextAfterClick += input.Text;
        _held.LeftClick |= input.LeftClick;
        _held.RightClick |= input.RightClick;
        _held.Keys.AddRange(input.Keys.Except(_held.Keys)); // [REMAKE] Tasten hat der Bildschirm im Original nicht
    }

    /// <summary>Die Eingabe des Bilds nach der Bewegung samt den gemerkten Klicks, ohne Text (<see cref="TextAfterClick"/>).</summary>
    public InputState Release(InputState input)
    {
        _held.MouseX = input.MouseX;
        _held.MouseY = input.MouseY;
        _held.LeftDown = input.LeftDown;
        _held.RightDown = input.RightDown;
        _held.Wheel = input.Wheel;
        return _held;
    }
}

/// <summary>Bildschirm, dessen Werte rollen (<see cref="ValueRoll"/>): Solange einer rollt, bleibt die Eingabe liegen.</summary>
public abstract class RollingScreen(ScreenHost host) : Screen(host)
{
    /// <summary>Laufende Bewegung oder null; <see cref="Handle"/> startet sie.</summary>
    protected ValueRoll? Roll { get; set; }

    /// <summary>Läuft eine Bewegung oder die Pause nach einem Schritt?</summary>
    public bool IsRolling => Roll is not null;

    public sealed override void Update(InputState input, GameActions actions)
    {
        if (Roll is not { } roll)
        {
            Handle(input, actions);
            return;
        }
        if (roll.Advance(input))
            return;
        Roll = null;
        input = roll.Release(input);
        if (!input.LeftClick || !input.RightClick && input.Keys.Count == 0)
        {
            Handle(input, actions);
            return;
        }
        // [ORIGINAL] 0x0FECF liefert je Abfrage ein Ereignis, die linke Taste zuerst; [REMAKE] Tasten danach wie die rechte.
        var rest = new InputState { MouseX = input.MouseX, MouseY = input.MouseY, RightClick = input.RightClick, RightDown = input.RightDown };
        rest.Keys.AddRange(input.Keys);
        input.RightClick = false;
        input.Keys.Clear();
        var shown = Host.Current; // im Live-Spiel der Rahmen um diesen Bildschirm
        Handle(input, actions);
        if (Roll is { } next)
            next.Remember(rest);
        else if (Host.Current == shown)
            Handle(rest, actions);
    }

    /// <summary>Eingabe eines Bilds ohne laufende Bewegung.</summary>
    protected abstract void Handle(InputState input, GameActions actions);
}
