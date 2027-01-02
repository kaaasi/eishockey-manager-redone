using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens.Team;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>[ABWEICHUNG] Training: Mit gehaltener Taste überstrichene Einheiten werden alle gesetzt, keine andere (<see cref="TrainingScreen"/>).</summary>
public class TrainingUeberstreichenTests
{
    private const TrainingKind Kind = (TrainingKind)5;

    private static (ScreenDriver D, MouseFeed Mouse) Open()
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.OpenTile("Training");
        for (var day = 0; day < TrainingPlan.Days; day++)
            for (var unit = 0; unit < TrainingPlan.UnitsPerDay; unit++)
                d.Host.Actions.Squads.SetTraining(day, unit, (TrainingKind)1);
        var icon = TrainingScreen.KindIcon(Kind);
        d.Click(icon.X + 5, icon.Y + 5);
        d.Move(icon.X + 5, icon.Y + 5);
        return (d, new MouseFeed(d));
    }

    private static (int X, int Y) Center(int day, int unit) =>
        (TrainingScreen.UnitHit(day, unit).X + 12, TrainingScreen.UnitHit(day, unit).Y + 9);

    private static List<(int Day, int Unit)> Set(ScreenDriver d)
    {
        var plan = ((TrainingScreen)d.Host.Current!).Plan;
        return [.. from day in Enumerable.Range(0, TrainingPlan.Days)
                   from unit in Enumerable.Range(0, TrainingPlan.UnitsPerDay)
                   where plan[day, unit] == Kind
                   select (day, unit)];
    }

    /// <summary>
    /// Fünf Einheiten in einem Zug, <paramref name="pixels"/> Pixel zwischen zwei gemeldeten Stellen, <paramref name="perFrame"/> Stellen je Bild. 33
    /// Pixel je Bild sind 22 ms je Einheit.
    /// </summary>
    [GameDataTheory]
    [InlineData(33, 1)]
    [InlineData(66, 1)]
    [InlineData(4, 8)]
    [InlineData(4, 100)]
    [InlineData(1, 3)]
    public void AlleUeberstrichenen_KeineAndere(int pixels, int perFrame)
    {
        for (var start = 0; start < 24; start += 5)
        {
            var (d, mouse) = Open();
            var (x, y) = (TrainingScreen.UnitHit(0, 1).X + start, Center(0, 1).Y);
            var end = TrainingScreen.UnitHit(4, 1).X + 20;
            mouse.Report('L', x, y);
            for (var n = 1; x < end; n++)
            {
                x = Math.Min(end, x + pixels);
                mouse.Report('M', x, y);
                if (n % perFrame == 0)
                    mouse.Frame();
            }
            mouse.Report('l', x, y);
            mouse.Report('M', Center(6, 1).X, y); // losgelassen: zählt nicht mehr
            mouse.Frames(4);
            Assert.Equal([(0, 1), (1, 1), (2, 1), (3, 1), (4, 1)], Set(d));
        }
    }

    /// <summary>Das letzte Stück vor dem Loslassen und ein Zug ganz zwischen zwei Bildern zählen auch.</summary>
    [GameDataFact]
    public void WegBisZumLoslassen_Zaehlt()
    {
        var (d, mouse) = Open();
        var (x, y) = Center(0, 0);
        mouse.Report('L', x, y);
        mouse.Report('M', Center(1, 0).X, y);
        mouse.Report('l', Center(2, 0).X, y);
        mouse.Frames(3);
        Assert.Equal([(0, 0), (1, 0), (2, 0)], Set(d));
    }

    /// <summary>Auf Umwegen gilt der gemeldete Weg, nicht das Rechteck darum.</summary>
    [GameDataFact]
    public void Umweg_SetztNurDenWeg()
    {
        var (d, mouse) = Open();
        mouse.Report('L', Center(0, 0).X, Center(0, 0).Y);
        mouse.Report('M', Center(0, 0).X, 153); // zwischen den Kästen
        mouse.Report('M', Center(1, 0).X, 153);
        mouse.Report('M', Center(1, 2).X, Center(1, 2).Y);
        mouse.Frames(2);
        Assert.Equal([(0, 0), (0, 1), (1, 2)], Set(d));
    }

    /// <summary>Ein Sprung über den nächsten Tag hinaus ist kein Überstreichen; nur die Zielstelle zählt.</summary>
    [GameDataTheory]
    [InlineData(2)]
    [InlineData(5)]
    public void Sprung_SetztNichtsDazwischen(int day)
    {
        var (d, mouse) = Open();
        mouse.Report('L', Center(0, 0).X, Center(0, 0).Y);
        mouse.Report('M', Center(day, 0).X, Center(day, 0).Y);
        mouse.Report('l', Center(day, 0).X, Center(day, 0).Y);
        mouse.Frames(3);
        Assert.Equal([(0, 0), (day, 0)], Set(d));
    }

    /// <summary>Ohne Drücken auf diesem Bildschirm und nach dem Loslassen setzt die Bewegung nichts; ein Zug über die Leiste wählt erst, wo er stehen bleibt.</summary>
    [GameDataFact]
    public void OhneDruecken_Nichts_UndLeisteNurUnterDerMaus()
    {
        var (d, mouse) = Open();
        foreach (var day in Enumerable.Range(0, 7))
        {
            mouse.Report('M', Center(day, 0).X, Center(day, 0).Y);
            mouse.Frame();
        }
        Assert.Empty(Set(d));
        var screen = (TrainingScreen)d.Host.Current!;
        mouse.Report('L', 10, 205);
        mouse.Report('M', 40, 225);
        mouse.Report('M', 40, 205);
        mouse.Report('l', 40, 225);
        mouse.Frames(3);
        Assert.Equal(Kind, screen.Selected);
        mouse.Report('L', 10, 205);
        mouse.Report('M', 40, 225);
        mouse.Frames(3);
        Assert.Equal((TrainingKind)0, screen.Selected);
    }
}
