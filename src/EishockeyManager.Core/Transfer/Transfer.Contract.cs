namespace EishockeyManager.Core;

/// <summary>
/// Vertragsverhandlung nach em.exe Overlay 0x118: Dialog 0x4A1DB (Stubeintrag
/// 0x118:0x75), Annahme 0x49A3B, Sperre Kaderplatz +0x18. Beträge in <b>Drittel-DM</b> wie im Original (Kaderplatz +0x28);
/// 32-Bit-Arithmetik wie LXMUL/LDIV (Werte bleiben hier weit unter dem Überlauf). Fundstellen: <c>docs/transfer.md</c>.
/// </summary>
public static class ContractRules
{
    /// <summary>
    /// Längste Laufzeit. [ORIGINAL] Datei 0x4AB93: mehr als 4 Jahre → „SOOOO lange / verpflichtet / sich kein /
    /// Eishockey-Spieler !“ (DGROUP 0x1471–0x147F), die Verhandlung scheitert.
    /// </summary>
    public const int MaxYears = 4;

    /// <summary>Spieltage einer Liga (DGROUP 0x7B6–0x7B8 = 44, 44, 44).</summary>
    public const int SeasonMatchDays = 44;

    /// <summary>
    /// Restanteil der Saison in Prozent: 100 − 100 · nächster Spieltag / 44. [ORIGINAL] Datei 0x4A851–0x4A8A6 und
    /// 0x49B97–0x49BD8: nächster Spieltag DGROUP 0x7A9 + Liga des Managers (Manager +0xD7), Spieltage 0x7B6 + Liga.
    /// </summary>
    public static int SeasonRemaining(int nextMatchDay, int seasonMatchDays = SeasonMatchDays) =>
        100 - 100 * nextMatchDay / seasonMatchDays;

    /// <summary>
    /// Gehaltsforderung, die der Dialog nach der Eingabe der Laufzeit ins Feld „Gehalt / Monat“ schreibt.
    /// [ORIGINAL] Datei 0x4A81B–0x4A9F2: S = Wert(Gehalt) · F / 100 mit F = DGROUP 0xE1A4 (random(85, 115) zu Beginn jedes
    /// Managerzugs, Datei 0x44E3F); U = (Jahre − 1) · 100 + Rest; W = (U / 6 + 122) · 8 / 10 (LXLSH 3, Datei 0x4A8F8);
    /// S = S · (W + 4) / 100; nach dem Saisonende zusätzlich S = S · (152 − Alter) / 100 (Datei 0x4A974). Vor dem Saisonende
    /// ist die Forderung nie kleiner als das bisherige Gehalt (0x4A9B3); nach dem Saisonende steht in +0x28 an dieser Stelle
    /// schon die Forderung selbst (0x4A9A1), die Untergrenze wirkt nicht (R8W3I-02).
    /// <para>Das Alter liest das Original aus Kaderplatz 3 des Managers statt aus dem verhandelten Spieler (Register DI
    /// steht nach der Zeichenschleife 0x4A3D3–0x4A407 auf 3, Datei 0x4A93F); der Aufrufer übergibt dieses Alter.</para>
    /// <para>Nach dem Saisonende schreibt das Original die Forderung und die Laufzeit sofort in den Kaderplatz (0x4A9A1);
    /// <see cref="Contracts.Decide"/> übernimmt sie mit „Mach' ich!“ (Ablehnung und Abbruch stellen beides zurück, 0x4AD3E→0x4AD54).</para>
    /// </summary>
    /// <param name="salaryValueThirds">Spielerwert 0x118:0x70 Art 1 (Gehalt) in Drittel-DM.</param>
    /// <param name="turnFactor">DGROUP 0xE1A4 (85–115).</param>
    /// <param name="remaining"><see cref="SeasonRemaining"/>.</param>
    /// <param name="years">eingegebene Laufzeit.</param>
    /// <param name="afterSeason">Tageszähler &gt; 232.</param>
    /// <param name="ageForFactor">Alter für den Faktor nach dem Saisonende (Kaderplatz 3, siehe oben).</param>
    /// <param name="currentSalaryThirds">bisheriges Gehalt (Kaderplatz +0x28).</param>
    public static int DemandThirds(int salaryValueThirds, int turnFactor, int remaining, int years, bool afterSeason,
        int ageForFactor, int currentSalaryThirds)
    {
        var s = unchecked(salaryValueThirds * turnFactor) / 100;
        var u = (years - 1) * 100 + remaining;
        var w = (u / 6 + 122) * 8 / 10;
        s = unchecked(s * (w + 4)) / 100;
        if (afterSeason)
            s = unchecked(s * (27 - ageForFactor + 125)) / 100;
        return afterSeason ? s : Math.Max(s, currentSalaryThirds);
    }

    /// <summary>
    /// Nimmt der Spieler das Angebot an? [ORIGINAL] em.exe Datei 0x49A3B–0x49D35 (gerufen von 0x4ACDA mit Laufzeit und Gehalt
    /// in Drittel-DM; 0 = unverändert):
    /// <list type="number">
    /// <item>Laufzeit gleich: mehr Gehalt → ja, weniger → nein, gleich → weiter.</item>
    /// <item>Laufzeit kürzer: über 120 % des bisherigen Gehalts → ja; bis 105 % → nein (der Dialog lässt kürzere Laufzeiten
    /// nicht zu, 0x4AC75).</item>
    /// <item>D = Wert(Gehalt) · random(85, 115) / 100; U = (Jahre − 1) · 100 + Rest; W = (U / 6 + 110) · 8 / 10;
    /// D = D · random(W − 6, W + 4) / 100; nach dem Saisonende D = D · random(132 − Alter, 152 − Alter) / 100.</item>
    /// <item>D ≥ 100.000 Drittel-DM → nein (0x49D09); sonst ja, wenn das Gehalt über D liegt.</item>
    /// </list>
    /// Den Wert ruft das Original vor dem ersten Zug (0x49C0F); er zieht hier keinen Zufall (Art 1).
    /// </summary>
    internal static bool Accepts(int currentYears, int currentSalaryThirds, int years, int salaryThirds, int salaryValueThirds,
        int remaining, bool afterSeason, int age, RandomSource random)
    {
        if (years == 0)
            years = currentYears;
        if (salaryThirds == 0)
            salaryThirds = currentSalaryThirds;
        if (years == currentYears)
        {
            if (currentSalaryThirds < salaryThirds)
                return true;
            if (currentSalaryThirds > salaryThirds)
                return false;
        }
        if (currentYears > years)
        {
            if ((long)currentSalaryThirds * 120 / 100 < salaryThirds)
                return true;
            if ((long)currentSalaryThirds * 105 / 100 >= salaryThirds)
                return false;
        }

        var u = (years - 1) * 100 + remaining;
        var d = unchecked(salaryValueThirds * TransferRules.Random16(random, 85, 115)) / 100;
        var w = (u / 6 + 110) * 8 / 10;
        d = unchecked(d * TransferRules.Random16(random, w - 6, w + 4)) / 100;
        if (afterSeason)
            d = unchecked(d * TransferRules.Random16(random, 27 - age + 105, 27 - age + 125)) / 100;
        if (d >= 100_000)
            return false;
        return salaryThirds > d;
    }

    /// <summary>
    /// Sperre nach einer gescheiterten Verhandlung in Tagen. [ORIGINAL] Datei 0x4AD3E: Kaderplatz +0x18 = random(10, 18);
    /// der Tagesablauf zählt sie herunter (0x76F6), solange sie gilt und das Saisonende nicht erreicht ist, antwortet der
    /// Spieler „ist im Moment nicht verhandlungsbereit.“ (0x4A704).
    /// </summary>
    internal static int LockDays(RandomSource random) => TransferRules.Random16(random, 10, 18);

    /// <summary>Faktor DGROUP 0xE1A4: random(85, 115), gezogen zu Beginn jedes Managerzugs (Datei 0x44E3F).</summary>
    internal static int TurnFactor(RandomSource random) => TransferRules.Random16(random, 85, 115);

    /// <summary>[REMAKE] Mitte von <see cref="TurnFactor"/> für einen noch nicht gezogenen Faktor (kein Gegenstück im Original).</summary>
    public const int NeutralTurnFactor = 100;
}

public sealed partial class TransferModule
{
    /// <summary>
    /// Faktor der Gehaltsforderung (DGROUP 0xE1A4) des laufenden Managerzugs. [ORIGINAL] Gezogen zu Beginn jedes Managerzugs
    /// (Datei 0x44E3F, <see cref="GameState.BeginManagerTurn"/>). Der erste Tag eines neuen Spiels zieht
    /// ihn in <see cref="NewGame.Create"/>. [REMAKE] Solange noch kein Managerzug gezogen hat (Spielstand ohne Hauptmenü, Tests),
    /// gilt die Mitte <see cref="ContractRules.NeutralTurnFactor"/>. Rein (zieht nichts).
    /// </summary>
    public int ContractTurnFactor => _contractTurnFactor != 0 ? _contractTurnFactor : ContractRules.NeutralTurnFactor;

    /// <summary>
    /// Nach dem Saisonende (Tageszähler 0x3B7 &gt; 232)? [ORIGINAL] Das Remake hat zwischen dem Bildschirm „Saisonende“ und
    /// der neuen Saison keine Spieltage; als „nach dem Saisonende“ gilt die Phase <see cref="SeasonPhase.SeasonOver"/> und die Zeit
    /// der Verhandlungen am Saisonende (<see cref="HasPendingRenewals"/>: Original 0x26F20 mit 0x3B7 = 233, Datei 0x26F55).
    /// </summary>
    public bool AfterSeasonEnd => _game.Seasons.Phase == SeasonPhase.SeasonOver || HasPendingRenewals;

    /// <summary>
    /// Restanteil der Saison für die Gehaltsrechnung (nächster Spieltag = gespielte + 1). [ORIGINAL] A206: Während der
    /// Verhandlungen am Saisonende steht der nächste Spieltag je Liga auf 1 (Schleife Datei 0x5613E für Liga 0–2, Aufruf des Fensters
    /// 0x5645D; Rücksetzung auf 0 erst für Liga 3–7, Datei 0x565E0), der Rest also bei 98 statt −2 (Spieltag 45; Rest aus DGROUP
    /// 0x7A9 + Liga, Datei 0x4A851–0x4A8A6). In der Phase <see cref="SeasonPhase.SeasonOver"/> davor gilt noch der Zähler der letzten
    /// Spiele (gespielte + 1 = 45).
    /// </summary>
    public int ContractSeasonRemaining => ContractRules.SeasonRemaining(
        _game.Seasons.Phase != SeasonPhase.SeasonOver && HasPendingRenewals ? 1 : _game.Cups.PlayedMatchDays + 1);

    /// <summary>Forderung (<see cref="ContractRules.DemandThirds"/>) mit Zugfaktor, Saisonrest und Saisonende dieses Stands.</summary>
    internal int ContractDemandThirds(int salaryValueThirds, int years, int ageForFactor, int currentSalaryThirds) =>
        ContractRules.DemandThirds(salaryValueThirds, ContractTurnFactor, ContractSeasonRemaining, years, AfterSeasonEnd, ageForFactor,
            currentSalaryThirds);

    /// <summary>Antwort des Spielers (0x49A3B, <see cref="ContractRules.Accepts"/>) auf ein Angebot.</summary>
    internal bool ContractAccepted(ContractFields fields, int years, int salaryThirds, int salaryValueThirds, int age, RandomSource random) =>
        ContractRules.Accepts(fields.SlotYears, fields.SlotSalaryThirds, years, salaryThirds, salaryValueThirds, ContractSeasonRemaining,
            AfterSeasonEnd, age, random);

    /// <summary>
    /// Je Lauf von 0x07169 am Takttag (Datei 0x76E5–0x76F6): Verhandlungssperren der Spieler des Managers zählen um eins
    /// herunter. Gerufen aus <see cref="AnnounceContractEnds"/>. Die Sperren nach abgelehnten Geboten löst 
    /// (A521) der Markt-Teil des Laufs an der Stelle des Originals (<see cref="GameState.DailyRunMarket"/>, Datei 0x071CC).
    /// </summary>
    private void AdvanceNegotiationLocks(Manager? only = null)
    {
        foreach (var club in _game.Seasons.ActiveManagers.Where(m => only is null || m == only).Select(m => _game.Clubs[m.ClubIndex]).Distinct())
            foreach (var p in club.Players)
                if (p.NegotiationLock > 0)
                    p.SetNegotiationLock(p.NegotiationLock - 1);
    }

    // Leistung der Spielerversicherung (em.exe 0x07089 und Saisonende 0x2772B).
    // Prämie und Abschluss: Player.InsurancePremium, Contracts.InsuranceOffer,
    // Contracts.ApplyInsurance.

    /// <summary>
    /// Zahlung der Versicherung für einen verletzten Spieler eines Managers und Meldung. [ORIGINAL] Datei 0x7089–0x7168:
    /// Betrag = +0x30 · 4 (0x709B, Verschiebung um 2), Meldung „NAME ist verletzt.“ / „Ein Fall für die Versicherung: Sie zahlt
    /// Ihnen … DM“ (DGROUP 0x134D–0x1359); bei Laufbahnende (+0x0D = 0xFF, Saisonende 0x2772B–0x277DE) · 60 und „NAME ist
    /// invalide.“ (0x135D). Ohne Versicherung (+0x30 = 0) keine Zahlung (0x752D, 0x38D46). [ABWEICHUNG] Das Original schreibt den
    /// Betrag ohne Buchungsaufruf aufs Konto (0x7147); hier als Einnahme der Kategorie Versicherung gebucht.
    /// Anschluss im Original: Spiel 0x38D6A, Tagesablauf 0x7542.
    /// </summary>
    /// <param name="text">Text vor „ ist verletzt.“, ohne Angabe der Name. [ORIGINAL] Der Aufrufer übergibt ihn: im Spiel den Poolnamen (Datei
    /// 0x38D54–0x38D69), im Tageslauf denselben Puffer wie in der Verletzungsmeldung, „NAME  (Art)“ (Datei 0x0753B–0x07540).</param>
    /// <returns>gezahlter Betrag in DM, 0 ohne Versicherung.</returns>
    internal long PayInsurance(Manager manager, Player p, bool careerEnd, string? text = null)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(p);
        if (p.InsurancePremiumThirds <= 0)
            return 0;
        var thirds = (long)p.InsurancePremiumThirds * (careerEnd ? Contracts.CareerEndPayoutFactor : Contracts.InjuryPayoutFactor);
        _game.BookThirds(manager, FinanceCategory.Versicherung, thirds);
        var amount = FinanceRules.ToMarks(thirds);
        _game.Finances.Notify(manager, showNow: careerEnd, InsuranceMessage(text ?? p.Name, amount, careerEnd));
        return amount;
    }

    /// <summary>Meldung der Versicherungsleistung (DGROUP 0x134D–0x135D).</summary>
    public static string[] InsuranceMessage(string text, long amount, bool careerEnd)
    {
        ArgumentNullException.ThrowIfNull(text);
        return [text + (careerEnd ? " ist invalide." : " ist verletzt."),
            "Ein Fall für die Versicherung: Sie zahlt Ihnen " + GameState.FormatMoney(amount)];
    }
}
