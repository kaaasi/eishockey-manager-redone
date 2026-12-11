namespace EishockeyManager.Core;

/// <summary>
/// [ORIGINAL] <c>time(0)</c> der Borland-Bibliothek in em.exe (Datei 0x02658: getdate 0x221A, gettime 0x222D, dostounix 0x39BC,
/// __isDST 0x3ED8; analyse/zufall-zugkarte.md „Generatoren“, im Interpreter gegen die Bytes geprüft). Ohne Umgebungsvariable
/// <c>TZ</c> setzt tzset (0x3CEA) timezone = 18.000 s (EST) und daylight = 1: Ergebnis = Ortszeit + 5 h, innerhalb der
/// US-Sommerzeitregel der Bibliothek 1 h weniger. Das Spiel nutzt davon nur die unteren 16 Bit (<c>srand</c>).
/// </summary>
public static class OriginalClock
{
    /// <summary>[ORIGINAL] Monatslängen DGROUP 0x59A2 (Februar ohne Schalttag).</summary>
    private static readonly int[] MonthDays = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    /// <summary>[ORIGINAL] Tage vor Monatsbeginn DGROUP 0x59AE (13 Wörter, Jahr ohne Schalttag).</summary>
    private static readonly int[] CumulativeDays = [0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334, 365];

    /// <summary>[ORIGINAL] timezone der Bibliothek ohne <c>TZ</c> (tzset 0x3CEA): 5 h (EST).</summary>
    private const int TimeZoneSeconds = 18_000;

    /// <summary>[ORIGINAL] Sekunden von 1970-01-01 bis 1980-01-01 (dostounix 0x39BC).</summary>
    private const int DosEpoch = 315_532_800;

    /// <summary>
    /// <c>time(0)</c> für DOS-Datum und -Uhrzeit <paramref name="local"/> (Sekundenauflösung, Jahre 1980–2099). Gleich
    /// <c>Clock.time</c> in <c>tools/reverse-engineering/zufall/zufall.py</c>.
    /// </summary>
    public static uint Time(DateTime local)
    {
        if (local.Year is < 1980 or > 2099)
            throw new ArgumentOutOfRangeException(nameof(local), local, "DOS-Datum nur 1980–2099.");
        long x = TimeZoneSeconds + DosEpoch;
        var y = local.Year - 1980;
        x += (y >> 2) * 126_230_400L + (y & 3) * 31_536_000L;
        if ((y & 3) != 0)
            x += 86_400;
        var days = MonthDays.Take(local.Month - 1).Sum() + local.Day - 1;
        if (local.Month > 2 && local.Year % 4 == 0)
            days++;
        var hours = days * 24 + local.Hour;
        if (IsDaylightSaving(local.Hour, days, local.Year - 1970))
            hours--;
        x += hours * 3600L + local.Minute * 60 + local.Second;
        return unchecked((uint)x);
    }

    /// <summary>
    /// Startwert eines neuen Spiels oder Imports aus der Uhr: <c>time(0)</c> als <c>int</c>. <see cref="OriginalRandom.StartProgram"/>
    /// nimmt davon wie <c>srand</c> die unteren 16 Bit.
    /// </summary>
    public static int Seed(DateTime local) => unchecked((int)Time(local));

    /// <summary>Startwert aus der Uhr des Rechners (Ortszeit, Standard beim Spielstart).</summary>
    public static int Now() => Seed(DateTime.Now);

    /// <summary>[ORIGINAL] __isDST (Datei 0x3ED8) mit Monat 0: Tag im Jahr <paramref name="yday"/> (ab 0), Jahre seit 1970.</summary>
    private static bool IsDaylightSaving(int hour, int yday, int yr)
    {
        var si = yday;
        if (yday >= 59 && (yr + 70) % 4 == 0)
            si--;
        var month = 0;
        while (CumulativeDays[month] <= si)
            month++;
        if (month is < 4 or > 10)
            return false;
        if (month is not 4 and not 10)
            return true;
        var cx = yr > 16 && month == 4 ? CumulativeDays[month - 1] + 7 : CumulativeDays[month];
        if ((yr + 1970) % 4 != 0)
            cx--;
        var bx = ((yr + 1) >> 2) + cx;
        var ax = (365 * yr + bx + 4) & 0xFFFF;
        cx -= ax % 7;
        return month == 4 ? yday > cx || (yday == cx && hour >= 2) : yday < cx || (yday == cx && hour <= 1);
    }
}

/// <summary>
/// Ergebnis des Startpfads bis zur Spielvorbereitung (<see cref="OriginalRandom.StartProgram"/>).
/// </summary>
/// <param name="WarmUp">Aufwärmzahl k (<c>random(100, 300)</c>).</param>
/// <param name="CountryDraws">Die 40 Züge der Ländermischung als Platz 0–11 in der WM-Reihenfolge (<c>lrandom(52, 63)</c> − 52),
/// paarweise getauscht.</param>
/// <param name="Places">Satzfolge Platz → Verein der 48 wählbaren Vereine nach der Ligamischung.</param>
/// <param name="SessionId">Sitzungskennung DGROUP 0x2C4 (−28.672 … 1).</param>
public sealed record OriginalStartMix(int WarmUp, IReadOnlyList<int> CountryDraws, IReadOnlyList<int> Places, int SessionId)
{
    /// <summary>Die Länderzüge als Quelle für <see cref="WorldCup.Mix"/> (liefert sie der Reihe nach, zieht sonst nichts).</summary>
    public Random CountrySource() => new ReplayRandom(CountryDraws);
}

public sealed partial class OriginalRandom
{
    /// <summary>[ORIGINAL] Erster Ländersatz DGROUP 0x6AD = 52 und 12 Länder (Bereich der Ländertausche).</summary>
    public const int FirstCountry = 52, Countries = 12;

    /// <summary>[ORIGINAL] Tausche der Länder (Datei 0x35EE3–0x35FC9) und je Liga (Datei 0x35FD2–0x3613F).</summary>
    public const int CountrySwaps = 20, LeagueSwaps = 55;

    /// <summary>[ORIGINAL] Gemischte Ligen 0–2 (Gruppen 0x7C0 + g), je 12 Plätze (0x7B1 + g); 48 wählbare Vereine.</summary>
    public const int MixedLeagues = 3, LeagueSize = 12, Places = 48;

    /// <summary>Züge von lrandom in der Mischung 0x35EDD: 20 × 2 + 3 × 55 × 2 = 370.</summary>
    public const int MixDraws = CountrySwaps * 2 + MixedLeagues * LeagueSwaps * 2;

    /// <summary>
    /// [ORIGINAL] Startfunktion 0x437D5 ab <c>srand(time(0))</c> Nr. 2 (Datei 0x439F5) bis zum Aufruf der Spielvorbereitung
    /// (Datei 0x43A61; analyse/zufall-zugkarte.md „Bis zur Spielvorbereitung“): <c>srand</c> mit den unteren 16 Bit von
    /// <paramref name="time"/>, Aufwärmen 0x25AF9 (Datei 0x439FA), Länder- und Ligamischung 0x35EDD (Datei 0x43A17; lrandom,
    /// 370 Züge), Sitzungskennung aus zwei <c>random(0, 0x8FFF)</c> (Datei 0x43A2D/0x43A42, der erste Zug geht verloren).
    /// Ein geladener Spielstand zieht bis zur Hauptschleife nichts weiter (Lader 0x5C3E3). Die Züge zwischen <c>srand</c> Nr. 1 und
    /// Nr. 2 (Handbuchfrage, Lader 0x2EF1B) wirken danach nicht weiter und entfallen. Setzt beide Ströme neu (lrandom ab 0, wie
    /// beim Programmstart: vor Nr. 2 zieht lrandom nicht).
    /// </summary>
    /// <param name="time">Wert von <c>time(0)</c> bei <c>srand</c> Nr. 2 (<see cref="OriginalClock"/>).</param>
    public OriginalStartMix StartProgram(int time)
    {
        using var scope = Draws.Scope("Programmstart");
        Rand.Seed(time);
        LRandom.Restore(0);
        var warmUp = WarmUp();

        int[] countries;
        var places = Enumerable.Range(0, Places).ToArray();
        using (Draws.Scope("Ligamischung"))
        {
            countries = new int[CountrySwaps * 2];
            for (var i = 0; i < countries.Length; i++)
                countries[i] = LRandom.Next(FirstCountry, FirstCountry + Countries - 1) - FirstCountry;
            for (var league = 0; league < MixedLeagues; league++)
            {
                var b = league * LeagueSize;
                for (var n = 0; n < LeagueSwaps; n++)
                {
                    var x = LRandom.Next(b, b + LeagueSize - 1);
                    var y = LRandom.Next(b, b + LeagueSize - 1);
                    (places[x], places[y]) = (places[y], places[x]);
                }
            }
        }

        int session;
        using (Draws.Scope("Sitzungskennung"))
        {
            Rand.Next(0, 0x8FFF);
            session = Rand.Next(0, 0x8FFF) + 1;
        }
        return new OriginalStartMix(warmUp, countries, places, session);
    }
}

/// <summary>Liefert festgehaltene Züge der Reihe nach als <see cref="Random"/> (für Mischungen mit Übergangsschnittstelle).</summary>
internal sealed class ReplayRandom(IReadOnlyList<int> values) : Random
{
    private int _next;

    public override int Next(int minValue, int maxValue)
    {
        if (_next >= values.Count)
            throw new InvalidOperationException("Keine festgehaltenen Züge mehr.");
        var value = values[_next++];
        if (value < minValue || value >= maxValue)
            throw new InvalidOperationException($"Festgehaltener Zug {value} außerhalb {minValue} … {maxValue - 1}.");
        return value;
    }

    public override int Next(int maxValue) => Next(0, maxValue);

    public override int Next() => throw new NotSupportedException();

    protected override double Sample() => throw new NotSupportedException();
}
