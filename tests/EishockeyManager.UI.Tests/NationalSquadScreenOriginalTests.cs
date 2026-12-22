using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Testing;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// „Spieler in WM-Kader“ zum Stand TAG07 wie in den Bildern <c>wmkader_vorher</c> und <c>wmkader_auto</c> des Originals (Referenz-Repo
/// <c>original/spielstaende/verlauf/file80-weltkugel/zweite-saison/auto</c>). Alle Seiten zeichnet der Ablauf <c>wm-kader-original</c>.
/// </summary>
public sealed class NationalSquadScreenOriginalTests
{
    private static (ScreenDriver Driver, NationalSquadScreen Screen, OriginalSaveGame Save) OpenTag07()
    {
        var d = FlowTests.CreateDriver();
        var save = OriginalSaveGame.Read(File.ReadAllBytes(HokImportAccessTests.OriginalSave("verlauf/file80-weltkugel/TAG07.HOK")));
        d.Host.Start(GameState.ImportOriginal(save, ClubDatabase.Load(d.Host.Assets.Game), seed: 1));
        var screen = new NationalSquadScreen(d.Host, new MainMenuScreen(d.Host));
        d.Host.Show(screen);
        d.Frame();
        return (d, screen, save);
    }

    /// <summary>Zeile wie im Original gezeichnet: Verein und Werte aus dem Bild bzw. dem Poolsatz, Farbe nach Datei 0x3C5D3–0x3C60A.</summary>
    private static byte[] Row(ScreenDriver d, int row, string role, string name, string club, string values, byte color)
    {
        var s = new Surface();
        NationalWidgets.FillInclusive(s, 0, 0, Surface.Width - 1, Surface.Height - 1, 1);
        var (x, y) = (NationalSquadScreen.List.X, NationalSquadScreen.List.Y + 5 + NationalSquadScreen.RowPitch * row);
        CompetitionWidgets.Left(s, d.Host.Assets.Mini, x + 1, y, role, color);
        CompetitionWidgets.Left(s, d.Host.Assets.Mini, x + 20, y, name, color);
        CompetitionWidgets.Left(s, d.Host.Assets.Mini, x + 80, y, club, color);
        CompetitionWidgets.Left(s, d.Host.Assets.Mini, x + 163, y, values, color);
        return Pixels(s, row);
    }

    private static string Values(int condition, int technique, int form, int average, int caps)
    {
        static string N(int v) => CompetitionWidgets.Number(v, 2);
        return $"{N(condition)}    {N(technique)}    {N(form)}    {N(average)}     {N(caps)}";
    }

    private static byte[] Pixels(Surface s, int row) =>
        Enumerable.Range(0, NationalSquadScreen.RowPitch).SelectMany(dy => Enumerable.Range(NationalSquadScreen.List.X, 254)
            .Select(x => s.Pixels[(NationalSquadScreen.List.Y + NationalSquadScreen.RowPitch * row + dy) * Surface.Width + x])).ToArray();

    [GameDataFact]
    public void Tag07_ErsteSeite_WieWmkaderVorherUndAuto()
    {
        var (d, _, _) = OpenTag07();
        const byte white = 7, squad = 29, foreigner = 3;
        void Check(int row, string name, string club, string values, byte color) =>
            Assert.Equal(Row(d, row, "TOR", name, club, values, color), Pixels(d.Surface, row));

        Check(1, "ENGLBRECHT", "DEUTSCHLAND", Values(79, 78, 50, 69, 0), white);
        Check(2, "KÜNAST", "DEUTSCHLAND", Values(76, 84, 53, 71, 8), white);
        Check(3, "FÜRBACHER", "ES WEIßWASSER", Values(47, 55, 55, 52, 0), foreigner);
        Check(10, "MERK", "SC PREUSSEN BERLIN", Values(87, 83, 50, 73, 8), white);

        var auto = NationalSquadScreen.ButtonRect(1);
        d.Click(auto.X + 5, auto.Y + 5);
        d.Move(5, 120);
        Check(1, "ENGLBRECHT", "DEUTSCHLAND", Values(79, 78, 50, 69, 0), white);
        Check(2, "KÜNAST", "DEUTSCHLAND", Values(76, 84, 53, 71, 8), squad);
        Check(3, "FÜRBACHER", "ES WEIßWASSER", Values(47, 55, 55, 52, 0), foreigner);
        Check(10, "MERK", "DEUTSCHLAND", Values(87, 83, 50, 73, 8), squad);
    }

    /// <summary>[ORIGINAL] Klick auf einen Ausländer bewirkt nichts (Datei 0x3C952–0x3C95A), auch keine Meldung.</summary>
    [GameDataFact]
    public void Klick_Auslaender_AendertNichts()
    {
        var (d, screen, _) = OpenTag07();
        var game = d.Host.View.Game;
        var y = NationalSquadScreen.List.Y + 3 * NationalSquadScreen.RowPitch + 3;
        Assert.True(screen.At(100, y)!.Player.IsForeigner);
        var before = StateFingerprint.Of(game);
        d.Click(100, y);
        Assert.Same(screen, d.Host.Current);
        Assert.Equal(before, StateFingerprint.Of(d.Host.View.Game));
    }

    /// <summary>[ORIGINAL] KO, TE, FO, GES, Lä-Sp. aller 179 Zeilen aus dem Poolsatz +0x15–0x17, +0x19 (Datei 0x3C6DC–0x3C7DC).</summary>
    [GameDataFact]
    public void Tag07_AlleZeilen_WerteDesPools()
    {
        var (d, screen, save) = OpenTag07();
        var pool = save.Block("far:8253");
        var next = NationalSquadScreen.ButtonRect(2);
        var different = 0;
        for (var index = 1; index <= 0xB3; index++)
        {
            var row = (index - 1) % NationalSquadScreen.Rows;
            if (row == 0 && index > 1)
            {
                d.Click(next.X + 5, next.Y + 5);
                d.Move(5, 120);
            }
            Assert.Equal(index - 1 - row, screen.First);
            var e = pool.AsSpan(index * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
            var member = screen.Candidates[index - 1];
            var values = Values(e[0x15], e[0x16], e[0x17], (e[0x15] + e[0x16] + e[0x17]) / 3, e[0x19]);
            var own = d.Host.View.Game.Managers.Any(m => m.ClubIndex == member.Club);
            var expected = Row(d, row, NationalSquadScreen.Role(member.Player.Role), member.Player.Name,
                own ? "DEUTSCHLAND" : d.Host.View.Game.Clubs[member.Club].Name, values, e[0x13] != 0 ? (byte)3 : (byte)7);
            Assert.Equal(expected, Pixels(d.Surface, row));
            if ((member.Player.Condition, member.Player.Technique) != (e[0x15], e[0x16]))
                different++;
        }
        Assert.True(different > 0, "Kein Spieler mit anderem Kaderplatz: die Probe prüft nichts.");
    }
}
