namespace EishockeyManager.Core;

/// <summary>Art einer Nachricht im Posteingang („Neuer“).</summary>
public enum MessageKind
{
    /// <summary>Reine Meldung.</summary>
    Info,

    /// <summary>
    /// „Möchten Sie den Vertrag mit … verlängern ?“ – Ja/Nein. Nur noch in Spielständen vor Schema 7: kommt die
    /// Frage im Werbebildschirm (<see cref="FinanceModule.OpenRenewal"/>), der Posteingang meldet nur den Verhandlungstisch.
    /// </summary>
    SponsorRenewal,

    /// <summary>Kreditangebot eines anderen Managers – Annehmen/Ablehnen, verfällt nach einer Woche.</summary>
    LoanRequest,
}
