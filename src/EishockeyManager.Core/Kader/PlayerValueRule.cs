namespace EishockeyManager.Core;

/// <summary>
/// Zählt der Wert eines Torhüters (<see cref="PlayerValue"/>) seine Gegentore mit? [ABWEICHUNG] Nein. Das Original liest für jede Rolle +0x03 als
/// Ligatore (Datei 0x49DA9); beim Torhüter stehen dort die Gegentore (Schreiber Datei 0xA3F7). Preis und Gehalt eines Torhüters steigen dort also, je
/// mehr Tore er kassiert: ein Fehler, denn das Feld bedeutet je Rolle etwas anderes. Hier zählen Gegentore weder als Plus noch als Minus;
/// alles Übrige am Wert bleibt wie im Original, und das Feld selbst behält sie (Export +0x03, Pool +0x1B).
/// <para>
/// [REMAKE] Die Regel hängt fest am Spielzustand. Sie ist ein Modul ohne Felder und steht deshalb nicht im Spielstand; ein geladener
/// Spielstand rechnet immer mit dieser Regel.
/// </para>
/// </summary>
public class PlayerValueRule : GameModule
{
    private protected PlayerValueRule(GameState game) : base(game)
    {
    }

    /// <summary>Regel eines Spiels; <paramref name="originalValue"/> nur für Vergleiche mit dem Original (<see cref="OriginalPlayerValueRule"/>).</summary>
    internal static PlayerValueRule Create(GameState game, bool originalValue) =>
        originalValue ? new OriginalPlayerValueRule(game) : new PlayerValueRule(game);

    /// <summary>Gehen die Gegentore eines Torhüters als Ligatore in seinen Wert ein?</summary>
    internal virtual bool CountsGoalsAgainst => false;
}

/// <summary>
/// [REMAKE] Wert eines Torhüters mit Gegentoren wie im Original, für den Vergleich mit dessen Ständen und Mitschnitten. Nur der interne Import
/// (<see cref="GameState.ImportOriginal"/> mit <c>originalValue</c>) legt sie an; neues Spiel, Laden-Dialog und geladener Spielstand haben immer die Regel des Spiels.
/// </summary>
internal sealed class OriginalPlayerValueRule(GameState game) : PlayerValueRule(game)
{
    internal override bool CountsGoalsAgainst => true;
}
