using System.Text;
using System.Text.Json.Nodes;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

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
    /// Ob ein Verweis leer sein darf, entscheidet beim Laden mit. Ohne passenden Schritt ist deshalb auch das „?“ eine Abweichung, ebenso eine
    /// Klasse, die zur Struktur wird: Sie steht ohne Objektnummer in der Datei.
    /// </summary>
    [Theory]
    [InlineData("Message.Player: Player?", "Message.Player: Player")]
    [InlineData(null, "InnerMove : struct")]
    [InlineData("Lineup._forwards: Player?[,]", "Lineup._forwards: Player[,]")]
    [InlineData("ClubTeamValues : struct", null)]
    public void GeaenderterVerweisOderTypart_MachtDenWaechterRot(string? bisher, string? neu)
    {
        var eingefroren = EingefroreneStaende.LiesFeldliste(SaveGame.SchemaVersion);
        Assert.True(bisher is null || eingefroren.Contains(bisher), $"„{bisher}“ steht nicht in der Feldliste");
        var geaendert = new SaveStages(SaveGame.SchemaVersion, () => SaveGame.SchemaDescription().Where(z => z != bisher).Concat(neu is null ? [] : [neu]));

        var abweichung = Abweichung(SaveGame.SchemaVersion, eingefroren, geaendert.Describe(SaveGame.SchemaVersion));

        string[] soll = [.. neu is null ? [] : new[] { $"Stufe {SaveGame.SchemaVersion}, ohne passenden Schritt neu: {neu}" },
            .. bisher is null ? [] : new[] { $"Stufe {SaveGame.SchemaVersion}, ohne passenden Schritt entfallen: {bisher}" }];
        Assert.Equal(string.Join('\n', soll), abweichung);
    }

    /// <summary>Das „?“ der Feldliste sagt dasselbe wie der Leser: Nur wo es steht, lädt ein Stand mit leerem Verweis.</summary>
    [Theory]
    [InlineData("Message", "Player", "Player?", false, EingefroreneStaende.Weltkugel)]
    [InlineData("ManagerFinance", "TalentSearch", "TalentSearch?")]
    [InlineData("TransferListing", "Player", "Player")]
    [InlineData("Club", "Lineup", "Lineup")]
    [InlineData("MatchDay", "Matches", "IReadOnlyList<ValueTuple<Int32,Int32>>")]
    [InlineData("Lineup", "_forwards", "Player?[,]", true)]
    [InlineData("NationalCoach", "_squad", "List<NationalSquadMember>", true)]
    [InlineData("Sponsoring", "Contracts", "List<SponsorContract>", true)]
    public void LeererVerweis_LaedtNurMitFragezeichen(string typ, string feld, string feldtyp, bool eintrag = false, string art = EingefroreneStaende.Saisonmitte)
    {
        Assert.Contains($"{typ}.{feld}: {feldtyp}", SaveGame.SchemaDescription());
        var root = JsonNode.Parse(EingefroreneStaende.LiesStand(SaveGame.SchemaVersion, art))!.AsObject();
        var tree = new SaveTree(root, new SaveSchema(SaveGame.SchemaDescription()));
        var objekt = tree.Objects(typ).First(o => o[feld] is JsonObject wert && (!eintrag || wert["items"] is JsonArray { Count: > 0 }));
        if (eintrag)
            objekt[feld]!["items"]![0] = null;
        else
            objekt[feld] = null;
        tree.Renumber();

        var loaded = SaveGame.Load(SaveText.Sealed(root));

        if (feldtyp.Contains('?'))
            Assert.True(loaded.Success, loaded.Error);
        else
            Assert.EndsWith("darf nicht leer sein.", loaded.Error);
    }

    /// <summary>Genau die Typen mit der Zeile „Typ : struct“ stehen ohne Objektnummer in der Datei (Verein, Manager und Spieler haben eigene Abschnitte).</summary>
    [Fact]
    public void StrukturInDerFeldliste_StehtOhneObjektnummerImStand()
    {
        var feldliste = SaveGame.SchemaDescription();
        var typen = SaveGame.CoverageProbe().Keys.Except(["GameState", "Club", "Manager", "Player"]).ToList();
        var gesehen = new HashSet<bool>();
        foreach (var art in EingefroreneStaende.Arten)
        {
            var tree = new SaveTree(JsonNode.Parse(EingefroreneStaende.LiesStand(SaveGame.SchemaVersion, art))!.AsObject(), new SaveSchema(feldliste));
            foreach (var typ in typen)
            {
                var struktur = feldliste.Contains($"{typ} : struct");
                foreach (var objekt in tree.Objects(typ))
                {
                    Assert.True(struktur != objekt.ContainsKey("$id"), typ);
                    gesehen.Add(struktur);
                }
            }
        }
        Assert.Equal(2, gesehen.Count);
        Assert.DoesNotContain("InnerMove : struct", feldliste);
    }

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
        var alle = CoreAssemblies.Types.Concat(typeof(PlayerRole).Assembly.GetTypes()).Where(t => t.IsEnum).Select(SaveGame.TypeName).ToList();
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

    // ---------- Falscher Inhalt mit passender Prüfsumme ----------

    /// <summary>
    /// Eine falsche Größe eines zweidimensionalen Feldes ergibt eine Meldung, bevor das Feld angelegt wird. Vorher belegten diese Werte bis zu
    /// 2 GB, oder die Ausnahme verließ das Laden.
    /// </summary>
    [Theory]
    [InlineData(2147483591, 1)]
    [InlineData(65536, 65536)]
    [InlineData(100000000, 1)]
    [InlineData(-1, -1)]
    [InlineData(1)]
    [InlineData(1, 1, 1)]
    public void FalscheFeldgroesse_WirdVorDemAnlegenAbgelehnt(params int[] dims)
    {
        var root = JsonNode.Parse(EingefroreneStaende.LiesStand(SaveGame.SchemaVersion, EingefroreneStaende.Saisonmitte))!;
        var gut = SaveText.Sealed(root);
        root["spiel"]!["_poolResidue"]!["dims"] = new JsonArray([.. dims.Select(d => JsonValue.Create(d))]);
        var falsch = SaveText.Sealed(root);
        Assert.True(SaveGame.Load(gut).Success);
        var vorher = GC.GetAllocatedBytesForCurrentThread();
        Assert.True(SaveGame.Load(gut).Success);
        var normal = GC.GetAllocatedBytesForCurrentThread() - vorher;

        vorher = GC.GetAllocatedBytesForCurrentThread();
        var loaded = SaveGame.Load(falsch);
        var belegt = GC.GetAllocatedBytesForCurrentThread() - vorher;

        Assert.EndsWith("_poolResidue: Feldgröße passt nicht.", loaded.Error);
        Assert.True(belegt <= normal, $"{belegt} Bytes belegt, ein gültiger Stand braucht {normal}");
    }

    /// <summary>
    /// Nennt die Liste der Vereine oder Manager einen doppelt, in anderer Reihenfolge oder gar nicht, gilt der Stand als beschädigt. Vorher lud
    /// er mit einem doppelten Manager und ließ sich danach nicht mehr sichern.
    /// </summary>
    [Theory]
    [InlineData("Managers", "$manager", 0, 0)]
    [InlineData("Managers", "$manager", 1, 0)]
    [InlineData("Managers", "$manager", 0)]
    [InlineData("Clubs", "$verein", 0, 0)]
    public void ListeNenntNichtJedenGenauEinmal_WirdAbgelehnt(string feld, string verweis, params int[] anfang)
    {
        var root = JsonNode.Parse(EingefroreneStaende.LiesStand(SaveGame.SchemaVersion, EingefroreneStaende.Saisonmitte))!;
        var liste = root["spiel"]![feld]!["items"]!.AsArray();
        for (var i = 0; i < 2; i++)
            liste.RemoveAt(0);
        for (var i = 0; i < anfang.Length; i++)
            liste.Insert(i, new JsonObject { [verweis] = anfang[i] });

        var loaded = SaveGame.Load(SaveText.Sealed(root));

        Assert.Equal($"Der Spielstand ist beschädigt: spiel.{feld}: Die Liste nennt nicht jeden Eintrag genau einmal.", loaded.Error);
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

    // ---------- 81 → 82: gewählter Blockreiter ----------

    /// <summary>
    /// Stand der Stufe 81 (Saisonmitte) mit „SEMI“, Block 1 = 80 + 10 bei „Unentschieden“ und angesehenem Reiter 2, für beide Manager und den
    /// Bundestrainer. <paramref name="second"/> ist der Grundwert des Einsatzes von Block 2, <paramref name="tab"/> der angesehene Reiter (ab 0).
    /// </summary>
    private static byte[] StandMitReiter2(int second, int tab = 1) => StandMitReiter2([second, second, second], tab);

    /// <summary>Wie oben, Einsatz des Blocks 2 je Zug: Manager 1, Manager 2, Bundestrainer.</summary>
    private static byte[] StandMitReiter2(int[] second, int tab = 1)
    {
        var root = JsonNode.Parse(EingefroreneStaende.LiesStand(81, EingefroreneStaende.Saisonmitte))!.AsObject();
        var taktiken = root["manager"]!.AsArray().Select(m => root["vereine"]![m!["ClubIndex"]!.GetValue<int>()]!["Tactics"]!)
            .Append(root["spiel"]!["NationalCoach"]!["Tactics"]!);
        foreach (var (taktik, zweiter) in taktiken.Zip(second, (t, s) => (t, s)))
        {
            taktik["EffortMode"] = nameof(TacticMode.Semi);
            var einsatz = taktik["_effort"]!["items"]!;
            einsatz[(int)ScoreSituation.Base] = 80;
            einsatz[(int)ScoreSituation.Tied] = 10;
            einsatz[Tactics.Situations] = zweiter;
            taktik["_matchEffort"] = 90; // Taktik verlassen
        }
        foreach (var zug in new[] { 0, 1, GameState.NationalCoachTurn })
            root["spiel"]!["_tacticsBlock"]!["items"]![zug] = tab;
        return SaveText.Sealed(root);
    }

    private static GameState Geladen(byte[] stand)
    {
        var loaded = SaveGame.Load(stand);
        Assert.True(loaded.Success, loaded.Error);
        return loaded.Game!;
    }

    /// <summary>
    /// In Stufe 81 zählte im Spiel immer Block 1. Ist der angesehene Reiter leer, wählt die Umstellung Reiter 1; ein Block mit eigenem Einsatz
    /// bleibt gewählt. Ein Stand der aktuellen Stufe behält auch einen leeren Reiter.
    /// </summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 1)]
    public void Stufe81_LeererReiter_WirdReiter1(int second, int soll)
    {
        var game = Geladen(StandMitReiter2(second));
        int[] zuege = [0, 1, GameState.NationalCoachTurn];
        Assert.All(zuege, zug => Assert.Equal(soll, game.Squads.TacticsBlockOfTurn(zug)));

        foreach (var zug in zuege)
            game.Squads.SetTacticsBlockOfTurn(zug, 1);
        var neu = Geladen(SaveGame.Save(game));
        Assert.All(zuege, zug => Assert.Equal(1, neu.Squads.TacticsBlockOfTurn(zug)));
    }

    /// <summary>Jeder Zug bekommt die Taktik seines eigenen Vereins: Nur der mit leerem Reiter wechselt auf Reiter 1.</summary>
    [Theory]
    [InlineData(0, 60, 60)]
    [InlineData(60, 0, 60)]
    [InlineData(60, 60, 0)]
    public void Stufe81_LeererReiter_JeZugDerEigeneVerein(int erster, int zweiter, int bundestrainer)
    {
        int[] einsatz = [erster, zweiter, bundestrainer];
        var game = Geladen(StandMitReiter2(einsatz));
        int[] zuege = [0, 1, GameState.NationalCoachTurn];
        Assert.NotEqual(game.Managers[0].ClubIndex, game.Managers[1].ClubIndex);
        Assert.Equal(einsatz.Select(e => e == 0 ? 0 : 1), zuege.Select(game.Squads.TacticsBlockOfTurn));
    }

    /// <summary>
    /// Der umgestellte Stand spielt wie der gleiche Stand mit Reiter 1: Einsatz 90 bei „Unentschieden“, sonst 80, weniger nur bei müden Reihen.
    /// Vorher fiel er nach dem ersten Halt auf 0.
    /// </summary>
    [Fact]
    public void Stufe81_LeererReiter_SpieltMitEinsatzVonBlock1()
    {
        var einsatz = Einsatz(StandMitReiter2(0));
        Assert.Equal(Einsatz(StandMitReiter2(0, tab: 0)), einsatz);
        Assert.Equal(90, einsatz[0]);
        Assert.All(einsatz, e => Assert.InRange(e, 50, 90));

        static List<int> Einsatz(byte[] stand)
        {
            var session = new GameSession(Geladen(stand));
            var halte = new List<int>();
            while (halte.Count < 6)
            {
                var run = session.StartLive();
                while (!run.Completed)
                {
                    foreach (var match in run.Day!.Matches)
                        foreach (var team in new[] { match.HomeTeam, match.AwayTeam })
                            if (match.Stepped && team is { Managed: true })
                                halte.Add(team.Effort);
                    run.Release();
                }
            }
            return halte;
        }
    }
}
