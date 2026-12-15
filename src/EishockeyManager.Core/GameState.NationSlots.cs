using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Satzfolge der Länder (Vereinssätze 52–63) ohne Weltmeisterschaft und der deutschen Vereine ohne Liga (Sätze 36–47).
/// </summary>
/// <remarks>
/// [ORIGINAL] Die Ländersätze stehen in der Folge, in der der Spielstart sie gemischt hat (0x3672D/0x36169); mit WM folgt der
/// Export der Ordnung der WM (<see cref="WorldCup.Order"/>). Ohne WM (Modus „nur Verein“) ändert im Spiel nichts die Folge: Im
/// Verlauf FILE52 Tag 1–8 schreibt nur Laden und Sichern 06AC und 026C (<c>docs/analyse/dosbox-debug.md</c> §4). Der Import hält die
/// Folge des Stands fest (FILE10: Land 0x3D, FILE29–FILE31: 0x3A), der Export schreibt sie zurück. [APPROX] Remake-eigene Stände
/// ohne WM schreiben die Indexfolge (Mischung beim Spielstart nicht nachgebaut).
/// <para>[ORIGINAL] Die Sätze 36–47 der deutschen Vereine ohne Liga ordnet nur der Saisonwechsel um (Auf- und Abstieg tauschen
/// Sätze); im Spiel bleiben sie stehen. Der Import hält die Folge fest (FILE14: Serien und Rekorde je Satz, FILE21 Pool 153 +0x1D
/// Satz 37), der Export setzt die Vereine ohne Liga in dieser Folge, danach die übrigen nach Index. [APPROX] Die Umordnung des
/// Saisonwechsels selbst ist nicht nachgebaut; Remake-eigene Stände schreiben die Indexfolge.</para>
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Verein je Ländersatz 52–63 aus dem importierten Stand; null = Indexfolge.</summary>
    private int[]? _nationSlotOrder;

    /// <summary>Folge der Länder für die Ländersätze, ohne WM die des importierten Stands.</summary>
    internal IReadOnlyList<int>? NationSlotOrder => _nationSlotOrder;

    /// <summary>Verein je Satz 36–47 (deutsche Vereine ohne Liga) aus dem importierten Stand; null ohne Import.</summary>
    private int[]? _outsideSlotOrder;

    /// <summary>Folge der deutschen Vereine ohne Liga aus dem importierten Stand.</summary>
    internal IReadOnlyList<int>? OutsideSlotOrder => _outsideSlotOrder;

    /// <summary>Import: Verein je Ländersatz (<paramref name="clubOf"/> der Sätze 52–63), nur ohne WM.</summary>
    private void KeepNationSlotOrder(OriginalSaveGame save, int[] clubOf)
    {
        _outsideSlotOrder = [.. Enumerable.Range(3 * ClubsPerLeague, OriginalExport.GermanSlots - 3 * ClubsPerLeague).Select(slot => clubOf[slot])];
        _nationSlotOrder = null;
        if (OriginalImport.Mode(save) != GameMode.ClubOnly)
            return;
        var order = Enumerable.Range(NationalTeams.First, WorldCup.Teams).Select(slot => clubOf[slot]).ToArray();
        _nationSlotOrder = order.Order().SequenceEqual(Enumerable.Range(NationalTeams.First, WorldCup.Teams)) ? order : null;
    }
}
