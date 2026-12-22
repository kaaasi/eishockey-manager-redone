using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Eigene Spieler auf der Transferliste außerhalb des Kaders (A380): Gehalt und Rückkehr am Saisonende.
/// </summary>
public sealed partial class TransferMarket
{
    /// <summary>
    /// Eigene Markt-Plätze des Vereins, deren Spieler nicht (mehr) im Kader steht (<see cref="Offer"/>); Altstände vor A380 mit
    /// dem Spieler noch im Kader zählen nicht doppelt.
    /// </summary>
    public IEnumerable<TransferListing> OwnListingsOutsideSquad(Club club) =>
        _listings.Where(l => l.Seller is not null && l.From == club && !l.IsFreeAgent && !l.FromPool
                             && !club.Players.Contains(l.Player));

    /// <summary>
    /// Spieler aller eigenen Markt-Plätze außerhalb des Kaders (A380). Sie stehen in keinem Kader und gehören trotzdem zum
    /// Spielstand (<see cref="SquadModule.AllPlayers"/>).
    /// </summary>
    internal IEnumerable<Player> ListedOutsideSquads(GameState game) =>
        game.Clubs.SelectMany(OwnListingsOutsideSquad).Select(l => l.Player);

    /// <summary>
    /// Markt-Teil des Tageslaufs 0x07169 für einen Manager, ohne Listenwechsel (4-05). Aufrufer seit der Hauptweg
    /// am Takttag je Manager und Schritt (c) der WM-Schleife für Manager 0 (<c>GameState.DailyRun.cs</c>). [ORIGINAL] Datei 0x0718F–0x07197: Die Schleife über alle Markt-Plätze (Satz 4,
    /// DGROUP 0x7623) mit dem Verfall der Gebote (Datei 0x07215–0x0726A) läuft nur für Manager 0 (DGROUP 0xA70E = 0); die zweite
    /// Schleife (ab Datei 0x0727C) würfelt Angebote nur für die Markt-Plätze mit Pool +0x1A = Manager (Datei 0x072A0–0x072DD).
    /// Den Listenwechsel 0x494EF rufen nur Datei 0x437D5 und 0x54C9F (Hauptweg 0x54E7C), nicht 0x07169; im Original bleibt die
    /// Liste in der WM gleich (FILE19 → FILE20).
    /// </summary>
    public void CatchUpManagerDay(GameState game, Manager manager)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        UpdatedDay = game.PlayedMatchDays;
        // Gebotsverfall je Markt-Platz schon in der ersten Schleife von 0x07169 (GameState.DailyRunMarket T03/A829).
        AdvanceBids(game, game.OriginalRandom, manager);
    }

    /// <summary>
    /// Saisonwechsel: Nicht verkaufte eigene Spieler kehren in den Kader zurück, nach Spielerart einsortiert, nicht eingesetzt
    /// (A091/A380, re-runde-14). [ORIGINAL] Saisonschleife 0x26F20 über alle Sätze (auch Satz 4 = Markt): Pool +0x1A (Besitzer)
    /// &lt; 4 und ≠ Satz → Kaderplatz anlegen (0x108:0x5C, Datei 0x42CB1), Platz kopieren (Datei 0x275D2), +0x0C = 0 und
    /// +0x18 &amp;= 0x7F (Datei 0x2764B, 0x27665), Markt-Platz frei (0x108:0x48, Datei 0x27628); Beleg FILE44 → FILE46
    /// (HOHENADL, Platz 11 vor dem ersten Stürmer). Das Remake gibt die Spieler im Saisonhaken der Manager vor dem Übertrag der
    /// Spiele und dem Löschen der Saisonzähler zurück (wie das Original: Löschen erst ab Datei 0x27A0C); sie
    /// laufen dann wie alle Kaderspieler durch den Kaderwechsel (Altern, Laufzeit − 1, Verhandlung bei Laufzeit 0).
    /// A706: [ORIGINAL] Die Rückkehr prüft den Besitz nicht: 0x42CB1 überspringt die Zählung 0x3CCEB, wenn Pool +0x1D der
    /// Managerverein ist (Datei 0x42CF7–0x42D1C), und die Rückgabe von 0x27578 wird nicht geprüft. Die Platzsuche läuft über
    /// die ersten 29 Plätze (Grenze 0x1D, Datei 0x42D55–0x42DA1); ab dem gefundenen Platz rücken die Plätze bis Index 29, dem 30.
    /// Platz des Satzes (0x618 / 0x34), nach (Datei 0x42DCD–0x42E22). Bei 29 Spielern steht der letzte danach auf dem 30. Platz;
    /// DOSBox-Beleg A706B → A706BN (BURKHARD auf Platz 14, SOLBACH auf dem 30. Platz, Aufstellung mit 30 Zeilen).
    /// [APPROX] Ist auch der 30. Platz belegt, überschreibt das Original ihn; sein Spieler bleibt im Pool dem Manager zugeordnet,
    /// ohne Kaderplatz. Das Remake macht ihn vertragslos wie bei der Leihrückkehr ohne freie Nummer (nicht im Original geprüft).
    /// </summary>
    internal void ReturnListedPlayers(GameState game)
    {
        foreach (var club in game.Clubs)
            foreach (var listing in OwnListingsOutsideSquad(club).ToList())
            {
                Unlist(listing, game);
                var p = listing.Player;
                game.Finances.RemoveMessagesOf(p); // [ORIGINAL] offene Meldung (Pool +0x1E) weg, Datei 0x274B9–0x274D6 → 0x4B270
                p.UnsolicitedOffer = null; // +0x09 &= 0x3F (Datei 0x274EB)
                var at = club.Players.FindIndex(q => q.Role > p.Role);
                club.Players.Insert(at is >= 0 and < MaxSquad ? at : Math.Min(club.Players.Count, MaxSquad), p);
                if (club.Players.Count > SquadSlots)
                {
                    var lost = club.Players[SquadSlots];
                    lost.ContractYears = 0;
                    lost.MonthlySalary = 0;
                    lost.Insured = false;
                    lost.InsuranceLocked = false;
                    club.RemovePlayer(lost);
                    Release(club, lost);
                }
                club.RenumberPlayers();
            }
    }

    /// <summary>Plätze eines Kadersatzes im Spielstand (0x618 / 0x34 = 30); belegt werden regulär nur <see cref="MaxSquad"/>.</summary>
    public const int SquadSlots = OriginalSaveGame.SquadSlotsPerManager;
}

public static partial class FinanceRules
{
    /// <summary>
    /// Monatliche Gehälter eines Managervereins samt eigener Spieler auf der Transferliste. [ORIGINAL] em.exe 0x3E8DC–0x3E99F:
    /// Summe +0x28 (Gehalt) und +0x30 über die Kaderplätze des Managers und über die Markt-Plätze (Satz 4) mit Pool +0x1A =
    /// Manager – der Spieler auf der Liste kostet weiter sein Gehalt (A380).
    /// </summary>
    public static long MonthlyWages(GameState game, Club club) => ToMarks(MonthlyWagesThirds(game, club));

    /// <summary>Wie <see cref="MonthlyWages(GameState, Club)"/> in Drittel-DM.</summary>
    public static long MonthlyWagesThirds(GameState game, Club club) =>
        MonthlyWagesThirds(club) + game.Transfers.TransferMarket.OwnListingsOutsideSquad(club).Sum(l => (long)l.Player.MonthlySalaryThirds);

    /// <summary>Monatliche Versicherungsprämien wie <see cref="MonthlyWages(GameState, Club)"/> (Kaderplätze und eigene Markt-Plätze).</summary>
    public static long MonthlyInsurance(GameState game, Club club) => ToMarks(MonthlyInsuranceThirds(game, club));

    /// <summary>Wie <see cref="MonthlyInsurance(GameState, Club)"/> in Drittel-DM.</summary>
    public static long MonthlyInsuranceThirds(GameState game, Club club) =>
        MonthlyInsuranceThirds(club) + game.Transfers.TransferMarket.OwnListingsOutsideSquad(club).Sum(l => (long)l.Player.InsurancePremiumThirds);
}
