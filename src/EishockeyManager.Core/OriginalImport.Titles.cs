using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class GameState
{
    /// <summary>
    /// Titelträger DGROUP 0x387 (DEB-Pokal), 0xD0E6 (Meister) und 0x388 (Europapokal) aus dem HOK (Vereinsindizes des Remakes); gilt
    /// nur in der Saison <see cref="_importedTitleHoldersSeason"/> und nur, solange <see cref="History"/> leer ist.
    /// </summary>
    private Dictionary<Title, int> _importedTitleHolders = [];

    private int _importedTitleHoldersSeason;

    /// <summary>
    /// Titelträger der Vorsaison für <paramref name="title"/>: der letzte Saisonabschluss in <see cref="History"/>, ohne ihn der Wert
    /// des importierten HOK in dessen Saison, sonst <paramref name="initial"/> (Wert des Originals beim Spielstart).
    /// [ORIGINAL] Vor dem jeweiligen Endspiel hält das Original in 0x387/0xD0E6/0x388 den Titelträger der Vorsaison (0x34ED6,
    /// 0x31CBF, 0x314D6 schreiben erst nach dem Endspiel). Der Import führt keine Vorsaison (<c>History</c> N) und übernimmt die
    /// drei Bytes deshalb: FILE46 (zweite Saison, vor dem ersten Spieltag) 0x387 = 2, 0xD0E6 = 2, 0x388 = 0x65; FILE11 (Modus „nur
    /// Weltkugel“, erste Saison) 0x387 = 0x0B statt des Spielstartwerts EV LANDSHUT (Herkunft ungedeutet).
    /// </summary>
    internal int PreviousTitleHolder(Title title, int initial)
    {
        // [ORIGINAL] Ohne Vereinssaison schreibt niemand die drei Bytes, nur der Satztausch führt sie mit (TAG06 → TAG07: 0x387 0B → 06,
        // 0xD0E6 06 → 0A, jeweils derselbe Verein).
        if (WorldOnly)
            return _importedTitleHolders.GetValueOrDefault(title, initial);
        if (History.Count > 0)
            return History[^1].Titles.GetValueOrDefault(title, initial);
        return Season == _importedTitleHoldersSeason && _importedTitleHolders.TryGetValue(title, out var club) ? club : initial;
    }

    /// <summary>Übernimmt die drei Titelbytes (Vereinssatz des Originals; Abbildung <paramref name="clubOf"/>).</summary>
    private void ApplyTitleHolders(OriginalSaveGame save, int[] clubOf)
    {
        _importedTitleHolders = [];
        _importedTitleHoldersSeason = Season;
        foreach (var (block, title) in new[] { ("0387", Title.CupWinner), ("D0E6", Title.GermanChampion), ("0388", Title.EuropeanCupWinner) })
            if (save.Block(block)[0] is var slot && slot < clubOf.Length)
                _importedTitleHolders[title] = clubOf[slot];
    }
}
