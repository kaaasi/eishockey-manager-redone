using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Laufende Talentsuche des „Spions“.</summary>
public sealed class TalentSearch
{
    /// <summary>
    /// Restzähler (1 … 16). [ORIGINAL] Managersatz +0xEC (DGROUP 0x9747 + 0x1AF · Manager); 0 = keine Suche (im Remake
    /// <c>null</c> statt eines Objekts mit 0).
    /// </summary>
    public required int TicksLeft { get; set; }
}

public sealed partial class ManagerFinance
{
    /// <summary>Laufende Talentsuche oder null.</summary>
    public TalentSearch? TalentSearch { get; internal set; }

    /// <summary>„Preis:“ der Talentsuche in DM. [ORIGINAL] DGROUP 0x20D + 4 · Manager (siehe <see cref="TalentScout.StartPrice"/>).</summary>
    public long TalentPrice { get; internal set; } = TalentScout.StartPrice;
}

/// <summary>
/// Talentsuche nach em.exe: Start in der Transferliste (Datei 0x465F1), Preis im Tagesabschluss
/// (Datei 0x3ED01), Zähler und Ergebnis zweimal je Woche (Datei 0x06FA5), Talent aus dem Spielerpool (Datei 0x06D7F),
/// Grenze 28 eigene und verliehene Spieler (Datei 0x3CCEB).
/// </summary>
public sealed partial class FinanceModule
{
    /// <summary>„Preis:“ der Talentsuche (ohne Rabatt; „Rabatt:“ gehört zur Stadion-Rückfrage, Datei 0x1B187).</summary>
    public long TalentSearchPrice(Manager manager) => _game.Finance(manager).TalentPrice;

    /// <summary>
    /// Schickt den „Spion“ los (Knopf „Talent“, „Aber immer!“) und bezahlt sofort (Finanzbuch „Talentsuche“).
    /// [ORIGINAL] Datei 0x4697D–0x46A10: nur wenn das Konto <b>größer</b> als der Preis ist (Vergleich 0x469A8–0x469B7), sonst
    /// „Sie haben nicht / genug Geld !“; Zähler = random(3, 10), mit random(0, 3) = 0 zusätzlich + 6. Eine Prüfung des Kaders
    /// gibt es beim Start nicht (A246; die Grenze 28 greift erst beim Ergebnis).
    /// [ABWEICHUNG] Das Original zieht den Preis direkt vom Konto ab (Datei 0x469CA); das Remake bucht ihn als Ausgabe
    /// („Talentsuche“), weil echte Ausgaben nur über <see cref="GameState.Book"/> laufen (AGENTS.md).
    /// </summary>
    internal TalentSearchStart StartTalentSearch(Manager manager)
    {
        var finance = _game.Finance(manager);
        if (finance.TalentSearch is not null)
            return TalentSearchStart.AlreadyRunning;
        var price = TalentSearchPrice(manager);
        if (manager.Money <= price)
            return TalentSearchStart.NotEnoughMoney;
        _game.Book(manager, FinanceCategory.Talentsuche, -price);
        var ticks = TransferRules.Random16(_game.OriginalRandom, TalentScout.MinTicks, TalentScout.MaxTicks);
        if (TransferRules.Random16(_game.OriginalRandom, 0, 3) == 0)
            ticks += TalentScout.ExtraTicks;
        finance.TalentSearch = new TalentSearch { TicksLeft = ticks };
        return TalentSearchStart.Started;
    }

    /// <summary>
    /// Neuer Preis der Talentsuche im Tagesabschluss an den Angebotstagen (<see cref="SponsorRules.IsOfferDay"/>), direkt nach
    /// den Werbeangeboten des Managers. [ORIGINAL] Datei 0x3EEAB–0x3EF4E: mit random(0, 1) ≠ 0 Preis = 60.000 + 10.000 ·
    /// random(0, 10) DM (<see cref="TalentScout.PriceBase"/>).
    /// </summary>
    private void RollTalentSearchPrice(Manager manager)
    {
        if (TransferRules.Random16(_game.OriginalRandom, 0, 1) == 0)
            return;
        _game.Finance(manager).TalentPrice = TalentScout.PriceBase
            + TalentScout.PriceStep * TransferRules.Random16(_game.OriginalRandom, 0, TalentScout.PriceSteps);
    }

    /// <summary>
    /// Zähler und Ergebnis der Talentsuche aller Manager an den Takttagen (<see cref="TalentScout.IsTick"/>).
    /// [ORIGINAL] Datei 0x06FA5 je Manager: Zähler 0 → nichts; sonst −1, und erst bei 0 das Ergebnis: Erfolg, wenn
    /// random(0, <see cref="TalentScout.SuccessDie"/>) = 0. Misserfolg: „Ihr Talentspäher gibt die / Suche ohne Erfolg auf...
    /// Pech...“ (DGROUP 0xC98/0xC9C). Erfolg: s = random(40, 90), Talent nach <see cref="JoinScoutedTalent"/>; kommt keins
    /// (Grenze 28), gibt es keine Nachricht, sonst „Ihre Talentsuche war ein Erfolg. / Ein junger Spieler stößt zu Ihrem
    /// Kader.“ (DGROUP 0xC90/0xC94). Der Schalter DGROUP 0x4860 (sofortiges Ende) ist immer 0 und fehlt im Remake.
    /// </summary>
    internal void DailyTalentSearch(int day)
    {
        if (!TalentScout.IsTick(day))
            return;
        foreach (var manager in _game.Managers)
        {
            var finance = _game.Finance(manager);
            if (finance.TalentSearch is not { } search || --search.TicksLeft > 0)
                continue;
            finance.TalentSearch = null;
            if (TransferRules.Random16(_game.OriginalRandom, 0, TalentScout.SuccessDie(manager.Level)) != 0)
            {
                Notify(manager, "Ihr Talentspäher gibt die", "Suche ohne Erfolg auf... Pech...");
                continue;
            }
            var s = TransferRules.Random16(_game.OriginalRandom, TalentScout.MinStrength, TalentScout.MaxStrength);
            if (JoinScoutedTalent(manager, s) is not null)
                Notify(manager, "Ihre Talentsuche war ein Erfolg.", "Ein junger Spieler stößt zu Ihrem Kader.");
        }
    }

    /// <summary>
    /// Spieler im Besitz des Managers: der eigene Kader ganz, dazu die an andere Vereine verliehenen und die eigenen Spieler auf
    /// dem Markt. [ORIGINAL] Datei 0x3CCEB: alle belegten Plätze des eigenen Satzes, aus den Sätzen der anderen Manager und des
    /// Markts (Satz 4) die Plätze mit Poolbesitzer +0x1A = Manager. Im Remake steht ein verliehener Spieler mit
    /// <see cref="PlayerLoan.Owner"/> = eigener Verein im fremden Kader; ein eigener Spieler auf dem Markt steht seit A380 außerhalb
    /// des Kaders (<see cref="TransferMarket.OwnListingsOutsideSquad"/>, Pool +0x1A bleibt Manager, Datei 0x470C4) und zählt
    /// mit (F089; bis dahin fehlte er).
    /// </summary>
    public int OwnedPlayers(Manager manager)
    {
        var club = _game.Clubs[manager.ClubIndex];
        return club.Players.Count
            + _game.Clubs.Where(c => c != club).Sum(c => c.Players.Count(p => p.Loan?.Owner == club))
            + _game.Transfers.TransferMarket.OwnListingsOutsideSquad(club).Count();
    }

    /// <summary>
    /// Talent der erfolgreichen Suche in den Kader des Managers (oder null, wenn er schon 28 Spieler besitzt).
    /// [ORIGINAL] Datei 0x06D7F(m, s, 80): Poolindex random(1, 179), bis Besitzer +0x1A = 6 (frei); Pool +0x19 = 0; Alter
    /// random(18, 21); Form +0x17 = random(45, 55); Technik +0x16 und Kondition +0x15 je random(s − 5, s + 1) (in dieser
    /// Reihenfolge); Verein +0x1D = Verein des Managers; Kaderplatz über 0x42CB1 (Energie +0x13 = random(80, 120), Datei
    /// 0x42E4C; Kondition/Technik/Form aus Pool +0x15–0x17, Datei 0x42EC3–0x42F06); Besitzer = Manager; Kaderplatz +0x19 =
    /// random(3, 12) · 16 + random(3, 12); Gehalt +0x28 = Wert(Gehalt) · 80 / 100; Preis +0x2C = Wert(Preis); Laufzeit +0x0B =
    /// random(2, 3). Name, Talent (+0x12) und Rolle bleiben die des Poolspielers.
    /// (A388, A675): Alle Würfe der Funktion ziehen in dieser Reihenfolge aus dem gemeinsamen Strom
    /// <see cref="GameState.OriginalRandom"/> – Poolindex (Datei 0x06DAE), Alter, Form, Technik, Kondition (0x06DE9–0x06E62), Energie und
    /// Tendenz in 0x42CB1 (Aufruf Datei 0x06EB9; 0x42E4C, 0x42E6B → 0x4907A), +0x19 (0x06F02, 0x06F16), Laufzeit (0x06F80).
    /// A827: [ORIGINAL] +0x28 = Wert(Gehalt) · Prozent / 100 (Datei 0x06F27–0x06F5A, 0x14C7:0x70 Art 1), dann
    /// +0x2C = Wert(Preis) (Datei 0x06F5E–0x06F74, Art 0; <see cref="Player.PurchasePrice"/>, Listenpreis beim Verkauf); beide
    /// ohne Zufall. Die Belastung random(80, 120) ist nicht begrenzt (<see cref="Player.Strain"/>). Die Platzsuche (Datei 0x06DAE)
    /// wiederholt ohne Grenze, bis ein freier Platz fällt. [ABWEICHUNG] Hat der Pool keinen freien Platz (Original: Endlosschleife) oder
    /// keinen Pool (Spielstände vor Schema 22), erzeugt das Remake einen neuen Spieler (<see cref="PlayerFactory.TalentName"/>,
    /// Rolle zufällig).
    /// </summary>
    internal Player? JoinScoutedTalent(Manager manager, int s) => JoinScoutedTalent(manager, s, TalentScout.SalaryPercent);

    /// <summary>
    /// Wie <see cref="JoinScoutedTalent(Manager, int)"/> mit dem dritten Argument von 0x06D7F: Gehalt = Wert(Gehalt) ·
    /// <paramref name="salaryPercent"/> / 100 (Talentsuche 80, Jugend am Saisonende 60; Datei 0x06F27–0x06F5A).
    /// </summary>
    private Player? JoinScoutedTalent(Manager manager, int s, int salaryPercent)
    {
        if (OwnedPlayers(manager) >= TalentScout.MaxOwned)
            return null;
        var random = _game.OriginalRandom; // [ORIGINAL] ein Generator (0x99F:0x847) für alle Würfe von 0x06D7F, siehe oben
        var club = _game.Clubs[manager.ClubIndex];
        var slot = DrawFreePoolSlot(random);
        var p = slot?.Player ?? NewTalent(random);
        if (slot is not null)
        {
            slot.Owner = PoolOwner.Taken;
            slot.Club = club.Index;
            if (p.Id == 0)
                _game.Squads.AssignPlayerId(p);
        }
        PlayerFactory.ApplyScoutedTalentValues(p, s, random);
        PlayerFactory.Join(club, p, contractYears: Contracts.MinYears, loan: false);
        // [ORIGINAL] Talentsuche ruft 0x42CB1 für den Managerkader (Datei 0x06EB9 in 0x06D7F): einsortiert nach Spielerart
        // (managerSquad = Vorgabe true; Test KaderStartRunde14Tests).
        // [ORIGINAL] Belastung des neuen Kaderplatzes random(80, 120) (Datei 0x42E4C–0x42E5E; A184).
        p.SetStrain(TransferRules.Random16(random, PlayerFactory.StartStrainMin, PlayerFactory.StartStrainMax));
        // A134: [ORIGINAL] 0x42CB1 ruft nach der Energie 0x4907A (Datei 0x42E6B): Tendenz und Steuerbyte.
        p.RollTrend(random);
        // [ORIGINAL] Kaderplatz +0x19 = random(3, 12) · 16 + random(3, 12) (Datei 0x06F02–0x06F23), oberes Halbbyte zuerst.
        HiddenSkills.Roll(p, random);
        p.SetMonthlySalary(Math.Max(Contracts.MinSalary,
            Contracts.ValueSalary(_game, manager, p) * salaryPercent / 100));
        p.SetPurchasePrice(Contracts.ValuePrice(_game, manager, p)); // A827: [ORIGINAL] +0x2C = Wert(Preis), Datei 0x06F5E–0x06F74
        p.SetContractYears(TransferRules.Random16(random, 2, 3));
        return p;
    }

    /// <summary>
    /// Jugend rückt am Saisonende in den Kader: je aktivem Manager n = random(0, 2), mit random(0, 1) ≠ 0 n = 0; ist das
    /// Jahr des 29. April größer als 1994, kommen n Spieler nach <see cref="JoinScoutedTalent(Manager, int, int)"/> mit der
    /// Stärke der Junioren als s und 60 % Gehalt (Grenze 28 eigene Spieler wie bei der Talentsuche).
    /// [ORIGINAL] Fenster „Saisonende“ 0x26F20 in der Managerschleife, Datei 0x2728C–0x27320: Zufall Datei 0x27293/0x272A4,
    /// Jahr DGROUP 0x5A18 (32 Bit) &gt; 0x7CA (Datei 0x272B4–0x272C3), Aufruf 0x20:0x89F = 0x06D7F(m, Junioren-Stärke DGROUP
    /// 0xA077 + 0x15 · m, 60) (Datei 0x272D8–0x272F6), je Erfolg Ereignissymbol 9 (Datei 0x27302–0x2730F: 0x06CA6 mit Symbol 9
    /// an der nächsten Stelle di). Keine Modusprüfung. Die Junioren-Stärke ist schon nach dem Saisonwechsel der Jugendteams
    /// (0x3A13B über Datei 0x55889, vor 0x5645D). Ein Neuer von Manager 0 altert und zählt seinen Vertrag mit allen
    /// Kaderplätzen in derselben Schleife herunter (Datei 0x274A7, 0x27500, nur im Zug von Manager 0); die der übrigen Manager nicht.
    /// (Ereignissymbol 9): Das Remake ruft dies am 29. April aus <see cref="SeasonModule.FinishSeason"/> je Manager nach
    /// den Prämien und vermerkt je Neuzugang <see cref="SeasonEvent.YouthJoined"/>; Altern und Herunterzählen folgen in
    /// <see cref="SquadModule.EndSquadSeason"/>. Das Original zieht die beiden Zufallszahlen auch 1994; das Remake ebenso.
    /// </summary>
    /// <param name="manager">Manager, dessen Kader die Jugend bekommt.</param>
    /// <param name="aprilYear">Jahr des 29. April der abgelaufenen Saison (DGROUP 0x5A18).</param>
    /// <returns>Die neuen Spieler.</returns>
    internal List<Player> JoinSeasonEndYouth(Manager manager, int aprilYear)
    {
        var joined = new List<Player>();
        var random = _game.OriginalRandom;
        var count = TransferRules.Random16(random, 0, SeasonEndYouth.MaxCount);
        if (TransferRules.Random16(random, 0, 1) != 0)
            count = 0;
        if (aprilYear <= SeasonEndYouth.LastYearWithout)
            return joined;
        var s = _game.Finance(manager).Youth[(int)YouthTeamKind.Junioren].Strength;
        for (var i = 0; i < count; i++)
            if (JoinScoutedTalent(manager, s, SeasonEndYouth.SalaryPercent) is { } p)
                joined.Add(p);
        return joined;
    }

    /// <summary>Jugend am Saisonende für alle aktiven Manager in Managerreihenfolge (<see cref="JoinSeasonEndYouth(Manager, int)"/>).</summary>
    /// <param name="aprilYear">Jahr des 29. April der abgelaufenen Saison (DGROUP 0x5A18).</param>
    /// <returns>Die neuen Spieler in Managerreihenfolge.</returns>
    internal List<Player> JoinSeasonEndYouth(int aprilYear) =>
        _game.Seasons.ActiveManagers.SelectMany(m => JoinSeasonEndYouth(m, aprilYear)).ToList();

    private PoolSlot? DrawFreePoolSlot(RandomSource random)
    {
        var pool = _game.Transfers.TransferMarket.Pool;
        if (pool.Count == 0)
            return null;
        var last = _game.Transfers.TransferMarket.PoolLayout.LeagueLast;
        // A827: [ORIGINAL] Datei 0x06DAE: random(1, 179), bis der Platz frei ist – ohne Grenze. [ABWEICHUNG] Ohne freien Platz
        // zieht das Remake nicht (das Original hinge).
        var free = pool.Where(s => s.Index >= 1 && s.Index <= last).GroupBy(s => s.Index).Select(g => g.First())
            .Where(s => s.Owner == PoolOwner.Free).ToDictionary(s => s.Index);
        if (free.Count == 0)
            return null;
        while (true)
        {
            if (free.TryGetValue(TransferRules.Random16(random, 1, last), out var slot))
                return slot;
        }
    }

    private Player NewTalent(RandomSource random)
    {
        var role = (PlayerRole)TransferRules.Random16(random, 0, 2);
        var name = PlayerFactory.TalentName(_game.Clubs.SelectMany(c => c.Players).ToList(), random);
        var p = new Player { Name = name, Role = role };
        p.SetTalent(TransferRules.Random16(random, 0, 9));
        _game.Squads.AssignPlayerId(p);
        return p;
    }
}

/// <summary>Werte der Jugend am Saisonende (<see cref="FinanceModule.JoinSeasonEndYouth"/>).</summary>
public static class SeasonEndYouth
{
    /// <summary>Höchstzahl je Manager und Saison. [ORIGINAL] random(0, 2), Datei 0x2728C–0x27293.</summary>
    public const int MaxCount = 2;

    /// <summary>Bis zu diesem Jahr (einschließlich) kommt niemand. [ORIGINAL] Vergleich mit 0x7CA, Datei 0x272BD.</summary>
    public const int LastYearWithout = 1994;

    /// <summary>Gehalt in Prozent von Wert(Gehalt). [ORIGINAL] drittes Argument 60 an 0x06D7F, Datei 0x272D8–0x272DE.</summary>
    public const int SalaryPercent = 60;
}
