using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens;

/// <summary>
/// Ein Regler der Spielvorbereitung rollt vom alten zum neuen Wert: Die Streifen in kb\1 stehen untereinander wie auf einer Walze, das Feld
/// zeigt einen Ausschnitt, der je Bild eine Zeile weiterwandert.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] em.exe Datei 0x0AF8D mit Richtung ±1 (Aufruf 0x28987): <see cref="StripHeight"/> + 1 Kopien 113 × 10 nach (195 |
///   81 + 28 · Regler), Quellzeile 10 · (Streifen − Richtung) + Richtung · n für n = 0 … 10, vor jeder ein Strahlrücklauf (0x10AA5). Die
///   Bildwiederholrate ist 60 Hz (320 × 240, Takt 0xE3 an Port 0x3C2, Datei 0x10282), eine Kopie dauert also ein Bild des Remakes.</item>
/// <item>[ORIGINAL] Nur ein geänderter Wert rollt: Am Anschlag und bei gesperrter Start-Liga springt 0x2891C–0x28948 an der Bewegung vorbei;
///   die Erstzeichnung (0x28571) ruft mit Richtung 0 auf, die Spielmodus-Knöpfe (0x28754–0x287D7) werden ohne Bewegung gesetzt.</item>
/// <item>[ORIGINAL] Die Bewegung fragt keine Eingabe ab. Ein Klick währenddessen bleibt als Merker stehen (0x0FECF, je Taste einer) und
///   wirkt danach an der Stelle, an der die Maus dann steht (0x285D3–0x285E6).</item>
/// </list>
/// </remarks>
public sealed class SetupRoll(SetupSlider slider, int fromStrip, int direction)
{
    public const int StripHeight = 10;

    /// <summary>Breite der Kopie (<c>mov ax,0x71</c>, Datei 0x2897D).</summary>
    public const int StripWidth = 113;

    /// <summary>Bilder nach dem Klick, bis das Feld den neuen Wert zeigt.</summary>
    public const int Frames = StripHeight;

    private readonly InputState _held = new();

    public SetupSlider Slider { get; } = slider;

    /// <summary>
    /// [REMAKE] Text, der nach dem gemerkten Linksklick getippt wurde. Er gehört in das Bild nach <see cref="Release"/>, weil erst der Klick
    /// die Namenseingabe öffnet; Text vor dem Klick hat wie ohne Bewegung keine Wirkung.
    /// </summary>
    public string TextAfterClick { get; private set; } = "";

    /// <summary>Zeilen, die das Feld schon gerollt ist (0 … 10).</summary>
    public int Step { get; private set; }

    /// <summary>Oberste gezeigte Zeile in kb\1.</summary>
    public int SourceY => fromStrip * StripHeight + direction * Step;

    /// <summary>Ein Bild weiter; merkt die Eingabe. Liefert false, wenn die Bewegung schon zu Ende war.</summary>
    public bool Advance(InputState input)
    {
        Remember(input);
        if (Step == Frames)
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
