using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public static partial class MatchEngine
{
    /// <summary>[ORIGINAL] Obergrenze beim Vorbereiten der Energie (Datei 0x8635/0x86EC: herunterzählen, solange &gt; 0x5B).</summary>
    public const int EnergyCeiling = 0x5B;

    /// <summary>
    /// Energie eines Kaderplatzes bei der Spielvorbereitung. [ORIGINAL] Datei 0x86B2–0x86EE: 101 − Belastung / 8
    /// (Spielerfeld 0x13 &gt;&gt; 3), dann herunterzählen, solange der Wert über 0x5B liegt – also min(…, 91) − 1.
    /// Belastung = <see cref="Player.Strain"/> (Datei 0x86B5, seit A184 eigenes Feld statt 150 − Energie).
    /// </summary>
    public static int PreparedPlayerEnergy(Player p) => Math.Min(101 - (TrainingRules.Fatigue(p) >> 3), EnergyCeiling) - 1;

    /// <summary>
    /// [ORIGINAL] Datei 0x388F6(Verein, Manager, Modus, Teil): eingesetzte Kaderplätze (+0x0A) des Teils (+0x15 Bit 7).
    /// Art: Torhüter (Gruppe 0x04180 = 0) 0, sonst nach +0x15 Bit 7 Abwehr 1 / Sturm 2 – ein Stürmer auf einem
    /// Abwehrplatz zählt also als Verteidiger. Modus 0 zählt Torhüter mit beliebiger Reihe ≠ 0, Modus 1/2 nur die Reihe
    /// auf dem Eis (<paramref name="lineOnIce"/>, Vereinsfeld 0x2E/0x30).
    /// </summary>
    public static int CountOnIce(LiveSquad squad, int mode, int part, int lineOnIce)
    {
        var n = 0;
        foreach (var p in squad.Players)
        {
            if ((p.Position & 0x80) != part << 7)
                continue;
            var line = p.Position & 0x7F;
            var kind = p.Goalie ? 0 : (p.Position & 0x80) != 0 ? 2 : 1;
            if ((mode != 0 || line == 0) && line - 1 != lineOnIce)
                continue;
            if (p.Dressed && kind == mode)
                n++;
        }
        return n;
    }

    /// <summary>
    /// Neuzählung der Feldspieler eines Managervereins (A089, A070). [ORIGINAL] Datei 0x38A36 (nur Vereine ≤ 0x95 mit
    /// Manager, Vereinsfeld 0x16 ≠ 0): Torhüter g (0x388F6 Modus 0; keiner → Abwehrreihe 0, Datei 0x38A2A), Verteidiger d
    /// und Stürmer f der Reihen auf dem Eis, belegte Strafbankplätze b (0x35540 Schalter 0). Grenze 6, ohne Torhüter und
    /// mit d + f &lt; 6 nur 5; g + d + f + b über der Grenze → f = 3 − Überschuss. Dann DGROUP 0xCC37 + 2 · Manager = d,
    /// +1 = f (<see cref="LiveSquad.SkatersPerPart"/>), Vereinsfeld 0x32 = d + f (<see cref="PenaltyBox.Skaters"/>),
    /// 0x2C Bit 3 (<see cref="LiveTeam.GoaliePulled"/>) genau bei d + f = 6.
    /// [APPROX] f unter 0 (mehr als drei über der Grenze) hält das Remake bei 0; im Original ein Byte (nicht geprüft).
    /// </summary>
    internal static void RecountSkaters(LiveTeam team)
    {
        // A840: [ORIGINAL] 0x38A36 prüft Vereinsfeld 0x16, nicht die Reihenliste – ohne Reihe zählt der Kader der Strafen.
        if (team.InjuryManager is null || team.PenaltyPlayers is not { } squad)
            return;
        var goalies = CountOnIce(squad, 0, 0, team.DefenseLine);
        if (goalies == 0)
            team.DefenseLine = 0;
        var defenders = CountOnIce(squad, 1, 0, team.DefenseLine);
        var forwards = CountOnIce(squad, 2, 1, team.AttackLine);
        var limit = goalies == 0 && defenders + forwards < 6 ? 5 : 6;
        var total = goalies + defenders + forwards + team.Box.Count;
        if (total > limit)
            forwards = Math.Max(0, 3 - (total - limit));
        squad.SkatersPerPart[0] = defenders;
        squad.SkatersPerPart[1] = forwards;
        team.Box.Skaters = defenders + forwards;
        team.GoaliePulled = defenders + forwards == 6;
    }

    /// <summary>[ORIGINAL] Drittelpause 0x84D7(1) (Datei 0x37A86): Energie + 20, dann wie oben min(…, 91) − 1.</summary>
    public static int RecoveredEnergy(int energy) => Math.Min(energy + 20, EnergyCeiling) - 1;

    /// <summary>
    /// Werte eines Mannschaftsteils in einer Reihe aus den eingesetzten Spielern eines Managervereins.
    /// [ORIGINAL] Datei 0x98F8–0x9C63 (0x977F, Weg der Managervereine in der Managerpaarung bzw. ohne Spiel):
    /// <list type="number">
    /// <item>Je Kaderplatz, der eingesetzt ist (+0x0A) und in Reihe/Teil steht (+0x15), höchstens so viele Feldspieler wie
    ///   <see cref="LiveSquad.SkatersPerPart"/> (nur im Spiel); in der Abwehr zählt der Torhüter (+0x15 = 1) immer mit.</item>
    /// <item>Energiefaktor e/2 + 50 % (+0x1B; ohne Spiel und beim Torhüter 100 %) auf die Technik; Kondition (+0x10) und
    ///   Form (+0x12) unverändert; Halbbytes Unterzahl/Überzahl (+0x19) aufsummiert.</item>
    /// <item>Im Spiel: Level 4/5 (0xED8 &lt; 2) Technik − 10 außerhalb der eingespielten Reihe (A093, Datei 0x09A65–0x09A8A:
    ///   (+0x02) − 1 ≠ Reihe und Technik nach dem Energiefaktor &gt; 12, auch bei +0x02 = 0 und beim Torhüter;
    ///   <see cref="Player.PlayedLine"/>, gewürfelt vor dem Spiel in <see cref="SquadSlotRules.RollPlayedLines"/>; [APPROX] nicht
    ///   beim Bundestrainer, dessen Satz 5 ein eigenes +0x02 hat, das das Remake nicht führt); 0xED8 &lt; 5 Technik − 15 auf
    ///   fremder Position (Gruppe 0x238:0 ≠ Teil); Bundestrainer (Manager 5) + Länderspiele / 8, höchstens 99.</item>
    /// <item>Abwehr: Technik · 80 % (Feldspieler) bzw. 140 % (Torhüter) – DGROUP 0x4946.</item>
    /// <item>A678: Zählt die Neuzählung vier Verteidiger (DGROUP 0xCC37 + 2 · Manager = 4, Datei 0x9B42–0x9B7B, ohne Blick auf
    ///   „im Spiel“): Abwehr Technik-Summe 0, Sturm Technik-Summe + Summe / 2 (Beleg <c>abgleich/a899_spiel.py</c> „vier-abwehr“).</item>
    /// <item>Summen / 3 (auch bei weniger Spielern). Abwehr in Unterzahl oder ohne Torhüter: Technik − (45 − Unterzahl +
    ///   16 · (−1 − Feldspielerdifferenz)), ohne Torhüter zusätzlich / 3, nicht unter 0. Ohne Torhüter im Spiel (Abwehr,
    ///   Sturm bis Minute 57) bei Differenz ≤ 0: Technik und Kondition 0, vor Minute 58 auch die Form.</item>
    /// <item>Sturm in Überzahl (Technik ≠ 0): + Überzahl + 16 · (Differenz − 1).</item>
    /// <item>Im Spiel: Kondition − (100 − Einsatz · Kondition / 100) / 4; alles auf 0 … 100 (0x14CF:0x52).</item>
    /// </list>
    /// </summary>
    internal static PartValues ManagedLineValues(LiveSquad squad, int line, int part, int skaterAdvantage, int effort,
        int minute, bool inMatch, bool nationalCoach = false)
    {
        if (part == 0)
            squad.HasGoalie = false;
        int condition = 0, technique = 0, form = 0, overplay = 0, underplay = 0, taken = 0;
        foreach (var p in squad.Players)
        {
            if (!p.Dressed)
                continue;
            var goalie = false;
            if (p.Position == 1 && p.Goalie && part == 0)
            {
                goalie = true;
                squad.HasGoalie = true;
            }
            var inLine = ((p.Position - 1) & 0x7F) == line && p.Position >> 7 == part;
            if (!inLine && !goalie)
                continue;
            if (squad.SkatersPerPart[part] <= taken && inMatch)
                continue;
            var factor = !inMatch || goalie ? 100 : (p.Energy >> 1) + 50;
            var (over, under) = HiddenSkills.ForMatch(p.Player, squad.NationalCoach); // Nationalteam 0x77 (Datei 0x3CB2C)
            overplay += over;
            underplay += under;
            condition += p.Player.Condition;
            var t = p.Player.Technique * factor / 100;
            if (squad.Difficulty < 2 && inMatch && !squad.NationalCoach && p.Player.PlayedLine - 1 != line && t > 12)
                t -= 10;
            if (squad.Difficulty < 5 && inMatch && !goalie && TrainingRules.Group(p.Player.Role) - 1 != part && t > 15)
                t -= 15;
            if (nationalCoach && inMatch)
                t = Math.Min(99, t + (p.Player.Caps >> 3));
            if (part == 0)
                t = t * (goalie ? 140 : 80) / 100;
            technique += t;
            form += p.Player.Form;
            if (!goalie)
                taken++;
        }
        // [ORIGINAL] A678: Datei 0x9B42–0x9B7B, vier Verteidiger nach der Neuzählung (Feldspieler in der Torzelle, a899_spiel.py).
        if (squad.SkatersPerPart[0] == 4)
            technique = part == 0 ? 0 : technique + (technique >> 1);
        condition /= 3;
        technique /= 3;
        form /= 3;
        if (part == 0 && (skaterAdvantage < 0 || !squad.HasGoalie))
        {
            technique -= 45 - underplay + ((-1 - skaterAdvantage) << 4);
            if (!squad.HasGoalie)
                technique /= 3;
            technique = Math.Max(0, technique);
        }
        if (!squad.HasGoalie && inMatch && (part == 0 || minute < 58) && skaterAdvantage <= 0)
        {
            technique = condition = 0;
            if (minute < 58)
                form = 0;
        }
        if (part == 1 && skaterAdvantage > 0 && technique != 0)
            technique += overplay + ((skaterAdvantage - 1) << 4);
        if (inMatch)
            condition -= (100 - effort * condition / 100) / 4;
        return new PartValues(Math.Clamp(condition, 0, 100), Math.Clamp(technique, 0, 100), Math.Clamp(form, 0, 100));
    }

    /// <summary>
    /// Teamwerte und Managerwert eines Managervereins aus der Aufstellung. [ORIGINAL] Datei 0x952C (gerufen u. a. aus der
    /// Spielabrechnung 0x54DAA/0x54FBF und nach Freundschaftsspielen 0x555D6): je Teil die Werte der Reihen 0 … 2 ohne Spiel
    /// (<see cref="ManagedLineValues"/> mit „im Spiel“ = 0), Vereinsfelder 0x18 + Teil = Summe Kondition / 3, 0x1A + Teil =
    /// Summe Technik / 3, 0x1C + Teil = Summe Form / 3. Managerwert (DGROUP 0x974B + 0x1AF · Manager) =
    /// clamp(d / 5 + 20, 0, 40) mit d = Summe über Teil und Reihe der laufenden Summen Kondition − Technik (so im Original:
    /// Reihe 0 zählt dreifach, Reihe 1 doppelt); bei weniger als neun Spielern 100 (Spielwertung, <c>StadiumStatistics</c>).
    /// </summary>
    internal static (PartValues Defense, PartValues Attack, int ManagerValue) ManagedTeamValues(LiveSquad squad, bool nineOrMore = true)
    {
        var c = new int[2];
        var t = new int[2];
        var f = new int[2];
        var d = 0;
        for (var part = 0; part < 2; part++)
        {
            for (var line = 0; line < 3; line++)
            {
                var v = ManagedLineValues(squad, line, part, 0, 0, 0, inMatch: false);
                c[part] += v.Condition;
                t[part] += v.Technique;
                f[part] += v.Form;
                d += c[part] - t[part];
            }
        }
        var managerValue = nineOrMore ? Math.Clamp(d / 5 + 20, 0, 40) : 100;
        return (new PartValues(c[0] / 3, t[0] / 3, f[0] / 3), new PartValues(c[1] / 3, t[1] / 3, f[1] / 3), managerValue);
    }

    /// <summary>
    /// Aufstellung im Spiel verlassen. [ORIGINAL] Am Ende von 0x40364 ruft das Original auch im Spiel 0x952C (Datei 0x41513–0x4151A): Neuzählung
    /// 0x38A36, dann die Vereinsfelder 0x18–0x1D aus den eingesetzten Spielern der Reihen 0 … 2 (ohne Verletzte und Bestrafte, +0x0A = 0) und
    /// der Merker „Torhüter“ DGROUP 0xDE16 (Datei 0x9920/0x999A). Ein Verein ohne Reihe spielt mit diesen Feldern weiter (0x977F, Datei
    /// 0x097DC–0x0984F): Fehlt nach der Verletzung der Torhüter, ist sein Tor offen, auch wenn die Aufstellung unverändert bleibt. Mit Reihe
    /// rechnet jede Minute aus den Spielern (0x98F8).
    /// </summary>
    internal static void OnLineupLeftInMatch(LiveTeam team) => RecalculateInMatch(team);

    /// <summary>
    /// 0x952C im laufenden Spiel aus den Kaderplätzen des Spiels (<see cref="OnLineupLeftInMatch"/>). Liefert den Managerwert, den der Aufruf mit
    /// Schalter 1 schreibt (Datei 0x09672–0x096E2: 100 bei weniger als neun Aufgestellten und Eingesetzten); null ohne Kader.
    /// </summary>
    private static int? RecalculateInMatch(LiveTeam team)
    {
        RecountSkaters(team);
        if (!team.Managed || team.PenaltyPlayers is not { } squad)
            return null;
        var (defense, attack, value) = ManagedTeamValues(squad,
            nineOrMore: OriginalMinutes.LineupPlayers(squad) >= FinanceModule.MinimumPlayers);
        team.StoreTeamValues?.Invoke(defense, attack);
        if (team.Squad is null)
        {
            (team.Defense, team.Attack) = (defense, attack);
            team.OpenNet = !squad.HasGoalie;
        }
        return value;
    }

    /// <summary>
    /// Ligapaarungen nach einem Drittel gezeigt. [ORIGINAL] Die Seite 0x4E8A3 ruft im Spielablauf (Modus 2) am Ende 0x952C mit Schalter 1 für jeden
    /// Manager m &lt; [0x386] (Datei 0x4F1C1–0x4F1E9); in der Paarungsansicht (Modus 0) nicht. Aus der Aufstellung dieses Augenblicks, ohne Verletzte
    /// und Bestrafte, entstehen der Managerwert DGROUP 0x974B und die Vereinsfelder 0x18–0x1D neu. Den Managerwert lesen danach die Verletzungen
    /// (Datei 0x38C27, 0x38C50) und mit dem Satz des nächsten Managers die Strafen (Datei 0x35897); die Zufallsfolge läuft ab hier anders. Ein Verein ohne
    /// Reihe spielt mit den neuen Vereinsfeldern weiter. Nachbildung <c>r36_funde_live.py</c>, Abschnitt 1.
    /// </summary>
    /// <param name="managers">Manager des Spielstands (Managersätze).</param>
    /// <param name="teams">Mannschaften des Spieltags. Ein Manager ohne Spiel behält seinen Wert: Seine Aufstellung ändert sich im Spieltag nicht.</param>
    internal static void OnLeaguePairingsShown(IReadOnlyList<Manager> managers, IEnumerable<LiveTeam> teams)
    {
        var managed = teams.Where(t => t.ManagerSlot is >= 0 and < OriginalImport.MarketRecord).OrderBy(t => t.ManagerSlot).ToList();
        foreach (var team in managed)
        {
            var record = team.ManagerSlot!.Value;
            if (record >= managers.Count || RecalculateInMatch(team) is not { } value)
                continue;
            managers[record].SetStoredManagerValue(value);
            team.TurnManager?.SetManagerValue(record, value);
            team.ManagerValue = value;
            foreach (var previous in managed.Where(t => t.ManagerSlot == record - 1))
                previous.PenaltyManagerValue = value;
        }
    }

    /// <summary>
    /// Teamwerte eines Managervereins aus seinem Kader wie für das Spiel (<see cref="LiveSquad.Create"/>: Platz in Reihe 0 … 2 und
    /// eingesetzt +0x0A). [ORIGINAL] 0x952C zählt nur eingesetzte Spieler der Reihen (/im Handbetrieb stehen Spieler in
    /// einer Reihe, ohne eingesetzt zu sein; FILE38–40, FILE44, FILE46 Abwehr bzw. Sturm 7–27 tiefer als mit allen Reihenspielern,
    /// <c>AbgleichFixLineupTests</c>).
    /// </summary>
    public static (PartValues Defense, PartValues Attack, int ManagerValue) ClubLineupTeamValues(Club club) =>
        ManagedTeamValues(ClubLineupSquad(club));

    /// <summary>
    /// Teamwerte aus einer Aufstellung (z. B. Nationalteam des Bundestrainers): wie <see cref="ManagedTeamValues"/>
    /// über einen Kader aus den Spielern der Aufstellung. [ORIGINAL] 0x952C mit Manager 5 (Bundestrainer) schreibt die
    /// Vereinsfelder 0x18–0x1D des Nationalteams; Aufruf nach Freundschaftsspielen (0x555D6) – den Aufruf enthält
    /// <c>Core/CupsNational*.cs</c>.
    /// </summary>
    public static (PartValues Defense, PartValues Attack, int ManagerValue) LineupTeamValues(Lineup lineup) =>
        ManagedTeamValues(LineupSquad(lineup));

    /// <summary>Kader aus den Spielern einer Aufstellung (<see cref="LineupTeamValues"/>).</summary>
    private static LiveSquad LineupSquad(Lineup lineup)
    {
        var squad = new LiveSquad();
        var slots = LineupSlot.All.Where(s => lineup[s] is not null)
            .OrderBy(s => s.Role).ThenBy(s => lineup[s]!.Number);
        foreach (var s in slots)
        {
            var p = lineup[s]!;
            squad.Players.Add(new LivePlayer
            {
                Player = p, Position = LiveSquad.PositionOf(s), Dressed = p.Available, Energy = PreparedPlayerEnergy(p),
            });
        }
        return squad;
    }
}
