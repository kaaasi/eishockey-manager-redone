namespace EishockeyManager.Core;

/// <summary>
/// Eigentümer einer Leihe bis zum Saisonende. Laufzeit, Gehalt und Versicherung halten den Stammvertrag beim Verleiher fest; die
/// Rückkehr nimmt seit A115 den Leihvertrag mit (Kopie des Kaderplatzes, <see cref="SeasonModule.StartNextSeason"/>), die Felder bleiben
/// nur für das Spielstandsschema.
/// </summary>
/// <param name="Origin">Verein, von dem der Spieler kommt (Kaderplatz +0x0C, Datei 0x47920). Bei einer Leihe vom Markt der Verein des
/// Poolsatzes, auch der eines Managers oder der eigene.</param>
/// <param name="FromMarket">Leihe vom Computermarkt: Pool +0x1A bleibt 4 (Datei 0x479B9–0x479C5), der Spieler gehört keinem Manager und ist am
/// Saisonende frei (Datei 0x275F1–0x275FF).</param>
public sealed record PlayerLoan(Club Origin, int ContractYears, int MonthlySalary, bool Insured, bool FromMarket = false)
{
    /// <summary>Manager-Verein, dem der verliehene Spieler gehört, sonst null.</summary>
    public Club? Owner => FromMarket ? null : Origin;

    /// <summary>Darf ein Spieler im Kader von <paramref name="club"/> diesen Leihvertrag tragen? Vom Markt auch mit dem eigenen Verein.</summary>
    internal bool IsValidIn(Club club) => FromMarket || Origin != club;
}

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
    public int ContractYears { get; private set; }

    internal void SetContractYears(int value) => ContractYears = value;

    /// <summary>Monatliches Gehalt in Drittel-DM ([ORIGINAL] Kaderplatz +0x28, 32 Bit).</summary>
    public int MonthlySalaryThirds { get; private set; }

    internal void SetMonthlySalaryThirds(int value) => MonthlySalaryThirds = value;

    /// <summary>
    /// Monatliches Gehalt in DM (Spalte WERT, „Monatliches Gehalt des Spielers“): <see cref="MonthlySalaryThirds"/> / 3 wie die
    /// Anzeige des Originals; Setzen nimmt ganze DM.
    /// </summary>
    public int MonthlySalary
    {
        get => MonthlySalaryThirds / FinanceRules.ThirdsPerMark;
        private set => MonthlySalaryThirds = checked(value * FinanceRules.ThirdsPerMark);
    }

    internal void SetMonthlySalary(int value) => MonthlySalary = value;

    /// <summary>
    /// Versicherungsprämie in Drittel-DM je Monat ([ORIGINAL] Kaderplatz +0x30); 0 = nicht versichert. Im Verhandlungsfenster
    /// Wert(Gehalt) / 2 (Datei 0x4AA9C, <see cref="Contracts.InsuranceOffer"/>); monatlich mit den Gehältern abgerechnet
    /// (0x3E8DC); Leistung bei Verletzungen <see cref="TransferModule.PayInsurance"/>.
    /// </summary>
    public int InsurancePremiumThirds { get; private set; }

    internal void SetInsurancePremiumThirds(int value) => InsurancePremiumThirds = value;

    /// <summary>Versicherungsprämie in DM (<see cref="InsurancePremiumThirds"/> / 3); Setzen nimmt ganze DM.</summary>
    public int InsurancePremium
    {
        get => InsurancePremiumThirds / FinanceRules.ThirdsPerMark;
        private set => InsurancePremiumThirds = checked(value * FinanceRules.ThirdsPerMark);
    }

    internal void SetInsurancePremium(int value) => InsurancePremium = value;

    /// <summary>
    /// Kaderplatz +0x2C Bit 31: Versicherung im Verhandlungsfenster abgeschlossen. [ORIGINAL] Datei 0x4AB73–0x4AB8D setzt das Bit
    /// bei „Mach' ich!“, wenn das Fenster die Versicherung neu eingeschaltet hat – vor der Prüfung des Ergebnisses, also auch
    /// bei einer gescheiterten Verhandlung (die Prämie wird dann zurückgesetzt, 0x4AD54, das Bit nicht). Danach lässt sich die
    /// Versicherung nicht mehr umschalten (0x4AA74).
    /// </summary>
    public bool InsuranceLocked { get; private set; }

    internal void SetInsuranceLocked(bool value) => InsuranceLocked = value;

    /// <summary>
    /// Versichert (Anzeige „(v)“ hinter der Vertragsdauer, em.exe 0x42410: +0x30 ≠ 0). Setzen ohne bekannte Prämie:
    /// [APPROX] <see cref="Contracts.LegacyInsurancePercent"/> % des Gehalts (bisheriges Modell; Aufrufer ohne Spielstand).
    /// </summary>
    public bool Insured
    {
        get => InsurancePremium > 0;
        private set => InsurancePremium = !value ? 0
            : InsurancePremium > 0 ? InsurancePremium
            : Math.Max(1, MonthlySalary * Contracts.LegacyInsurancePercent / 100);
    }

    internal void SetInsured(bool value) => Insured = value;

    /// <summary>
    /// Ausgeliehener Spieler („ (ausgeliehen)“) – am Saisonende zurück zum verleihenden Manager bzw. frei, wenn er vom Markt
    /// (Computerverein) geliehen war (A115).
    /// </summary>
    public bool OnLoan { get; private set; }

    public PlayerLoan? Loan { get; private set; }

    /// <summary>Setzt Leihkennzeichen und Leihvertrag gemeinsam.</summary>
    internal void SetLoan(bool onLoan, PlayerLoan? loan)
    {
        OnLoan = onLoan;
        Loan = loan;
    }

    /// <summary>Ende des Vertrags: Laufzeit, Gehalt, Versicherung und deren Sperre auf 0.</summary>
    internal void ClearContract()
    {
        ContractYears = 0;
        MonthlySalary = 0;
        Insured = false;
        InsuranceLocked = false;
    }

    /// <summary>
    /// Verhandlungssperre in Tagen (Kaderplatz +0x18, Werte 1–99): nach einer gescheiterten Verhandlung random(10, 18)
    /// (<see cref="ContractRules.LockDays"/>), täglich um 1 herunter. 0 = keine Sperre.
    /// </summary>
    public int NegotiationLock { get; private set; }

    internal void SetNegotiationLock(int value) => NegotiationLock = value;

    private Club? _unsolicitedOffer;

    /// <summary>
    /// Unaufgefordertes Angebot eines Vereins (Kaderplatz +0x09 Bit 0x40, Verein in +0x16), sonst null. Gesetzt im Tagesablauf
    /// (<see cref="TransferModule.RollUnsolicitedOffers"/>), gelöscht beim Anklicken (<see cref="TransferModule.OpenUnsolicitedOffer"/>).
    /// Der Verein bleibt als <see cref="OfferClubResidue"/> stehen (SquadResidue.cs).
    /// </summary>
    public Club? UnsolicitedOffer
    {
        get => _unsolicitedOffer;
        private set
        {
            _unsolicitedOffer = value;
            if (value is not null)
                SetOfferClubResidue(value);
        }
    }

    internal void SetUnsolicitedOffer(Club? value) => UnsolicitedOffer = value;

    /// <summary>Ankündigung im letzten Vertragsjahr (nur Spieler der Manager-Vereine), bis zum Saisonwechsel.</summary>
    public ContractNotice Notice { get; private set; }

    /// <summary>Bei <see cref="ContractNotice.Offered"/>: angebotene Gesamtlaufzeit („von 1 auf n Jahre“).</summary>
    public int NoticeYears { get; private set; }

    /// <summary>Setzt die Ankündigung; <see cref="NoticeYears"/> bleibt.</summary>
    internal void SetNotice(ContractNotice notice) => Notice = notice;

    /// <summary>Setzt die Ankündigung mit der angebotenen Laufzeit.</summary>
    internal void SetNotice(ContractNotice notice, int years)
    {
        Notice = notice;
        NoticeYears = years;
    }

    /// <summary>„2 Jahre“, „1 Jahr“.</summary>
    public static string YearsText(int years) => years == 1 ? "1 Jahr" : $"{years} Jahre";

    /// <summary>Spalte V.DAUER: „2 Jahre“, mit Versicherung „4 Jahre(v)“ (ohne Vertrag zeigt die Liste „kein V.“, <c>ContractsScreen</c>).</summary>
    public string ContractText => YearsText(ContractYears) + (Insured ? "(v)" : "");
}

public sealed partial class SquadModule
{
    // Vor jeder Mutation des Saisonwechsels prüfen: Ein boolesches Leihflag allein reicht nicht zur Rückgabe.
    internal void ValidateSeasonSquads()
    {
        var players = _game.Clubs.SelectMany(c => c.Players).ToArray();
        if (players.Distinct().Count() != players.Length)
            throw new InvalidOperationException("Ein Spieler steht in mehreren Kadern.");
        foreach (var club in _game.Clubs)
            foreach (var player in club.Players)
                if (player.OnLoan != (player.Loan is not null)
                    || player.Loan is { } loan && (!_game.Clubs.Contains(loan.Origin) || !loan.IsValidIn(club)))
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
    /// (Laufzeit 0) bleiben bis zur Verhandlung in der neuen Saison im Kader (<see cref="TransferModule.BeginExpiredRenewals"/>).
    /// </remarks>
    internal void EndSquadSeason()
    {
        var market = _game.Transfers.TransferMarket;
        SeasonModule.SeasonEndObserver?.Invoke(SeasonModule.SeasonEndCheckpoint.SquadRun, _game);
        var managed = _game.Managers.Select(m => m.ClubIndex).ToHashSet();
        // Kadergröße je Position vor dem Wechsel: Computervereine füllen höchstens bis dahin wieder auf.
        var before = _game.Clubs.Where(c => c.Players.Count > 0 && !managed.Contains(c.Index)).ToDictionary(c => c,
            c => Enum.GetValues<Formats.PlayerRole>().ToDictionary(r => r, r => c.Players.Count(p => p.Role == r)));

        _game.Transfers.AgeFreeAgents();
        if (!_game.National.WorldOnly)
            market.CountDownMarketContracts(); // Datei 0x27500 auch in den Markt-Plätzen (Transfer.MarketSlot.cs)
        // Snapshot vor Rückgaben: Vereinsreihenfolge darf keinen Spieler zweimal altern lassen. A091/A380: Die nicht verkauften
        // eigenen Spieler auf der Transferliste altern wie alle Kaderspieler und kehren unten in den Kader zurück.
        var listed = new HashSet<Player>(ReferenceEqualityComparer.Instance);
        var clubs = _game.Clubs;
        var players = clubs.Where(c => !_game.National.WorldOnly || !managed.Contains(c.Index))
            .SelectMany(c => c.Players.Select(p => (Club: c, Player: p))).ToList();
        foreach (var club in clubs)
            foreach (var listing in market.OwnListingsOutsideSquad(club).ToList())
            {
                // Der Verein des letzten Gebots (+0x16) bleibt im kopierten Platz stehen (Datei 0x274EB löscht nur +0x09 Bit 0x80).
                if (market.Bids.FirstOrDefault(b => b.Listing == listing) is { } bid)
                    listing.Player.SetOfferClubResidue(bid.Buyer);
                market.Unlist(listing, _game);
                listed.Add(listing.Player);
                players.Add((club, listing.Player));
                _game.Transfers.DropOpenMessage(listing.Player); // offene Meldung (Pool +0x1E) weg, Datei 0x274B9–0x274D6 → 0x4B270
                listing.Player.SetUnsolicitedOffer(null); // +0x09 &= 0x3F (Datei 0x274EB)
            }
        // ausgelaufene Verträge im Kader eines Managers werden am Saisonende verhandelt
        // (0x27D05). Im Modus „nur Weltkugel“ gibt es keine Vereinssaison und damit keine Verhandlung.
        var renewers = _game.National.WorldOnly ? [] : _game.Seasons.ActiveManagers.Select(m => m.ClubIndex).ToHashSet();
        var returns = new List<(Club Owner, Player Player)>();
        foreach (var (club, player) in players)
        {
            player.AgeOneYear();
            // [ORIGINAL] A1050: Die erste Schleife löscht in jedem Kaderplatz die Angebotsbits (+0x09 &= 0x3F, Datei 0x274EB) –
            // Gebot am Markt und unaufgefordertes Angebot – und mit Pool +0x1E die offene Meldung (0x4B270, Datei 0x274D6).
            if (managed.Contains(club.Index))
            {
                player.SetUnsolicitedOffer(null);
                _game.Transfers.DropOpenMessage(player);
            }
            // [ORIGINAL] Das Saisonende 0x26F20 lässt die Sperre +0x18 stehen (0x274E8–0x27539); nur der Durchlauf ohne
            // Halt (DGROUP 0x1DB, gibt es im Remake nicht) setzt sie bei 0x27534 auf 0. Sie zählt im Tagesablauf weiter herunter.
            var notice = player.Notice;
            player.SetNotice(ContractNotice.None, 0);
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
                player.SetLoan(false, null);
                if (loan.Owner is not { } lender || !managed.Contains(lender.Index))
                {
                    player.ClearContract();
                    if (market.EndMarketLoan(loan.Origin, player))
                        player.LeaveSquadForPool();
                    continue;
                }
                owner = lender;
                notice = ContractNotice.None; // +0x18 &= 0x7F (Datei 0x27665)
            }

            if (!_game.National.WorldOnly || !managed.Contains(club.Index))
                player.SetContractYears(Math.Max(0, player.ContractYears - 1));
            if (listed.Contains(player))
            {
                returns.Add((owner, player));
                if (notice == ContractNotice.Retiring)
                    notice = ContractNotice.None; // +0x18 &= 0x7F (Datei 0x27665)
            }
            if (!managed.Contains(owner.Index))
            {
                // Kader-KI statt der Überbrückung „Computervereine verlängern immer“ aus Welle B.
                _game.Transfers.ComputerContractDecision(owner, club, player);
                if (_game.Transfers.RetiredPlayers.Contains(player))
                    continue;
            }
            else if (player.ContractYears == 0 && notice == ContractNotice.Retiring)
            {
                // „… wird sich mit Ablauf des Vertrages zur Ruhe setzen.“ – angekündigt im letzten Vertragsjahr. [ORIGINAL] A1050:
                // Das Laufbahnende liegt in der Poolschleife im Zug des Managers (Datei 0x278AB–0x279D6, RunSquadPlace) mit
                // Neuanlage des Platzes; bis dahin bleibt der Spieler mit Laufzeit 0 im Kader und kommt nicht in die Verhandlung.
                player.SetNotice(ContractNotice.Retiring);
                continue;
            }
            // A231: Das Ruhestand-Bit +0x18 & 0x80 bleibt über den Saisonwechsel stehen (0x26F20
            // setzt +0x18 nicht zurück); der Spieler hört erst bei Vertragsende auf (Datei 0x2787A).
            if (notice == ContractNotice.Retiring && player.ContractYears > 0 && managed.Contains(owner.Index))
                player.SetNotice(ContractNotice.Retiring);
            if (listed.Contains(player) || player.ContractYears == 0 && owner == club && renewers.Contains(owner.Index))
                continue; // Laufzeit 0: Verhandlung in der neuen Saison (BeginExpiredRenewals)
            if (owner != club)
                returns.Add((owner, player)); // auch mit Laufzeit 0: Verhandlung beim Stammverein nach dem Einsortieren
            else if (player.ContractYears == 0)
            {
                owner.RemovePlayer(player);
                player.SetMonthlySalary(0);
                player.SetInsured(false);
                player.SetInsuranceLocked(false);
                market.Release(owner, player);
            }
        }
        // [ORIGINAL] Rückkehr in Poolfolge (Schleife Datei 0x2743B–0x27674): Leihen und eigene Spieler vom Markt gemischt; die Folge
        // bestimmt den Platz unter Spielern gleicher Art.
        foreach (var (owner, player) in returns.OrderBy(r => market.PoolIndexOf(r.Player)))
        {
            if (listed.Contains(player))
            {
                market.ReturnListedPlayer(_game, owner, player);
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
            _ = SquadSlotRules.Roll(_game.OriginalRandom);
            PlayerFactory.InsertSlot(owner, player, managerSquad: true);
            owner.RenumberPlayers();
            market.SetPoolClub(player, owner);
            // [ORIGINAL] Die Verhandlungen laufen nach dem Einsortieren über alle Kaderplätze der Manager (Schleife ab Datei
            // 0x27B64), also auch für den Rückkehrer mit Laufzeit 0.
            if (player.ContractYears == 0 && !renewers.Contains(owner.Index))
            {
                owner.RemovePlayer(player);
                ReleaseWithoutContract(owner, player);
            }
        }
        _game.Transfers.RefillComputerSquads(before);
        _game.Transfers.LimitFreeAgents();
        CleanLineups();
        market.EndSeason(_game);
    }

    private void ReleaseWithoutContract(Club owner, Player player)
    {
        player.ClearContract();
        _game.Transfers.TransferMarket.Release(owner, player);
    }

    /// <summary>
    /// Neue Saison der Kader: ausgelaufene Verträge zur Verhandlung stellen. [ORIGINAL] Datei 0x27B64 ff. nach allen Managerzügen und
    /// dem Löschen der Saisonzähler, vor den neuen Namen (Datei 0x56467). Im Modus „nur Weltkugel“ keine Verhandlung.
    /// </summary>
    internal void BeginSquadRenewals()
    {
        if (_game.National.WorldOnly)
            return;
        _game.Transfers.RetireRemainingAtContractEnd(); // A1050: Rückfall ohne Poolplatz; sonst schon in der Poolschleife
        _game.Transfers.BeginExpiredRenewals();
    }
}

public sealed partial class Club
{
    /// <summary>
    /// Symbol 11 des Fensters „Saisonende“: Hört ein Spieler des Kaders jetzt auf? [ORIGINAL] Erste Poolschleife im Zug jedes Managers (Datei
    /// 0x27443–0x2748A): ein Kaderplatz mit Laufzeit 0 und angekündigtem Ruhestand (+0x0B = 0, +0x18 &amp; 0x80) oder ein Sportinvalide
    /// (+0x0D = 0xFF). Die Laufzeit zählt dieselbe Schleife im Zug von Manager 0 erst nach der Prüfung herunter (Datei 0x27500): Bei ihm
    /// zeigt das Original deshalb nur Sportinvaliden an, bei den übrigen Managern auch das Laufbahnende.
    /// </summary>
    internal bool HasCareerEnd => Players.Any(p => p.InjuredGames == PlayerInjuries.Permanent
        || p.ContractYears == 0 && p.Notice == ContractNotice.Retiring);
}
