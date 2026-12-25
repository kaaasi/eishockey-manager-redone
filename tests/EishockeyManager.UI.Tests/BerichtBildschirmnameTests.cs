using System.Text.RegularExpressions;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.BugReport;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Live;

namespace EishockeyManager.UI.Tests;

/// <summary>[REMAKE] Ordner und Text eines Berichts nennen das Fenster, in dem das Spiel gerade steht (F12 und Absturz).</summary>
public sealed class BerichtBildschirmnameTests : IDisposable
{
    private static readonly DateTime Time = new(2026, 12, 25, 12, 1, 20);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "em-name-" + Guid.NewGuid().ToString("N"));

    public BerichtBildschirmnameTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string[] Folders() => [.. Directory.GetDirectories(Path.Combine(_root, "Fehlerberichte")).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)];

    private string Report() => File.ReadAllText(Path.Combine(Directory.GetDirectories(Path.Combine(_root, "Fehlerberichte")).Single(), "bericht.md"));

    private BugReportControl NewControl() => new(new BugReportWriter(_root), () => Time);

    private static void Frame(BugReportControl control, ScreenHost? host, bool open = false) =>
        control.Update(new InputState(), new BugReportKeys(Open: open), new Surface(), host, new BugReportWindowInfo(960, 720));

    private void Submit(ScreenHost? host)
    {
        var control = NewControl();
        Frame(control, host, open: true);
        control.Update(new InputState { Text = "Text" }, new BugReportKeys(Any: true), new Surface(), host, default);
        var send = new InputState();
        send.Keys.Add(Key.Enter);
        control.Update(send, new BugReportKeys(Control: true, Any: true), new Surface(), host, default);
        Assert.NotNull(control.Window!.SavedTo);
    }

    /// <summary>Jede Klasse, die von <see cref="Screen"/> erbt, hat genau einen eigenen Eintrag mit einem im Ordner brauchbaren Namen.</summary>
    [Fact]
    public void JederBildschirm_HatEinenNamen()
    {
        var screens = typeof(Screen).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Screen)) && !t.IsAbstract).ToHashSet();
        Assert.NotEmpty(screens);
        Assert.Equal(screens.Select(t => t.Name).Order(), BugReportScreens.Names.Keys.Select(t => t.Name).Order());
        Assert.All(BugReportScreens.Names.Values, name =>
        {
            Assert.Matches(new Regex(@"^[\p{L}\d]+(-[\p{L}\d]+)*$"), BugReportScreens.FolderPart(name));
            Assert.Equal(name.Replace(' ', '-'), BugReportScreens.FolderPart(name)); // nichts gekürzt oder gestrichen
        });
        // Nur der Rahmen eines Eingriffs teilt sich den Namen mit dem Live-Spiel; er nennt dazu seinen Bildschirm.
        Assert.Equal(["Live-Spiel"], BugReportScreens.Names.Values.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key));
    }

    [Theory]
    [InlineData("DEB-Pokal-Auslosung", "DEB-Pokal-Auslosung")]
    [InlineData("Penaltyschießen Übung 2", "Penaltyschießen-Übung-2")]
    [InlineData(" a / b\\c:*?\"<>|_. - d ", "a-bc-d")]
    [InlineData("../..", "")]
    [InlineData(null, "")]
    [InlineData("1234567890123456789012345678901234567890123", "1234567890123456789012345678901234567890")]
    [InlineData("123456789012345678901234567890123456789 x", "123456789012345678901234567890123456789")]
    public void Ordnername_NurErlaubteZeichen(string? name, string expected) => Assert.Equal(expected, BugReportScreens.FolderPart(name));

    [Fact]
    public void OhneSpielordner_NameDerMeldung()
    {
        Submit(null);
        Submit(null);
        Assert.Equal(["2026-12-25_120120_Spielordner-fehlt", "2026-12-25_120120_Spielordner-fehlt_2"], Folders());
    }

    /// <summary>Der Absturz vor dem ersten Bild kennt keinen Bildschirm.</summary>
    [Fact]
    public void AbsturzVorDemErstenBild_OhneNamen()
    {
        new CrashReport(NewControl(), _ => { }).Handle(new InvalidOperationException("eins"));
        Assert.Equal(["2026-12-25_120120_Absturz"], Folders());
        Assert.Contains("- Bildschirm: Programmstart\n", Report());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AbsturzUndNamensfindungScheitert_BerichtEntstehtTrotzdem(bool hangs)
    {
        using var release = new ManualResetEventSlim();
        var control = NewControl();
        Frame(control, null);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        new CrashReport(control, _ => { }, TimeSpan.FromSeconds(1), screenName: () =>
        {
            if (hangs)
                release.Wait(TimeSpan.FromMinutes(1));
            throw new InvalidOperationException("kein Name");
        }).Handle(new InvalidOperationException("eins"));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), $"{clock.Elapsed}");
        release.Set();
        Assert.Equal(["2026-12-25_120120_Absturz"], Folders());
        Assert.Contains("eins", Report());
        Assert.Contains("Name des Bildschirms: " + (hangs ? "Zeit abgelaufen" : "System.InvalidOperationException: kein Name"), Report());
        Assert.Contains("- `eingaben.txt`: ", Report());
    }

    private sealed class NamelessScreen(ScreenHost host) : Screen(host);

    /// <summary>F12 auf wirklichen Bildschirmen, dazu eine Klasse ohne Eintrag.</summary>
    [GameDataFact]
    public void F12_OrdnerUndBerichtNennenDenBildschirm()
    {
        var d = FlowTests.CreateDriver();
        d.Host.Show(new SetupScreen(d.Host));
        Submit(d.Host);
        Assert.Contains("- Bildschirm: SetupScreen (Spielvorbereitung)\n", Report());
        d.StopAtDebCupDraw = true;
        d.StartNewGame();
        Submit(d.Host);
        d.Press(Key.Escape);
        Submit(d.Host);
        d.Host.Show(new NamelessScreen(d.Host));
        Submit(d.Host);
        Assert.Equal(new[] { "DEB-Pokal-Auslosung", "Hauptmenü", "Nameless", "Spielvorbereitung" }.Select(n => "2026-12-25_120120_" + n), Folders());
    }

    /// <summary>Ein Eingriff im Live-Spiel (Klick auf das Wappen: links Aufstellung, rechts Taktik) nennt dazu seinen eigenen Bildschirm.</summary>
    [GameDataTheory]
    [InlineData(false, "Aufstellung")]
    [InlineData(true, "Taktik")]
    public void F12_EingriffImLiveSpielNenntSeinenBildschirm(bool right, string name)
    {
        var d = FlowTests.CreateDriver();
        d.StartNewGame();
        d.Game.Options.MatchSpeed = 0;
        d.NextDay();
        for (var i = 0; d.Host.Current is MatchDayScreen; i++)
        {
            Assert.True(i < 2000);
            d.Frame();
        }
        var live = Assert.IsType<LiveMatchScreen>(d.Host.Current);
        var x = LiveMatchScreen.CrestX(Assert.Single(live.Session.Shown).HomeTeam!.Managed ? 0 : 1) + 10;
        if (right)
            d.RightClick(x, 20);
        else
            d.Click(x, 20);
        Submit(d.Host);
        Assert.Equal(["2026-12-25_120120_Live-Spiel-" + name], Folders());
        Assert.Contains($"(Live-Spiel {name})\n", Report());
    }

    /// <summary>Wirft ein Bildschirm beim Betreten, nennt der Bericht ihn und nicht den vorigen.</summary>
    [GameDataFact]
    public void Absturz_NenntDenAktivenBildschirm()
    {
        var host = FlowTests.CreateDriver().Host;
        var control = NewControl();
        control.Scene = () => (new InputState(), host, "");
        host.Show(new TitleScreen(host));
        Frame(control, host);
        host.Show(new SetupScreen(host));
        new CrashReport(control, _ => { }).Handle(new InvalidOperationException("eins"));
        Assert.Equal(["2026-12-25_120120_Absturz_Spielvorbereitung"], Folders());
        Assert.Contains("- Bildschirm: SetupScreen (Spielvorbereitung)\n", Report());
    }
}
