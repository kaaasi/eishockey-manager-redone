using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Wer nach einem Gegentor von der Strafbank zurückkommt. [ORIGINAL] 0x35691(Verein, 0, 0): Mit belegtem Platz 1 wird die Uhr
/// von Platz 1 frei, die Platznummer bleibt aber 0 – der Spieler von Platz 0 kommt zurück, der von Platz 1 rückt mit der
/// Restzeit von Platz 0 nach (Datei 0x356D9 → 0x35706, 0x35726–0x35806). Beleg: Mitschnitt FILE52 Tag 6 im Referenz-Repo
/// (<c>original/spielstaende/verlauf/file52/mitschnitt/tag06/zuege-original.tsv.gz</c>): Strafen der Managerpaarung in Minute 2
/// (Nr 1628–1671, Platz 11) und 3 (Nr 2023–2033, Platz 5), Tor in Minute 4 (Nr 2340/2341 an 0x0A7BF/0x0A7EF); die Energie 0x87F7
/// danach (Nr 2342 ff.) zählt Platz 11 auf dem Eis und Platz 5 nicht mehr.
/// </summary>
public class StrafbankGegentorTests
{
    private static LivePlayer Skater(string name) => new()
    {
        Player = new Player { Name = name, Role = PlayerRole.Defender }.With(condition: 80, technique: 80, form: 50),
        Position = 2,
        Dressed = true,
        Energy = 80,
    };

    private static (PenaltyBox Box, LivePlayer First, LivePlayer Second) TwoPenalties(int firstCode)
    {
        var box = new PenaltyBox();
        var first = Skater("ERSTER");
        var second = Skater("ZWEITER");
        box.Add(0, firstCode);
        first.Dressed = false;
        box.Occupants[0] = first;
        box.Add(1, 2);
        second.Dressed = false;
        box.Occupants[1] = second;
        return (box, first, second);
    }

    [Fact]
    public void Gegentor_ZweiStrafen_SpielerVonPlatz0KommtZurueck()
    {
        var (box, first, second) = TwoPenalties(firstCode: 1);

        box.Release(0, force: false);

        Assert.True(first.Dressed);
        Assert.False(second.Dressed);
        Assert.Same(second, box.Occupants[0]);
        Assert.Null(box.Occupants[1]);
        // Uhr: Platz 1 frei, Platz 0 behält seine Restzeit (jetzt für den zweiten Spieler).
        Assert.Equal((1, 4), (box.State, box.Skaters));

        // Läuft die Restzeit ab, kommt der zweite Spieler zurück.
        Assert.Equal(0, box.Tick());
        Assert.True(second.Dressed);
        Assert.Equal((0, 5), (box.State, box.Skaters));
    }

    /// <summary>
    /// Nachrücken beim Herunterzählen (Datei 0x3563A–0x35686): Platz 1 ist danach leer. Im Original bleibt der Spieler dort eingetragen, und
    /// das Tagesende setzt ihn noch einmal ein, auch wenn er sich inzwischen verletzt hat (Mitschnitt FILE84 TAG02); das ist ein Fehler.
    /// </summary>
    [Fact]
    public void Nachruecken_LeertPlatz1()
    {
        var (box, first, second) = TwoPenalties(firstCode: 1);

        Assert.Equal(1, box.Tick());

        Assert.True(first.Dressed);
        Assert.Same(second, box.Occupants[0]);
        Assert.Null(box.Occupants[1]);
        Assert.Equal((1, 4), (box.State, box.Skaters));
    }

    [Fact]
    public void Gegentor_FuenfMinutenAufPlatz0_SpielerVonPlatz0KommtZurueck()
    {
        // [ORIGINAL] Auch bei einer markierten Strafe auf Platz 0 (Code 13) wird die Uhr von Platz 1 frei und der Satz von
        // Platz 0 wieder eingesetzt; der zweite Spieler sitzt die fünf Minuten ab.
        var (box, first, second) = TwoPenalties(firstCode: 13);

        box.Release(0, force: false);

        Assert.True(first.Dressed);
        Assert.False(second.Dressed);
        Assert.Same(second, box.Occupants[0]);
        Assert.Equal((13, 4), (box.State, box.Skaters));
    }

    [Fact]
    public void Gegentor_MarkiertePlatz1_KeinSpielerZurueck()
    {
        var box = new PenaltyBox();
        var first = Skater("ERSTER");
        var second = Skater("ZWEITER");
        box.Add(0, 2);
        first.Dressed = false;
        box.Occupants[0] = first;
        box.Add(1, 13);
        second.Dressed = false;
        box.Occupants[1] = second;

        box.Release(0, force: false);

        Assert.False(first.Dressed);
        Assert.False(second.Dressed);
        Assert.Equal((0xD2, 3), (box.State, box.Skaters));
    }
}
