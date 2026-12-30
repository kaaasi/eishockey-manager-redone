using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public static partial class OriginalMinutes
{
    /// <summary>
    /// Energie je Minute in Managerpaarungen. [ORIGINAL] Datei 0x87F7 (Aufruf 0x37FA8/0x37FB2 nach den Abschlüssen, nur
    /// Managerpaarungen):
    /// <list type="bullet">
    /// <item>Computerverein, je Teil und Reihe 0 … 3: Reihe nicht auf dem Eis und Energie &lt; 90 → + 1, mit 1/5 und
    ///   Kondition (Vereinsfeld 0x18 + Teil) &gt; lrandom(0, 100) + 1 mehr. Reihe auf dem Eis: Minuten auf dem Eis + 1 = m;
    ///   − ((lrandom(0, Einsatz) + 75) / 40 + 1) − 4 (m ≥ lrandom(0, 5)) − 8 (m &gt; lrandom(5, 15)), begrenzt 1 … 99.</item>
    /// <item>Managerverein je eingesetztem Kaderplatz ebenso mit der Kondition des Spielers (+0x10); auf dem Eis vorher
    ///   lrandom(0, 4 + (Kondition &gt; Technik)) = 0 → Belastung + 1 (<see cref="Player.Strain"/>, Datei 0x8C82; A184,
    ///   ohne das Nationalteam, siehe dort). Danach Energie der Reihen = (Summe der Feldspieler, Abwehr mit 90 für den fehlenden
    ///   dritten Platz) / 3 (Vereinsfeld 0x1E + 4 · Teil + Reihe).</item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// im Bereich (<c>docs/archiv/analyse/abgleich-dosbox.md</c> §4.2, §4.5): Der DOSBox-Lauf FILE02 → FILE63 lag mit den
    /// Treffern „Belastung + 1“ unter dieser Regel (139 gegen 182 ± 12); fünf weitere Läufe von Spieltag 2 aus FILE50 (FILE66–70)
    /// liegen im Mittel bei 58,4 Treffern gegen 60,9 ± 6,7 im Remake (FILE61 dieses Laufs: 49) – Zufall eines Laufs, keine
    /// kleinere Rate (<c>AbgleichDosboxStrainHitsTests</c>). Gelesene Stellen wie hier (Datei 0x8B31–0x8C82, 0x8DF8,
    /// 0x37E03–0x37FB7, lrandom 0xBFD5).
    /// </remarks>
    internal static void DrainEnergy(LiveTeam team, RandomSource random)
    {
        // A071: [ORIGINAL] Datei 0x08830–0x08A3E: [0xA70E] = Vereinsfeld 0x16 (− 1 bei einem Manager).
        if (team.TurnManager is { } turn)
            turn.Manager = team.ManagerSlot ?? 0;
        if (team.Squad is not { } squad)
        {
            for (var part = 0; part < 2; part++)
            {
                var condition = part == 0 ? team.Defense.Condition : team.Attack.Condition;
                for (var line = 0; line < 4; line++)
                {
                    var e = team.LineEnergy(part, line);
                    if (team.Line(part) != line)
                    {
                        if (e < 90)
                            team.SetLineEnergy(part, line, e + 1 + Bonus(condition, random));
                        continue;
                    }
                    var m = ++team.OnIceMinutes[part];
                    team.SetLineEnergy(part, line, Math.Clamp(e - Drain(team.Effort, m, random), 1, 99));
                }
            }
            return;
        }
        var counts = new int[4, 2];
        var sums = new int[2, 4];
        for (var line = 0; line < 4; line++)
        {
            for (var part = 0; part < 2; part++)
            {
                counts[line, part] = squad.SkatersPerPart[part];
                sums[part, line] = counts[line, part] > 1 ? (3 - counts[line, part]) * 90 : 0;
            }
        }
        var started = new bool[2];
        var minutes = 0;
        foreach (var p in squad.Players)
        {
            if (!p.Dressed)
                continue;
            var part = p.Position >> 7;
            if ((p.Position & 0x7F) - 1 != team.Line(part))
            {
                if (p.Energy < 90)
                    p.Energy += 1 + Bonus(p.Player.Condition, random);
            }
            else
            {
                if (!started[part])
                {
                    minutes = ++team.OnIceMinutes[part];
                    started[part] = true;
                }
                // [ORIGINAL] Datei 0x8C53–0x8C82: lrandom(0, 4 + (Kondition > Technik)) = 0 → Belastung (+0x13) + 1, Byte (A184),
                // auch beim Nationalteam (A551): dort der Kaderplatz in Satz 5 (eigener Platz A412).
                // P3-3 nicht belegt (docs/archiv/analyse/re-reste-23.md §2): Zug, Bedingung und Byte-Zähler stimmen mit
                // 0x8C53–0x8C82 überein; die Messung FILE19 → FILE20 (JOORIS 76 nach fünf WM-Spielen) erklärt die Rücksetzung aller
                // belegten Plätze des Satzes 5 auf 70 beim Aufbau von „WM Vorbereitung“ (0x3BB20–0x3BB5A, A883 Klasse E).
                if (OriginalMatch.LRnd(random, 0, 4 + (p.Player.Condition > p.Player.Technique ? 1 : 0)) == 0)
                    p.Player.SetStrain((p.Player.Strain + 1) & 0xFF);
                p.Energy = Math.Clamp(p.Energy - Drain(team.Effort, minutes, random), 1, 99);
            }
            var l = p.Position & 0x7F;
            if (l == 0 || p.Goalie)
                continue;
            l--;
            var part2 = ((p.Position - 1) & 0x80) != 0 ? 1 : 0;
            if (counts[l, part2] == 0)
                continue;
            counts[l, part2]--;
            sums[part2, l] += p.Energy;
        }
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < 4; line++)
                team.SetLineEnergy(part, line, sums[part, line] / 3);
    }

    private static int Bonus(int condition, RandomSource random) =>
        OriginalMatch.LRnd(random, 0, 4) == 0 && condition > OriginalMatch.LRnd(random, 0, 100) ? 1 : 0;

    private static int Drain(int effort, int minutes, RandomSource random)
    {
        var d = (OriginalMatch.LRnd(random, 0, effort) + 75) / 40 + 1;
        d += minutes >= OriginalMatch.LRnd(random, 0, 5) ? 4 : 0;
        d += minutes > OriginalMatch.LRnd(random, 5, 15) ? 8 : 0;
        return d;
    }

    /// <summary>[ORIGINAL] Drittelpause 0x84D7(1): Energie aller Reihen und Kaderplätze + 20, höchstens 90.</summary>
    internal static void RecoverEnergy(LiveTeam team)
    {
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < 4; line++)
                team.SetLineEnergy(part, line, MatchEngine.RecoveredEnergy(team.LineEnergy(part, line)));
        if (team.Squad is { } squad)
            foreach (var p in squad.Players)
                p.Energy = MatchEngine.RecoveredEnergy(p.Energy);
    }

    /// <summary>
    /// Linienwechsel-Modus und Torhüter der Computervereine, ungerade Minuten der Managerpaarung. [ORIGINAL] Datei 0x80CB
    /// (a, b, Tore a, Tore b, Minute), Stärken aus dem Puffer der Minute (0x368B1, Gewichtung 1):
    /// <list type="number">
    /// <item>Modi (a, b) = (2, 2); (2, 1), wenn a nach Minute 40 führt oder a weniger Feldspieler hat; (1, 2), wenn a nach
    ///   Minute 40 zurückliegt oder mehr Feldspieler hat – dann ohne Stärkevergleich. Sonst mit s = 2 · Stärke (8 Bit,
    ///   übernommen): s_a + 20 &lt; s_b → (3, 2); s_b + 15 &lt; s_a → (2, 3).</item>
    /// <item>Modus schreiben bei Computervereinen und bei Managern mit „Automatisch“.</item>
    /// <item>Nur Computervereine: in Minute 58, 59, 68, 69 mit 5 Feldspielern und genau einem Tor Rückstand Torhüter raus
    ///   (6 Feldspieler); sonst kommt ein draußen stehender Torhüter zurück (− 1 Feldspieler). Gerufen wird nur in ungeraden
    ///   Minuten, wirksam also 59 und 69.</item>
    /// </list>
    /// </summary>
    internal static void ComputerLineModes(LiveTeam a, LiveTeam b, int goalsA, int goalsB, int minute, int strengthA, int strengthB)
    {
        int modeA = 2, modeB = 2;
        var skA = a.Box.Skaters;
        var skB = b.Box.Skaters;
        if ((minute > 40 && goalsA > goalsB) || skA < skB)
            (modeA, modeB) = (2, 1);
        if ((minute > 40 && goalsA < goalsB) || skA > skB)
        {
            (modeA, modeB) = (1, 2);
        }
        else
        {
            var sa = (strengthA << 1) & 0xFF;
            var sb = (strengthB << 1) & 0xFF;
            if (sa < sb && sa + 20 < sb)
                (modeA, modeB) = (3, 2);
            if (sb < sa && sb + 15 < sa)
                (modeA, modeB) = (2, 3);
        }
        Apply(a, modeA, goalsA, goalsB, minute);
        Apply(b, modeB, goalsB, goalsA, minute);

        static void Apply(LiveTeam team, int mode, int own, int other, int minute)
        {
            if (team.LineChange is null or LineChangeMode.Automatic)
                team.LineMode = mode;
            if (team.Managed)
                return;
            if (minute is 58 or 59 or 68 or 69 && team.Box.Skaters == 5 && own < other && own + 1 == other)
            {
                team.GoaliePulled = true;
                team.Box.Skaters = 6;
            }
            else if (team.GoaliePulled)
            {
                team.GoaliePulled = false;
                team.Box.Skaters--;
            }
        }
    }

    /// <summary>
    /// Reihenwechsel je Teil, jede Minute der Managerpaarung. [ORIGINAL] Datei 0x8EF2 (mit 0x8E5F vierte Reihe, 0x91FF
    /// Reihen nach Energie):
    /// <list type="bullet">
    /// <item>Manager: „Voll manuell“ → kein Wechsel; sonst ein anderer Modus als „Automatisch“ überschreibt den Modus
    ///   (Vereinsfeld 0x2C Bits 0–2). Abwehr nicht bei herausgenommenem Torhüter.</item>
    /// <item>Reihen nach Energie absteigend (0x91FF): betrachtet 4 Reihen mit vierter Reihe, sonst 3, im Modus 1 nur 2 (mit vierter Reihe
    ///   anders als im Original, siehe <see cref="LinesByEnergy"/>).</item>
    /// <item>Modus 1/2: Wechsel nach mehr als 3 Minuten auf dem Eis zur energiestärksten Reihe (bzw. zur zweiten, wenn die
    ///   stärkste schon spielt). Die zusätzliche Bedingung „Energie + 4 &lt; beste Reihe“ vergleicht im Original die Energie
    ///   mit der Nummer der Reihe und greift nie (übernommen).</item>
    /// <item>Modus 3: Reihe des gegnerischen anderen Teils, außer dieser spielt mit der vierten Reihe (dann die
    ///   energiestärkste); die Energieprüfung „+ 8“ vergleicht wieder mit der Nummer (übernommen).</item>
    /// <item>Modus 4 (Minuten-Vorgabe, nur Manager): Zähler der Reihe + 1; über der umgerechneten Vorgabe
    ///   (<see cref="Tactics.MinuteQuota"/>, Datei 0x09140 gegen DGROUP 0xCC73) Zähler 0 und weiter zur
    ///   nächsten Reihe mit Vorgabe ≠ 0 (Ring über 3 bzw. 4 Reihen, höchstens 250 Schritte).</item>
    /// <item>Neue Reihe: Minuten auf dem Eis 0.</item>
    /// </list>
    /// [ORIGINAL] Beleg DOSBox `runde-17` und `runde-19` (FILE02 → FILE50 → FILE61 → FILE63, Spieltage 1–3 im Live-Spiel ohne
    /// Mausklick, Anzeigetafel je Minute): Eisminuten je Reihe, Wechsel und getrennte Abwehr-/Sturmreihen beider Vereine liegen in
    /// der Verteilung des Remakes (<c>AbgleichDosboxLinesTests</c>, <c>docs/archiv/analyse/abgleich-dosbox.md</c> §1, §4.1); Sturm 1 und
    /// Sturm 3 spielen im Original gleich lang – die Ungleichverteilung aus FILE02→03 wiederholt sich nicht.
    /// [ORIGINAL] Bei Spielbeginn stehen die Reihen aus dem Vorspiel (Vereinsfelder 0x2E/0x30, von 0x84D7 nicht zurückgesetzt,
    /// Datei 0x84EB–0x857D; <see cref="Tactics.MatchDefenseLine"/>), die Minuten auf dem Eis bei 0: im Modus 1/2 wechselt die
    /// Reihe also erst in Minute 4, im Modus 3 sofort (DOSBox `runde-19`: Spieltag 2 Köln aus FILE50 Abwehr 0, Sturm 2 bis
    /// Minute 3; Spieltag 3 Modus 3 gegen Kaufbeuren 0/0 ab Minute 1; <c>ReiheBeiSpielbeginnTests</c>).
    /// </summary>
    internal static void ChangeLines(LiveTeam team, LiveTeam opponent)
    {
        if (team.LineChange is { } managerMode)
        {
            if (managerMode == LineChangeMode.FullyManual)
                return;
            if (managerMode != LineChangeMode.Automatic)
                team.LineMode = (int)managerMode;
        }
        for (var part = 0; part < 2; part++)
        {
            if (part == 0 && team.GoaliePulled)
                continue;
            var fourth = team.Squad?.HasFourthLine(part) ?? false;
            var old = team.Line(part);
            var current = old;
            var (best, second) = LinesByEnergy(team, part, fourth, team.LineMode);
            switch (team.LineMode)
            {
                case 1:
                case 2:
                    if (team.LineEnergy(part, current) + 4 < best || team.OnIceMinutes[part] > 3)
                        current = current == best ? second : best;
                    break;
                case 3:
                    var other = opponent.Line(1 - part);
                    current = team.LineEnergy(part, other) + 8 < best || other == 3 ? best : other;
                    break;
                case 4 when team.Squad is { } squad:
                    var limit = (int l) => squad.Tactics?.MinuteQuota(l, forwards: part == 1) ?? 0;
                    var counter = ++squad.MinuteCounters[part, current];
                    if (limit(current) >= counter)
                        break;
                    squad.MinuteCounters[part, current] = 0;
                    var tries = 0;
                    do
                    {
                        current++;
                        // [ABWEICHUNG] „≥“ statt „=“ (Datei 0x09181): Fällt die vierte Reihe weg, während sie spielt, zählt das Original über
                        // das Ende der Vorgabe-Tabelle hinaus und behält eine Reihe, die es nicht gibt. Der Ring beginnt hier wieder bei Reihe 1.
                        if (current >= (fourth ? 1 : 0) + 3)
                            current = 0;
                    }
                    while (tries++ < 250 && limit(current) == 0);
                    break;
            }
            if (current != old)
                team.OnIceMinutes[part] = 0;
            team.SetLine(part, current);
        }
    }

    /// <summary>
    /// [ORIGINAL] Datei 0x91FF: Reihennummern nach Energie absteigend (Tausch bei kleinerer Energie), die ersten zwei.
    /// [ABWEICHUNG] Mit besetzter vierter Reihe und Modus ≠ 1 setzt das Original die Zahl der wegzulassenden Reihen nicht (<c>[bp-4]</c>,
    /// Datei 0x0920C–0x0921C): Der Stapelrest ist so groß, dass die Sortierung ganz entfällt und nur Reihe 1 und 2 wechseln. Das ist ein
    /// Fehler; hier zählen alle besetzten Reihen.
    /// </summary>
    public static (int Best, int Second) LinesByEnergy(LiveTeam team, int part, bool fourthLine, int mode)
    {
        var skip = fourthLine ? 0 : 1;
        if (mode == 1)
            skip = 2;
        var index = new[] { 0, 1, 2, 3 };
        var energy = new[] { team.LineEnergy(part, 0), team.LineEnergy(part, 1), team.LineEnergy(part, 2), team.LineEnergy(part, 3) };
        for (var i = 0; i < 3 - skip; i++)
        {
            for (var j = i + 1; j < 4 - skip; j++)
            {
                if (energy[i] >= energy[j])
                    continue;
                (energy[i], energy[j]) = (energy[j], energy[i]);
                (index[i], index[j]) = (index[j], index[i]);
            }
        }
        return (index[0], index[1]);
    }

    /// <summary>[ORIGINAL] 0x37A30: höchstens 150 Züge der Spielerwahl 0x378C5.</summary>
    public const int MaxPenaltyDraws = 150;

    /// <summary>
    /// Bestrafter Spieler eines Managervereins bzw. des Nationalteams des Bundestrainers. [ORIGINAL] Datei 0x378C5:
    /// n = Kaderplätze − 1, unter 5 keiner. Höchstens 150 Versuche (der Zähler [bp-0xb] wird vor jedem Zug
    /// geprüft, 0x378ED springt zur Prüfung 0x37A2A, `cmp al,0x96; jnc` an 0x37A30 vor dem Zug 0x378FC): Platz
    /// random(0, n); eingesetzt und aufgestellt, in der Managerpaarung (Reihenliste 0x52B91) nur auf dem Eis (Reihe = Reihe des Teils; Schalter
    /// DGROUP 0x4E80 [ORIGINAL] immer aus: ohne Schreiber, Startwert 0, Datei 0x16DD0 + 0x4E80; Leser Datei 0x3797F, 0x379C7, 0x379E3); Technik &lt; Kondition → mit random(0, 10) &gt; 3, sonst &gt; 7; ein Torhüter bleibt mit
    /// random(0, 2) ≠ 0 verschont.
    /// </summary>
    /// <returns>Der Kaderplatz oder null (Original 100).</returns>
    internal static LivePlayer? PenalizedPlayer(LiveTeam team, RandomSource random)
    {
        if (team.PenaltyPlayers is not { } squad)
            return null;
        var n = squad.Players.Count - 1;
        if (n < 5)
            return null;
        var tries = 0;
        while (true)
        {
            var p = squad.Players[OriginalMatch.Rnd(random, 0, n)];
            var line = p.Position & 0x7F;
            var picked = false;
            // A840: [ORIGINAL] Datei 0x3797F–0x379AB: ein Spieler außerhalb der Reihe auf dem Eis scheidet nur aus, wenn der
            // Verein in der Reihenliste steht (0x52B91 ≠ 0); ohne Reihe (nur PenaltySquad) zählt jeder aufgestellte Spieler.
            if (p.Dressed && line != 0 && (team.Squad is null || team.Line(p.Part) + 1 == line))
            {
                picked = p.Player.Technique - p.Player.Condition < 0
                    ? OriginalMatch.Rnd(random, 0, 10) > 3
                    : OriginalMatch.Rnd(random, 0, 10) > 7;
                if (picked && p.Goalie && OriginalMatch.Rnd(random, 0, 2) != 0)
                    picked = false;
            }
            if (picked)
                return p;
            if (++tries >= MaxPenaltyDraws)
                return null;
        }
    }
}
