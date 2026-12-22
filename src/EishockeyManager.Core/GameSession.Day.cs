namespace EishockeyManager.Core;

/// <summary>Antwort der Session auf „Tag weiter“ (<see cref="GameSession.RequestDay"/>).</summary>
public enum DayRequest
{
    /// <summary>Der Tag bzw. die Abgabe an den nächsten Manager darf beginnen.</summary>
    Accepted,

    /// <summary>Abgewiesen: Der Bundestrainer hat weniger als <see cref="NationalCoach.MinSquad"/> Spieler im WM-Kader.</summary>
    WorldCupSquadTooSmall,
}

public sealed partial class GameSession
{
    /// <summary>
    /// Ereignis „Klick auf ‚Tag weiter‘ im Hauptmenü“: Prüft wie das Original vor dem Verlassen des Menüs, ob der Tag beginnen darf
    /// (<see cref="NationalModule.WorldCupSquadTooSmall"/>). Ändert nichts am Spielstand und zieht keinen Zufall; die Oberfläche zeigt bei
    /// einer Abweisung die Kurzmeldung. <see cref="Continue"/>, <see cref="ContinueLive"/> und <see cref="StartLive"/> beginnen einen
    /// abgewiesenen Tag nicht.
    /// </summary>
    public DayRequest RequestDay() => Game.National.WorldCupSquadTooSmall ? DayRequest.WorldCupSquadTooSmall : DayRequest.Accepted;

    private void EnsureDayAccepted()
    {
        if (RequestDay() is not DayRequest.Accepted and var request)
            throw new InvalidOperationException($"„Tag weiter“ abgewiesen ({request}).");
    }
}
