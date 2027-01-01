namespace EishockeyManager.Core;

/// <summary>
/// Taktik eines Vereins (Hauptmenü → Mannschaft → Taktik): Torwartwechsel, Linienwechsel mit Minuten je Reihe
/// und für jeden der vier Blöcke Einsatz und Angriff je Spielstand.
/// </summary>
/// <remarks>
/// Belege aus em.exe (Taktikbildschirm Datei 0x47F2B, Spielvorbereitung Datei 0x8365, Spielstand Datei 0x939A):
/// <list type="bullet">
/// <item>[ORIGINAL] Je Block und Spielstand ein Byte; Zeile „Grundwert“ ist der Grundwert, die übrigen fünf Zeilen
///   sind Zuschläge darauf. Einsatz ist ein Prozentwert (Obergrenze 100), Angriff eine Stufe (Obergrenze 7);
///   Grundwert + Zuschlag darf die Obergrenze nicht überschreiten (Datei 0x488E9–0x48925, 0x48971–0x489A8).
///   Je Manager 4 Blöcke × 6 Werte: Einsatz DGROUP 0xCAE9 + 0x30 · Manager, Angriff 0xCB01 + 0x30 · Manager.</item>
/// <item>[ORIGINAL] Modus 0 „AUTOM.“, 1 „SEMI“, 2 „MANUELL“ (Texte DGROUP 0x5A4; Einsatz DGROUP 0xA6FB, Angriff 0xA707
///   je Manager). Nur bei „SEMI“ sind die Werte hell und mit den Pfeilen änderbar (Datei 0x47D9B, 0x488F6), Schritt 1.</item>
/// <item>[ORIGINAL] Vor jedem Spiel setzt die Automatik die Werte des Vereins, wenn der Modus „AUTOM.“ ist oder der
///   Verein keinen Manager hat (Datei 0x8365, Aufruf je Paarung Datei 0x36D12): Sind die doppelten Stärken beider
///   Teams weniger als 25 auseinander, Einsatz 60 mit Zuschlägen 0/25/20/30/0, sonst 40 mit 20/20/15/20/0
///   (DGROUP 0x4912); Angriff 0 mit 5/6/4/4/0, wenn das eigene Team schwächer ist, sonst 4/5/6/7/4 (DGROUP 0x491C).</item>
/// <item>[ORIGINAL] Im Spiel gilt Grundwert + Zuschlag des Spielstands; „hoch“ ab 3 Toren Differenz. Einsatz wird auf
///   0…100 begrenzt, Angriff in drei Bit gespeichert (Datei 0x939A–0x9506). Bei „MANUELL“ überschreibt das Spiel
///   die Werte nicht (sie werden im Live-Spiel gesetzt, Datei 0x94E2, 0x9516).</item>
/// <item>[ORIGINAL] A180, Vereine wie das Nationalteam: Beim Spielstart stehen die eigenen Werte (DGROUP 0xCAE9/0xCB01
///   + 0x30 · m) und die Vereinsfelder 0x26–0x2B/0x35–0x3A aller Vereine auf 0 (FILE29/30, FILE01/12/15/27); die Automatik
///   schreibt erst vor dem ersten Spiel (FILE31: Kaufbeuren 60/0/25/20/30/0 und 0/4/5/6/7/4, eigene Werte weiter 0). Die
///   Anzeige „AUTOM.“ zeigt bis dahin 0, danach die Zeile des letzten Spiels (<see cref="RecordAutoLine"/>, aufgerufen je
///   Spiel aus <see cref="MatchEngine.LiveTeamOf"/>); SEMI zeigt die eigenen Werte, anfangs 0 (<c>file33_15</c>).
///   <c>docs/archiv/analyse/re-runde-14.md</c>, A180. [REMAKE] ältere Spielstände behalten Startwert und Anzeige der
///   ausgeglichenen Zeile (<see cref="KeepsLastAutoLine"/> = false, keine Migration).</item>
/// <item>[ORIGINAL] Der Bildschirm zeigt und ändert in jedem Modus die Vereinsfelder. Nach einem Klick auf ein Modusfeld, das danach auf 1 steht
///   („SEMI“), werden sie zu den eigenen Werten des gezeigten Blocks, Einsatz und Angriff zusammen (Datei 0x48CA2–0x48D15): „SEMI“ beginnt mit
///   den Werten der Automatik (<see cref="SwitchEffortMode"/>). Zurück auf „AUTOM.“ bleiben sie stehen, bis 0x8365 vor dem nächsten Spiel
///   schreibt. Der Reiter lädt die eigenen Werte seines Blocks in die Vereinsfelder (Datei 0x485DD–0x4864A); Verlassen und Spiel rechnen also mit dem
///   gewählten Block. Nachbildung <c>r36_funde_mannschaft.py</c>, Abschnitte 1 und 2. [ABWEICHUNG] Bei „AUTOM.“ lädt der Reiter nichts: Im
///   Original spielte „AUTOM.“ danach mit den eigenen Werten, meist ohne Einsatz, nur weil der Manager einen Reiter ansieht.</item>
/// <item>[ORIGINAL] Nationalteam (<see cref="National"/>): kein Startwert. Die Automatik 0x8365 schreibt
///   Einsatz (Felder 0x26–0x2B) und Angriff (0x35–0x3A) in den Vereinssatz nur vor einem Spiel, und nur wenn der Verein
///   keinen Manager hat oder dessen Modus „AUTOM.“ ist (Datei 0x8421–0x847D Einsatz, 0x8481–0x84BD Angriff); Aufrufe
///   nur je Paarung des Spieltagsablaufs (Datei 0x36D12/0x36D49, 0x36F27/0x36F5A). Es gibt keinen Start- oder
///   Ernennungswert und keine Unterscheidung nach Modus: bis zum ersten Spiel steht „AUTOM.“ auf 0 (DOSBox
///   `nur-weltkugel/26`), danach auf den Werten des letzten Spiels (<see cref="RecordAutoLine"/>). Die eigenen Werte
///   des Bundestrainers (DGROUP 0xCAE9/0xCB01 + 0x30 · 5) schreibt nur der Taktikbildschirm (Datei 0x48607 ff.) und
///   das Laden (Datei 0x5C38C, 0x5CD7D) – sie beginnen ebenfalls bei 0.</item>
/// <item>[ORIGINAL] „MANUELL“: vor dem Spiel die eigenen Werte wie „SEMI“ (Vereinsfeld 0x26 = Grundwert + „Unentschieden“,
///   Datei 0x48E62); im Spiel schreibt 0x939A weder Einsatz (Datei 0x9516) noch Angriff (Datei 0x94E2) – kein
///   Nachführen nach dem Spielstand und kein Energieabzug (<see cref="OriginalMinutes.FollowTactics"/>). Das Live-Spiel mit Eingriff
///   (<c>MatchIntervention.SetEffort</c>, <c>SetAttack</c>, LiveMatchScreen) setzt die Werte bei „MANUELL“ wie das Original.</item>
/// <item>[ORIGINAL] Der Einsatz wirkt nur über Vereinsfeld 0x26 in der Spielberechnung (0x368B1/0x977F, Energie
///   0x87F7), nicht als Zuschlag auf eine Spielstärke (A178, A182).</item>
/// </list>
/// </remarks>
public sealed partial class Tactics
{
    public const int Blocks = Lineup.Blocks;
    public const int Situations = 6;

    /// <summary>[ORIGINAL] Obergrenze des Einsatzes (Prozent; Datei 0x488E9: 0x64).</summary>
    public const int MaxEffort = 100;

    /// <summary>[ORIGINAL] Obergrenze des Angriffs (Datei 0x48923: 7).</summary>
    public const int MaxAttack = 7;

    /// <summary>
    /// [ORIGINAL] Minuten-Vorgabe: die vier Reihen eines Teils zusammen höchstens 20 Minuten (Datei 0x48899: 0x14,
    /// Pfeilgrenze Datei 0x4889F–0x488CE und 0x489C3).
    /// </summary>
    public const int MaxMinutesPerPart = 20;

    /// <summary>[ORIGINAL] Summe der umgerechneten Minuten-Vorgabe je Teil (Datei 0x48FA7/0x49019: 8).</summary>
    public const int MinuteQuotaSum = 8;

    /// <summary>[ORIGINAL] Tordifferenz ab der eine Führung bzw. ein Rückstand „hoch“ ist (Datei 0x93E7: Differenz &gt; 2).</summary>
    public const int HighMargin = 3;

    /// <summary>[ORIGINAL] Grenze der doppelten Stärkedifferenz für ein ausgeglichenes Spiel (Datei 0x840E: 0x19).</summary>
    public const int EvenMatchLimit = 25;

    /// <summary>[ORIGINAL] Einsatz der Automatik: Grundwert und Zuschläge (DGROUP 0x4912 ff., Datei 0x8413/0x841C).</summary>
    private static readonly int[] EvenEffort = [60, 0, 25, 20, 30, 0];
    private static readonly int[] UnevenEffort = [40, 20, 20, 15, 20, 0];

    /// <summary>[ORIGINAL] Angriff der Automatik (DGROUP 0x491C ff.; Grundwert 0, Datei 0x8499).</summary>
    private static readonly int[] UnderdogAttack = [0, 5, 6, 4, 4, 0];
    private static readonly int[] FavouriteAttack = [0, 4, 5, 6, 7, 4];

    private readonly int[,] _effort = new int[Blocks, Situations];
    private readonly int[,] _attack = new int[Blocks, Situations];
    private readonly int[,] _minutes = new int[Blocks, 2];

    /// <summary>
    /// Angezeigte Werte unter „AUTOM.“ (Grundwert und fünf Zuschläge) = Werte, die die Automatik vor dem letzten Spiel
    /// geschrieben hat (Vereinssatz 0x26–0x2B bzw. 0x35–0x3A). null = Anzeige der ausgeglichenen Zeile (Spielstände vor
    /// [REMAKE] siehe Klasse).
    /// </summary>
    private readonly int[]? _shownAutoEffort;
    private readonly int[]? _shownAutoAttack;

    /// <summary>
    /// Wurde seit der letzten Automatik ein Blockreiter geklickt? [ORIGINAL] Dann stehen in den Vereinsfeldern die eigenen Werte des gezeigten Blocks (Datei
    /// 0x485DD–0x4864A), und „SEMI“ kopiert sie auf sich selbst: Eigene Werte gehen nicht verloren (<see cref="SwitchMode"/>). Die Spielvorbereitung
    /// schreibt die Felder neu (<see cref="RecordAutoLine"/>).
    /// </summary>
    private bool _tabLoaded;

    /// <summary>
    /// [ORIGINAL] Taktik eines Vereins (A180, siehe Klasse): eigene Werte und Anzeige unter „AUTOM.“ stehen auf 0, bis die
    /// Automatik vor dem ersten Spiel schreibt – wie <see cref="National"/>.
    /// </summary>
    public Tactics()
        : this(new int[Situations], new int[Situations], new int[Situations], new int[Situations])
    {
    }

    /// <summary>
    /// Startwerte eines Vereins älterer Spielstände (ausgeglichene Zeile 60/0/25/20/30/0 und 0/4/5/6/7/4, Anzeige „AUTOM.“ ohne
    /// letzte Automatik, <see cref="KeepsLastAutoLine"/> = false) – so laden Spielstände vor A180. Gebraucht zum Erkennen
    /// unveränderter alter Startwerte und in Tests der
    /// Taktikrechnung.
    /// </summary>
    public static Tactics LegacyStart() => new(EvenEffort, FavouriteAttack);

    private Tactics(int[] effort, int[] attack)
    {
        for (var b = 0; b < Blocks; b++)
        {
            for (var i = 0; i < Situations; i++)
            {
                _effort[b, i] = effort[i];
                _attack[b, i] = attack[i];
            }
        }
    }

    /// <summary>
    /// [ORIGINAL] Taktik des Nationalteams ohne Startwert (siehe Klasse): eigene Werte und Anzeige unter „AUTOM.“
    /// stehen auf 0, bis die Automatik vor dem ersten Spiel schreibt.
    /// </summary>
    public static Tactics National()
    {
        var zero = new int[Situations];
        return new Tactics(zero, zero, new int[Situations], new int[Situations]);
    }

    private Tactics(int[] effort, int[] attack, int[] shownAutoEffort, int[] shownAutoAttack)
        : this(effort, attack)
    {
        _shownAutoEffort = shownAutoEffort;
        _shownAutoAttack = shownAutoAttack;
    }

    /// <summary>Führt diese Taktik die Werte des letzten Spiels für die Anzeige unter „AUTOM.“ (jede neue Taktik)?</summary>
    public bool KeepsLastAutoLine => _shownAutoEffort is not null;

    /// <summary>
    /// [ORIGINAL] Spielvorbereitung 0x8365 für die Anzeige: schreibt die Zeile der Automatik gegen einen Gegner, wenn
    /// der jeweilige Modus „AUTOM.“ ist (Einsatz und Angriff getrennt, Datei 0x8421 bzw. 0x8481). Nur bei Taktiken
    /// mit <see cref="KeepsLastAutoLine"/>; die Werte bleiben bis zum nächsten Spiel stehen, auch über den
    /// Saisonwechsel. Auch das Nachführen im Spiel liest sie (<see cref="FollowedEffort"/>, <see cref="FollowedAttack"/>).
    /// [ORIGINAL] Ohne Manager (Vereinsfeld 0x16 = 0, Datei 0x842B) schreibt 0x8365 beide Zeilen ohne Blick auf die
    /// Modi (<paramref name="unmanaged"/>).
    /// </summary>
    internal void RecordAutoLine(int ownStrength, int opponentStrength, bool unmanaged = false)
    {
        if (_shownAutoEffort is null || _shownAutoAttack is null)
            return;
        if (unmanaged || EffortMode == TacticMode.Auto || AttackMode == TacticMode.Auto)
            _tabLoaded = false;
        for (var i = 0; i < Situations; i++)
        {
            if (unmanaged || EffortMode == TacticMode.Auto)
                _shownAutoEffort[i] = AutoEffort(ownStrength, opponentStrength, (ScoreSituation)i);
            if (unmanaged || AttackMode == TacticMode.Auto)
                _shownAutoAttack[i] = AutoAttack(ownStrength, opponentStrength, (ScoreSituation)i);
        }
    }

    public GoalieMode Goalie { get; internal set; }
    public LineChangeMode LineChange { get; internal set; }
    public TacticMode EffortMode { get; internal set; }
    public TacticMode AttackMode { get; internal set; }

    /// <summary>[ORIGINAL] Eigene Werte sind nur bei „SEMI“ änderbar (Datei 0x488F6/0x48930).</summary>
    public static bool Editable(TacticMode mode) => mode == TacticMode.Semi;

    /// <summary>Eigener Einsatz eines Blocks (0–3) für einen Spielstand: Grundwert bzw. Zuschlag.</summary>
    public int Effort(int block, ScoreSituation situation) => _effort[block, (int)situation];

    /// <summary>Eigenen Einsatz setzen; begrenzt auf 0 … <see cref="EffortLimit"/>.</summary>
    internal void SetEffort(int block, ScoreSituation situation, int value) =>
        _effort[block, (int)situation] = Math.Clamp(value, 0, EffortLimit(block, situation));

    /// <summary>Eigener Angriff eines Blocks (0–3) für einen Spielstand: Grundwert bzw. Zuschlag.</summary>
    public int Attack(int block, ScoreSituation situation) => _attack[block, (int)situation];

    /// <summary>Eigenen Angriff setzen; begrenzt auf 0 … <see cref="AttackLimit"/>.</summary>
    internal void SetAttack(int block, ScoreSituation situation, int value) =>
        _attack[block, (int)situation] = Math.Clamp(value, 0, AttackLimit(block, situation));

    /// <summary>Höchster zulässiger Einsatz eines Feldes (siehe <see cref="Limit"/>).</summary>
    public int EffortLimit(int block, ScoreSituation situation) => Limit(_effort, MaxEffort, block, situation);

    /// <summary>Höchster zulässiger Angriff eines Feldes (siehe <see cref="Limit"/>).</summary>
    public int AttackLimit(int block, ScoreSituation situation) => Limit(_attack, MaxAttack, block, situation);

    /// <summary>
    /// [ORIGINAL] Zuschlag ≤ Obergrenze − Grundwert; Grundwert ≤ Obergrenze − größter Zuschlag der Zeilen
    /// „hohe Führung“ bis „knapper Rückstand“ (Datei 0x4896C: Schleife 1…4 – „hoher Rückstand“ wird dabei nicht
    /// geprüft). Ein Wert über der Grenze (z. B. nach Senken der Grenze) bleibt stehen, steigt aber nicht weiter.
    /// </summary>
    private static int Limit(int[,] values, int max, int block, ScoreSituation situation)
    {
        int limit;
        if (situation == ScoreSituation.Base)
        {
            limit = max;
            for (var i = 1; i < Situations - 1; i++)
                limit = Math.Min(limit, max - values[block, i]);
        }
        else
            limit = max - values[block, (int)ScoreSituation.Base];
        return Math.Max(limit, Math.Min(values[block, (int)situation], max));
    }

    /// <summary>Minuten-Vorgabe einer Reihe (0–3); <paramref name="forwards"/> = Sturm, sonst Abwehr.</summary>
    public int Minutes(int line, bool forwards) => _minutes[line, forwards ? 1 : 0];

    /// <summary>Minuten setzen; begrenzt auf 0 … <see cref="MinutesLimit"/>. Eine Änderung sichert die Umrechnung (0xCC73).</summary>
    internal void SetMinutes(int line, bool forwards, int value)
    {
        var minutes = Math.Clamp(value, 0, MinutesLimit(line, forwards));
        if (minutes != _minutes[line, forwards ? 1 : 0])
            MarkMinuteQuotaSaved();
        _minutes[line, forwards ? 1 : 0] = minutes;
    }

    /// <summary>
    /// [ORIGINAL] Höchster zulässiger Wert eines Minutenfeldes: 20 − Minuten der übrigen Reihen des Teils (Datei
    /// 0x4889F–0x488CE). Ein Wert über der Grenze (z. B. aus einem älteren Spielstand) bleibt stehen, steigt aber nicht.
    /// </summary>
    public int MinutesLimit(int line, bool forwards)
    {
        var part = forwards ? 1 : 0;
        var others = 0;
        for (var l = 0; l < Blocks; l++)
            if (l != line)
                others += _minutes[l, part];
        return Math.Max(MaxMinutesPerPart - others, Math.Min(_minutes[line, part], MaxMinutesPerPart));
    }

    /// <summary>
    /// Umgerechnete Minuten-Vorgabe einer Reihe, gegen die die Spielberechnung im Modus 4 zählt (DGROUP 0xCC73 + 8 ·
    /// Manager + 4 · Teil + Reihe, Datei 0x09140). [ORIGINAL] Datei 0x48E62 beim Verlassen des Taktikbildschirms
    /// (Datei 0x48EEA–0x4901D): Reihe 1–3 ⌊Min / 2⌋ | (Min &amp; 1), Reihe 4 ⌊Min / 2⌋; dann von Reihe 4 rückwärts im Ring
    /// auf Summe 8: bei Summe &gt; 8 −1 nur bei Werten &gt; 1, sonst +1 (bei Werten ≤ 1 nicht in Reihe 4). Das Remake
    /// rechnet bei Bedarf aus den Minutenfeldern; das ist gleich, weil nur der Bildschirm Minuten und Modus 4 setzt.
    /// </summary>
    public int MinuteQuota(int line, bool forwards) => MinuteQuotas(forwards)[line];

    private int[] MinuteQuotas(bool forwards)
    {
        var part = forwards ? 1 : 0;
        var quota = new int[Blocks];
        var sum = 0;
        for (var l = 0; l < Blocks; l++)
        {
            var m = _minutes[l, part] & 0xFF;
            quota[l] = l < Blocks - 1 ? (m >> 1) | (m & 1) : m >> 1;
            sum += quota[l];
        }
        var step = sum > MinuteQuotaSum ? -1 : 1;
        for (var l = Blocks - 1; sum != MinuteQuotaSum; l = l == 0 ? Blocks - 1 : l - 1)
        {
            if (quota[l] > 1 || (step == 1 && l != Blocks - 1))
            {
                quota[l] += step;
                sum += step;
            }
        }
        return quota;
    }

    /// <summary>Sind die Minutenfelder in Gebrauch? (Nur bei „Minuten-Vorgabe (s.u.)“.)</summary>
    public bool MinutesActive => LineChange == LineChangeMode.MinutesPreset;

    /// <summary>[ORIGINAL] Spielstand aus Sicht des eigenen Teams (Datei 0x93E2–0x9460).</summary>
    public static ScoreSituation Situation(int goalDifference) => goalDifference switch
    {
        >= HighMargin => ScoreSituation.HighLead,
        > 0 => ScoreSituation.NarrowLead,
        0 => ScoreSituation.Tied,
        > -HighMargin => ScoreSituation.NarrowDeficit,
        _ => ScoreSituation.HighDeficit,
    };

    /// <summary>
    /// [ORIGINAL] Einsatz der Automatik für ein Spiel (Datei 0x8365 ff.): ausgeglichen, wenn die doppelten Stärken
    /// weniger als <see cref="EvenMatchLimit"/> auseinanderliegen.
    /// </summary>
    public static int AutoEffort(int ownStrength, int opponentStrength, ScoreSituation situation) =>
        (Math.Abs(2 * ownStrength - 2 * opponentStrength) < EvenMatchLimit ? EvenEffort : UnevenEffort)[(int)situation];

    /// <summary>[ORIGINAL] Angriff der Automatik: Zeile für den Schwächeren, wenn die eigene Stärke kleiner ist.</summary>
    public static int AutoAttack(int ownStrength, int opponentStrength, ScoreSituation situation) =>
        (ownStrength < opponentStrength ? UnderdogAttack : FavouriteAttack)[(int)situation];

    /// <summary>
    /// Angezeigter Einsatz: bei „AUTOM.“ die Werte des letzten Spiels (vorher 0, [ORIGINAL] A180/); in Spielständen vor
    /// beim Verein die Automatik für ein ausgeglichenes Spiel ([APPROX], siehe Klasse); sonst der eigene Wert.
    /// </summary>
    public int ShownEffort(int block, ScoreSituation situation) =>
        EffortMode != TacticMode.Auto ? Effort(block, situation)
        : _shownAutoEffort is { } shown ? shown[(int)situation]
        : AutoEffort(0, 0, situation);

    /// <summary>
    /// Modus des Einsatzes wechseln, <paramref name="block"/> ist der gezeigte Block. [ORIGINAL] Datei 0x48C90–0x48D15, siehe Klasse.
    /// </summary>
    internal void SwitchEffortMode(TacticMode mode, int block) => SwitchMode(mode, EffortMode, () => EffortMode = mode, block);

    /// <summary>Modus des Angriffs wechseln, sonst wie <see cref="SwitchEffortMode"/>.</summary>
    internal void SwitchAttackMode(TacticMode mode, int block) => SwitchMode(mode, AttackMode, () => AttackMode = mode, block);

    private void SwitchMode(TacticMode mode, TacticMode before, Action set, int block)
    {
        if (mode == before)
            return;
        // [ABWEICHUNG] Ein Block ohne Einsatz bekommt auch nach einem Reiterklick die gezeigte Zeile, der Angriff nur, wenn der Block ganz leer ist (Angriff 0
        // ist eine gültige Eingabe); im Original begänne „SEMI“ dort mit Einsatz 0.
        var situations = Enum.GetValues<ScoreSituation>();
        var keepEffort = _tabLoaded && situations.Any(s => Effort(block, s) != 0);
        var keepAttack = _tabLoaded && (keepEffort || situations.Any(s => Attack(block, s) != 0));
        var shown = situations.Select(s => (Effort: mode == TacticMode.Semi && keepEffort ? Effort(block, s) : ShownEffort(block, s),
            Attack: mode == TacticMode.Semi && keepAttack ? Attack(block, s) : ShownAttack(block, s))).ToArray();
        set();
        for (var i = 0; i < Situations; i++)
        {
            if (mode == TacticMode.Semi)
                (_effort[block, i], _attack[block, i]) = shown[i];
            if (_shownAutoEffort is not null && _shownAutoAttack is not null)
                (_shownAutoEffort[i], _shownAutoAttack[i]) = shown[i];
        }
    }

    /// <summary>Klick auf den Reiter von <paramref name="block"/>: hält die gezeigten Werte fest (<see cref="StoreShownLine"/>, <see cref="_tabLoaded"/>).</summary>
    internal void SelectTab(int block)
    {
        StoreShownLine(block);
        _tabLoaded = true;
    }

    /// <summary>
    /// Hält die gezeigten Werte des Blocks nach einem Reiter oder einer Eingabe als Vereinsfelder 0x2D, 0x27–0x2B und 0x35–0x3A fest, wo der Modus
    /// eigene Werte zeigt. [ORIGINAL] Reiter Datei 0x485DD–0x48654, Eingabe Datei 0x48A2F–0x48A4F.
    /// </summary>
    internal void StoreShownLine(int block)
    {
        if (_shownAutoEffort is null || _shownAutoAttack is null)
            return;
        for (var i = 0; i < Situations; i++)
        {
            _shownAutoEffort[i] = ShownEffort(block, (ScoreSituation)i);
            _shownAutoAttack[i] = ShownAttack(block, (ScoreSituation)i);
        }
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x48E98–0x48EDC beim Verlassen: Zuschläge des Einsatzes über 100 − Grundwert werden darauf gekürzt. Das trifft nur
    /// „hoher Rückstand“, weil die Pfeilgrenze des Grundwerts ihn auslässt (<see cref="Limit"/>). [APPROX] Das Original kürzt nur die Vereinsfelder; hier
    /// kürzt es auch den eigenen Wert des Blocks, der im Original beim nächsten Klick auf seinen Reiter ungekürzt wiederkäme.
    /// </summary>
    internal void TrimEffort(int block)
    {
        var room = MaxEffort - ShownEffort(block, ScoreSituation.Base);
        for (var i = 1; i < Situations; i++)
        {
            if (ShownEffort(block, (ScoreSituation)i) <= room)
                continue;
            if (EffortMode != TacticMode.Auto)
                _effort[block, i] = room;
            if (_shownAutoEffort is not null)
                _shownAutoEffort[i] = room;
        }
    }

    /// <summary>
    /// Einsatz, den das Verlassen des Taktikbildschirms nach Vereinsfeld 0x26 schreibt, in jedem Modus: Grundwert + Zuschlag „Unentschieden“
    /// des gezeigten Blocks ([ORIGINAL] 0x48E62, Datei 0x4902B–0x4903E: 0x26 = 0x2D + 0x29).
    /// </summary>
    internal int EffortAfterScreen(int block) => ShownEffort(block, ScoreSituation.Base) + ShownEffort(block, ScoreSituation.Tied);

    /// <summary>Angezeigter Angriff: wie <see cref="ShownEffort"/>.</summary>
    public int ShownAttack(int block, ScoreSituation situation) =>
        AttackMode != TacticMode.Auto ? Attack(block, situation)
        : _shownAutoAttack is { } shown ? shown[(int)situation]
        : AutoAttack(0, 0, situation);

    /// <summary>
    /// [ORIGINAL] Wirksamer Einsatz eines Blocks beim gegebenen Spielstand: Grundwert + Zuschlag, 0…100.
    /// Bei „AUTOM.“ die Automatik gegen einen Gegner der Stärke <paramref name="opponentStrength"/>.
    /// </summary>
    public int EffectiveEffort(int block, int goalDifference, int ownStrength = 0, int opponentStrength = 0)
    {
        var situation = Situation(goalDifference);
        var value = EffortMode == TacticMode.Auto
            ? AutoEffort(ownStrength, opponentStrength, ScoreSituation.Base) + AutoEffort(ownStrength, opponentStrength, situation)
            : _effort[block, 0] + _effort[block, (int)situation];
        return Math.Clamp(value, 0, MaxEffort);
    }

    /// <summary>
    /// [ORIGINAL] Wirksamer Angriff eines Blocks beim gegebenen Spielstand: (Grundwert + Zuschlag) in drei Bit
    /// (Datei 0x94F9–0x9506: <c>shl al,4</c>, Maske 0x70).
    /// </summary>
    public int EffectiveAttack(int block, int goalDifference, int ownStrength = 0, int opponentStrength = 0)
    {
        var situation = Situation(goalDifference);
        var value = AttackMode == TacticMode.Auto
            ? AutoAttack(ownStrength, opponentStrength, ScoreSituation.Base) + AutoAttack(ownStrength, opponentStrength, situation)
            : _attack[block, 0] + _attack[block, (int)situation];
        return value & MaxAttack;
    }

    /// <summary>
    /// Einsatz beim Nachführen im Spiel. [ORIGINAL] 0x939A liest die Vereinsfelder 0x2D und 0x27–0x2B, ohne nach „AUTOM.“ zu fragen (Datei 0x93CA–0x9460): Wer
    /// im Halt auf „AUTOM.“ stellt, spielt bis zum Ende mit den gezeigten Werten weiter, erst die Vorbereitung des nächsten Spiels (0x8365) schreibt die
    /// Zeile der Automatik. Die eigenen Werte bleiben. Nachbildung <c>r36_funde_reste.py</c>, Abschnitt 2. Ohne festgehaltene Zeile (alte
    /// Spielstände) wie <see cref="EffectiveEffort"/>.
    /// </summary>
    internal int FollowedEffort(int block, int goalDifference, int ownStrength, int opponentStrength) =>
        EffortMode == TacticMode.Auto && _shownAutoEffort is { } line
            ? Math.Clamp(line[0] + line[(int)Situation(goalDifference)], 0, MaxEffort)
            : EffectiveEffort(block, goalDifference, ownStrength, opponentStrength);

    /// <summary>Angriff beim Nachführen im Spiel, sonst wie <see cref="FollowedEffort"/> (Vereinsfelder 0x35–0x3A, Datei 0x94E9–0x9506).</summary>
    internal int FollowedAttack(int block, int goalDifference, int ownStrength, int opponentStrength) =>
        AttackMode == TacticMode.Auto && _shownAutoAttack is { } line
            ? (line[0] + line[(int)Situation(goalDifference)]) & MaxAttack
            : EffectiveAttack(block, goalDifference, ownStrength, opponentStrength);

    /// <summary>„AUTOM.“, „SEMI“, „MANUELL“ (DGROUP 0x5A4).</summary>
    public static string ModeText(TacticMode mode) => mode switch
    {
        TacticMode.Semi => "SEMI",
        TacticMode.Manual => "MANUELL",
        _ => "AUTOM.",
    };

    public static string ModeText(GoalieMode mode) => mode == GoalieMode.Manual ? "MANUELL" : "AUTOM.";

    public static string LineChangeText(LineChangeMode mode) => mode switch
    {
        LineChangeMode.TwoLinesOnly => "Spiel nur mit 2 Reihen",
        LineChangeMode.StrongestBlock => "Energiestärkster Block",
        LineChangeMode.ByOpponentLine => "Nach Gegnerreihe",
        LineChangeMode.MinutesPreset => "Minuten-Vorgabe (s.u.)",
        LineChangeMode.FullyManual => "Voll manuell",
        _ => "Automatisch",
    };

    public static string SituationText(ScoreSituation situation) => situation switch
    {
        ScoreSituation.HighLead => "hohe Führung",
        ScoreSituation.NarrowLead => "knappe Führung",
        ScoreSituation.Tied => "Unentschieden",
        ScoreSituation.NarrowDeficit => "knapper Rückstand",
        ScoreSituation.HighDeficit => "hoher Rückstand",
        _ => "Grundwert",
    };
}

public sealed partial class Club
{
    public Tactics Tactics { get; } = new();
}

/// <summary>Ereignis „Taktikbildschirm verlassen“ (A553).</summary>
public sealed partial class SquadModule
{
    /// <summary>
    /// [ORIGINAL] Der Taktikbildschirm des Vereins setzt beim Aufbau Vereinsfeld 0x26 = 0x2D (Grundwert, Datei 0x48003–0x48007),
    /// bearbeitet 0x26 als Grundwert und ruft beim Verlassen ohne Bedingung 0x48E62 (Aufruf Datei 0x48E19): Zuschläge 0x27–0x2B
    /// höchstens 100 − Grundwert, dann 0x2D = 0x26 und 0x26 = 0x2D + 0x29 (Datei 0x4902B–0x4903E; 0x29 = Zuschlag
    /// „Unentschieden“). Die Angriffsbits 0x2C schreibt er nicht. Danach beginnt ein Managerverein mit „SEMI“/„MANUELL“ das nächste
    /// Spiel mit diesem Einsatz (<see cref="MatchEngine.PrepareMatch"/> schreibt 0x26 nur ohne Manager bzw. bei „AUTOM.“), die
    /// Stärke der Vorbereitung 0x368B1 liest ihn in jedem Modus. Bei „AUTOM.“ stehen in den Feldern die Zeilen der Automatik
    /// (<see cref="Tactics.ShownEffort"/>). Verlassen ist eine Bedienaktion, kein bloßes Öffnen (AGENTS.md §4); der Bildschirm
    /// meldet es ohne Bedingung. Bundestrainer: <see cref="OnNationalTacticsLeft"/>.
    /// </summary>
    internal void OnTacticsLeft(Club club)
    {
        ArgumentNullException.ThrowIfNull(club);
        if (club.Index >= NationalTeams.First || !_game.Seasons.IsClubActivelyManaged(club.Index))
            return;
        LeaveTactics(club.Tactics, TacticsBlockOf(club));
    }

    private static void LeaveTactics(Tactics tactics, int block)
    {
        tactics.TrimEffort(block);
        tactics.RecordMatchFields(tactics.EffortAfterScreen(block), tactics.MatchAttack);
    }

    /// <summary>
    /// Block, dessen eigene Werte für <paramref name="club"/> gelten: der im Taktikbildschirm gewählte seines Managers, beim Land des Bundestrainers
    /// der des Zugs 5, sonst 0. [ORIGINAL] Spiel und Vorbereitung lesen die Vereinsfelder, die der Reiter lädt (Datei 0x485DD–0x4864A).
    /// </summary>
    internal int TacticsBlockOf(Club club)
    {
        var turn = MatchEngine.CoachOf(_game, club) is not null ? GameState.NationalCoachTurn
            : _game.Managers.ToList().FindIndex(m => !m.Dismissed && m.ClubIndex == club.Index);
        return turn < 0 ? 0 : ShownBlock(turn);
    }

    private int ShownBlock(int turn) => Math.Clamp(_tacticsBlock[turn], 0, Tactics.Blocks - 1);

    /// <summary>
    /// Verlassen des Taktikbildschirms des Bundestrainers (B31, A893). [ORIGINAL] Derselbe Bildschirm 0x47F2B: der Satz ist der des
    /// Teams des Managers am Zug (Datei 0x47FDA–0x47FFD; Teambyte des Managersatzes 5 DGROUP 0x9EDA = 0x3F Deutschland, gesetzt
    /// bei der Ernennung Datei 0x55485), 0x48E62 schreibt dort beim Verlassen 0x26 = Grundwert + Zuschlag „Unentschieden“ wie
    /// beim Verein (Datei 0x4902B–0x4903E). Das Remake führt diesen Satz als <see cref="NationalModule.NationFieldTactics"/> Deutschlands (A494);
    /// die Spielvorbereitung liest ihn über <see cref="NationalModule.NationalMatchStrength(int)"/>.
    /// </summary>
    internal void OnNationalTacticsLeft()
    {
        if (_game.National.NationalCoach is not { Nation: NationalTeams.Germany })
            return;
        LeaveTactics(_game.National.NationalTactics, ShownBlock(GameState.NationalCoachTurn));
    }

    /// <summary>DGROUP 0xCAE3 + Zug: gewählter Block im Taktikbildschirm (<see cref="GameState.TacticsBlock"/>).</summary>
    private readonly int[] _tacticsBlock = new int[GameState.NationalCoachTurn + 1];

    internal int TacticsBlockOfTurn(int turn) => _tacticsBlock[turn];

    internal void SetTacticsBlockOfTurn(int turn, int block) => _tacticsBlock[turn] = block;
}
