using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>Spielstand – Teil des Pakets „wettbewerbe“: Nationalteams, Bundestrainer, WM-Kader, Freundschaftsspiele.</summary>
public sealed partial class NationalModule
{
    private (int ConditionDefense, int TechniqueDefense, int ConditionAttack, int TechniqueAttack)? _germanyRatings;

    /// <summary>Bundestrainer dieser Saison oder null (Modus 1 ab dem Sprung zur WM, Modus 4 ab dem 13. April, Modus 2 nie).</summary>
    public NationalCoach? NationalCoach { get; internal set; }

    /// <summary>
    /// Länder in der Folge ihrer Sätze 52 … 63 (DGROUP 0x6AD … + 11): die gemischte Folge der WM <paramref name="worldCup"/>, ohne WM die des
    /// Imports, sonst die Indexfolge.
    /// </summary>
    internal IReadOnlyList<int> NationRecords(WorldCup? worldCup) =>
        worldCup?.NextOrder ?? worldCup?.Order ?? NationSlotOrder ?? [.. Enumerable.Range(NationalTeams.First, WorldCup.Teams)];

    /// <summary>
    /// Spielklasse eines Vereins oder Landes im Gehalt eines neuen Kaderplatzes. [ORIGINAL] Datei 0x34FD5 vergleicht die Satznummer: erst
    /// Sätze über DGROUP 0x6AD (52) zählen als Klasse 1, das Land im ersten Ländersatz also als Klasse 4 (Verlauf FILE94 TAG05, TAG45).
    /// </summary>
    internal int ValueClass(Club club) =>
        club.Index < NationalTeams.First ? CupClass.Of(club) : club.Index == NationRecords(_game.Cups.WorldCup)[0] ? 4 : 1;

    /// <summary>
    /// Länder in der Folge ihrer Sätze in der Spielvorbereitung, bevor die WM entsteht: Indexfolge nach der Mischung des Programmstarts
    /// ([ORIGINAL] Datei 0x43A17 → 0x35EDD; <paramref name="countryDraws"/> aus <see cref="OriginalStartMix.CountryDraws"/>).
    /// </summary>
    internal static IReadOnlyList<int> StartNationRecords(IReadOnlyList<int> countryDraws)
    {
        var records = Enumerable.Range(NationalTeams.First, WorldCup.Teams).ToList();
        Core.WorldCup.Mix(records, countryDraws);
        return records;
    }

    /// <summary>Kaderplätze des Satzes 5 (leer ohne Bundestrainer).</summary>
    internal IEnumerable<Player> CoachSlots => NationalCoach?.Squad.Select(m => m.Player) ?? [];

    /// <summary>Etat, den der Bundestrainer beim nächsten Amtsantritt bekommt (DM, im Original DGROUP 0x29C).</summary>
    public long NationalBudget { get; private set; } = NationalCoach.FirstBudget;

    /// <summary>
    /// Konto des Bundestrainers (DM). [ORIGINAL] Datei 0x554A6: Der Etat wird dem Konto des Nationalteam-Datensatzes
    /// (DGROUP 0xA055, Manager-Satz 4) gutgeschrieben, nicht dem Vereinskonto des Managers; Freundschaftsspiele
    /// werden von dort bezahlt (0x3BFC4). Ein Rest bleibt für den nächsten Amtsantritt stehen.
    /// </summary>
    public long NationalAccount { get; internal set; }

    /// <summary>
    /// Buchungen auf dem <see cref="NationalAccount"/> (Etat, Freundschaftsspiele), älteste zuerst. Die Summe ist der
    /// Kontostand, solange niemand das Konto direkt setzt (nur Tests)..
    /// </summary>
    internal List<NationalBooking> NationalBookings { get; } = [];

    /// <summary>Bucht einen Betrag auf das Nationalkonto und in <see cref="NationalBookings"/>.</summary>
    private void BookNational(NationalBookingKind kind, long amount)
    {
        NationalAccount += amount;
        NationalBookings.Add(new NationalBooking(_game.Season, kind, amount));
    }

    /// <summary>
    /// Spielwerte eines Nationalteams. [ORIGINAL] Ohne menschlichen Bundestrainer würfelt das Original die Werte
    /// des eigenen Landes am Markierungstag des Hauptwegs (13. April) neu aus (Datei 0x554CF; die Markierung 255 am Ende der WM-Schleife,
    /// 29. April, führt bei Datei 0x55743 in den Saisonwechsel):
    /// Kondition random(84, 94), Technik random(79, 89), Form random(45, 55) – je Abwehr und Sturm. Bis dahin gelten
    /// die Werte aus DGROUP 0x4C4E (<see cref="NationalTeamRatings"/>).
    /// </summary>
    public (int ConditionDefense, int TechniqueDefense, int ConditionAttack, int TechniqueAttack) NationalRatings(int club) =>
        club == NationalTeams.Germany && _germanyRatings is { } r ? r : NationalTeamRatings.Of(club);

    /// <summary>Markierungstag 13. April: Werte des eigenen Landes neu auswürfeln, wenn es keinen Bundestrainer hat.</summary>
    internal void RerollNationalRatings()
    {
        if (NationalCoach?.Nation == NationalTeams.Germany)
            return;
        var r = _game.OriginalRandom; // [ORIGINAL] Würfe Datei 0x554FD, 0x5552A, 0x55557 im Tageslauf
        // Reihenfolge wie im Original: je Abwehr/Sturm Kondition, Technik, Form.
        int[] condition = new int[2], technique = new int[2], form = new int[2];
        for (var i = 0; i < 2; i++)
        {
            condition[i] = r.Next(84, 95);
            technique[i] = r.Next(79, 90);
            form[i] = r.Next(45, 56);
        }
        _germanyRatings = (condition[0], technique[0], condition[1], technique[1]);
        // A493: [ORIGINAL] Die Form schreibt 0x554CF in die Vereinsfelder des Landes +0x1C + i (Datei
        // 0x55557–0x55560; i = 0 Abwehr, 1 Sturm), wie Kondition +0x18 + i und Technik +0x1A + i. Im Remake steht sie im Vereinsplatz
        // (wie UpdateNationalTeamValues); die nächste Wanderung der Teamwerte würfelt sie wie bei allen Plätzen weiter.
        if (NationalTeams.Germany < _game.Clubs.Count)
        {
            var club = _game.Clubs[NationalTeams.Germany];
            if (club.TeamValues is null)
                MatchEngine.EnsureTeamValues(_game);
            club.SetTeamValues(MatchEngine.TeamValuesOf(club) with { DefenseForm = form[0], AttackForm = form[1] });
        }
    }

    /// <summary>
    /// Länderwerte aus der Aufstellung des Bundestrainers: 0x952C mit Manager 5 (Datei 0x0952C–0x0977E) schreibt die
    /// Vereinsfelder 0x18–0x1D des Landes ohne Bedingung aus Reihe 0–2 der Aufstellung, leere Plätze zählen 0
    /// (<see cref="MatchEngine.LineupTeamValues"/>; DOSBox FILE20: nur ein Stürmer 88/96/57 in Reihe 1 → 00 09 00 0A 00 06).
    /// Kondition und Technik (0x18–0x1B) stehen in <see cref="NationalRatings"/>, die Form (0x1C/0x1D) im Vereinsplatz
    /// (<see cref="Club.TeamValues"/>), den der Saisonwechsel wie bei allen Plätzen neu würfelt (DOSBox FILE20 → FILE21:
    /// 0x18–0x1B bleiben, 0x1C/0x1D neu).
    /// <list type="bullet">
    /// <item>[ORIGINAL] Aufrufe (A009, <c>docs/archiv/analyse/re-runde-13.md</c>): Verlassen der Aufstellung
    ///   (Datei 0x41506–0x4151A, <see cref="OnNationalLineupLeft"/>), Tageslauf (Datei 0x54F9C–0x54FBF) und nach dem Menü des
    ///   Bundestrainers an WM-Tagen (Datei 0x555D6). Nicht nach einem Freundschaftsspiel.</item>
    /// <item>[ORIGINAL] Modus 4 nach der Ernennung (WM-Schleife Datei 0x55570–0x55740): nur an Tagen mit Ereignis nach
    ///   dem Menü (Datei 0x555D6), dann die WM-Spiele; keine Wanderung, Deutschland spielt mit der Form der Aufstellung. Der Aufruf
    ///   im Tageslauf des Hauptwegs (Datei 0x54FBF vor der Wanderung 0x55292) ist mit Bundestrainer nicht erreichbar.
    ///   [APPROX] Im Modus „nur Weltkugel“ rechnet das Remake an jedem Tag vor dessen Spielen (das Original nur 0x555D6, kein
    ///   Tageslauf); zwischen zwei WM-Tagen ändert sich die Aufstellung dort nur über den Bildschirm, der beim Verlassen ohnehin
    ///   rechnet.</item>
    /// <item>[ORIGINAL] Eine leere Aufstellung schreibt 0 (A009, DOSBox FILE47: 0x18–0x1D = 00 00 00 00 00 00 schon nach dem
    ///   Verlassen der geleerten Aufstellung; FILE18 vorher 58 5A 53 57 33 33).</item>
    /// <item>[APPROX] Mit leerem WM-Kader schreibt das Remake nichts. Das Original schriebe auch dann 0; einen leeren Kader am
    ///   Spieltag schließt dort die Warnung vor dem Weiterschalten aus (A300, DOSBox `file11_11`), und 0x555D6 rechnet nach dem Menü
    ///   neu. Ohne die Ausnahme fiele Deutschland bei einem Bundestrainer ohne Kader (passiver Manager, Proben) auf 0.</item>
    /// <item>[ORIGINAL] Die Teamwerte stehen ab dem Spielstart (Lader Datei 0x439BB, A485). [REMAKE] Nur in
    ///   Spielständen ohne Teamwerte (vor Schema 12) zieht der Aufruf sie vorher (<see cref="MatchEngine.EnsureTeamValues"/>), damit
    ///   der Lader die Form nicht überschreibt.</item>
    /// </list>
    /// </summary>
    internal void UpdateNationalTeamValues()
    {
        if (NationalCoach is not { Nation: NationalTeams.Germany, Squad.Count: > 0 } coach)
            return;
        coach.OrderFormation();
        var (defense, attack) = MatchEngine.NationLineupValues(coach.TeamValueFormation(), NationFieldTactics(coach.Nation));
        StoreNationalTeamValues(defense, attack);
    }

    /// <summary>Länderwerte 0x18–0x1D des Landes des Bundestrainers setzen (<see cref="UpdateNationalTeamValues"/>).</summary>
    internal void StoreNationalTeamValues(PartValues defense, PartValues attack)
    {
        if (NationalCoach is not { Nation: NationalTeams.Germany, Squad.Count: > 0 } coach)
            return;
        var club = _game.Clubs[coach.Nation];
        if (club.TeamValues is null)
            MatchEngine.EnsureTeamValues(_game);
        _germanyRatings = (defense.Condition, defense.Technique, attack.Condition, attack.Technique);
        club.SetTeamValues(MatchEngine.TeamValuesOf(club) with { DefenseForm = defense.Form, AttackForm = attack.Form });
    }

    /// <summary>
    /// WM-Stufe: gespielte WM-Termine. [ORIGINAL] DGROUP 0x7AE: 0 bei der Anmeldung der WM (0x30E7B mit Argument 0, Datei
    /// 0x30E89), + 1 nach jedem Termin (einziger Zähler Datei 0x311C8) außer dem Finale: Bei Stufe 7 springt der Termin bei
    /// Datei 0x31152 (<c>cmp [0x7ae],7</c> / <c>jnl 0x311CF</c>) am Zähler vorbei. 5 Gruppentermine, dann drei
    /// K.-o.-Termine; nach dem Finale also 7.
    /// </summary>
    public int WorldCupStage => _game.Cups.WorldCup is not { Groups.Count: > 0 } wm
        ? 0
        : Math.Min(wm.Groups[0].Results.Count / (WorldCup.GroupSize / 2) + wm.Knockout.Count, FinalWorldCupStage);

    /// <summary>Höchste WM-Stufe (Finaltermin, Datei 0x31152): 5 Gruppentermine + 2 K.-o.-Termine.</summary>
    public const int FinalWorldCupStage = WorldCup.GroupDates + 2;

    /// <summary>
    /// „Transfer“ („Spieler in WM-Kader“) und „Training“ („WM Vorbereitung“) im Menü des Bundestrainers gesperrt.
    /// [ORIGINAL] Datei 0x4509E–0x450A4: im Zug von Manager 5 Sperrbytes DGROUP 0x518C/0x518D = WM-Stufe
    /// DGROUP 0x7AE, also ab dem ersten gespielten WM-Termin bis zur neuen Saison (DOSBox `file19_26`, 20.04.1994). Die Menüs
    /// der Vereinsmanager sperrt das Original damit nicht (Zweig Datei 0x45057–0x4509C).
    /// </summary>
    public bool NationalSquadLocked => WorldCupStage > 0;

    /// <summary>
    /// Ereignis „Aufstellung des Bundestrainers verlassen“. [ORIGINAL] Datei 0x41506–0x4151A: 0x952C mit DGROUP 0xA70E ohne
    /// Bedingung; der Bildschirm meldet es bei jedem Verlassen, auch ohne Änderung. Das bloße
    /// Öffnen ändert nichts (AGENTS.md §4).
    /// </summary>
    internal void OnNationalLineupLeft() => UpdateNationalTeamValues();

    /// <summary>
    /// Ein Manager wird Bundestrainer des eigenen Landes (Datei 0x55440 ff.): Der Etat <see cref="NationalBudget"/>
    /// geht auf das <see cref="NationalAccount"/>, der Kader beginnt leer. Ist er in dieser Saison schon
    /// ernannt, bleibt alles unverändert (kein zweiter Etat, Kader bleibt).
    /// </summary>
    internal NationalCoach AppointNationalCoach(Manager manager)
    {
        var index = _game.Managers.ToList().IndexOf(manager);
        if (index < 0)
            throw new ArgumentException("Unbekannter Manager.", nameof(manager));
        if (NationalCoach is { } current)
            return current.Manager == index
                ? current
                : throw new InvalidOperationException("In dieser Saison ist bereits ein anderer Manager Bundestrainer.");
        NationalCoach = new NationalCoach(index, NationalTeams.Germany);
        if (NationalTeams.Germany < _game.Clubs.Count)
            _game.SetWatchMode(_game.Clubs[NationalTeams.Germany], evict: true, GameState.WatchLive); // [ORIGINAL] Datei 0x55457
        _game.ShowWorldCupForNationalCoach(); // A541: [ORIGINAL] Datei 0x5541F/0x5545F
        NationalCoach.TakeOverAutoLineup(_nationalAutoLineupSaved); // A009: DGROUP 0x37F/0x380 überdauern das Amt
        HandNationalPowerPlayToCoach(NationalCoach); // Satz 5 +0x177 (CupsNational.ManagerRecord.cs)
        HandNationalTacticsToCoach(NationalCoach);
        BookNational(NationalBookingKind.Budget, NationalBudget);
        return NationalCoach;
    }

    /// <summary>
    /// Zeilen der Liste „Spieler in WM-Kader“ mit ihrem Verein, samt Ausländern.
    /// <list type="bullet">
    /// <item>A020: [ORIGINAL] Die Liste läuft über die Poolplätze 1 … 0xB3 (Datei 0x3C5C9–0x3C5D0, Seiten zu
    ///   15 Zeilen ab Datei 0x3C826) in Poolfolge. Pool +0x13 ≠ 0 (Ausländer; FILE05 DOROCHIN, CHAIDAROV) steht in Farbe 3 und lässt sich
    ///   nicht aufnehmen (Datei 0x3C952–0x3C95A geht in den Zweig „herausnehmen“, der in Satz 5 nichts findet; Bild
    ///   <c>wmkader_vorher</c> zu TAG07: FÜRBACHER, Poolplatz 4). Die Poolplätze sind die Kader der Manager, der Markt und die
    ///   Poolspieler der Computervereine – die übrigen Spieler der Computerkader führt nur das Remake (Kader vollständig) und
    ///   bietet sie deshalb nicht an. Die Plätze 0xB4 … 199 (Nationalspieler) fehlen, auch wenn der Spieler im Kader eines Managers steht
    ///   (FILE77 ZALAPSKI, Poolplatz 189).</item>
    /// <item>[REMAKE] Ohne Pool (Spielstände ohne <see cref="TransferMarket.Pool"/>, Proben) alle deutschen Spieler
    ///   der Ligavereine und des Markts nach Kondition + Technik + Form. Spieler eines Managerkaders ohne Poolplatz (neues Spiel
    ///   „nur Weltkugel“, <see cref="TransferMarket.SeatManagerSquads"/>) stehen hinter den Poolplätzen, in Kaderfolge.</item>
    /// </list>
    /// </summary>
    public IReadOnlyList<NationalSquadMember> NationalSquadList()
    {
        if (_game.Transfers.TransferMarket.Pool.Count > 0)
            return PoolSquadList();
        var list = new List<NationalSquadMember>();
        foreach (var club in _game.Clubs)
            if (club.League is not null)
                list.AddRange(club.Players.Where(p => !p.IsForeigner).Select(p => new NationalSquadMember(p, club.Index)));
        foreach (var listing in _game.Transfers.TransferMarket.Listings)
            // Poolspieler stehen in keinem Kader; ihr Platz wird beim Listen- und
            // Saisonwechsel neu vergeben, deshalb nicht nominierbar (wie bisher nur Kaderspieler und Vertragslose).
            if (!listing.FromPool && !listing.Player.IsForeigner && list.All(c => c.Player != listing.Player))
                list.Add(new NationalSquadMember(listing.Player, listing.From.Index));
        return list.OrderByDescending(c => c.Player.Condition + c.Player.Technique + c.Player.Form)
            .ThenBy(c => c.Player.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// Kandidaten für den WM-Kader: die Liste (<see cref="NationalSquadList"/>) ohne Ausländer. [ORIGINAL] „auto“ durchsucht dieselben
    /// Poolplätze 1 … 0xB3 (Datei 0x3CCDB) und überspringt Pool +0x13 ≠ 0 (Datei 0x3CC81).
    /// </summary>
    public IReadOnlyList<NationalSquadMember> NationalCandidates() =>
        NationalSquadList().Where(c => !c.Player.IsForeigner).ToList();

    /// <summary>Liste aus dem Pool (A020, siehe <see cref="NationalSquadList"/>).</summary>
    private List<NationalSquadMember> PoolSquadList()
    {
        var last = _game.Transfers.TransferMarket.PoolLayout.LeagueLast;
        var list = new List<NationalSquadMember>();
        var seen = new HashSet<Player>(ReferenceEqualityComparer.Instance);
        foreach (var slot in _game.Transfers.TransferMarket.Pool.Where(s => s.Index >= 1).OrderBy(s => s.Index))
            // Auch die Plätze hinter 0xB3 gelten als gesehen: Ihr Spieler steht im Managerkader, aber nicht in der Liste.
            if (seen.Add(slot.Player) && slot.Index <= last)
                list.Add(new NationalSquadMember(slot.Player, (uint)slot.Club < (uint)_game.Clubs.Count ? slot.Club : NationalTeams.Germany));
        // Ein vom Markt geliehener Spieler steht einmal in der Liste, mit seinem Poolsatz (FILE41 VALLIERE, Poolplatz 179; PoolIndices).
        Dictionary<Player, int>? indices = null;
        foreach (var manager in _game.Managers)
            if ((uint)manager.ClubIndex < (uint)_game.Clubs.Count && _game.Clubs[manager.ClubIndex] is { } club)
                foreach (var p in club.Players)
                    if (seen.Add(p) && !(indices ??= _game.Transfers.PoolIndices()).ContainsKey(p))
                        list.Add(new NationalSquadMember(p, club.Index));
        return list;
    }

    /// <summary>
    /// Summe der Grundstärken eines Kandidaten (Pool +0x15–0x17), nach der „auto“ wählt (Datei 0x3CC01) und die Liste ST zeigt.
    /// Bei Spielern eines Managerkaders weichen die Poolwerte nach dem Training vom Kaderplatz ab (<see cref="Player.PoolStrengths"/>,
    /// <see cref="Player.PoolForm"/>). Beleg AUTO08 (<c>verlauf/file80-weltkugel/zweite-saison/auto</c>): alle 29 Plätze in der Folge
    /// der Poolsummen, z. B. R.SCHNEIDER mit 225 auf Platz 21 (Summe seines Kaderplatzes: 218).
    /// </summary>
    internal static int NationalCandidateSum(Player p)
    {
        var (condition, technique, form) = NationalListValues(p);
        return condition + technique + form;
    }

    /// <summary>
    /// Werte KO, TE, FO der Liste „Spieler in WM-Kader“: Grundstärken des Pools +0x15–0x17 (Datei 0x3C6DC, 0x3C71F, 0x3C762), auch bei
    /// Spielern eines Managerkaders und bei Nominierten.
    /// </summary>
    public static (int Condition, int Technique, int Form) NationalListValues(Player p) =>
        (p.PoolStrengths.Condition, p.PoolStrengths.Technique, p.PoolForm ?? p.Form);

    /// <summary>
    /// Klick auf einen Spieler in „Spieler in WM-Kader“ (Datei 0x3C928): Kaderspieler werden entlassen, andere Spieler
    /// aufgenommen, solange weniger als 29 im Kader stehen.
    /// <list type="bullet">
    /// <item>A873: [ORIGINAL] Keine Prüfung der Verletzung: Datei 0x3C952–0x3C983 prüft nur Pool +0x13 (Ausländer) und
    ///   Pool +0x1D (schon im Kader), dann nimmt 0x3CABF auf. Die Verletzung steht am Vereinsplatz (+0x09, +0x0D), der neue Platz im
    ///   Satz 5 beginnt unverletzt (<see cref="NewNationalSlot"/>, 0x42CB1); die Verletzung des Vereinsplatzes bleibt dort.</item>
    /// <item>[ORIGINAL] A085 (Sitzung 5): Bei vollem Kader bewirkt der Klick nichts (Datei 0x3C928–0x3C9C0, Platzsuche
    ///   über Satz 5 +0x0F; Angabe Nutzer). Herausnehmen rückt auf (Datei 0x3CA71 → 0x425B6, wie der Verkauf), Aufnehmen sortiert nach
    ///   Art ein (Datei 0x3CABF → 0x42CB1/0x42D55, wie der Kauf; <see cref="NationalCoach.Add"/>): ENGLBRECHT (TW) steht in FILE49A
    ///   auf Platz 3, wo KÜNAST stand. Die Aufnahme merkt den Verein im Kaderplatz +0x0C (<see cref="NationalSquadMember.Club"/>),
    ///   das Herausnehmen schreibt ihn zurück. Eingesetzt wird der Neue nicht durch die Aufnahme (0x3CABF setzt +0x0A nicht), sondern
    ///   durch die Neuaufstellung beim nächsten Menüaufbau, wenn „automatisch aufstellen“ an ist (A009).</item>
    /// </list>
    /// </summary>
    internal NominationResult ToggleNomination(Player player)
    {
        var coach = NationalCoach ?? throw new InvalidOperationException("Kein Bundestrainer.");
        if (coach.Contains(player))
        {
            ReturnNominatedClubs(coach.Squad.Where(m => m.Player == player || m.Source == player));
            coach.Remove(player);
            return NominationResult.Removed;
        }
        if (player.IsForeigner)
            return NominationResult.Foreigner;
        if (coach.Squad.Count >= NationalCoach.MaxSquad)
            return NominationResult.SquadFull;
        var club = NationalCandidates().FirstOrDefault(c => c.Player == player)
            ?? throw new ArgumentException("Spieler steht nicht zur Auswahl.", nameof(player));
        coach.Add(player, club.Club, NewNationalSlot(player, club.Club)); // A412: eigener Kaderplatz im Satz 5
        return NominationResult.Added;
    }

    /// <summary>
    /// „auto“ (Datei 0x3CA06 ff.): Kader leeren, dann je Art die Besten nach Kondition + Technik + Form.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Kaderplätze 0–2 Torhüter, 3–12 Verteidiger, 13–28 Stürmer, je Art absteigend nach der Summe; bei
    ///   Gleichstand gewinnt der zuerst durchsuchte Spieler (Datei 0x3CC01: Schleife über Pool 1 … 0xB3, strikter Vergleich
    ///   Datei 0x3CCBA–0x3CCC4). Beleg DOSBox FILE18, Satz 5: LEDLIN (Pool 129) vor DEISENBERGER (169), je 228; LEE (114) vor
    ///   KUHNKE (166), je 220 – nicht nach dem Namen (A085).</item>
    /// <item>A487: [ORIGINAL] Gleichstand in Poolfolge – die Kandidaten stehen in der Folge der Poolplätze
    ///   (<see cref="NationalCandidates"/>, A020), die Auswahl ist stabil. Summe aus den Grundstärken des Pools
    ///   (<see cref="NationalCandidateSum"/>).</item>
    /// <item>A873: [ORIGINAL] Auch Verletzte: 0x3CC01 prüft nur die Summe (Pool +0x15–0x17), Pool +0x13 (Ausländer) und
    ///   Pool +0x1D (Datei 0x3CC28–0x3CCAE), keine Verletzung. Der neue Kaderplatz des Satzes 5 ist unverletzt
    ///   (<see cref="NewNationalSlot"/>); die Verletzung des Vereinsplatzes bleibt dort.</item>
    /// </list>
    /// </summary>
    internal void AutoNominate()
    {
        var coach = NationalCoach ?? throw new InvalidOperationException("Kein Bundestrainer.");
        ReturnNominatedClubs(coach.Squad);
        coach.ClearSquad();
        var candidates = NationalCandidates();
        PlayerRole[] roles = [PlayerRole.Goalkeeper, PlayerRole.Defender, PlayerRole.Forward];
        for (var r = 0; r < roles.Length; r++)
            foreach (var c in candidates.Where(c => c.Player.Role == roles[r])
                         .OrderByDescending(c => NationalCandidateSum(c.Player)) // stabil: Poolfolge bei Gleichstand
                         .Take(NationalCoach.AutoSquad[r]))
                coach.Add(c.Player, c.Club, NewNationalSlot(c.Player, c.Club));
    }

    /// <summary>
    /// Freundschaftsspiel vereinbaren und sofort austragen („WM Vorbereitung“, Datei 0x3BF9B ff.): Kosten vom
    /// <see cref="NationalAccount"/>, Ergebnis, Wertebonus für alle Kaderspieler, Länderspiele der Aufstellung.
    /// [APPROX] Das Original setzt die Belastung (Kaderplatz +0x13) aller Kaderspieler beim Öffnen von „WM Vorbereitung“ auf
    /// <see cref="NationalCoach.FriendlyEnergy"/> (Datei 0x3BB51). Bildschirme ändern beim Öffnen keinen Zustand,
    /// deshalb setzt das Remake sie beim ersten Freundschaftsspiel der Saison, vor dem Spiel (Entscheidung des Nutzers).
    /// Abweichung: Im Original setzt jedes erneute Öffnen wieder auf 70, im Remake nur das erste Spiel. Den
    /// Abzug je Spiel (DOSBox: 46 nach drei Spielen) führt der Code nicht.
    /// </summary>
    internal FriendlyResult PlayFriendly(int opponent, bool home)
    {
        var coach = NationalCoach ?? throw new InvalidOperationException("Kein Bundestrainer.");
        if (opponent == coach.Nation)
            return FriendlyResult.OwnNation;
        if (coach.Friendlies.Count >= NationalCoach.MaxFriendlies)
            return FriendlyResult.TooMany;
        var cost = NationalCoach.FriendlyCost(opponent, home);
        if (NationalAccount < cost)
            return FriendlyResult.NotEnoughMoney;
        BookNational(NationalBookingKind.Friendly, -cost);
        if (coach.Friendlies.Count == 0)
            foreach (var member in coach.Squad)
                member.Player.SetStrain(NationalCoach.FriendlyEnergy); // Kaderplatz +0x13 (A184)

        var random = _game.OriginalRandom; // Gemeinsamer Strom (Freundschaftsspiel 0x3C05E → 0x30365)
        // Reihenfolge der Zufallszahlen wie im Original: x vor dem Spiel, Bonus danach.
        var xRoll = random.Next(0, 51);
        var (homeClub, awayClub) = home ? (coach.Nation, opponent) : (opponent, coach.Nation);
        CountNationalCaps();
        // A008/A110: [ORIGINAL] Spielberechnung des Originals mit Wettbewerbscode 0xD
        // (Datei 0x30365 → 0x36B5D): wie das WM-Gruppenspiel ohne K.-o. (Unentschieden möglich, keine Verlängerung), aber
        // ohne WM-Regeln (DGROUP 0x12B = 0) – siehe MatchCompetition.Friendly.
        var report = MatchEngine.PlayWithEvents(_game, RatedNation(homeClub), RatedNation(awayClub), MatchCompetition.Friendly,
            knockOut: false, random);
        var (hg, ag) = (report.HomeGoals, report.AwayGoals);
        var (own, against) = home ? (hg, ag) : (ag, hg);
        var (x, bonus) = NationalCoach.FriendlyBonus(cost, xRoll, home, own, against, random);
        foreach (var member in coach.Squad)
        {
            NationalCoach.ApplyBonus(member.Player, x, bonus);
            // A551: [ORIGINAL] Nach dem Spiel zeichnet „WM Vorbereitung“ neu (Datei 0x3C291: Merker [bp−5] = 1,
            // 0x3C34D → 0x3B929) und setzt dabei die Belastung aller belegten Plätze des Satzes 5 wieder auf 70 (0x3BB51). Die
            // Belastungszüge des Spiels (0x8C53) bleiben deshalb nicht stehen: DOSBox FILE18 → FILE19 alle 29 Plätze +0x13 = 70.
            member.Player.SetStrain(NationalCoach.FriendlyEnergy);
        }
        coach.AddFriendly(new FriendlyMatch(homeClub, awayClub, hg, ag, bonus));
        FriendlyRow = coach.Friendlies[^1]; // DGROUP 0x5CAB/0x5CAC (NationalTeamResidue.cs)
        EnterNationalResult(homeClub, awayClub, hg, ag, NationalMatchKind.Friendly); // 0x50283, Code 0xD (Datei 0x303BA)
        // A009: [ORIGINAL] Das Freundschaftsspiel schreibt die Länderwerte nicht neu (kein Aufrufer
        // von 0x952C im Overlay 0xF8, Datei 0x3BF9B/0x3C05E; DOSBox FILE18 → FILE19: Werte von Verein 54 unverändert trotz
        // Bonus und neuer Aufstellung).
        return FriendlyResult.Played;
    }

    /// <summary>
    /// Nationalteam als Spielpartner der Spielberechnung: ein Vereinsplatz ohne Kader, dessen Werte
    /// <see cref="MatchEngine.LiveTeamOf"/> über <see cref="MatchEngine.NationalLiveTeam"/> aus
    /// <see cref="NationalTeamValues"/> bildet.
    /// </summary>
    internal Club RatedNation(int club) => new()
    {
        Index = club,
        Name = _game.Clubs[club].Name,
        Strength = _game.Clubs[club].Strength, // Datenbankwert, wirkt nicht (NationalTeamRatings)
        // A455: [ORIGINAL] Die Markierung zum Zusehen (Vereinsfeld 0x34 Bit 7, 0x0AE2B) sitzt am Vereinsplatz
        // des Landes; die Ernennung markiert Deutschland (Datei 0x5545F), also läuft dessen Länderspiel mit Anzeigereihe
        // (Liste 0x233, 0x52B91) und Live-Bildschirm wie eine Managerpaarung.
        WatchMode = _game.Clubs[club].WatchMode,
    };

    /// <summary>
    /// Beginn eines WM-Termins oder Freundschaftsspiels: Länderspiele des WM-Kaders zählen (<see cref="Core.NationalCoach.CountCaps"/>), auch
    /// wenn das eigene Land an dem Termin nicht spielt.
    /// </summary>
    internal void CountNationalCaps()
    {
        NationalCoach?.CountCaps();
    }

    /// <summary>
    /// Verein der Kaderspieler des Bundestrainers an ihren Poolplatz zurückschreiben. [ORIGINAL] Pool +0x1D = Kaderplatz des Satzes 5 +0x0C
    /// &amp; 0x7F beim Herausnehmen (Datei 0x3CA71) und für alle am Saisonende (Datei 0x557A5–0x557E3), vor Ligamischung, neuen Namen und
    /// Umverteilung. [REMAKE] Nur ein importierter Stand führt das Land am Poolplatz; eine Aufnahme im Remake lässt den Verein stehen.
    /// </summary>
    internal void ReturnNominatedClubs(IEnumerable<NationalSquadMember> members)
    {
        if (NationalCoach is not { } coach)
            return;
        var clubs = new Dictionary<Player, int>(ReferenceEqualityComparer.Instance);
        foreach (var member in members)
            clubs[member.Source] = member.Club;
        foreach (var slot in _game.Transfers.TransferMarket.Pool)
            if (slot.Club == coach.Nation && clubs.TryGetValue(slot.Player, out var club))
                slot.Club = club;
    }

    /// <summary>
    /// Saisonwechsel der Nationalteams (aus <see cref="WorldCup.StartSeason"/>): Kaderspieler kehren zurück
    /// (Datei 0x557B0), Freundschaftsspiele beginnen bei null (Datei 0x30EBE), das Amt endet (Datei 0x5580E).
    /// </summary>
    internal void StartNationalSeason()
    {
        TakeNationalTacticsFromCoach();
        _game.RestoreWorldCupOption(); // A541: [ORIGINAL] Datei 0x55757–0x5575A vor dem Amtsende 0x5580E
        if (NationalCoach is { } coach)
        {
            _nationalAutoLineupSaved = coach.SavedAutoLineup;
            KeepFriendlyResidue(coach); // DGROUP 0xD0DB ff. (NationalTeamResidue.cs)
            KeepNationalPowerPlay(coach); // Satz 5 +0x177 (CupsNational.ManagerRecord.cs)
        }
        NationalCoach = null;
        _nationalTurn = false;
        ClearFriendlyRow(); // 0x30E7B(0) → 0x30427 (NationalTeamResidue.cs)
    }

    /// <summary>Nach der WM: Etat für die nächste Saison aus dem Platz des eigenen Landes (Datei 0x31293 ff.).</summary>
    internal void SetNationalBudget(IReadOnlyList<int> ranking)
    {
        var place = ranking.ToList().IndexOf(NationalTeams.Germany) + 1;
        NationalBudget = NationalCoach.BudgetFor(place == 0 ? null : place);
    }

    // Spielstand – Ausländerkennung der Poolplätze (Player.IsForeigner, Pool +0x13) beim Spielstart und am Saisonwechsel.
    // [ORIGINAL] Spielstart 0x5AF50: Nur ein Spieler von einem Datenbankplatz des Managervereins kommt mit dem ganzen Datenbanksatz
    //   (0x14 Byte, Datei 0x5B137) samt Ausländer-Byte in den Pool. Gezogene Namen eines leeren Kaderplatzes (Datei 0x5B1AB) und der
    //   freien Plätze (Datei 0x5B347) kopiert es nur als Text, +0x13 bleibt 0: FILE01 trägt 2 Ausländer, beide im Managerkader, 12
    //   weitere Plätze mit Ausländernamen stehen auf 0.
    // [ORIGINAL] Saisonwechsel 0x5ACA0: Jeder freie Platz bekommt den ganzen Satz (Datei 0x5AED6), also das Byte seines neuen Namens;
    //   Markt- und Managerplätze behalten ihres (FILE77 → FILE78, FILE84 → FILE85: JOORIS auf dem Markt weiter 0), ebenso freie Plätze,
    //   deren Verein (+0x1D) ein Manager führt (Datei 0x5AD3C–0x5AD6E).

    /// <summary>[REMAKE] Namen der Ausländer der Datenbank (Byte hinter Name[19]); das Original liest die Datenbank am Saisonwechsel neu.</summary>
    private readonly List<string> _foreignNames = [];

    /// <summary>Datenbanknamen der Ausländer merken (neues Spiel und Import).</summary>
    internal void KeepForeignNames(ClubDatabase database)
    {
        _foreignNames.Clear();
        _foreignNames.AddRange(database.Clubs.SelectMany(c => c.Players).Where(p => p.IsForeigner).Select(p => p.Name).Distinct());
    }

    /// <summary>Kennung beim Spielstart, nach dem Aufbau von Pool und Managerkadern (siehe Klasse).</summary>
    internal void SetStartForeigners(ClubDatabase database)
    {
        KeepForeignNames(database);
        foreach (var slot in _game.Transfers.TransferMarket.Pool)
        {
            var own = slot.Owner == PoolOwner.Taken && _game.Clubs.FirstOrDefault(c => c.Players.Contains(slot.Player)) is { } club
                ? database[ClubIdentity.Of(database, club)].Players
                : [];
            slot.Player.SetIsForeigner(own.Any(p => p.IsForeigner && p.Name == slot.Player.Name && p.Role == slot.Player.Role));
        }
    }

    /// <summary>Kennung am Saisonwechsel: die Plätze, die 0x5ACA0 neu benennt, nach dem Umbenennen (siehe Klasse).</summary>
    internal void RenewForeigners(IEnumerable<PoolSlot> renamed)
    {
        var names = _foreignNames.ToHashSet(StringComparer.Ordinal);
        foreach (var slot in renamed)
            slot.Player.SetIsForeigner(names.Contains(slot.Player.Name));
    }

    // Spielstand – Taktik des Nationalteams über die Amtszeiten hinweg.
    // [ORIGINAL] Die Werte unter „AUTOM.“ stehen im Vereinssatz des Landes (Felder 0x26–0x2B, 0x35–0x3A), die
    //   eigenen Werte des Bundestrainers in DGROUP 0xCAE9/0xCB01 + 0x30 · 5; beide werden beim Saisonwechsel und bei der
    //   Ernennung nicht zurückgesetzt (keine Schreibstelle außer Spielvorbereitung 0x8365, Taktikbildschirm 0x48607 ff.
    //   und Laden). Das Remake führt deshalb eine Taktik je Nationalteam Deutschland, die beim Amtsantritt an den
    //   Bundestrainer geht und beim Saisonwechsel zurück in den Spielstand.
    // [ORIGINAL] Vor jedem Länderspiel schreibt die Automatik ihre Zeile (Tactics.RecordAutoLine), mit und
    //   ohne Bundestrainer: 0x8365 aus dem Spieltagsablauf (Datei 0x36F27/0x36F5A), über den auch WM-Endrunde und
    //   Freundschaftsspiel laufen (Datei 0x30365 → 0x36B5D, A008/A110; A494, vorher hier ohne
    //   Freundschaftsspiele gelesen). Ablauf: MatchEngine.PrepareNationalMatch.
    // [ORIGINAL] Stärken für die Automatik: NationalMatchStrength beider Länder – die doppelten Stärken
    //   aus 0x149D:0x61 = 0x368B1 (Datei 0x83AD/0x83CA, Argumente Verein, 1, 0, 0, 1; A015).

    /// <summary>Taktik des Nationalteams, solange kein Bundestrainer im Amt ist (sonst null; dann hält sie der Bundestrainer).</summary>
    private Tactics? _vacantNationalTactics = Tactics.National();

    /// <summary>Taktik des Nationalteams Deutschland: beim Bundestrainer, sonst im Spielstand.</summary>
    public Tactics NationalTactics => NationalCoach?.Tactics ?? _vacantNationalTactics
        ?? throw new InvalidOperationException("Taktik des Nationalteams fehlt.");

    /// <summary>Amtsantritt: Der neue Bundestrainer übernimmt die Taktik des Nationalteams.</summary>
    private void HandNationalTacticsToCoach(NationalCoach coach)
    {
        if (_vacantNationalTactics is { } tactics)
            coach.TakeOverTactics(tactics);
        _vacantNationalTactics = null;
    }

    /// <summary>Amtsende beim Saisonwechsel: Die Taktik bleibt beim Nationalteam.</summary>
    private void TakeNationalTacticsFromCoach()
    {
        if (NationalCoach is { } coach)
            _vacantNationalTactics = coach.Tactics;
    }

    /// <summary>
    /// Satz eines Landes mit den Vereinsfeldern der Spielvorbereitung (0x26 Einsatz, 0x2C Angriff, Zeile „AUTOM.“; A494).
    /// [ORIGINAL] Deutschland: die Taktik des Nationalteams (<see cref="NationalTactics"/>, Vereinssatz des Landes DGROUP 0x6AC);
    /// die übrigen Länder: ihr Vereinsplatz (<see cref="Club.Tactics"/>). Ohne Bundestrainer steht im Vereinsfeld 0x16 Deutschlands
    /// 0: die Tagesfunktion setzt es am Tagesende auf 0 (Datei 0x5540E, Satz 0x3D Bytes ab DGROUP 0x9657, Land DGROUP 0x6AC) und
    /// nur bei der Ernennung auf 6 (Manager 5 + 1, Datei 0x55494), 0x55752 wieder auf 0. Dann schreibt 0x8365 ohne Blick auf die
    /// Modi.
    /// </summary>
    public Tactics NationFieldTactics(int nation) => nation == NationalTeams.Germany ? NationalTactics : _game.Clubs[nation].Tactics;
}
