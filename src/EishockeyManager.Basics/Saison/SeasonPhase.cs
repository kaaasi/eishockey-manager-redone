namespace EishockeyManager.Core;

/// <summary>Abschnitt der laufenden Saison.</summary>
public enum SeasonPhase
{
    /// <summary>Hauptrunde, Play-Offs, Pokale.</summary>
    Running,

    /// <summary>Vereinssaison beendet (ab 14. April): Infoleiste zeigt „Saisonende“, nur noch WM-Termine.</summary>
    ClubSeasonOver,

    /// <summary>Saisonende erreicht (29. April): Bildschirm „Saisonende“, danach <c>SeasonModule.StartNextSeason</c>.</summary>
    SeasonOver,

    /// <summary>Gewählte Spieldauer abgelaufen oder alle Manager entlassen.</summary>
    GameOver,

    /// <summary>
    /// Saisonwechsel, Verhandlungen der ausgelaufenen Verträge (<c>SeasonModule.StartNextSeasonWithRenewals</c>); neue Namen im
    /// Pool, Sommerpause und Wettbewerbe folgen erst danach (<c>SeasonModule.CompleteSeasonStart</c>).
    /// </summary>
    Renewals,
}
