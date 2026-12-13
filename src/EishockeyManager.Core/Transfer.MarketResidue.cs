using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Reste im Markt-Satz 4 hinter dem letzten Angebot: Kaderplätze DGROUP 0x7623 + k · 0x34 mit +0x0F = 0, k = Listenlänge … 10.
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x425B6 (Stub 0x108:0x48; Argumente Platz k, Schalter, letzter Platz) gibt einen Kaderplatz frei: Ist k nicht der
/// letzte Platz, verschiebt es die Plätze k + 1 … letzter nach k … letzter − 1 (memmove 0x0B830, Länge (letzter − k) · 0x34, Datei
/// 0x4263C–0x42696); danach setzt es nur +0x0F des letzten Platzes auf 0 (Datei 0x426B2). Alle übrigen Bytes des letzten Platzes
/// bleiben stehen. Für den Markt ist der letzte Platz immer 10 (Kauf Datei 0x474A7, Rücknahme Datei 0x4794A, Gebot angenommen
/// über den Kaufzweig, Listenwechsel 0x494EF Datei 0x49516, neuer Manager Datei 0x29B12). Belege: FILE41 Platz 10 = Platz 9 mit
/// +0x0F = 0; FILE43/FILE43A Plätze 8–10, FILE44A/FILE46 Plätze 7–10 dieselbe Kopie (jede weitere Freigabe zieht den Rest einen
/// Platz nach vorn). Ein neues Angebot belegt den ersten freien Platz ganz und verdeckt den Rest.
/// </remarks>
public sealed partial class TransferMarket
{
    /// <summary>Letzter Platz des Markt-Satzes, den 0x425B6 verschiebt (Argument 10).</summary>
    internal const int LastMarketSlot = MaxListings - 1;

    /// <summary>Bytes der Markt-Plätze 0 … 10, gültig ab der Listenlänge (darunter verdeckt durch die Angebote).</summary>
    private readonly byte[,] _marketResidue = new byte[MaxListings, OriginalSaveGame.SquadSlotLength];

    /// <summary>Rest auf Markt-Platz <paramref name="slot"/> (Export, nur hinter der Liste).</summary>
    internal void CopyMarketResidue(int slot, Span<byte> target)
    {
        for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
            target[i] = _marketResidue[slot, i];
    }

    /// <summary>Import: Platz <paramref name="slot"/> ohne Spieler (+0x0F = 0) übernimmt seine Bytes.</summary>
    internal void SetMarketResidue(int slot, ReadOnlySpan<byte> bytes)
    {
        for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
            _marketResidue[slot, i] = bytes[i];
    }

    /// <summary>
    /// Bild des letzten Markt-Platzes vor einer Freigabe, solange er belegt ist (sonst <c>null</c>). Aufrufer, die den Spieler vor
    /// der Freigabe verändern (Kauf), holen es vorher.
    /// </summary>
    internal byte[]? LastMarketSlotImage(GameState? game) =>
        _listings.Count > LastMarketSlot && game is not null ? game.MarketSlotImage(_listings[LastMarketSlot]) : null;

    /// <summary>
    /// [ORIGINAL] 0x425B6(k, ·, 10) für den Markt, vor dem Entfernen eines Angebots aufgerufen (siehe Klasse): Ist Platz 10 belegt,
    /// bleibt sein Bild mit +0x0F = 0 stehen; sonst rücken die Reste hinter der Liste einen Platz nach vorn, Platz 10 bleibt.
    /// [APPROX] Ohne Spielzustand (Rücknahme ohne <see cref="GameState"/>) bleibt Platz 10 leer.
    /// </summary>
    private void ShiftMarketResidue(GameState? game, byte[]? lastImage = null)
    {
        var count = _listings.Count;
        if (count > LastMarketSlot)
        {
            var image = lastImage ?? LastMarketSlotImage(game) ?? new byte[OriginalSaveGame.SquadSlotLength];
            image[0x0F] = 0;
            SetMarketResidue(LastMarketSlot, image);
            return;
        }
        for (var j = Math.Max(count - 1, 0); j < LastMarketSlot; j++)
            for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
                _marketResidue[j, i] = _marketResidue[j + 1, i];
    }
}
