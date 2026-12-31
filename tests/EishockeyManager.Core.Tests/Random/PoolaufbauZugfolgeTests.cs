using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Poolaufbau des Spielstarts (em.exe Datei 0x5AF50) Zug für Zug wie im Original: 200 Starts, acht Vereine zu je 25 Startwerten. Die
/// erwarteten Prüfsummen (CRC-32 über Grenzen und Ergebnis jedes Zugs, rund 2.200 je Start) rechnet
/// <c>tools/reverse-engineering/abgleich/r36_poolaufbau.py</c> aus den Bytes von em.exe.
/// </summary>
public class PoolaufbauZugfolgeTests
{
    /// <summary>
    /// [ORIGINAL] Ein Name, der schon im Pool steht – auch einer auf dem Kaderplatz eines Managers (Datei 0x5AB83–0x5ABA9) –, erweitert die Wahl auf
    /// alle drei Ligen; ein leerer Datenbankplatz (0x5AB7B, EC HARZ BRAUNLAGE Platz 7) führt nur zu einem neuen Versuch.
    /// </summary>
    [GameDataTheory]
    [InlineData(0, "20D2B2AD 5CD18E54 7FDDD858 2369E959 72AD21BE 1683B8BC A95346DD 25F1ED04 40777B1A 7F2A62C6 15EDD48B 75D9CE0F " +
        "BDD48249 7946785D FC12D980 025FEE31 309BA78C AE46E986 CDC0E497 1D8196B3 5B75EBCD AEFF87FB 6FA04EDB EE288B1C 69B5CB6A")]
    [InlineData(3, "9FADE872 B05EFBCB 0D812F29 192C7449 E0FACD07 BD016C19 4D033278 9B1E0389 7CD2C18E FF23FD1C DBF571DC 29C79D45 " +
        "1546841E 4C8297E4 60F2E703 C0200027 08C81902 8FC5189B 7AE6CE3A F5345374 D155B5CD 99D6290A 844E6EA2 F60E7C7F 1DCAEAC8")]
    [InlineData(8, "FDB60FA3 7970FB5C A6FD4EE0 D3234E6E 7DDB96D6 4F89BDED 90C0DE8F 7C3A52C3 54ABCF93 B77C7E03 BA7B3CF9 7C0A1F51 " +
        "30688B06 FFC16872 BBBD47A6 AD8FA4EF EDE16020 B8792B9A BB5C7631 AC61F287 47C9CD63 EF1988D5 CF8CB63C F01BF7D9 E0E84170")]
    [InlineData(11, "FDA61F33 6D33B0A9 5907CE1A 235D7D9D 4124D5A9 719F7465 7ADA4519 B6361CAD 8913D55B EAEB5A52 E0ECC134 63D50759 " +
        "912A1443 FA8518FD D389D9A1 9281A9A8 6C88DE3F 24512E55 B8DE7600 18002500 0A1B246A D44C9A22 56FB0A58 6903D8EC 8E3A7874")]
    [InlineData(14, "2E179200 0A7D0A96 B040CA3D 6FAB3A21 D7270FDD 591B9A0D 824427EF EE6B8377 7E51B5D3 675E28EC 0EF2E987 95840F83 " +
        "06374575 F3E2AF4C 632F305C 4E9D8721 02B4570C 6A4FD10B C3D4D671 245EBDEB FF10642B 460C95F0 F122DF78 B1C33248 92919CE9")]
    [InlineData(20, "96A65D49 112B4351 164F5C0F 9ACAF15F 35987339 ED29C1D9 DC0ADEC0 8D0F51A3 964C93CC 490BD9F2 DB97533D 184B18EF " +
        "994ED99C 1C299D93 81A81002 7127D269 7246F25E 103CE3AB E4B6400A 38CB7274 832D7360 3E959EB2 1C884C80 9298DAD3 814F6463")]
    [InlineData(27, "B428F1DF DD77BDAB E9B99B87 C50D956E D4E36571 BC966919 00729DE4 2EAE09FF 42CAFDD5 C6DD6676 F4348255 C18E0079 " +
        "E5D692FB 1D88B4F0 EF0500A3 E02492D3 1A19487B 1596AA72 43B591BF CD7CB010 8AD1C148 6CBB69A1 1841E1C1 3534D454 5C05F0F3")]
    [InlineData(33, "5E743B04 BCA429F3 6B202E6F 4691EE37 78290C46 F785B3BC 6674818C 85FA1181 7520BB98 18B98DCC A847F82F E5CDC630 " +
        "F76B4627 641502DC 10A027EF CBEC9D4F 4307D1E4 11CEAD97 D4A3AFAF 214A5896 36828AA5 70371506 8125B06E 1BFC8C23 499296CA")]
    public void Spielstart_ZiehtWieDasOriginal(int club, string expected)
    {
        var database = ClubDatabase.Load(TestGameData.Load());
        var actual = Enumerable.Range(1, 25).Select(k => Checksum(database, club, (uint)(club * 1_000_003 + k * 7919 + 1)));
        Assert.Equal(expected.Split(' '), actual);
    }

    private static string Checksum(ClubDatabase database, int club, uint state)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "TRAINER", Head = 0, ClubIndex = club, StartLeague = League.Bundesliga });
        DrawLog? log = null;
        var crc = "";
        // Die Aufzeichnung gilt für den laufenden Ablauf; sie beginnt und endet an den Schritten des Spielstarts.
        NewGame.Create(database, setup, 1, (step, game) =>
        {
            if (step == NewGame.StartStep.Pool)
            {
                game.OriginalRandom.Restore(new OriginalRandomState(state, 0));
                log = Draws.Record();
            }
            else if (step == NewGame.StartStep.EuropeanCup)
            {
                log!.Dispose();
                crc = Crc32(log.Entries).ToString("X8", System.Globalization.CultureInfo.InvariantCulture);
            }
        });
        return crc;
    }

    /// <summary>CRC-32 (wie zlib) über Untergrenze, Obergrenze und Ergebnis jedes Zugs als 16-Bit-Wörter.</summary>
    private static uint Crc32(IEnumerable<DrawRecord> draws)
    {
        var crc = uint.MaxValue;
        foreach (var d in draws)
            foreach (var word in new[] { d.Low, d.High, d.Value })
                foreach (var b in new[] { (byte)word, (byte)(word >> 8) })
                {
                    crc ^= b;
                    for (var i = 0; i < 8; i++)
                        crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
                }
        return ~crc;
    }
}
