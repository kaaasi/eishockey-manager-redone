using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Zufallswerte eines neuen Kaderplatzes in der Reihenfolge von „Kaderplatz anlegen“ (Datei 0x42CB1): Belastung +0x13, dann
/// Tendenz +0x0E und Steuerbyte +0x14.
/// </summary>
public readonly record struct SlotStart(int Strain, int TrendScore, int TrendControl);

/// <summary>
/// Werte am Kaderplatz statt am Spieler (A545, A674, A690, A691, A714).
/// </summary>
/// <remarks>
/// [ORIGINAL] Das Original führt jeden Spieler in einem Poolsatz (far:8253, 33 Byte) und nur Spieler der Manager und des Markts
/// zusätzlich in einem Kaderplatz (DGROUP 0x5DC3, 0x34 Byte). „Kaderplatz anlegen“ (Datei 0x42CB1) löscht den Platz (memset
/// 0x42E3A), schreibt +0x0F = Poolindex (0x42E48), Belastung +0x13 = random(80, 120) (0x42E4C–0x42E5E), +0x0E = 0 und ruft
/// 0x4907A (Tendenz, 0x42E6B), dann +0x03 = Pool +0x1B (Ligatore, 0x42E93), +0x06 = Pool +0x1C (Ligaspiele, 0x42EAE), +0x10–+0x12
/// = Pool +0x15–+0x17 (Kondition, Technik, Form; 0x42EC9–0x42F06) und das Gehalt; bei einer Leihe (+0x0C = 99) zusätzlich
/// random(90, 115) (0x42F1F–0x42F34). Alle übrigen Felder – Strafen, Pokal- und Europapokalzähler, Verletzung, Ankündigung +0x18,
/// Über-/Unterzahl +0x19 – sind danach 0.
/// Beleg FILE05 → FILE07 (DAFFNER, Pool 158, vom Computermarkt gekauft): Markt-Platz +0x19 = 0xCA, +0x13 = 103, +0x0E = 40 →
/// neuer Kaderplatz +0x19 = 0, +0x13 = 99, +0x0E = 57; Stärken 67/88/51 und +0x06 = 2 wie im Pool.
/// Der Kauf 0x477E7 legt so einen Platz an und kopiert den Markt-Platz nur bei einer Leihe ([bp−0xC]) oder beim Zurückziehen des
/// eigenen Angebots ([bp−0x11], 0x474E4) darüber (0x478CF–0x47907); beim Kauf von einem Manager ([bp−0x12], 0x4774E) übernimmt er
/// nur +0x09, +0x17, +0x0D, +0x00, +0x01 und +0x02 (0x4787D–0x478CB).
/// </remarks>
public static class SquadSlotRules
{
    /// <summary>Höchstwert der Byte-Zähler Pool +0x1B/+0x1C und Kaderplatz +0x03/+0x06. [ORIGINAL] Datei 0x542D5, 0x54322 (cmp 0xFF).</summary>
    public const int CounterMax = 255;

    /// <summary>
    /// Zieht Belastung und Tendenz eines neuen Kaderplatzes. [ORIGINAL] Datei 0x42E4C–0x42E5E: random(80, 120); Datei 0x4907A:
    /// +0x0E = random(35, 65), +0x14 = random(1, 13) | random(1, 3) &lt;&lt; 4 | random(0, 1) &lt;&lt; 7 (<see cref="Player.RollTrend"/>).
    /// </summary>
    internal static SlotStart Roll(RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var strain = TransferRules.Random16(random, PlayerFactory.StartStrainMin, PlayerFactory.StartStrainMax);
        var (score, control) = Player.DrawTrend(random);
        return new SlotStart(strain, score, control);
    }

    /// <summary>
    /// Zug des Leihgehalts in 0x42CB1 (Datei 0x42F1F–0x42F34: · random(90, 115) / 100 bei Argument 99), ohne das Gehalt zu bilden
    /// (Zwillingsströme in Tests). Das Gehalt selbst bleibt nach der Kopie des Markt-Platzes erhalten (Datei 0x4783A, 0x47929) und
    /// entsteht in <see cref="Contracts.LoanSalary"/> (A118).
    /// </summary>
    internal static void ConsumeLoanSalary(RandomSource random) => _ = TransferRules.Random16(random, 90, 115);

    /// <summary>
    /// Eingespielte Reihe (Kaderplatz +0x02, A093) aller Kaderplätze eines Managers vor dem Spiel. [ORIGINAL] Spielabrechnung 0x544C0
    /// (läuft vor den Minuten, <c>MatchGate.cs</c>), Kaderplatzschleife Datei 0x548A8–0x548E7: je Kaderplatz in Kaderfolge (Anzahl
    /// 0x120:0x66 Modus 0, Datei 0x5482D) random(0, 4); bei 0 wird +0x02 = +0x15 &amp; 0x7F (Reihe der Aufstellung ohne Sturmbit, 0 =
    /// nicht aufgestellt, Torhüter 1). Jeder Platz würfelt, auch nicht eingesetzte. Beleg <c>a093</c>: FILE71/72 alle +0x02 = 0, nach
    /// einem Spieltag FILE73 Berlin Plätze 1, 4, 6, 19 und München 14, FILE74 München 2, 14, 18 – jeweils gleich der Reihe, rund ein
    /// Fünftel der Plätze. [ORIGINAL] A939: Gelesen wird +0x15 jedes Platzes (<see cref="Club.SlotLine"/>): ein Verletzter, den das
    /// Remake aus der Aufstellung nimmt, spielt wie im Original seine alte Reihe ein (<see cref="Player.LastLine"/>).
    /// </summary>
    internal static void RollPlayedLines(Club club, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(club);
        ArgumentNullException.ThrowIfNull(random);
        var players = club.Players.ToList();
        for (var i = 0; i < Math.Min(players.Count, OriginalSaveGame.SquadSlotsPerManager); i++)
        {
            if (TransferRules.Random16(random, 0, 4) != 0)
                continue;
            players[i].SetPlayedLine(club.SlotLine(players[i]) & 0x7F);
        }
    }
}

public sealed partial class Player
{
    /// <summary>
    /// Kondition im Poolsatz (Pool +0x15), wenn sie von der des Kaderplatzes (+0x10, <see cref="Condition"/>) abweicht; sonst null.
    /// Wer den Kaderplatz eines Spielers mit Kaderplatz ändert, schreibt über <see cref="SetSlotStrengths"/> (hält den Poolwert fest).
    /// [ORIGINAL] Die Drift 0x054D9 ändert den Poolsatz jedes Platzes 1 … 199, auch von Spielern mit Kaderplatz (Datei 0x0564C–0x05712,
    /// A714); der Kaderplatz übernimmt den Poolwert erst, wenn er neu angelegt wird (0x42EC9). Spieler ohne Kaderplatz (Computervereine,
    /// freie Poolplätze) tragen den Poolwert direkt in <see cref="Condition"/>.
    /// </summary>
    public int? PoolCondition { get; private set; }

    internal void SetPoolCondition(int? value) => PoolCondition = value;

    /// <summary>Technik im Poolsatz (Pool +0x16), wenn sie von der des Kaderplatzes (+0x11) abweicht; sonst null (wie <see cref="PoolCondition"/>).</summary>
    public int? PoolTechnique { get; private set; }

    internal void SetPoolTechnique(int? value) => PoolTechnique = value;

    /// <summary>
    /// Eingespielte Reihe am Kaderplatz (+0x02, A093): 1 … 4 wie die Reihe der Aufstellung (+0x15 ohne Sturmbit), 0 = keine. Gewürfelt
    /// vor jedem Spiel (<see cref="SquadSlotRules.RollPlayedLines"/>), gelesen im Spiel bei Level 4/5 (<c>MatchEngine.ManagedLineValues</c>,
    /// Datei 0x09A65–0x09A8A). [ORIGINAL] Ein neuer Kaderplatz beginnt mit 0 (memset 0x42E3A), der Kauf von einem Manager übernimmt den
    /// Wert (Datei 0x478C4); der Saisonwechsel lässt ihn stehen (Datei 0x27A0C–0x27AA8, A088).
    /// </summary>
    public int PlayedLine { get; private set; }

    internal void SetPlayedLine(int value) => PlayedLine = value;

    /// <summary>Kondition und Technik des Poolsatzes (Pool +0x15/+0x16).</summary>
    public (int Condition, int Technique) PoolStrengths => (PoolCondition ?? Condition, PoolTechnique ?? Technique);

    /// <summary>
    /// Schreibt Kondition und Technik in den Poolsatz. Mit Kaderplatz (<paramref name="hasSlot"/>) bleiben die Werte des Platzes, die
    /// Poolwerte stehen abweichend in <see cref="PoolCondition"/>/<see cref="PoolTechnique"/>; ohne Kaderplatz sind sie die Werte des
    /// Spielers.
    /// </summary>
    internal void SetPoolStrengths(int condition, int technique, bool hasSlot)
    {
        if (!hasSlot)
        {
            (Condition, Technique) = (condition, technique);
            PoolCondition = PoolTechnique = null;
            return;
        }
        PoolCondition = condition == Condition ? null : condition;
        PoolTechnique = technique == Technique ? null : technique;
    }

    /// <summary>
    /// Schreibt Kondition und Technik in den Kaderplatz (+0x10/+0x11); der Poolsatz (+0x15/+0x16) bleibt. [ORIGINAL] Das Training
    /// (Funktion Datei 0x659C, <see cref="TrainingRules.Apply"/>) ändert nur den Kaderplatz: zwischen zwei Ständen derselben Saison
    /// ändert sich Pool +0x15/+0x16 nie, auch nicht bei vorher gleichen Werten (FILE50→FILE63, FILE02→FILE03, FILE71→FILE74;
    /// -01). War der Poolwert gleich dem Kaderplatz (null), wird er vor dem Schreiben festgehalten.
    /// </summary>
    internal void SetSlotStrengths(int condition, int technique)
    {
        if (condition != Condition)
            PoolCondition ??= Condition;
        if (technique != Technique)
            PoolTechnique ??= Technique;
        (Condition, Technique) = (condition, technique);
    }

    /// <summary>
    /// Kaderplatz aus dem Pool (Kondition, Technik, Form). [ORIGINAL] Datei 0x42EC9–0x42F06 (in 0x42CB1). Gilt auch, wenn der
    /// Spieler einen Managerkader verlässt (Verkauf an einen Computerverein, Datei 0x46F3C–0x46FCF; Abgabe vom Markt 0x474B1): der
    /// Kaderplatz entfällt, es bleiben die Poolwerte. [REMAKE] Computervereine haben keine Kaderplätze; ihr Spieler trägt die Poolwerte.
    /// </summary>
    internal void AdoptPoolValues()
    {
        (Condition, Technique) = PoolStrengths;
        PoolCondition = PoolTechnique = null;
        AdoptPoolForm();
    }

    /// <summary>Neuer Spieler (ohne ID) mit Art, Alter, Talent, Stärken und Belastung dieses Spielers und anderem Namen.</summary>
    internal Player CopyBaseValues(string name) => new()
    {
        Name = name, Role = Role, Age = Age, Talent = Talent, Condition = Condition, Technique = Technique, Form = Form, Strain = Strain,
    };

    /// <summary>Tauscht Alter, Talent und Stärken mit <paramref name="other"/>.</summary>
    internal void SwapBaseValues(Player other)
    {
        (Age, other.Age) = (other.Age, Age);
        (Talent, other.Talent) = (other.Talent, Talent); // Platzwert 0 (N1)
        (Condition, other.Condition) = (other.Condition, Condition);
        (Technique, other.Technique) = (other.Technique, Technique);
        (Form, other.Form) = (other.Form, Form);
    }

    /// <summary>Tauscht die Länderspiele mit <paramref name="other"/>.</summary>
    internal void SwapCaps(Player other) => (Caps, other.Caps) = (other.Caps, Caps);

    /// <summary>
    /// Der Spieler verlässt am Saisonende den Kader und steht wieder nur im Pool (Ende einer Leihe vom Markt): Werte des Poolsatzes, keine
    /// Verletzung oder Sperre (beide führt nur der Kaderplatz). Das Alter zählt die Poolschleife noch einmal hoch (<see cref="TransferMarket.AgePool"/>),
    /// der Kaderlauf hat es schon getan.
    /// </summary>
    internal void LeaveSquadForPool()
    {
        AdoptPoolValues();
        Age--;
        InjuredGames = 0;
        SuspendedGames = 0;
    }

    /// <summary>
    /// Felder eines neu angelegten Kaderplatzes (Datei 0x42CB1, siehe <see cref="SquadSlotRules"/>): Belastung und Tendenz aus
    /// <paramref name="start"/>, Über-/Unterzahl 0 (memset; A674), Liga-Tore und -Spiele aus dem Pool (+0x1B/+0x1C, höchstens 255;
    /// A545), beim Torhüter statt der Tore die Gegentore (Datei 0x42E93–0x42E9A kopiert Pool +0x1B für jede Rolle), Pokal- und
    /// Europapokalzähler 0, Ankündigung und Sperre +0x18 = 0, Stärken aus dem Pool (<see cref="AdoptPoolValues"/>). [APPROX] Torhüter eines
    /// Managers (<paramref name="fromManager"/>) beginnen mit 0 Gegentoren: Ihr Poolsatz +0x1B bekommt den Wert im Original erst durch die
    /// Anzeige der Rangliste (Datei 0x25E6E), die das Remake nicht nachbildet. Strafen, Verletzung und eingespielte Reihe (+0x00, +0x01, +0x09, +0x0D,
    /// +0x17, +0x02) übernimmt nur der Kauf von einem Manager (<paramref name="fromManager"/>, Datei 0x4787D–0x478CB).
    /// </summary>
    internal void ApplyNewSlot(SlotStart start, bool fromManager)
    {
        // [ORIGINAL] Der neue Platz übernimmt Pool +0x1C (0x42CB1), also ohne Play-offs und Aufstiegsrunde.
        var leagueGames = Math.Min(SquadSlotRules.CounterMax, PoolLeagueGames);
        var leagueGoals = Role == PlayerRole.Goalkeeper ? 0 : Math.Min(SquadSlotRules.CounterMax, SeasonGoals(CompetitionSlot.League));
        Games = leagueGames;
        Goals = leagueGoals;
        CupGames = EuropeGames = CupGoals = EuropeGoals = PlayoffGames = 0;
        if (Role == PlayerRole.Goalkeeper)
            GoalsAgainst = fromManager ? 0 : Math.Min(SquadSlotRules.CounterMax, GoalsAgainst);
        if (!fromManager)
        {
            Penalties2 = Penalties5 = 0;
            PlayedLine = 0;
            InjuredGames = 0;
            InjuryKind = InjuryKinds.Unknown;
            SetOfferClubResidue(null);
        }
        RecordMatchSlot(played: false, energy: 0); // +0x1A/+0x1B = 0 (memset 0x42E3A; der Kauf vom Manager übernimmt sie nicht)
        LastLine = 0; // A939: +0x15 = 0 (memset 0x42E3A; der Kauf vom Manager übernimmt +0x15 nicht)
        Notice = ContractNotice.None;
        NoticeYears = 0;
        NegotiationLock = 0;
        HiddenSkill1 = HiddenSkill2 = 0;
        Strain = start.Strain;
        SetTrendScore(start.TrendScore, start.TrendControl);
        AdoptPoolValues();
    }
}

/// <summary>
/// Kaderplatz +0x19: unteres Halbbyte = Unterzahl (<see cref="Player.HiddenSkill1"/>), oberes = Überzahl
/// (<see cref="Player.HiddenSkill2"/>), je 0 … 15. Analyse: docs/archiv/analyse/re-nachtrag.md, Abschnitt 6 (A185, A186).
/// </summary>
/// <remarks>
/// [ORIGINAL] Schreiber: Spielstart Managerkader Datei 0x299F4 und Managerkader-Neuanlage in Datei 0x5AF50 (Datei 0x5B239,
/// 0x5B262), Talent Datei 0x06F23, Listenwechsel auf den Transfermarkt Datei 0x49803 – je (random(3, 12) &lt;&lt; 4) |
/// random(3, 12), das obere Halbbyte zuerst gezogen; Kader des Nationalteams Datei 0x3CB2C = 0x77; Training Datei 0x06B01
/// (0 … 15, <see cref="TrainingRules.Apply"/>). Beleg Spielstände: FILE01/09/10/12 alle Plätze 3 … 12.
/// [ORIGINAL] (A674): Der Wert gehört zum Kaderplatz. Jeder neue Platz beginnt mit 0 (memset 0x42E3A in
/// 0x42CB1, <see cref="Player.ApplyNewSlot"/>); der Kauf vom Markt legt so einen Platz an und kopiert den Markt-Platz nur bei einer
/// Leihe oder beim Zurückziehen des eigenen Angebots darüber (Datei 0x478CF–0x47907) – beim Kauf ist der Wert danach 0 (FILE05 →
/// FILE07: DAFFNER Markt 0xCA → 0). Länderspiele rechnen mit 7/7 (<see cref="ForMatch"/>), ohne den Vereinswert zu ändern.
/// (A675, A676): Jeder Startwurf zieht an der Stelle des Originals aus dem gemeinsamen Strom
/// <see cref="GameState.OriginalRandom"/> – Spielstart je Kaderplatz nach 0x42CB1 (Datei 0x299BF, 0x299D3;
/// <see cref="TransferModule.ApplyStartSalaries"/>), Talent Datei 0x06F02/0x06F16 (<see cref="FinanceModule.JoinScoutedTalent(Manager, int, int)"/>),
/// Markt Datei 0x497C7 (<see cref="TransferPoolRules.RollSlotFields"/>). Die frühere eigene Quelle (aus dem Zustand des Stroms
/// abgeleitet) entfällt; neue Spieler ohne Kaderplatz eines Managers (Nachwuchs der Computervereine, Neuanlage im Pool) würfeln
/// nicht mehr und behalten den Vorgabewert, bis sie einen Kaderplatz bekommen.
/// </remarks>
public static class HiddenSkills
{
    /// <summary>Grenzen des Startwurfs je Halbbyte. [ORIGINAL] random(3, 12), siehe oben.</summary>
    public const int StartMin = 3, StartMax = 12;

    /// <summary>Wert je Halbbyte im Kader des Nationalteams. [ORIGINAL] Datei 0x3CB2C: 0x77.</summary>
    public const int NationalTeam = 7;

    /// <summary>Größter Wert je Halbbyte (Training). [ORIGINAL] Datei 0x4BD35: 0 … 15.</summary>
    public const int Max = 15;

    /// <summary>
    /// Startwurf eines Kaderplatzes: erst Überzahl (oberes Halbbyte), dann Unterzahl. [ORIGINAL] Datei 0x299B7–0x299F4.
    /// </summary>
    internal static void Roll(Player p, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(p);
        p.SetHiddenSkill2(TransferRules.Random16(random, StartMin, StartMax));
        p.SetHiddenSkill1(TransferRules.Random16(random, StartMin, StartMax));
    }

    /// <summary>
    /// Werte im Spiel: (Überzahl, Unterzahl). Im Länderspiel des Bundestrainers 7/7 (Satz 5, Datei 0x3CB2C), sonst die des
    /// Spielers.
    /// </summary>
    public static (int Overplay, int Underplay) ForMatch(Player p, bool nationalTeam) =>
        nationalTeam ? (NationalTeam, NationalTeam) : (p.HiddenSkill2, p.HiddenSkill1);
}
