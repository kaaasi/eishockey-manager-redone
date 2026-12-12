namespace EishockeyManager.Core;

/// <summary>Freundschaftsspiele früherer Ämter in den Feldern DGROUP 0xD0DB/0xD0D3/0xD0CB/0xD0C3 (je 8 Byte).</summary>
/// <remarks>
/// [ORIGINAL] Die Anmeldung der WM 0x30E7B(0) setzt nur die Zahl DGROUP 0xD0C1 auf 0 (Datei 0x30EBE); Heim, Gast und Tore je Spiel
/// (geschrieben Datei 0x3C248–0x3C288) löscht niemand. Nach dem Saisonwechsel stehen die Spiele des letzten Amts darum weiter im
/// Spielstand, bis ein neues Spiel den Platz überschreibt (FILE21: Platz 0 Deutschland – Schweden 2:1 aus FILE19, Zahl 0). Das
/// Remake beginnt jedes Amt mit einer leeren Liste (<see cref="NationalCoach.Friendlies"/>); hier stehen nur die Reste je Platz.
/// </remarks>
public sealed partial class GameState
{
    private readonly FriendlyMatch?[] _friendlyResidue = new FriendlyMatch?[NationalCoach.MaxFriendlies];

    /// <summary>Freundschaftsspiel auf Platz <paramref name="index"/> der Felder ohne laufendes Amt (null = Platz nie belegt).</summary>
    internal FriendlyMatch? FriendlyResidue(int index) => _friendlyResidue[index];

    internal void SetFriendlyResidue(int index, FriendlyMatch? match) => _friendlyResidue[index] = match;

    /// <summary>[ORIGINAL] Amtsende: die Spiele des Bundestrainers bleiben auf ihren Plätzen stehen (siehe Klasse).</summary>
    internal void KeepFriendlyResidue(NationalCoach coach)
    {
        for (var i = 0; i < coach.Friendlies.Count && i < _friendlyResidue.Length; i++)
            _friendlyResidue[i] = coach.Friendlies[i];
    }
}
