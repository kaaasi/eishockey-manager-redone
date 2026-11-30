using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur <c>live-rechtsklick</c> Teil 1 (#1086, A678/A899): Spielrechnung mit den Kaderplätzen, die der Rechtsklick im Spiel im Original
/// erzeugt (Feldspieler in der Torzelle +0x15 = 1, Torhüter in einer Abwehr- oder Sturmzelle). Erwartete Werte aus der Nachbildung
/// <c>tools/reverse-engineering/abgleich/a899_spiel.py</c> (Neuzählung 0x38A36 mit 0x388F6, Reihenwerte 0x977F → 0x98F8 aus den Bytes
/// von em.exe, gleiche Kaderplätze: Kondition 60 + 2i, Technik 60 + 4i, Form 40 + 3i, Energie 80, Level 0xED8 = 2, Einsatz 100).
/// Synthetisch, ohne Originaldaten.
/// </summary>
public class RechtsklickSpielrechnungTests
{
    private static int s_nextId = 1_086_000;

    /// <summary>Kader der Nachbildung: Art und +0x15 je Kaderplatz (alle eingesetzt).</summary>
    public static readonly Dictionary<string, (PlayerRole Role, int Position)[]> Squads = new()
    {
        ["normal"] = [(PlayerRole.Goalkeeper, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81)],
        ["feld-im-tor"] = [(PlayerRole.Defender, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81)],
        ["tw-abwehr-1"] = [(PlayerRole.Goalkeeper, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81)],
        ["tw-abwehr-2"] = [(PlayerRole.Goalkeeper, 2), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 2),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81)],
        ["tw-sturm"] = [(PlayerRole.Goalkeeper, 0x81), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81)],
        ["vier-abwehr"] = [(PlayerRole.Defender, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1), (PlayerRole.Defender, 1),
            (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81), (PlayerRole.Forward, 0x81)],
    };

    private static LiveTeam NewTeam(string name)
    {
        var squad = new LiveSquad { Difficulty = 2 };
        var i = 0;
        foreach (var (role, position) in Squads[name])
        {
            var p = new Player
            {
                Name = $"P{i}", Role = role, Condition = 60 + 2 * i, Technique = 60 + 4 * i, Form = 40 + 3 * i, Age = 25,
                ContractYears = 2, PlayedLine = 1,
            };
            typeof(Player).GetProperty(nameof(Player.Id))!.SetValue(p, Interlocked.Increment(ref s_nextId));
            squad.Players.Add(new LivePlayer { Player = p, Position = position, Dressed = true, Energy = 80 });
            i++;
        }
        return new LiveTeam { Managed = true, Squad = squad, InjuryManager = 0, Effort = 100, Energy = 90 };
    }

    /// <summary>
    /// [ORIGINAL] Neuzählung 0x38A36 (Ausgabe <c>a899_spiel.py</c> Teil 2): Torhüter zählen nach Gruppe 0x04180 in der Abwehr mit
    /// beliebiger Reihe ≠ 0, Feldspieler nach +0x15; der Feldspieler in der Torzelle (+0x15 = 1) ist ein Verteidiger der Reihe 1.
    /// </summary>
    [Theory]
    [InlineData("normal", 2, 3, 5, false)]
    [InlineData("feld-im-tor", 3, 3, 6, true)]
    [InlineData("tw-abwehr-1", 2, 3, 5, false)]
    [InlineData("tw-abwehr-2", 2, 3, 5, false)]
    [InlineData("tw-sturm", 2, 2, 4, false)]
    [InlineData("vier-abwehr", 4, 2, 6, true)]
    public void Neuzaehlung_WieOriginal(string name, int defenders, int forwards, int skaters, bool pulled)
    {
        var team = NewTeam(name);

        MatchEngine.RecountSkaters(team);

        Assert.Equal([defenders, forwards], team.Squad!.SkatersPerPart);
        Assert.Equal(skaters, team.Box.Skaters);
        Assert.Equal(pulled, team.GoaliePulled);
    }

    /// <summary>
    /// [ORIGINAL] Reihenwerte 0x977F → 0x98F8 im Spiel (Ausgabe <c>a899_spiel.py</c> Teil 3): Torhüter auf dem Eis nur bei Gruppe 0 und
    /// +0x15 = 1 (Datei 0x9966–0x999A); ein Torhüter in Abwehr Reihe 2 oder im Sturm ist ein Feldspieler seiner Zelle (80 %, −15 auf
    /// fremder Position), das Tor ist leer. „vier-abwehr“: 0xCC37 = 4 (Datei 0x9B42–0x9B7B) – Abwehr Technik 0, Sturm Technik × 1,5.
    /// </summary>
    [Theory]
    [InlineData("normal", 20, 0, 0, 53, 59, 43, true)]
    [InlineData("normal", 20, 1, 0, 0, 28, 13, true)]
    [InlineData("normal", 20, 0, 1, 60, 68, 52, true)]
    [InlineData("normal", 60, 0, 1, 60, 68, 52, true)]
    [InlineData("feld-im-tor", 20, 0, 0, 0, 0, 0, false)]
    [InlineData("feld-im-tor", 20, 0, 1, 0, 0, 0, false)]
    [InlineData("feld-im-tor", 60, 0, 0, 0, 0, 43, false)]
    [InlineData("feld-im-tor", 60, 1, 0, 0, 0, 0, false)]
    [InlineData("feld-im-tor", 60, 0, 1, 60, 68, 52, false)]
    [InlineData("tw-abwehr-1", 20, 0, 0, 53, 59, 43, true)]
    [InlineData("tw-abwehr-1", 20, 1, 0, 0, 28, 13, true)]
    [InlineData("tw-abwehr-2", 20, 0, 0, 0, 0, 0, false)]
    [InlineData("tw-abwehr-2", 60, 0, 0, 0, 0, 29, false)]
    [InlineData("tw-abwehr-2", 60, 1, 0, 0, 0, 29, false)]
    [InlineData("tw-abwehr-2", 60, 0, 1, 63, 71, 55, false)]
    [InlineData("tw-sturm", 20, 0, 1, 0, 0, 0, false)]
    [InlineData("tw-sturm", 60, 0, 0, 0, 0, 29, false)]
    [InlineData("tw-sturm", 60, 0, 1, 28, 34, 29, false)]
    [InlineData("vier-abwehr", 20, 0, 0, 0, 0, 0, false)]
    [InlineData("vier-abwehr", 60, 0, 0, 0, 0, 59, false)]
    [InlineData("vier-abwehr", 60, 0, 1, 33, 70, 35, false)]
    public void Reihenwerte_WieOriginal(string name, int minute, int line, int part, int condition, int technique, int form,
        bool goalie)
    {
        var team = NewTeam(name);
        MatchEngine.RecountSkaters(team);
        var squad = team.Squad!;
        MatchEngine.ManagedLineValues(squad, 0, 0, 0, 100, minute, inMatch: true); // setzt DGROUP 0xDE16 wie der Abwehraufruf

        var v = MatchEngine.ManagedLineValues(squad, line, part, 0, 100, minute, inMatch: true);

        Assert.Equal((condition, technique, form), (v.Condition, v.Technique, v.Form));
        Assert.Equal(goalie, squad.HasGoalie);
    }
}
