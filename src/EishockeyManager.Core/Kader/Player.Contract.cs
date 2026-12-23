namespace EishockeyManager.Core;

/// <summary>
/// Eigentümer einer Leihe bis zum Saisonende. Laufzeit, Gehalt und Versicherung halten den Stammvertrag beim Verleiher fest; die
/// Rückkehr nimmt seit A115 den Leihvertrag mit (Kopie des Kaderplatzes, <see cref="GameState.StartNextSeason"/>), die Felder bleiben
/// nur für das Spielstandsschema.
/// </summary>
public sealed record PlayerLoan(Club Origin, int ContractYears, int MonthlySalary, bool Insured);

/// <summary>
/// Ankündigung eines Spielers im letzten Vertragsjahr (Posteingang, Texte aus em.exe). Gilt bis zum Saisonwechsel.
/// </summary>
public enum ContractNotice
{
    /// <summary>Noch nichts angekündigt.</summary>
    None,

    /// <summary>„… bietet Ihnen an, von 1 auf n Jahre zu verlängern.“</summary>
    Offered,

    /// <summary>„… kündigt an, daß er seinen Vertrag nicht mehr verlängern wird.“ – nicht verhandlungsbereit.</summary>
    Refused,

    /// <summary>Wie <see cref="Refused"/>, setzt sich aber mit Ablauf des Vertrages zur Ruhe.</summary>
    Retiring,
}

/// <summary>Vertragsdaten eines Spielers (Bildschirm „Verträge“: V.DAUER und Gehalt).</summary>
public sealed partial class Player
{
    /// <summary>Restlaufzeit des Vertrags in Saisons („2 Jahre“). 0 = Vertrag läuft zum Saisonende aus.</summary>
    public int ContractYears { get; internal set; }

    /// <summary>Monatliches Gehalt in Drittel-DM ([ORIGINAL] Kaderplatz +0x28, 32 Bit).</summary>
    public int MonthlySalaryThirds { get; internal set; }

    /// <summary>
    /// Monatliches Gehalt in DM (Spalte WERT, „Monatliches Gehalt des Spielers“): <see cref="MonthlySalaryThirds"/> / 3 wie die
    /// Anzeige des Originals; Setzen nimmt ganze DM.
    /// </summary>
    public int MonthlySalary
    {
        get => MonthlySalaryThirds / FinanceRules.ThirdsPerMark;
        internal set => MonthlySalaryThirds = checked(value * FinanceRules.ThirdsPerMark);
    }

    /// <summary>
    /// Versicherungsprämie in Drittel-DM je Monat ([ORIGINAL] Kaderplatz +0x30); 0 = nicht versichert. Im Verhandlungsfenster
    /// Wert(Gehalt) / 2 (Datei 0x4AA9C, <see cref="Contracts.InsuranceOffer"/>); monatlich mit den Gehältern abgerechnet
    /// (0x3E8DC); Leistung bei Verletzungen <see cref="GameState.PayInsurance"/>.
    /// </summary>
    public int InsurancePremiumThirds { get; internal set; }

    /// <summary>Versicherungsprämie in DM (<see cref="InsurancePremiumThirds"/> / 3); Setzen nimmt ganze DM.</summary>
    public int InsurancePremium
    {
        get => InsurancePremiumThirds / FinanceRules.ThirdsPerMark;
        internal set => InsurancePremiumThirds = checked(value * FinanceRules.ThirdsPerMark);
    }

    /// <summary>
    /// Kaderplatz +0x2C Bit 31: Versicherung im Verhandlungsfenster abgeschlossen. [ORIGINAL] Datei 0x4AB73–0x4AB8D setzt das Bit
    /// bei „Mach' ich!“, wenn das Fenster die Versicherung neu eingeschaltet hat – vor der Prüfung des Ergebnisses, also auch
    /// bei einer gescheiterten Verhandlung (die Prämie wird dann zurückgesetzt, 0x4AD54, das Bit nicht). Danach lässt sich die
    /// Versicherung nicht mehr umschalten (0x4AA74).
    /// </summary>
    public bool InsuranceLocked { get; internal set; }

    /// <summary>
    /// Versichert (Anzeige „(v)“ hinter der Vertragsdauer, em.exe 0x42410: +0x30 ≠ 0). Setzen ohne bekannte Prämie:
    /// [APPROX] <see cref="Contracts.LegacyInsurancePercent"/> % des Gehalts (bisheriges Modell; Aufrufer ohne Spielstand).
    /// </summary>
    public bool Insured
    {
        get => InsurancePremium > 0;
        internal set => InsurancePremium = !value ? 0
            : InsurancePremium > 0 ? InsurancePremium
            : Math.Max(1, MonthlySalary * Contracts.LegacyInsurancePercent / 100);
    }

    /// <summary>
    /// Ausgeliehener Spieler („ (ausgeliehen)“) – am Saisonende zurück zum verleihenden Manager bzw. frei, wenn er vom Markt
    /// (Computerverein) geliehen war (A115).
    /// </summary>
    public bool OnLoan { get; internal set; }

    public PlayerLoan? Loan { get; internal set; }

    /// <summary>
    /// Verhandlungssperre in Tagen (Kaderplatz +0x18, Werte 1–99): nach einer gescheiterten Verhandlung random(10, 18)
    /// (<see cref="ContractRules.LockDays"/>), täglich um 1 herunter. 0 = keine Sperre.
    /// </summary>
    public int NegotiationLock { get; internal set; }

    /// <summary>
    /// Unaufgefordertes Angebot eines Vereins (Kaderplatz +0x09 Bit 0x40, Verein in +0x16), sonst null. Gesetzt im Tagesablauf
    /// (<see cref="GameState.RollUnsolicitedOffers"/>), gelöscht beim Anklicken (<see cref="GameState.OpenUnsolicitedOffer"/>).
    /// Der Verein bleibt als <see cref="OfferClubResidue"/> stehen (Player.OfferResidue.cs).
    /// </summary>
    public Club? UnsolicitedOffer
    {
        get => _unsolicitedOffer;
        internal set
        {
            _unsolicitedOffer = value;
            if (value is not null)
                OfferClubResidue = value;
        }
    }

    /// <summary>Ankündigung im letzten Vertragsjahr (nur Spieler der Manager-Vereine), bis zum Saisonwechsel.</summary>
    public ContractNotice Notice { get; internal set; }

    /// <summary>Bei <see cref="ContractNotice.Offered"/>: angebotene Gesamtlaufzeit („von 1 auf n Jahre“).</summary>
    public int NoticeYears { get; internal set; }

    /// <summary>„2 Jahre“, „1 Jahr“.</summary>
    public static string YearsText(int years) => years == 1 ? "1 Jahr" : $"{years} Jahre";

    /// <summary>Spalte V.DAUER: „2 Jahre“, mit Versicherung „4 Jahre(v)“ (ohne Vertrag zeigt die Liste „kein V.“, <c>ContractsScreen</c>).</summary>
    public string ContractText => YearsText(ContractYears) + (Insured ? "(v)" : "");
}

public sealed partial class GameState
{
    // Vor jeder Mutation des Saisonwechsels prüfen: Ein boolesches Leihflag allein reicht nicht zur Rückgabe.
    private void ValidateSeasonSquads()
    {
        var players = Clubs.SelectMany(c => c.Players).ToArray();
        if (players.Distinct().Count() != players.Length)
            throw new InvalidOperationException("Ein Spieler steht in mehreren Kadern.");
        foreach (var club in Clubs)
            foreach (var player in club.Players)
                if (player.OnLoan != (player.Loan is not null)
                    || player.Loan is { } loan && (!Clubs.Contains(loan.Origin) || loan.Origin == club))
                    throw new InvalidOperationException($"Ungültiger Leihursprung für {player.Name}.");
        // Kapazität wird nicht vorab geprüft, sondern beim Rückführen aufgelöst (siehe EndSquadSeason): So können
        // Vorprüfung und Ausführung nicht auseinanderlaufen.
    }

    /// <summary>
    /// Kaderübergang am Saisonende: alle Spieler einmal altern, Laufzeit − 1, Leihen und eigene Spieler vom Markt zurückführen,
    /// Verträge beenden, Kader-KI der Computervereine (Verlängern, Neuzugänge aus Pool und Talenten), Pool begrenzen und altern.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Erste Poolschleife von 0x26F20 (Datei 0x2743B–0x27674). Sie liegt in der Managerschleife, ihr Rumpf läuft aber nur
    /// im Zug von Manager 0 (Datei 0x2748E): nach dessen Prämien und Jugend und vor denen der übrigen Manager. Die Jugend von Manager
    /// 0 altert deshalb hier schon und verliert ein Vertragsjahr, die der anderen Manager nicht. Ausgelaufene Verträge
    /// (Laufzeit 0) bleiben bis zur Verhandlung in der neuen Saison im Kader (<see cref="BeginExpiredRenewals"/>).
    /// </remarks>
    private void EndSquadSeason()
    {
        SeasonEndObserver?.Invoke(SeasonEndCheckpoint.SquadRun, this);
        var managed = Managers.Select(m => m.ClubIndex).ToHashSet();
        // Kadergröße je Position vor dem Wechsel: Computervereine füllen höchstens bis dahin wieder auf.
        var before = Clubs.Where(c => c.Players.Count > 0 && !managed.Contains(c.Index)).ToDictionary(c => c,
            c => Enum.GetValues<Formats.PlayerRole>().ToDictionary(r => r, r => c.Players.Count(p => p.Role == r)));

        AgeFreeAgents();
        if (!WorldOnly)
            TransferMarket.CountDownMarketContracts(); // Datei 0x27500 auch in den Markt-Plätzen (Transfer.MarketContract.cs)
        // Snapshot vor Rückgaben: Vereinsreihenfolge darf keinen Spieler zweimal altern lassen. A091/A380: Die nicht verkauften
        // eigenen Spieler auf der Transferliste altern wie alle Kaderspieler und kehren unten in den Kader zurück.
        var listed = new HashSet<Player>(ReferenceEqualityComparer.Instance);
        var players = Clubs.Where(c => !WorldOnly || !managed.Contains(c.Index))
            .SelectMany(c => c.Players.Select(p => (Club: c, Player: p))).ToList();
        foreach (var club in Clubs)
            foreach (var listing in TransferMarket.OwnListingsOutsideSquad(club).ToList())
            {
                // Der Verein des letzten Gebots (+0x16) bleibt im kopierten Platz stehen (Datei 0x274EB löscht nur +0x09 Bit 0x80).
                if (TransferMarket.Bids.FirstOrDefault(b => b.Listing == listing) is { } bid)
                    listing.Player.OfferClubResidue = bid.Buyer;
                TransferMarket.Unlist(listing, this);
                listed.Add(listing.Player);
                players.Add((club, listing.Player));
                RemoveMessagesOf(listing.Player); // offene Meldung (Pool +0x1E) weg, Datei 0x274B9–0x274D6 → 0x4B270
                listing.Player.UnsolicitedOffer = null; // +0x09 &= 0x3F (Datei 0x274EB)
            }
        // ausgelaufene Verträge im Kader eines Managers werden am Saisonende verhandelt
        // (0x27D05). Im Modus „nur Weltkugel“ gibt es keine Vereinssaison und damit keine Verhandlung.
        var renewers = WorldOnly ? [] : ActiveManagers.Select(m => m.ClubIndex).ToHashSet();
        var returns = new List<(Club Owner, Player Player)>();
        foreach (var (club, player) in players)
        {
            player.Age++;
            // [ORIGINAL] A1050: Die erste Schleife löscht in jedem Kaderplatz die Angebotsbits (+0x09 &= 0x3F, Datei 0x274EB) –
            // Gebot am Markt und unaufgefordertes Angebot – und mit Pool +0x1E die offene Meldung (0x4B270, Datei 0x274D6).
            if (managed.Contains(club.Index) && player.UnsolicitedOffer is not null)
            {
                player.UnsolicitedOffer = null;
                RemoveMessagesOf(player);
            }
            // [ORIGINAL] Das Saisonende 0x26F20 lässt die Sperre +0x18 stehen (0x274E8–0x27539); nur der Durchlauf ohne
            // Halt (DGROUP 0x1DB, gibt es im Remake nicht) setzt sie bei 0x27534 auf 0. Sie zählt im Tagesablauf weiter herunter.
            var notice = player.Notice;
            player.Notice = ContractNotice.None;
            player.NoticeYears = 0;
            var owner = club;
            if (player.Loan is { } loan)
            {
                // A115: Saisonschleife 0x26F20, Datei 0x27547–0x27665. [ORIGINAL] Pool +0x1A (Besitzer)
                // ≥ 4 – Leihe vom Markt, also von einem Computerverein – → +0x1A = 6, der Spieler ist frei (Datei 0x275FF, Platz
                // frei 0x27628; FILE44 → FILE46 VALLIERE, Pool 179 +0x1A 4 → 6, weder im Kader noch im Markt). Besitzer < 4 – ein
                // Manager – → neuer Kaderplatz bei ihm (0x42CB1, nach Spielerart) mit einer Kopie des Leih-Kaderplatzes (0x34 Byte,
                // 0x48:0x2BD4 kopiert alt → neu wie bei HOHENADL FILE44 Satz 4 Platz 5 → FILE46 Satz 0 Platz 11): Laufzeit (schon
                // heruntergezählt, Datei 0x27500), Gehalt und Versicherung aus der Leihe, danach +0x0C = 0 (Leihe) und +0x18 &= 0x7F
                // (Ruhestand-Ankündigung). Der Stammvertrag in PlayerLoan bleibt ungenutzt (Feld nur für ältere Spielstände).
                // [ABWEICHUNG] Vor dem Löschen stellt das Original 0xA70E auf den Manager am Zug zurück (Datei 0x27630–0x27636), in dieser
                // Schleife immer 0: Kehrt der Spieler zu Manager 1–3 zurück, trifft es den Platz gleicher Nummer im Satz von Manager 0
                // (Datei 0x27639–0x27665), ein fremder Spieler. Das ist ein Fehler des Originals; hier gelten beide Vermerke dem Rückkehrer.
                // [ORIGINAL] A629: Leihe zwischen Managern belegt mit FILE77 → FILE78 (file78_09/10): LOTH
                // (Pool 100) zurück zu EV LANDSHUT auf Platz 21 hinter den letzten Stürmer, +0x0C = 0, Besitzer 0, Laufzeit 1,
                // Verhandlung 8.174 DM (AbgleichDosbox22cTests.A629_LoanBetweenManagers_ReturnsToLender_LikeFile78).
                club.RemovePlayer(player);
                player.OnLoan = false;
                player.Loan = null;
                if (!managed.Contains(loan.Origin.Index))
                {
                    player.ContractYears = 0;
                    player.MonthlySalary = 0;
                    player.Insured = false;
                    player.InsuranceLocked = false;
                    TransferMarket.Release(loan.Origin, player);
                    continue;
                }
                owner = loan.Origin;
                notice = ContractNotice.None; // +0x18 &= 0x7F (Datei 0x27665)
            }

            if (!WorldOnly || !managed.Contains(club.Index))
                player.ContractYears = Math.Max(0, player.ContractYears - 1);
            if (listed.Contains(player))
            {
                returns.Add((owner, player));
                if (notice == ContractNotice.Retiring)
                    notice = ContractNotice.None; // +0x18 &= 0x7F (Datei 0x27665)
            }
            if (!managed.Contains(owner.Index))
            {
                // Kader-KI statt der Überbrückung „Computervereine verlängern immer“ aus Welle B.
                ComputerContractDecision(owner, club, player);
                if (RetiredPlayers.Contains(player))
                    continue;
            }
            else if (player.ContractYears == 0 && notice == ContractNotice.Retiring)
            {
                // „… wird sich mit Ablauf des Vertrages zur Ruhe setzen.“ – angekündigt im letzten Vertragsjahr. [ORIGINAL] A1050:
                // Das Laufbahnende liegt in der Poolschleife im Zug des Managers (Datei 0x278AB–0x279D6, RunSquadPlace) mit
                // Neuanlage des Platzes; bis dahin bleibt der Spieler mit Laufzeit 0 im Kader und kommt nicht in die Verhandlung.
                player.Notice = ContractNotice.Retiring;
                continue;
            }
            // A231: Das Ruhestand-Bit +0x18 & 0x80 bleibt über den Saisonwechsel stehen (0x26F20
            // setzt +0x18 nicht zurück); der Spieler hört erst bei Vertragsende auf (Datei 0x2787A).
            if (notice == ContractNotice.Retiring && player.ContractYears > 0 && managed.Contains(owner.Index))
                player.Notice = ContractNotice.Retiring;
            if (listed.Contains(player) || player.ContractYears == 0 && owner == club && renewers.Contains(owner.Index))
                continue; // Laufzeit 0: Verhandlung in der neuen Saison (BeginExpiredRenewals)
            if (owner != club)
                returns.Add((owner, player)); // auch mit Laufzeit 0: Verhandlung beim Stammverein nach dem Einsortieren
            else if (player.ContractYears == 0)
            {
                owner.RemovePlayer(player);
                player.MonthlySalary = 0;
                player.Insured = false;
                player.InsuranceLocked = false;
                TransferMarket.Release(owner, player);
            }
        }
        // [ORIGINAL] Rückkehr in Poolfolge (Schleife Datei 0x2743B–0x27674): Leihen und eigene Spieler vom Markt gemischt; die Folge
        // bestimmt den Platz unter Spielern gleicher Art.
        foreach (var (owner, player) in returns.OrderBy(r => TransferMarket.PoolIndexOf(r.Player)))
        {
            if (listed.Contains(player))
            {
                TransferMarket.ReturnListedPlayer(this, owner, player);
                continue;
            }
            if (owner.Players.Count >= PlayerFactory.MaxNumber)
            {
                // [APPROX] Stammverein hat keine freie Rückennummer mehr: Spieler wird vertragslos statt verloren.
                ReleaseWithoutContract(owner, player);
                continue;
            }
            // Stammvertrag erhalten; Join würde ihn überschreiben. [ORIGINAL] Rückkehr zu einem Managerverein über
            // 0x42CB1 mit dem Manager des Stammvereins (Pool +0x1A, Saisonende Datei 0x27553–0x2758B), also nach Spielerart einsortiert.
            // Der neue Platz zieht Belastung und Tendenz (Datei 0x42E54, 0x4907A); die Kopie des Leihplatzes (Datei 0x275D2)
            // überschreibt beide, die fünf Züge bleiben.
            // Seit A115 kommen hier nur Rückkehrer zu Managervereinen an: eine Leihe von einem Computerverein endet oben frei
            // (Datei 0x275FF).
            _ = SquadSlotRules.Roll(OriginalRandom);
            PlayerFactory.InsertSlot(owner, player, managerSquad: true);
            owner.RenumberPlayers();
            // [ORIGINAL] Die Verhandlungen laufen nach dem Einsortieren über alle Kaderplätze der Manager (Schleife ab Datei
            // 0x27B64), also auch für den Rückkehrer mit Laufzeit 0.
            if (player.ContractYears == 0 && !renewers.Contains(owner.Index))
            {
                owner.RemovePlayer(player);
                ReleaseWithoutContract(owner, player);
            }
        }
        RefillComputerSquads(before);
        LimitFreeAgents();
        CleanLineups();
        TransferMarket.EndSeason(this);
    }

    private void ReleaseWithoutContract(Club owner, Player player)
    {
        player.ContractYears = 0;
        player.MonthlySalary = 0;
        player.Insured = false;
        player.InsuranceLocked = false;
        TransferMarket.Release(owner, player);
    }

    /// <summary>
    /// Neue Saison der Kader: ausgelaufene Verträge zur Verhandlung stellen. [ORIGINAL] Datei 0x27B64 ff. nach allen Managerzügen und
    /// dem Löschen der Saisonzähler, vor den neuen Namen (Datei 0x56467). Im Modus „nur Weltkugel“ keine Verhandlung.
    /// </summary>
    private void BeginSquadRenewals()
    {
        if (WorldOnly)
            return;
        RetireRemainingAtContractEnd(); // A1050: Rückfall ohne Poolplatz; sonst schon in der Poolschleife
        BeginExpiredRenewals();
    }
}

/// <summary>Ergebnis einer Vertragsverhandlung (Meldungen aus em.exe, Dialog 0x4A1DB).</summary>
public enum NegotiationResult
{
    /// <summary>Vertrag geändert; der Dialog schließt ohne Meldung.</summary>
    Accepted,

    /// <summary>„… ist nicht an Ihrem Angebot interessiert.“ (DGROUP 0x148D–0x1497, Datei 0x4ACFE).</summary>
    NotInterested,

    /// <summary>„… ist im Moment nicht verhandlungsbereit.“ – Sperre nach einer gescheiterten Verhandlung (0x4A704).</summary>
    NotWilling,

    /// <summary>„… wird sich mit Ablauf des Vertrages zur Ruhe setzen.“ (Kaderplatz +0x18 Bit 0x80, 0x4A6C7).</summary>
    Retiring,

    /// <summary>„… ist leider von … nur ausgeliehen.“ (Kaderplatz +0x0C, 0x4A692).</summary>
    Loaned,

    /// <summary>„SOOOO lange verpflichtet sich kein Eishockey-Spieler !“ – mehr als 4 Jahre (0x4AB93).</summary>
    TooLong,

    /// <summary>„So dumm ist … leider nicht...“ – kürzer als der laufende Vertrag (0x4AC75).</summary>
    TooShort,

    /// <summary>„Dieser Betrag ist nicht erlaubt (unfair) !“ – [APPROX] Gehalt unter 1 DM (Eingabe im Video).</summary>
    Unfair,
}

/// <summary>
/// Gehälter und Vertragsverhandlung. Verhandlung nach em.exe 0x4A1DB/0x49A3B (<see cref="ContractRules"/>,
/// <see cref="Negotiate"/>). Startgehalt der Manager-Kader und Gehalt nach einem Kauf = Wert(Gehalt) (<see cref="ValueSalary"/>), nach
/// einer Leihe Wert(Gehalt) · random(90, 115) / 100 (<see cref="LoanSalary"/>, A118), nach der Talentsuche Wert(Gehalt) · 80 / 100
/// (<c>FinanceTalent.cs</c>). [REMAKE] Nur Spieler der Computervereine tragen <see cref="Demand"/> (A120): Computervereine haben im
/// Original keine Kaderplätze und damit kein Gehalt (Poolsatz 0x21 Byte ohne +0x28); ihr Gehalt bucht nichts.
/// </summary>
public static class Contracts
{
    public const int MinYears = 1;

    /// <summary>Längste Laufzeit (<see cref="ContractRules.MaxYears"/>).</summary>
    public const int MaxYears = ContractRules.MaxYears;

    /// <summary>
    /// Laufzeit des neuen Kaderplatzes nach einem Kauf, mit der die Verhandlung beginnt. [ORIGINAL] Datei 0x477E0 übergibt 1 an
    /// 0x42CB1, das +0x0B setzt (0x42E75–0x42E78); FILE07: gekaufter DAFFNER +0x0B = 1 nach „Mach' ich!“ ohne Eingabe.
    /// </summary>
    public const int PurchaseYears = 1;

    /// <summary>Kleinster erlaubter Betrag. Im Video springt eine Eingabe von 0 DM auf 1 DM.</summary>
    public const int MinSalary = 1;

    /// <summary>[REMAKE] Prämie in Prozent des Gehalts, wenn eine Versicherung ohne bekannten Betrag gesetzt wird
    /// (<see cref="Player.Insured"/>, Aufrufer ohne Spielstand; früher auch Migration älterer Spielstände). Das Original kennt nur
    /// den Betrag +0x30.</summary>
    public const int LegacyInsurancePercent = 10;

    /// <summary>Vielfaches der Prämie bei einer Verletzung (Datei 0x7089: +0x30 · 4, Aufrufe 0x7542 Tagesablauf, 0x38D6A Spiel).</summary>
    public const int InjuryPayoutFactor = 4;

    /// <summary>Vielfaches der Prämie, wenn die Verletzung die Laufbahn beendet (+0x0D = 0xFF, Saisonende 0x2772B–0x277DE: · 60).</summary>
    public const int CareerEndPayoutFactor = 60;

    /// <summary>
    /// Gehalt eines Spielers eines Computervereins aus Stärke und Talent, auf 100 DM gerundet; Torhüter verdienen ein Viertel mehr.
    /// [REMAKE] Ohne Gegenstück im Original (A120): Computervereine haben dort keine Kaderplätze und kein Gehaltsfeld; das Remake braucht
    /// einen Wert für den Vertrag (Anzeige, Leihvertrag des Stammvereins), Geld bewegt er nicht. Kaderplätze der Manager bekommen stets
    /// Wert(Gehalt) (<see cref="ValueSalary"/>, <see cref="LoanSalary"/>, Talentsuche). Feldspieler der Stärke 35 liegen bei
    /// 900–1.300 DM, Torhüter bei 1.100–1.600 DM.
    /// </summary>
    public static int Demand(Player p)
    {
        double value = 25 * p.Strength + 50 * p.Talent;
        if (p.Role == Formats.PlayerRole.Goalkeeper)
            value *= 1.25;
        return Math.Max(100, (int)Math.Round(value / 100) * 100);
    }

    /// <summary>
    /// Gehalt bei Spielbeginn für Kaderplätze der Computervereine: die Forderung des Spielers. Kaderplätze der Manager bekommen
    /// danach <see cref="ValueSalary"/> (<see cref="GameState.ApplyStartSalaries"/>).
    /// </summary>
    public static int BaseSalary(Player p, RandomSource random) => Demand(p);

    /// <summary>
    /// Start- und Wechselgehalt eines Kaderplatzes des Managers in DM: Wert(Gehalt) (0x118:0x70 Art 1) im Verein des Managers.
    /// [ORIGINAL] Spielstart Datei 0x29EE4–0x29EF3, Kauf Datei 0x42F11–0x42F65 (Kaderplatz aus 0x108:0x5C = 0x42CB1, ohne Leihe),
    /// Listenwechsel Datei 0x497A1. Wert(Gehalt) ist ein Vielfaches von 300 Drittel-DM, also ganze 100 DM. Rein, ohne Zufall.
    /// [ORIGINAL] Tore und Spiele gehen als Zähler je Wettbewerb ein (DGROUP 0xD0BF, A135, spielberechnung.md §17) (wie bei allen Aufrufen von <see cref="PlayerValue"/>).
    /// </summary>
    public static int ValueSalary(GameState game, Manager manager, Player p)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        return Math.Max(MinSalary, SalaryThirds(game, manager, p, null) / 3);
    }

    /// <summary>
    /// Startgehalt nach einem angenommenen Kauf in DM: Wert(Gehalt) des neuen Kaderplatzes im Verein des Käufers. [ORIGINAL] Datei
    /// 0x42F11–0x42F65 rechnet am frisch angelegten Platz (0x42CB1, Aufruf Datei 0x477E7), also mit dessen Tendenz und ohne Spiele
    /// beim Verein (<see cref="PlayerValue.NewSlotInputs"/>; A951). Ohne gezogenen Platz wie
    /// <see cref="ValueSalary(GameState, Manager, Player)"/>.
    /// </summary>
    public static int ValueSalary(GameState game, TransferPurchase purchase)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        return Math.Max(MinSalary, SalaryThirds(game, purchase.Buyer, purchase.Player, purchase) / 3);
    }

    /// <summary>
    /// Wert(Gehalt) in Drittel-DM (0x118:0x70 Art 1) im Verein des Managers. Mit <paramref name="purchase"/> (gezogener neuer
    /// Kaderplatz) am neuen Platz statt am Markt-Platz: [ORIGINAL] Datei 0x4786A ruft den Dialog 0x4A1DB mit dem neuen Kaderplatz
    /// (A951), auch beim Kauf von einem Manager noch mit Strafen 0 (VR-01). Zieht keinen Zufall.
    /// </summary>
    private static int SalaryThirds(GameState game, Manager manager, Player p, TransferPurchase? purchase)
    {
        var club = game.Clubs[manager.ClubIndex];
        if (purchase?.NewSlot is not { } start)
            return game.SalaryValueOf(p, club, manager.Level);
        var inputs = PlayerValue.NewSlotInputs(p, start, club, manager.Level);
        return PlayerValue.Compute(inputs, PlayerValueKind.Salary, PlayerValue.NoDraw);
    }

    /// <summary>
    /// Gehalt eines geliehenen Spielers im Kader des Managers in DM (A118). [ORIGINAL] Die Leihe legt den Kaderplatz mit 0x42CB1 an
    /// (Aufruf Datei 0x477E7 mit Argument [bp−0xC] · 99, [bp−0xC] = Leihe wie bei der Leihgebühr Preis / 3, Datei 0x47564–0x4757F):
    /// +0x28 = Wert(Gehalt) (0x118:0x70 Art 1, Datei 0x42F11) · random(90, 115) / 100 (Datei 0x42F1F–0x42F4D, 32 Bit, abgeschnitten).
    /// Datei 0x4783A sichert +0x28, 0x47907 kopiert den Markt-Platz über den neuen Platz, Datei 0x47929–0x47933 schreibt das gesicherte
    /// Gehalt zurück. Zieht genau einen Wurf aus <paramref name="random"/>. [APPROX] Ganze DM (Drittel abgerundet, mindestens
    /// <see cref="MinSalary"/>); Eingänge von Wert(Gehalt) wie bei <see cref="ValueSalary"/>.
    /// </summary>
    public static int LoanSalary(GameState game, Manager manager, Player p, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        var club = game.Clubs[manager.ClubIndex];
        long thirds = game.SalaryValueOf(p, club, manager.Level);
        thirds = thirds * TransferRules.Random16(random, LoanSalaryMinPercent, LoanSalaryMaxPercent) / 100;
        return (int)Math.Max(MinSalary, thirds / 3);
    }

    /// <summary>Grenzen des Zufallsfaktors beim Leihgehalt in Prozent. [ORIGINAL] Datei 0x42F2C/0x42F30: random(0x5A, 0x73).</summary>
    public const int LoanSalaryMinPercent = 90;

    /// <inheritdoc cref="LoanSalaryMinPercent"/>
    public const int LoanSalaryMaxPercent = 115;

    /// <summary>
    /// Startpreis eines Kaderplatzes des Managers in DM: Wert(Preis) (0x118:0x70 Art 0) im Verein des Managers / 3.
    /// [ORIGINAL] Spielstart Datei 0x29EB4 (Kaderplatz +0x2C). Ohne Angebot eines Vereins (+0x09 Bit 0x80) zieht Art 0 keinen
    /// Zufall (0x4A0F9); mit Angebot wirft die Berechnung (bei Spielbeginn gibt es keine Angebote).
    /// </summary>
    public static long ValuePrice(GameState game, Manager manager, Player p)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        var club = game.Clubs[manager.ClubIndex];
        var noDraw = new OriginalRandom();
        var value = game.PlayerValueOf(p, club, PlayerValueKind.Price, noDraw, manager.Level) / 3;
        if (noDraw.Capture() != new OriginalRandomState(1, 0))
            throw new InvalidOperationException("Der Startpreis nach 0x118:0x70 Art 0 zieht keinen Zufall.");
        return value;
    }

    /// <summary>Monatliche Versicherungsprämie eines Spielers (Kaderplatz +0x30, <see cref="Player.InsurancePremium"/>).</summary>
    public static int InsurancePremium(Player p) => p.InsurancePremium;

    /// <summary>
    /// Prämie, die das Verhandlungsfenster beim Einschalten einträgt. [ORIGINAL] Datei 0x4AA9C–0x4AABF: Wert(Gehalt) (0x9D36 Art 1)
    /// / 2, in Drittel-DM (ein Vielfaches von 3, es wird nichts abgerundet). [APPROX] Mindestens 1 DM, damit „versichert“ erhalten
    /// bleibt (das Original belegt den Fall Wert 0 nicht). Rein, ohne Zufall.
    /// </summary>
    public static int InsuranceOffer(GameState game, Manager manager, Player p)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        return InsuranceOffer(SalaryThirds(game, manager, p, null));
    }

    /// <summary>
    /// Prämie im Verhandlungsfenster nach einem Kauf: Wert(Gehalt) des neuen Kaderplatzes / 2 ([ORIGINAL] Datei 0x4786A → 0x4A1DB
    /// mit dem neuen Platz, 0x4AA9C; A951). Nach dem Abschluss rechnet <see cref="ApplyInsurance"/> am angelegten Platz gleich.
    /// </summary>
    public static int InsuranceOffer(GameState game, TransferPurchase purchase)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        return InsuranceOffer(SalaryThirds(game, purchase.Buyer, purchase.Player, purchase));
    }

    private static int InsuranceOffer(int valueThirds) => Math.Max(1, valueThirds / 2 / 3);

    /// <summary>
    /// Lässt sich die Versicherung im Verhandlungsfenster umschalten? [ORIGINAL] Datei 0x4AA74–0x4AA90: nicht nach einem Abschluss
    /// im Fenster (+0x2C Bit 31, <see cref="Player.InsuranceLocked"/>) und nicht bei einem verletzten Spieler (+0x09 &amp; 3 = 2).
    /// </summary>
    public static bool CanChangeInsurance(Player p) => !p.InsuranceLocked && p.InjuredGames == 0;

    /// <summary>
    /// Versicherung nach „Mach' ich!“ (nicht nach „Abbruch“: 0x4AB6E springt vorbei). <paramref name="insured"/> ist der Stand
    /// im Fenster; ohne <see cref="CanChangeInsurance"/> bleibt er wie beim Öffnen. [ORIGINAL] 0x4AB73–0x4AB8D: neu eingeschaltet →
    /// Bit 31 (<see cref="Player.InsuranceLocked"/>), auch wenn die Verhandlung scheitert; gescheitert → Prämie wie beim Öffnen
    /// (0x4AD54); angenommen → Prämie aus dem Fenster (eingeschaltet: <see cref="InsuranceOffer"/>, ausgeschaltet: 0).
    /// </summary>
    internal static void ApplyInsurance(GameState game, Manager manager, Player p, bool insured, bool accepted, bool lockOnFailure)
    {
        if (!CanChangeInsurance(p))
            insured = p.Insured;
        var added = insured && !p.Insured;
        if (added && (accepted || lockOnFailure))
            p.InsuranceLocked = true;
        if (!accepted)
            return;
        if (added)
            p.InsurancePremium = InsuranceOffer(game, manager, p);
        else if (!insured)
            p.InsurancePremium = 0;
    }

    /// <summary>
    /// Darf über Laufzeit oder Gehalt verhandelt werden? [ORIGINAL] Datei 0x4A692–0x4A770 (beim Anklicken der Felder
    /// „Vertragsdauer“ und „Gehalt / Monat“): ausgeliehen → <see cref="NegotiationResult.Loaned"/>; Ruhestand angekündigt →
    /// <see cref="NegotiationResult.Retiring"/>; Sperre +0x18 und Saisonende nicht erreicht →
    /// <see cref="NegotiationResult.NotWilling"/>. [APPROX] Die Absage <see cref="ContractNotice.Refused"/> des Remakes
    /// gilt wie eine Sperre bis zum Saisonwechsel. null = Verhandlung möglich.
    /// </summary>
    public static NegotiationResult? Availability(GameState game, Player p)
    {
        if (p.OnLoan)
            return NegotiationResult.Loaned;
        if (p.Notice == ContractNotice.Retiring)
            return NegotiationResult.Retiring;
        if (p.Notice == ContractNotice.Refused || p.NegotiationLock > 0 && !game.AfterSeasonEnd)
            return NegotiationResult.NotWilling;
        return null;
    }

    /// <summary>
    /// Gehaltsforderung in DM, die nach Eingabe der Laufzeit im Feld „Gehalt / Monat“ steht (<see cref="ContractRules.DemandThirds"/>),
    /// oder null, wenn das Original das Feld nicht füllt (Level 5: DGROUP 0xED8 = 5 − Level = 0, Datei 0x4A9DB). Rein.
    /// </summary>
    public static int? DemandAfterYears(GameState game, Manager manager, Player p, int years) =>
        DemandAfterYears(game, manager, p, years, p.MonthlySalary);

    /// <summary>Wie oben mit ausdrücklichem bisherigem Gehalt.</summary>
    public static int? DemandAfterYears(GameState game, Manager manager, Player p, int years, int currentSalary) =>
        manager.Level >= 5 ? null : ComputedDemandThirds(game, manager, p, years, currentSalary * 3, null) / 3;

    /// <summary>
    /// Forderung nach einem Kauf: bisheriger Vertrag und Wert(Gehalt) des neuen Kaderplatzes (<see cref="TransferPurchase"/>;
    /// [ORIGINAL] Datei 0x4786A ruft 0x4A1DB mit dem neuen Platz, A951).
    /// </summary>
    public static int? DemandAfterYears(GameState game, TransferPurchase purchase, int years)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(purchase);
        return purchase.Buyer.Level >= 5
            ? null
            : ComputedDemandThirds(game, purchase.Buyer, purchase.Player, years, purchase.Salary * 3, purchase) / 3;
    }

    /// <summary>
    /// Forderung in Drittel-DM unabhängig vom Level. [ORIGINAL] 0x4A81B–0x4A9A1 rechnet ohne Levelabfrage (einzige Abfrage von
    /// DGROUP 0xED8 in 0x4A9DB, nur für das Füllen des Feldes) und schreibt die Drittel ungeteilt ins Gehaltsfeld; die Anzeige
    /// teilt durch 3 (0x99F:0x02D8).
    /// </summary>
    private static int ComputedDemandThirds(GameState game, Manager manager, Player p, int years, int currentSalaryThirds,
        TransferPurchase? purchase)
    {
        var club = game.Clubs[manager.ClubIndex];
        var value = SalaryThirds(game, manager, p, purchase);
        // [ORIGINAL] Alter aus Kaderplatz 3 des Managers (0x4A93F). A125: Players ist die Platzfolge des Originals (Start
        // Torhüter/Abwehr/Sturm, Kauf nach Spielerart einsortiert Datei 0x42D55 (Stürmer hinten FILE07), Verkauf rückt
        // auf FILE26 Datei 0x425B6, Saisonwechsel unverändert FILE22/FILE23: Platz 3 = DOLL p23 in beiden).
        var age = club.Players.Count > 3 ? club.Players[3].Age : p.Age;
        return ContractRules.DemandThirds(value, game.ContractTurnFactor, game.ContractSeasonRemaining, years,
            game.AfterSeasonEnd, age, currentSalaryThirds);
    }

    /// <summary>
    /// „Mach' ich!“ im Verhandlungsdialog. [ORIGINAL] Datei 0x4AB66–0x4AD7A: mehr als 4 Jahre → <see cref="NegotiationResult.TooLong"/>;
    /// steht die vom Dialog gefüllte Forderung im Gehaltsfeld (<paramref name="demandFilled"/>, nur nach Eingabe der Laufzeit
    /// und ohne spätere Gehaltseingabe) → angenommen; ebenso ohne Eingaben bzw. bei gleicher Laufzeit und mindestens gleichem
    /// Gehalt; kürzere Laufzeit → <see cref="NegotiationResult.TooShort"/>; sonst entscheidet 0x49A3B
    /// (<see cref="ContractRules.Accepts"/>), abgelehnt → <see cref="NegotiationResult.NotInterested"/>. Scheitert die
    /// Verhandlung, ist der Spieler random(10, 18) Tage gesperrt (0x4AD3E). [ORIGINAL]: Würfe der
    /// Annahme (Datei 0x49A3B–0x49D35) und der Sperre (Datei 0x4AD3E) aus dem gemeinsamen Strom <see cref="GameState.OriginalRandom"/>
    /// (vorher ContractRandom).
    /// </summary>
    /// <param name="years">eingegebene Laufzeit, 0 = nicht eingegeben.</param>
    /// <param name="salary">Gehalt im Feld in DM, 0 = nicht eingegeben.</param>
    public static NegotiationResult Negotiate(GameState game, Manager manager, Player p, int years, int salary, bool insured,
        bool demandFilled)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(p);
        if (salary < 0 || years < 0)
            return NegotiationResult.Unfair;
        // Eingaben setzen im Original das Anklicken der Felder voraus, das Leihe, Ruhestand und Sperre schon abweist.
        if ((years != 0 || salary != 0) && Availability(game, p) is { } refusal)
            return refusal;
        var (result, newYears, newSalaryThirds) = NegotiateTerms(game, manager, p, CurrentYears(p), p.MonthlySalaryThirds, years,
            salary, demandFilled);
        // Prämie vor dem neuen Gehalt: das Original rechnet sie beim Umschalten im Fenster (0x4AA9C), vor „Mach' ich!“.
        ApplyInsurance(game, manager, p, insured, result == NegotiationResult.Accepted, lockOnFailure: true);
        if (result == NegotiationResult.Accepted)
        {
            p.ContractYears = newYears;
            p.MonthlySalaryThirds = newSalaryThirds;
        }
        else
            p.NegotiationLock = ContractRules.LockDays(game.OriginalRandom);
        return result;
    }

    /// <summary>
    /// Verhandlung ohne Prüfung der Verfügbarkeit gegen einen gegebenen Vertrag (<paramref name="current"/> Jahre,
    /// <paramref name="currentSalaryThirds"/> Drittel-DM); ändert den Spieler nicht. Liefert den neuen Vertrag (Gehalt in Drittel-DM),
    /// wenn er steht. Gemeinsamer Kern von <see cref="Negotiate"/> und dem Kauf (<see cref="TransferMarket.Sign"/>, Datei 0x4786A
    /// ruft denselben Dialog). [ORIGINAL] Das Gehaltsfeld des Dialogs hält Drittel-DM: eine Eingabe steht dort als DM · 3, die
    /// gefüllte Forderung ungeteilt (0x4A9DB); „Mach' ich!“ vergleicht und übernimmt das Feld in Drittel (0x4AB66–0x4AD7A).
    /// </summary>
    /// <param name="salary">eingegebenes Gehalt in DM, 0 = nicht eingegeben.</param>
    internal static (NegotiationResult Result, int Years, int SalaryThirds) NegotiateTerms(GameState game, Manager manager,
        Player p, int current, int currentSalaryThirds, int years, int salary, bool demandFilled,
        TransferPurchase? purchase = null)
    {
        if (salary < 0 || years < 0)
            return (NegotiationResult.Unfair, 0, 0);
        // Gefüllt und unverändert hält das Feld die Forderung ungeteilt; angezeigt (und übergeben) ist sie / 3.
        var demandThirds = demandFilled && years != 0
            ? ComputedDemandThirds(game, manager, p, years, currentSalaryThirds, purchase)
            : (int?)null;
        var fieldThirds = demandThirds is { } d && d / FinanceRules.ThirdsPerMark == salary
            ? d
            : checked(salary * FinanceRules.ThirdsPerMark);
        // [ORIGINAL] 0x4A9A1: Nach dem Saisonende schreibt der Dialog Forderung und Laufzeit
        // auf jedem Level sofort in den Kaderplatz; „Mach' ich!“ vergleicht danach mit diesen Werten (0x4ABD1–0x4AC75).
        // [ORIGINAL] 0x4AD3E→0x4AD54: Bei Ablehnung und Abbruch stellt das Original die beim Öffnen gesicherten Werte zurück
        // (0x4A239–0x4A25F) – das Remake ändert den Spieler dann gar nicht.
        if (game.AfterSeasonEnd && years != 0)
            (current, currentSalaryThirds) =
                (years, ComputedDemandThirds(game, manager, p, years, currentSalaryThirds, purchase));
        var result = Decide(game, manager, p, current, currentSalaryThirds, years, fieldThirds, demandFilled, purchase);
        return (result, years == 0 ? current : years, fieldThirds == 0 ? currentSalaryThirds : fieldThirds);
    }

    /// <summary>
    /// Laufzeit, mit der der Dialog rechnet: die bisherige, bei einem Verlängerungsangebot des Spielers die angebotene.
    /// [ORIGINAL] Kaderplatz +0x18 &gt; 99 (Angebot, Tagesablauf) → beim Öffnen +0x0B = +0x18 − 100 (Datei 0x4A3AF); „Mach'
    /// ich!“ ohne Eingaben nimmt das Angebot damit zum bisherigen Gehalt an.
    /// </summary>
    /// <remarks>[ORIGINAL] Ein offenes Angebot verfällt mit random(0, 5) = 0 je Lauf (Datei 0x0767A–0x076E3, Transfer.Squads.cs); das Angebot gilt nur, solange
    /// der Spieler im letzten Vertragsjahr ist. Am Saisonende (Laufzeit 0, Angebot 1 Jahr) ist es das Angebot +0x18 = 101 des
    /// Originals (Datei 0x27D15, <see cref="GameState.IsRenewalPending"/>).</remarks>
    public static int CurrentYears(Player p) =>
        p.Notice == ContractNotice.Offered && p.ContractYears <= 1 ? p.NoticeYears : p.ContractYears;

    private static NegotiationResult Decide(GameState game, Manager manager, Player p, int current, int currentSalaryThirds,
        int years, int salaryThirds, bool demandFilled, TransferPurchase? purchase)
    {
        if (years > ContractRules.MaxYears)
            return NegotiationResult.TooLong;
        var accept = demandFilled
                     || years == 0 && (salaryThirds == 0 || current == 0)
                     || years == current && salaryThirds >= currentSalaryThirds;
        var y = years == 0 ? current : years;
        var s = salaryThirds == 0 ? currentSalaryThirds : salaryThirds;
        if (y < current)
            return NegotiationResult.TooShort;
        if (accept)
            return NegotiationResult.Accepted;
        var value = SalaryThirds(game, manager, p, purchase);
        return ContractRules.Accepts(current, currentSalaryThirds, y, s, value, game.ContractSeasonRemaining,
            game.AfterSeasonEnd, p.Age, game.OriginalRandom)
            ? NegotiationResult.Accepted
            : NegotiationResult.NotInterested;
    }

    /// <summary>Meldung zum Ergebnis einer Verhandlung mit diesem Spieler (Zeilen wie im Original, 0x120:0x4D).</summary>
    public static string[] Message(NegotiationResult result, Player p) => result switch
    {
        NegotiationResult.NotWilling => [p.Name, "ist im Moment", "nicht verhandlungs-", "bereit."],
        NegotiationResult.Retiring => [p.Name, "wird sich mit", "Ablauf des Vertrages", "zur Ruhe setzen."],
        NegotiationResult.Loaned => [p.Name, "ist leider von", p.Loan?.Origin.Name ?? "", "nur ausgeliehen."],
        NegotiationResult.NotInterested => [p.Name, "ist nicht an", "Ihrem Angebot", "interessiert."],
        NegotiationResult.TooShort => ["So dumm", "ist", p.Name, "leider nicht..."],
        NegotiationResult.TooLong => ["SOOOO lange", "verpflichtet", "sich kein", "Eishockey-Spieler !"],
        NegotiationResult.Accepted => [],
        _ => ["Dieser Betrag ist", "nicht erlaubt (unfair) !"],
    };
}
