using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens;

/// <summary>Ein Regler der Spielvorbereitung rollt vom alten zum neuen Wert (<see cref="ValueRoll"/>); die Streifen stehen in kb\1.</summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] em.exe Datei 0x0AF8D, Aufruf 0x28987: elf Kopien 113 × 10 nach (195 | 81 + 28 · Regler). Die Option „Scrolling“
///   (<see cref="Manager.Scrolling"/>) wird hier nicht abgefragt (0x2894A).</item>
/// <item>[ORIGINAL] Nur ein geänderter Wert rollt: Am Anschlag und bei gesperrter Start-Liga springt 0x2891C–0x28948 an der Bewegung vorbei;
///   die Erstzeichnung (0x28571) ruft mit Richtung 0 auf, die Spielmodus-Knöpfe (0x28754–0x287D7) werden ohne Bewegung gesetzt.</item>
/// <item>[ORIGINAL] Klicks währenddessen wirken danach (0x285D3–0x285E6).</item>
/// </list>
/// </remarks>
public sealed class SetupRoll(SetupSlider slider, int fromStrip, int direction) : ValueRoll(fromStrip, direction, StripHeight)
{
    public const int StripHeight = 10;

    /// <summary>Breite der Kopie (<c>mov ax,0x71</c>, Datei 0x2897D).</summary>
    public const int StripWidth = 113;

    /// <summary>Bilder nach dem Loslassen des Pfeils, bis das Feld den neuen Wert zeigt.</summary>
    public const int Frames = StripHeight;

    public SetupSlider Slider { get; } = slider;
}
