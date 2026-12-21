namespace EishockeyManager.Core;

public sealed partial class NationalCoach
{
    /// <summary>[ORIGINAL] Mindestzahl Kaderspieler, ab der „Tag weiter“ den Tag beginnt (Datei 0x454D6: <c>cmp al,0xA</c>).</summary>
    public const int MinSquad = 10;
}

/// <summary>
/// WM-Kader des Bundestrainers im Tageslauf: Abweisung von „Tag weiter“ und erneute Ernennung beim Laden im Modus „nur Weltkugel“.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Weist das Hauptmenü „Tag weiter“ gerade ab, weil im WM-Kader zu wenige Spieler stehen? [ORIGINAL] Datei 0x454C2–0x454F2: Ist
    /// der Bundestrainer am Zug (DGROUP 0xA70E = 5) und zählt 0x4BE17(5, 0) (Plätze des Satzes 5 mit +0x0F ≠ 0) weniger als 10,
    /// springt die Menüschleife an den Anfang zurück (0x4535B): kein Tag, kein Zufall, kein Schreibzugriff. Den Kader leert der
    /// Saisonwechsel (<see cref="StartNationalSeason"/>; im Original Satz 5 nach dem Saisonwechsel 0 Plätze, davor 29).
    /// Die Prüfung gehört zum Menü und steht deshalb in der Session (<see cref="GameSession.RequestDay"/>), nicht in
    /// <see cref="Continue"/>.
    /// </summary>
    public bool WorldCupSquadTooSmall =>
        NationalCoachMenu && NationalCoach is { } coach && coach.Squad.Count < NationalCoach.MinSquad;

    /// <summary>
    /// Laden im Modus „nur Weltkugel“: Der Bundestrainer wird erneut ernannt und bekommt den Etat noch einmal. In den anderen
    /// Spielarten und ohne Bundestrainer ohne Wirkung.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Der Lader ruft die Tagesfunktion (Datei 0x43B09 → 0x54C9F, Argument „geladen“), die im Modus 1 immer über
    /// 0x54CEE läuft: Am WM-Tag zählt sie nicht weiter (Datei 0x54D05–0x54D0E), setzt die Ernennung (0x54D19, DGROUP 0xD0BA = 1) und
    /// geht nach 0x553FF. Dort sichert Datei 0x5541F den Schalter „WM-Spiele“ (0x22C := 0x229, also den schon eingeschalteten Wert:
    /// nach der WM bleibt er an), 0x55457 markiert Deutschland zum Zusehen, 0x5545F schaltet „WM-Spiele“ ein und 0x554A6 bucht den
    /// Etat DGROUP 0x29C auf Satz 5. Der WM-Kader bleibt. Gemessen an <c>verlauf/file80-weltkugel</c>: je Laden + 1.500.000
    /// Drittel-DM (TAG00–TAG10), „Tag weiter“ selbst bucht nichts.
    /// <para>
    /// [APPROX] Der Etat 0x29C steht nicht im HOK: Ein Import bucht den Wert des Programmstarts (<see cref="NationalCoach.FirstBudget"/>),
    /// auch wenn im Original im selben Programmlauf schon eine WM den Etat geändert hat. Der Remake-Spielstand führt den Etat mit und
    /// bucht ihn.
    /// </para>
    /// </remarks>
    public void ReappointNationalCoachAfterLoad()
    {
        if (!WorldOnly || NationalCoach is not { } coach || !NationalCoachPlaysOn(CurrentDay))
            return;
        ImportWorldCupOptionBackup(null); // 0x5541F sichert ohne Bedingung neu
        ShowWorldCupForNationalCoach();
        if (coach.Nation < Clubs.Count)
            SetWatchMode(Clubs[coach.Nation], evict: true, WatchLive);
        BookNational(NationalBookingKind.Budget, NationalBudget);
    }
}
