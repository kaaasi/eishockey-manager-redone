namespace EishockeyManager.Core;

/// <summary>Ergebnis des Auftrags an den „Spion“ (Knopf „Talent“ in der Transferliste).</summary>
public enum TalentSearchStart
{
    /// <summary>Bezahlt, der „Spion“ ist unterwegs; das Ergebnis kommt nach einigen Tagen als Nachricht.</summary>
    Started,

    /// <summary>
    /// Es läuft schon eine Suche. [ORIGINAL] Im Original gibt es diesen Fall nicht: Die Transferliste zeichnet den Knopf
    /// „Talent“ nur bei Zähler 0 (Datei 0x46704) und wertet den Klick nur dann aus (Datei 0x468C1).
    /// </summary>
    AlreadyRunning,

    /// <summary>„Sie haben nicht / genug Geld !“ (DGROUP 0x1211, Datei 0x46A3D).</summary>
    NotEnoughMoney,
}
