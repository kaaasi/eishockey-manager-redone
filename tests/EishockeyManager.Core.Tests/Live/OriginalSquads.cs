using EishockeyManager.Core;
using EishockeyManager.Tests.Support;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>Kader der Nachbildungen <c>r35_verletzung.py</c> und <c>r36_funde_live.py</c> (Kondition 60, Technik 50, Form 40).</summary>
internal static class OriginalSquads
{
    private static readonly int[] Lines =
        [1, 0, 1, 1, 2, 2, 3, 3, 0, 0, 0x81, 0x81, 0x81, 0x82, 0x82, 0x82, 0x83, 0x83, 0x83, 0, 0, 0, 0, 0, 0];

    /// <summary>25 Plätze: 2 Torhüter, 8 Verteidiger, 15 Stürmer; drei Reihen, eingesetzt außer <paramref name="missing"/> die ersten 22.</summary>
    public static LiveSquad Create(params int[] missing)
    {
        var squad = new LiveSquad();
        for (var k = 0; k < Lines.Length; k++)
            squad.Players.Add(new LivePlayer
            {
                Player = new Player
                {
                    Name = $"SPIELER{k}",
                    Role = k < 2 ? PlayerRole.Goalkeeper : k < 10 ? PlayerRole.Defender : PlayerRole.Forward,
                }.With(number: k, condition: 60, technique: 50, form: 40),
                Position = Lines[k], Dressed = k < 22 && !missing.Contains(k), Energy = 90,
            });
        return squad;
    }

    /// <summary>Kaderplätze ab <paramref name="count"/>: nur die ersten bleiben eingesetzt.</summary>
    public static int[] From(int count) => [.. Enumerable.Range(count, Lines.Length - count)];
}
