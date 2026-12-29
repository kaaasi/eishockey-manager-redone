using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests.Spielstand;

/// <summary>Stufen des Spielstandformats: Jede ältere Stufe lädt in der aktuellen Version, und keine Änderung geht ohne Schritt durch.</summary>
public class StufenTests
{
    public static TheoryData<int> Stufen() => [.. Enumerable.Range(SaveGame.Stages.Oldest, SaveGame.SchemaVersion - SaveGame.Stages.Oldest + 1)];

    public static TheoryData<int, string> Staende()
    {
        var data = new TheoryData<int, string>();
        foreach (var stufe in Enumerable.Range(SaveGame.Stages.Oldest, SaveGame.SchemaVersion - SaveGame.Stages.Oldest + 1))
            foreach (var art in EingefroreneStaende.Arten)
                data.Add(stufe, art);
        return data;
    }

    // ---------- Wächter ----------

    /// <summary>
    /// Wächter: Die Feldliste jeder Stufe, von der aktuellen aus über die Umstellungsschritte zurückgerechnet, ist die eingefrorene. Wer ein
    /// Feld, einen Typ oder eine Aufzählung ändert, ohne Stufe und Schritt anzulegen, sieht hier Feld und Stufe.
    /// </summary>
    [Theory]
    [MemberData(nameof(Stufen))]
    public void Feldliste_JederStufe_IstDieEingefrorene(int stufe)
    {
        const string Hinweis = "Entwurf prüfen und nach tests/EishockeyManager.Core.Tests/Spielstand/Stufen kopieren: ";
        if (!File.Exists(Path.Combine(EingefroreneStaende.Ordner, EingefroreneStaende.Feldliste(stufe))))
            Assert.Fail(stufe == SaveGame.SchemaVersion ? $"Stufe {stufe} ist noch nicht eingefroren. {Hinweis}{EingefroreneStaende.Entwurf()}" : $"Feldliste der Stufe {stufe} fehlt.");
        var abweichung = Abweichung(stufe, EingefroreneStaende.LiesFeldliste(stufe), SaveGame.Stages.Describe(stufe));
        if (abweichung.Length > 0 && stufe == SaveGame.SchemaVersion)
            abweichung += $"\nNur wenn Stufe {stufe} noch nicht veröffentlicht ist: {Hinweis}{EingefroreneStaende.Entwurf()}";
        Assert.True(abweichung.Length == 0, abweichung); // ungekürzt
    }

    /// <summary>Leer oder die abweichenden Zeilen mit Stufe.</summary>
    internal static string Abweichung(int stufe, IReadOnlyCollection<string> eingefroren, IReadOnlyCollection<string> berechnet) =>
        string.Join('\n', berechnet.Except(eingefroren).Select(z => $"Stufe {stufe}, ohne passenden Schritt neu: {z}")
            .Concat(eingefroren.Except(berechnet).Select(z => $"Stufe {stufe}, ohne passenden Schritt entfallen: {z}")));

    [Fact]
    public void Feldliste_ZerlegtUndZusammengesetzt_IstGleich() =>
        Assert.Equal(SaveGame.SchemaDescription(), SaveGame.Stages.Describe(SaveGame.SchemaVersion));

    /// <summary>
    /// Aufzählungen des Kerns, die nie im Spielstand stehen, weder als Name noch als Zahl oder Index. Eine neue Aufzählung kommt hierher oder,
    /// wenn ihr Zahlenwert gespeichert wird, nach <see cref="SaveGame.IndexedEnums"/>.
    /// </summary>
    private static readonly string[] NichtGespeichert =
    [
        "ClubCategory", "Competition", "DayEvents", "DayRequest", "DrawSource", "FontKind", "FriendlyResult", "GameMode", "InterventionMode",
        "LineupResult", "LivePageKind", "LiveRun+Command", "MatchCompetition", "MatchEventKind", "NationalMatchKind", "NegotiationResult",
        "NewGame+StartStep", "NominationResult", "Opl2+EnvelopeState", "Opl2+KeySource", "PlayerStatus", "PlayerValueKind", "RenewalOutcome",
        "RightClickPlacement", "SaveGame+Kind", "SeasonModule+SeasonEndCheckpoint", "SetupSlider", "SkaterRanking", "StadiumProject",
        "StrengthView", "TableView", "TalentSearchStart", "TeamValueDrift", "TransferResult", "VocBlockType",
    ];

    [Fact]
    public void Aufzaehlungen_SindEingefroren_OderNichtGespeichert()
    {
        var inFeldliste = SaveGame.SchemaDescription().Where(z => z.Contains(" = ", StringComparison.Ordinal)).Select(z => z[..z.IndexOf(" = ", StringComparison.Ordinal)]).ToList();
        Assert.Empty(SaveGame.IndexedEnums.Select(SaveGame.TypeName).Except(inFeldliste));
        var alle = new[] { typeof(GameState).Assembly, typeof(PlayerRole).Assembly }.SelectMany(a => a.GetTypes()).Where(t => t.IsEnum).Select(SaveGame.TypeName).ToList();
        Assert.Equal(alle.Order(StringComparer.Ordinal), inFeldliste.Concat(NichtGespeichert).Order(StringComparer.Ordinal));
    }

    // ---------- Eingefrorene Spielstände ----------

    [Fact]
    public void Eingefroren_SindZweiStaendeJeStufe()
    {
        var stufen = SaveGame.SchemaVersion - SaveGame.Stages.Oldest + 1;
        Assert.Equal(2 * stufen, Directory.GetFiles(EingefroreneStaende.Ordner, "*.ems.br").Length);
        Assert.Equal(2 * stufen, Directory.GetFiles(EingefroreneStaende.Ordner, "*.werte.br").Length);
        Assert.Equal(stufen, Directory.GetFiles(EingefroreneStaende.Ordner, "*.felder.txt").Length);
    }

    [Theory]
    [MemberData(nameof(Staende))]
    public void Eingefroren_LaedtMitAllenWerten_UndSichertGleich(int stufe, string art)
    {
        var data = EingefroreneStaende.LiesStand(stufe, art);
        Assert.Contains($"\"schema\": {stufe},", Encoding.UTF8.GetString(data, 0, 200));

        var loaded = SaveGame.Load(data);

        Assert.True(loaded.Success, loaded.Error);
        var unterschiede = WertAbdruck.Unterschiede(EingefroreneStaende.LiesSollwerte(stufe, art), WertAbdruck.Von(loaded.Game!));
        Assert.True(unterschiede.Count == 0, string.Join('\n', unterschiede));
        SaveGameTests.AssertRoundTrip(loaded.Game!);
        if (stufe == SaveGame.SchemaVersion)
            Assert.Equal(data, SaveGame.Save(loaded.Game!));
    }

    [Theory]
    [MemberData(nameof(Staende))]
    public void Eingefroren_SpieltVierSaisonwechsel(int stufe, string art)
    {
        var game = SaveGame.Load(EingefroreneStaende.LiesStand(stufe, art)).Game!;
        var season = game.Season;
        RngTwinProbeTests.Run(game, active: art == EingefroreneStaende.Saisonmitte);
        Assert.Equal(season + 4, game.Season);
        SaveGameTests.AssertRoundTrip(game);
    }

    /// <summary>
    /// Die eingefrorenen Stände belegen das Format: Nur diese Typen kommen darin nicht vor (Saisonende, Gebot am Markt und Reste, die nur ein
    /// importierter Originalstand hat).
    /// </summary>
    [Fact]
    public void Eingefroren_EnthaeltFastJedenTyp()
    {
        var belegt = EingefroreneStaende.Arten.SelectMany(a => EingefroreneStaende.LiesSollwerte(SaveGame.SchemaVersion, a)).Select(w => w.Text).ToHashSet();
        var typen = SaveGame.CoverageProbe().Keys;
        Assert.Equal("InnerMove, PlayoffSeries, Playoffs, PoolDatabaseName, RelegationGroup, TransferBid, ValueTuple<Byte,Byte>, ValueTuple<Byte,UInt32>",
            string.Join(", ", typen.Where(t => !belegt.Contains(t))));
    }

    // ---------- Prüfsumme ----------

    /// <summary>Jedes geänderte Byte fällt auf, auch Leerraum und die Prüfsumme selbst; nichts wird halb geladen.</summary>
    [Fact]
    public void GeaendertesByte_WirdAbgelehnt()
    {
        var data = SaveGame.Save(TestGames.Create());
        Assert.True(SaveGame.Load(data).Success);
        var random = OriginalRandom.FromSeed(81);
        foreach (var at in Enumerable.Range(0, 260).Concat(Enumerable.Range(0, 300).Select(_ => (int)((long)random.Next(30000) * data.Length / 30000))).Append(data.Length - 1))
        {
            var changed = (byte[])data.Clone();
            changed[at] ^= 1;
            var result = SaveGame.Load(changed);
            Assert.False(result.Success, $"Byte {at} geändert und trotzdem geladen");
        }
        var inhalt = (byte[])data.Clone();
        inhalt[data.Length / 2] ^= 1;
        Assert.Equal("Der Spielstand ist beschädigt: Die Prüfsumme stimmt nicht.", SaveGame.Load(inhalt).Error);
        Assert.False(SaveGame.Load(inhalt).WrongVersion);
    }

    [Fact]
    public void AbgeschnitteneDatei_IstBeschaedigt_NichtFremd()
    {
        var data = SaveGame.Save(TestGames.Create());
        foreach (var length in new[] { 200, data.Length / 3, data.Length / 2, data.Length - 2, data.Length - 1 })
            Assert.Equal("Der Spielstand ist beschädigt: Die Prüfsumme stimmt nicht.", SaveGame.Load(data[..length]).Error);
        Assert.Equal("Der Spielstand ist beschädigt: Die Prüfsumme stimmt nicht.", SaveGame.Load([.. data, (byte)'\n']).Error);
    }

    [Fact]
    public void OhnePruefsumme_IstBeschaedigt()
    {
        var text = Encoding.UTF8.GetString(SaveGame.Save(TestGames.Create()));
        var ohne = System.Text.RegularExpressions.Regex.Replace(text, "  \"pruefsumme\": .*\n", "");
        Assert.NotEqual(text, ohne);
        Assert.Equal("Der Spielstand ist beschädigt: Die Prüfsumme fehlt.", SaveGame.Load(Encoding.UTF8.GetBytes(ohne)).Error);
    }

    /// <summary>
    /// Steht ein Feld doppelt und fehlt dafür ein anderes, stimmt die Zahl der Felder. Vorher lud so ein Stand, und das fehlende Feld hatte
    /// still den Wert 0.
    /// </summary>
    [Fact]
    public void DoppeltesStattFehlendesFeld_WirdAbgelehnt()
    {
        var text = Encoding.UTF8.GetString(SaveGame.Save(TestGames.Create()));
        var at = text.LastIndexOf("\"Talent\": ", StringComparison.Ordinal);
        var result = SaveGame.Load(SaveText.Sealed(text[..at] + "\"Age\": " + text[(at + 10)..]));
        Assert.False(result.Success);
        Assert.StartsWith("Der Spielstand ist beschädigt: ", result.Error);
    }
}
