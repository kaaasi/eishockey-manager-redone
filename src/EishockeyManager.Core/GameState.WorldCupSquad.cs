namespace EishockeyManager.Core;

public sealed partial class NationalCoach
{
    /// <summary>[ORIGINAL] Mindestzahl Kaderspieler, ab der „Tag weiter“ den Tag beginnt (Datei 0x454D6: <c>cmp al,0xA</c>).</summary>
    public const int MinSquad = 10;
}

/// <summary>
/// WM-Kader des Bundestrainers im Tageslauf: Abweisung von „Tag weiter“ und erneute Ernennung beim Laden im Modus „nur Weltkugel“.
/// </summary>
public sealed partial class NationalModule
{
    /// <summary>
    /// Weist das Hauptmenü „Tag weiter“ gerade ab, weil im WM-Kader zu wenige Spieler stehen? [ORIGINAL] Datei 0x454C2–0x454F2: Ist
    /// der Bundestrainer am Zug (DGROUP 0xA70E = 5) und zählt 0x4BE17(5, 0) (Plätze des Satzes 5 mit +0x0F ≠ 0) weniger als 10,
    /// springt die Menüschleife an den Anfang zurück (0x4535B): kein Tag, kein Zufall, kein Schreibzugriff. Den Kader leert der
    /// Saisonwechsel (<see cref="StartNationalSeason"/>; im Original Satz 5 nach dem Saisonwechsel 0 Plätze, davor 29).
    /// Die Prüfung gehört zum Menü und steht deshalb in der Session (<see cref="GameSession.RequestDay"/>), nicht in
    /// <see cref="SeasonModule.Continue"/>.
    /// </summary>
    public bool WorldCupSquadTooSmall =>
        NationalCoachMenu && NationalCoach is { } coach && coach.Squad.Count < NationalCoach.MinSquad;

    /// <summary>
    /// Laden im Modus „nur Weltkugel“: Der Bundestrainer wird erneut ernannt; das sichert den Schalter „WM-Spiele“ neu, schaltet ihn ein
    /// und markiert Deutschland zum Zusehen. Einen Etat gibt es dafür nicht. In den anderen Spielarten und ohne Bundestrainer ohne
    /// Wirkung.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Der Lader ruft die Tagesfunktion (Datei 0x43B09 → 0x54C9F, Argument „geladen“), die im Modus 1 immer über
    /// 0x54CEE läuft: Am WM-Tag zählt sie nicht weiter (Datei 0x54D05–0x54D0E), setzt die Ernennung (0x54D19, DGROUP 0xD0BA = 1) und
    /// geht nach 0x553FF. Dort sichert Datei 0x5541F den Schalter „WM-Spiele“ (0x22C := 0x229, also den schon eingeschalteten Wert:
    /// nach der WM bleibt er an), 0x55457 markiert Deutschland zum Zusehen und 0x5545F schaltet „WM-Spiele“ ein. Der WM-Kader bleibt.
    /// <para>
    /// [ABWEICHUNG] Das Original bucht dabei auch den Etat DGROUP 0x29C noch einmal auf Satz 5 (Datei 0x554A6; gemessen an
    /// <c>verlauf/file80-weltkugel</c>: je Laden + 1.500.000 Drittel-DM), Sichern und Laden vermehrt also das Nationalkonto beliebig.
    /// Das ist ein Fehler des Originals. Das Remake bucht den Etat genau einmal je Ernennung
    /// (<see cref="AppointNationalCoach"/>), beim Laden nie.
    /// </para>
    /// </remarks>
    public void ReappointNationalCoachAfterLoad()
    {
        if (!WorldOnly || NationalCoach is not { } coach || !NationalCoachPlaysOn(_game.Seasons.CurrentDay))
            return;
        _game.ImportWorldCupOptionBackup(null); // 0x5541F sichert ohne Bedingung neu
        _game.ShowWorldCupForNationalCoach();
        if (coach.Nation < _game.Clubs.Count)
            _game.SetWatchMode(_game.Clubs[coach.Nation], evict: true, GameState.WatchLive);
    }
}
