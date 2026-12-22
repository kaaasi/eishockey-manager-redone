namespace EishockeyManager.Core;

/// <summary>Kennzeichen des Saisonendes je Manager (Managersatz +0xF3, DGROUP 0x974E) aus dem importierten Stand.</summary>
/// <remarks>
/// [ORIGINAL] Der Tageslauf 0x54C9F setzt das Byte am Tag nach dem 14. April auf 0 (Datei 0x553C8) und danach Bits je Ereignis der
/// Saisonwende: 0x40 (Datei 0x553ED, nach 0x34769, nicht im Modus „nur Fahne“), 0x08/0x10/0x20 (Datei 0x55C09, 0x55D12, 0x55DAD),
/// 0x04 (Datei 0x55F87: Liga-Stufe +0xEB &lt; 2, keine Bits 0x28); der Bildschirm „Saisonende“ 0x26F20 liest es (Datei 0x26FBE).
/// Bits 0x01/0x02 schreibt keine dieser Stellen (FILE14, FILE93: 03). Stände der Folgesaison tragen das Byte der letzten Saisonwende
/// (FILE17, FILE23: 04). [APPROX] Das Remake setzt die Bits nicht selbst; der Import hält das Byte fest, der Export schreibt es, bis
/// das Original es zurücksetzt (Tag nach dem 14. April der Saison des Imports bzw. der folgenden).
/// </remarks>
public sealed partial class SeasonModule
{
    /// <summary>Byte +0xF3 je Manager (Index in <see cref="GameState.Managers"/>) aus dem importierten Stand.</summary>
    private readonly Dictionary<int, int> _seasonEndFlagsResidue = [];

    /// <summary>Saison, in der <see cref="_seasonEndFlagsResidue"/> zuletzt gilt (bis zum Tag nach dem 14. April).</summary>
    private int _seasonEndFlagsSeason;

    /// <summary>Import: Byte +0xF3 des Managers <paramref name="m"/> festhalten.</summary>
    internal void KeepSeasonEndFlags(int m, int flags)
    {
        _seasonEndFlagsResidue[m] = flags;
        _seasonEndFlagsSeason = _game.Season;
    }

    /// <summary>Export: Byte +0xF3 des Managers <paramref name="m"/> (0 nach dem Zurücksetzen bzw. ohne Import).</summary>
    internal int SeasonEndFlags(int m) =>
        _game.Season == _seasonEndFlagsSeason && CurrentDay <= SeasonCalendar.ClubSeasonEnd + 1 && _seasonEndFlagsResidue.TryGetValue(m, out var flags)
            ? flags
            : 0;
}
