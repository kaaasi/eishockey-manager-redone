using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// #1106 (P3 aus Spur weltkugel-satz0): Die Managerschleife des Spielstarts (Datei 0x29B57–0x2A0A3) fragt den Modus nicht ab; auch
/// im Modus „nur Weltkugel“ kommen Kondition, Technik und Form von Satz 0 aus dem gemeinsamen Strom. Vorher würfelte das Remake sie
/// im Modus 1 aus einer eigenen Quelle – rot, weil die Werte von denen des Modus 3 mit gleicher Saat abwichen.
/// </summary>
public class WeltkugelStartwerteStromTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(23)]
    public void WorldOnly_StartValuesOfManagerSquad_EqualFullMode(int seed)
    {
        var worldOnly = GameModeTests.Create(seed, flag: false, globe: true, 1);
        var full = GameModeTests.Create(seed, flag: true, globe: true, 1);
        Assert.True(worldOnly.WorldOnly);
        Assert.False(full.WorldOnly);
        var a = worldOnly.Clubs[worldOnly.Managers[0].ClubIndex].Players.Select(p => (p.Condition, p.Technique, p.Form)).ToList();
        var b = full.Clubs[full.Managers[0].ClubIndex].Players.Select(p => (p.Condition, p.Technique, p.Form)).ToList();
        Assert.NotEmpty(a);
        Assert.Equal(b, a);
    }
}
