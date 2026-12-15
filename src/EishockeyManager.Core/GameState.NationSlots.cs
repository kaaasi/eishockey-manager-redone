using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Satzfolge der Länder (Vereinssätze 52–63) ohne Weltmeisterschaft.
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Ländersätze stehen in der Folge, in der der Spielstart sie gemischt hat (0x3672D/0x36169); mit WM folgt der
/// Export der Ordnung der WM (<see cref="WorldCup.Order"/>). Ohne WM (Modus „nur Verein“) ändert im Spiel nichts die Folge: Im
/// Verlauf FILE52 Tag 1–8 schreibt nur Laden und Sichern 06AC und 026C (<c>docs/analyse/dosbox-debug.md</c> §4). Der Import hält die
/// Folge des Stands fest (FILE10: Land 0x3D, FILE29–FILE31: 0x3A), der Export schreibt sie zurück. [APPROX] Remake-eigene Stände
/// ohne WM schreiben die Indexfolge (Mischung beim Spielstart nicht nachgebaut).
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Verein je Ländersatz 52–63 aus dem importierten Stand; null = Indexfolge.</summary>
    private int[]? _nationSlotOrder;

    /// <summary>Folge der Länder für die Ländersätze, ohne WM die des importierten Stands.</summary>
    internal IReadOnlyList<int>? NationSlotOrder => _nationSlotOrder;

    /// <summary>Import: Verein je Ländersatz (<paramref name="clubOf"/> der Sätze 52–63), nur ohne WM.</summary>
    private void KeepNationSlotOrder(OriginalSaveGame save, int[] clubOf)
    {
        _nationSlotOrder = null;
        if (OriginalImport.Mode(save) != GameMode.ClubOnly)
            return;
        var order = Enumerable.Range(NationalTeams.First, WorldCup.Teams).Select(slot => clubOf[slot]).ToArray();
        _nationSlotOrder = order.Order().SequenceEqual(Enumerable.Range(NationalTeams.First, WorldCup.Teams)) ? order : null;
    }
}
