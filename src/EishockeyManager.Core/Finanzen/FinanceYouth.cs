namespace EishockeyManager.Core;

public sealed partial class ManagerFinance
{
    /// <summary>Jugendmannschaften (Schüler, Jugend, Junioren); <see cref="GameState.Finance"/> setzt die Startliga.</summary>
    public IReadOnlyList<YouthTeam> Youth => WritableYouth;

    /// <summary>Schreibzugriff des Kerns auf <see cref="Youth"/>; im Spielstand steht das Feld unter dessen Namen.</summary>
    [field: StateName(nameof(Youth))]
    internal YouthTeam[] WritableYouth { get; init; } = YouthTeam.StartTeams(League.Oberliga);

    /// <summary>Gesamte Jugendförderung pro Monat.</summary>
    public long YouthFunding => Youth.Sum(t => t.Funding);
}

public sealed partial class FinanceModule
{
    /// <summary>
    /// Setzt die Förderung einer Jugendmannschaft: begrenzt auf 0 bis <see cref="YouthTeam.MaxFunding"/> und auf den
    /// Schritt der Mannschaft abgerundet (wie der Klick in den Balken, Datei 0x3A798).
    /// </summary>
    internal void SetYouthFunding(Manager manager, YouthTeamKind kind, long amount)
    {
        var step = YouthTeam.FundingStep(kind);
        _game.Finance(manager).Youth[(int)kind].Funding = Math.Clamp(amount, 0, YouthTeam.MaxFunding(kind)) / step * step;
    }

    /// <summary>
    /// Pfeilklick neben dem Balken: einen Schritt mehr bis zum Deckel bzw. weniger bis 0.
    /// [ORIGINAL] Datei 0x3A713 (x &gt; 190, unter dem Deckel: + Schritt) und 0x3A755 (x &lt; 121, nicht 0: − Schritt).
    /// </summary>
    internal void StepYouthFunding(Manager manager, YouthTeamKind kind, bool up)
    {
        var team = _game.Finance(manager).Youth[(int)kind];
        var step = YouthTeam.FundingStep(kind);
        if (up && team.Funding < YouthTeam.MaxFunding(kind))
            team.Funding += step;
        else if (!up && team.Funding != 0)
            team.Funding -= step;
    }

    /// <summary>
    /// Monatlich: Förderung bezahlen (Finanzbuch „Jugend“, [ORIGINAL] Ausgaben Datei 0x3E811). Die Wirkung läuft je
    /// Ligaspieltag (<see cref="YouthMatchDay"/>) und im Saisonwechsel (<see cref="YouthSeasonChange"/>).
    /// </summary>
    internal void SettleYouth(Manager manager)
    {
        foreach (var team in _game.Finance(manager).Youth)
            if (team.Funding > 0)
                _game.Book(manager, FinanceCategory.Jugend, -team.Funding);
    }

    /// <summary>
    /// Ligaspieltag für die Jugendteams aller Manager, vor den Spielen des Tages. [ORIGINAL] Tagesablauf Datei
    /// 0x55008–0x5502C: an Tagen mit Kalenderbit 0–2 (<see cref="DayEvents.League"/>) je menschlichem Manager Datei 0x39DEC
    /// (Stub 0xF8:0x2F), danach erst die Spiele (0xF0:0x3E). Der Zähler DGROUP 0x7A9 (Bundesliga) steht dann auf dem
    /// noch nicht gespielten Spieltag; das Remake bestimmt ihn aus dem Datum, damit ein Nachholen ihn nicht verschiebt.
    /// </summary>
    internal void DailyYouth(int day)
    {
        var index = SeasonCalendar.DaysOf(DayEvents.League).ToList().IndexOf(day);
        if (index < 0)
            return;
        var counter = (_game.Cups.Schedules.TryGetValue(Core.League.Bundesliga, out var days) ? Math.Min(index, days.Count) : index) + 1;
        foreach (var manager in _game.Managers)
            YouthMatchDay(manager, counter);
    }

    /// <summary>Anzahl der Schrittweiten-Felder der Jugend (Stapelfeld <c>[bp−0x36]</c>, Datei 0x39DF3–0x39E2F).</summary>
    public const int YouthStepSlots = 44;

    /// <summary>
    /// Jugendteams eines Managers an einem Ligaspieltag. [ORIGINAL] em.exe Datei 0x39DEC (Ov 0xF8 + 0x41C), Zufall
    /// random(a, b) = Datei 0xC037 (<see cref="TransferRules.Random16"/>), Reihenfolge der Züge wie im Original:
    /// <code>
    /// T[0..43]: a = 4; je k: T[k] = a; wenn a &gt; 0 und random(0, 8) == 0: a −= 1      (bei jedem Aufruf neu)
    /// je Team t = 0..2:
    ///   F = Förderung / 3 (DM); s = Stärke; p = Platz (0–11); ref = DGROUP 0x4EBA[Liga] − p
    ///   X = (F · 100 / (10000 · 2^t)) / 2 + 40;  Y = X · 100 / s
    ///   d = sign(Y − 100); wenn random(0, 4) == 0: d = random(0, 2) − 1
    ///   e = random(0, 30) &lt; |Y − 100| ? d : 0;  wenn random(0, 2) == 0: s += e;  s = klemme(s, 10, 85)
    ///   g = s − ref; d = sign(g); wenn random(0, 4) == 0: d = random(0, 2) − 1
    ///   wenn random(0, 3) != 0 und random(1, 18) &gt; 2 · |g|: d = 0
    ///   p −= random(1, T[DGROUP 0x7A9]) · d;  p = klemme(p, 0, 11)       (Klemme Datei 0x4BD56 mit Vorzeichen)
    /// </code>
    /// T[44] liegt im Original auf dem Stapelplatz von a (<c>[bp−0xA]</c>) und trägt dessen Endwert; der Zähler erreicht 44
    /// am 44. Bundesliga-Spieltag. Der Remake-Spielstand führt die Förderung in DM (Original Drittel-DM, DGROUP 0x79D = 3,
    /// 0x7A1 = 1), F ist damit dieselbe Zahl.
    /// </summary>
    /// <param name="nextMatchDay">DGROUP 0x7A9: Nummer des anstehenden Bundesliga-Spieltags (1 am ersten).</param>
    private void YouthMatchDay(Manager manager, int nextMatchDay)
    {
        var random = _game.OriginalRandom;
        int R(int lo, int hi) => TransferRules.Random16(random, lo, hi);

        var steps = new int[YouthStepSlots + 1];
        var a = 4;
        for (var k = 0; k < YouthStepSlots; k++)
        {
            steps[k] = a;
            if (a != 0 && R(0, 8) == 0)
                a--;
        }
        steps[YouthStepSlots] = a;
        // [APPROX] Zähler über 44 kommen im Remake nicht vor (höchstens 44 Ligaspieltage); sie läsen im Original weitere
        // Stapelbytes. Das Remake nimmt dann das letzte Feld.
        var step = steps[Math.Clamp(nextMatchDay, 0, YouthStepSlots)];

        foreach (var team in _game.Finance(manager).Youth)
        {
            var t = (int)team.Kind;
            var s = team.Strength;
            var p = team.Rank - 1;
            var reference = YouthTeam.LeagueReference[team.League - 1] - p;

            var x = team.Funding * 100 / (10_000L << t) / 2 + 40;
            var y = x * 100 / s;
            var d = Math.Sign(y - 100);
            if (R(0, 4) == 0)
                d = R(0, 2) - 1;
            var e = R(0, 30) < Math.Abs(y - 100) ? d : 0;
            if (R(0, 2) == 0)
                s += e;
            s = Math.Clamp(s, YouthTeam.MinStrength, YouthTeam.MaxStrength);
            team.Strength = s;

            var g = s - reference;
            d = Math.Sign(g);
            if (R(0, 4) == 0)
                d = R(0, 2) - 1;
            if (R(0, 3) != 0 && R(1, 18) > 2 * Math.Abs(g))
                d = 0;
            p -= R(1, step) * d;
            team.Rank = Math.Clamp(p, 0, YouthTeam.TeamsPerLeague - 1) + 1;
        }
    }

    /// <summary>
    /// Saisonwechsel der Jugendteams aller Manager (ohne Zufall). [ORIGINAL] em.exe Datei 0x3A13B (Ov 0xF8 + 0x76B), gerufen
    /// je menschlichem Manager im Saisonwechsel (Datei 0x55889), Teams t = 2, 1, 0:
    /// <code>
    /// neu = 5 (6. Platz); Platz 1–2 und nicht 1. Liga: eine Liga höher, neu = Platz + 10 (11./12.)
    /// Platz 12 und nicht 3. Liga: eine Liga tiefer, neu = 1 (2. Platz)
    /// t &gt; 0: Stärke[t] = (2 · Stärke[t] + Stärke[t − 1]) / 3      (das jüngere Team rückt nach)
    /// </code>
    /// </summary>
    internal void YouthSeasonChange(Manager manager)
    {
        var youth = _game.Finance(manager).Youth;
        for (var t = youth.Count - 1; t >= 0; t--)
        {
            var team = youth[t];
            var p = team.Rank - 1;
            var l = team.League - 1;
            var next = YouthTeam.StartRank - 1;
            if (p < 2 && l > 0)
            {
                l--;
                next = p + 10;
            }
            if (p > 10 && l < YouthTeam.Leagues - 1)
            {
                l++;
                next = p - 10;
            }
            if (t > 0)
                team.Strength = (2 * team.Strength + youth[t - 1].Strength) / 3;
            team.Rank = next + 1;
            team.League = l + 1;
        }
    }
}
