using System.Text;
using System.Text.Json.Nodes;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests.Spielstand;

/// <summary>
/// Zwei erfundene ältere Stufen vor der aktuellen, nur hier: Sie brauchen jede Art von Umstellungsschritt. Der alte Stand entsteht von Hand aus
/// einem aktuellen (<see cref="AlterStand"/>), ohne die Schritte rückwärts zu benutzen; umgestellt muss er wieder genau der aktuelle sein.
/// </summary>
public class KuenstlicheStufenTests
{
    private const int Aktuell = SaveGame.SchemaVersion, Erste = Aktuell - 2, Zweite = Aktuell - 1;

    private static readonly string[] AltePraemie =
        ["AltePraemie.Betrag: Int32", "AltePraemie.Pokal: Pokal?", "AltePraemie.Tafeln: Int32[]?", "AltePraemie.Vertrag: SponsorContract"];

    private static readonly string[] Kategorien = [.. Enum.GetNames<FinanceCategory>().Reverse()];

    private static JsonNode? Umdrehen(JsonNode? feld, SaveTree tree) => tree.NewItems(feld!["items"]!.AsArray().Reverse().Select(n => n!.DeepClone()));

    /// <summary>Schritte der beiden Stufen, je Name einer; Gegenproben lassen einen weg oder tauschen ihn aus.</summary>
    private static List<(int Von, string Name, SaveStep Schritt)> Schritte() =>
    [
        (Erste, "entfallen", new RemoveField("GameState", "_alt", "List<AltePraemie>", AltePraemie)),
        (Erste, "umbenannt", new RenameField("Stadium", "Plaetze", "Seats")),
        (Zweite, "neu", new AddField("SponsorContract", "Cancellable", false)),
        (Zweite, "neue Liste", new AddField("GameState", "RetiredPlayers", (_, tree) => tree.NewItems())),
        (Zweite, "Typ", new ConvertField("Club", "Strength", "String", (alt, _) => int.Parse(alt!.GetValue<string>()[1..]))),
        (Zweite, "Aufzählungswert", new ChangeEnum("League", ["ErsteLiga", "ZweiteLiga", "Oberliga"], ("ErsteLiga", "Bundesliga"))),
        (Zweite, "Aufzählung als Index", new ChangeEnum("FinanceCategory", Kategorien)),
        (Zweite, "Index laufend", new ConvertField("FinanceBook", "_current", "Int64[]", Umdrehen)),
        (Zweite, "Index Vorjahr", new ConvertField("FinanceBook", "_previous", "Int64[]", Umdrehen)),
        (Zweite, "Klasse", new RenameType("Bankkonto", "BankAccount")),
        (Zweite, "Klasse mit Typangabe", new RenameType("Pokal", "DebCup")),
    ];

    private static SaveStages Stufen(List<(int Von, string Name, SaveStep Schritt)>? schritte = null)
    {
        schritte ??= Schritte();
        return new SaveStages(Aktuell, SaveGame.SchemaDescription,
            [.. new[] { Erste, Zweite }.Select(von => new SaveStage(von, [.. schritte.Where(s => s.Von == von).Select(s => s.Schritt)]))]);
    }

    private static List<(int Von, string Name, SaveStep Schritt)> Ohne(string name, SaveStep? dafür = null)
    {
        var schritte = Schritte();
        var i = schritte.FindIndex(s => s.Name == name);
        Assert.True(i >= 0);
        if (dafür is null)
            schritte.RemoveAt(i);
        else
            schritte[i] = schritte[i] with { Schritt = dafür };
        return schritte;
    }

    private static byte[] AktuellerStand() => EingefroreneStaende.LiesStand(Aktuell, EingefroreneStaende.Saisonmitte);

    // ---------- Alter Stand von Hand ----------

    private static IEnumerable<JsonObject> Objekte(JsonNode? node)
    {
        var children = node switch { JsonObject o => o.Select(p => p.Value), JsonArray a => a, _ => [] };
        return children.ToList().SelectMany(Objekte).Prepend(node).OfType<JsonObject>();
    }

    /// <summary>
    /// Stand der ersten erfundenen Stufe. Die alte Prämie steht am Anfang und enthält die Objekte ausgeschrieben, auf die Spielstand und Manager
    /// später nur verweisen: einen Werbevertrag, dessen Bandenliste und den DEB-Pokal (dort ist das Feld eine Schnittstelle).
    /// </summary>
    private static byte[] AlterStand(byte[] aktuell)
    {
        var root = JsonNode.Parse(Encoding.UTF8.GetString(aktuell).Replace("\"Bundesliga\"", "\"ErsteLiga\"", StringComparison.Ordinal))!.AsObject();
        root["schema"] = Erste;
        var spiel = root["spiel"]!.AsObject();
        foreach (var o in Objekte(root).ToList())
        {
            o.Remove("Cancellable");
            if (o.IndexOf("Seats") is >= 0 and var at)
            {
                var plätze = o["Seats"]!.DeepClone();
                o.RemoveAt(at);
                o.Insert(at, "Plaetze", plätze);
            }
            foreach (var buch in new[] { "_current", "_previous" })
                if (o[buch]?["items"] is JsonArray beträge)
                    o[buch]!["items"] = new JsonArray([.. beträge.Reverse().Select(b => b!.DeepClone())]);
        }
        foreach (var verein in root["vereine"]!.AsArray())
            verein!["Strength"] = "S" + verein["Strength"];
        Assert.Empty(spiel["RetiredPlayers"]!["items"]!.AsArray());
        spiel.Remove("RetiredPlayers");

        var wettbewerbe = spiel["Competitions"]!["items"]!.AsArray();
        var pokal = wettbewerbe[0]!.DeepClone().AsObject();
        Assert.Equal("DebCup", (string?)pokal["$type"]);
        pokal.Remove("$type");
        wettbewerbe[0] = Verweis(pokal);
        var verträge = root["manager"]![1]!["FinanceData"]!["Sponsoring"]!["Contracts"]!["items"]!.AsArray();
        var vertrag = verträge[1]!.DeepClone().AsObject();
        verträge[1] = Verweis(vertrag);
        spiel.Insert(0, "_alt", new JsonObject
        {
            ["$id"] = 1_000_000,
            ["items"] = new JsonArray(
                new JsonObject { ["$id"] = 1_000_001, ["Betrag"] = 5, ["Pokal"] = pokal, ["Tafeln"] = null, ["Vertrag"] = vertrag },
                new JsonObject
                {
                    ["$id"] = 1_000_002, ["Betrag"] = 7, ["Pokal"] = null, ["Tafeln"] = Verweis(vertrag["Boards"]!), ["Vertrag"] = Verweis(vertrag),
                }),
        });

        var nummern = new Dictionary<int, int>();
        foreach (var o in Objekte(root))
        {
            if (o["$id"] is { } id)
                o["$id"] = nummern[(int)id] = nummern.Count;
            else if (o["$ref"] is { } verweis)
                o["$ref"] = nummern[(int)verweis];
        }
        return SaveText.Sealed(root);

        static JsonObject Verweis(JsonNode objekt) => new() { ["$ref"] = (int)objekt["$id"]! };
    }

    // ---------- Umstellen ----------

    [Fact]
    public void AlterStand_MitJederArtVonSchritt_LaedtWieDerAktuelle()
    {
        var aktuell = AktuellerStand();
        var alt = AlterStand(aktuell);
        var vorher = (byte[])alt.Clone();

        var loaded = SaveGame.Load(alt, Stufen());

        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(aktuell, SaveGame.Save(loaded.Game!));
        Assert.Equal(vorher, alt); // Laden ändert die Datei nicht
        // Ohne die erfundenen Stufen ist derselbe Stand zu alt.
        if (SaveGame.Stages.Oldest > Erste)
            Assert.True(SaveGame.Load(alt).WrongVersion);
    }

    /// <summary>Jeder Schritt ist nötig: Fehlt er, weicht die Feldliste ab, und der Stand lädt nicht oder anders.</summary>
    [Theory]
    [InlineData("entfallen", "GameState._alt")]
    [InlineData("umbenannt", "Stadium.Plaetze")]
    [InlineData("neu", "SponsorContract.Cancellable")]
    [InlineData("neue Liste", "GameState.RetiredPlayers")]
    [InlineData("Typ", "Club.Strength")]
    [InlineData("Aufzählungswert", "League = ErsteLiga")]
    [InlineData("Aufzählung als Index", "FinanceCategory = Praemien")]
    [InlineData("Klasse", "Bankkonto.CreditThirds")]
    [InlineData("Klasse mit Typangabe", "Pokal._draw")]
    public void FehlenderSchritt_MachtDenWaechterRot(string name, string genannt)
    {
        var eingefroren = Stufen().Describe(Erste);
        Assert.Equal("", StufenTests.Abweichung(Erste, eingefroren, Stufen().Describe(Erste)));

        var stufen = Stufen(Ohne(name));
        var abweichung = StufenTests.Abweichung(Erste, eingefroren, stufen.Describe(Erste));

        Assert.Contains($"Stufe {Erste}, ", abweichung);
        Assert.Contains(genannt, abweichung);
        if (name is not ("Aufzählung als Index" or "Klasse")) // beide stehen nur in der Feldliste, nicht im Stand
        {
            var loaded = SaveGame.Load(AlterStand(AktuellerStand()), stufen);
            Assert.False(loaded.Success);
            Assert.StartsWith("Der Spielstand ist beschädigt: ", loaded.Error);
        }
    }

    /// <summary>Ein falscher Anfangswert lädt ohne Meldung; der Abdruck der Werte nennt das Feld.</summary>
    [Fact]
    public void FalscherAnfangswert_FaelltImAbdruckAuf()
    {
        var soll = WertAbdruck.Von(SaveGame.Load(AktuellerStand()).Game!);
        var falsch = SaveGame.Load(AlterStand(AktuellerStand()), Stufen(Ohne("neu", new AddField("SponsorContract", "Cancellable", true))));

        Assert.True(falsch.Success, falsch.Error);
        var unterschied = Assert.Single(WertAbdruck.Unterschiede(soll, WertAbdruck.Von(falsch.Game!)));
        Assert.StartsWith("SponsorContract.Cancellable (", unterschied);
    }

    /// <summary>Eine umgeordnete Aufzählung, die nur als Index gespeichert ist, ändert die Feldliste.</summary>
    [Fact]
    public void UmgeordneteFinanceCategory_MachtDenWaechterRot()
    {
        var eingefroren = EingefroreneStaende.LiesFeldliste(Aktuell);
        var zeile = "FinanceCategory = " + string.Join(',', Enum.GetNames<FinanceCategory>());
        Assert.Contains(zeile, eingefroren);
        var umgeordnet = new SaveStages(Aktuell, () => SaveGame.SchemaDescription().Select(z => z == zeile ? "FinanceCategory = " + string.Join(',', Kategorien) : z));
        Assert.Contains("FinanceCategory", StufenTests.Abweichung(Aktuell, eingefroren, umgeordnet.Describe(Aktuell)));
    }

    /// <summary>
    /// Ein alter Stand mit passender Prüfsumme, aber falschem Inhalt an beliebiger Stelle: Das Umstellen wirft nie, es gibt eine Meldung oder
    /// (wo der Wert zulässig ist) einen Stand. Feste Stichprobe.
    /// </summary>
    [Fact]
    public void FalscherInhaltImAltenStand_WirftNie()
    {
        var alt = Encoding.UTF8.GetString(AlterStand(AktuellerStand()));
        var stufen = Stufen();
        var random = OriginalRandom.FromSeed(79);
        var abgelehnt = 0;
        const int Proben = 48;
        for (var i = 0; i < Proben; i++)
        {
            var root = JsonNode.Parse(alt)!;
            JsonObject ziel;
            if (i % 2 == 0) // jede zweite Probe trifft ein Objekt, das ein Schritt anfasst
            {
                var betroffen = Objekte(root).Where(o => o.ContainsKey("Plaetze") || o.ContainsKey("_current") || o.ContainsKey("Betrag") || o.ContainsKey("Cancellable")
                    || o.ContainsKey("Strength") || o.ContainsKey("_alt") || o.ContainsKey("SignedRating")).ToList();
                ziel = betroffen[random.Next(betroffen.Count)];
            }
            else
            {
                var alle = Objekte(root).Where(o => o.Count > 0 && o != root).ToList();
                ziel = alle[(int)((long)random.Next(30000) * alle.Count / 30000)];
            }
            var name = ziel.GetAt(random.Next(ziel.Count)).Key;
            if (i % 8 < 2)
                ziel.Remove(name);
            else
                ziel[name] = (i % 8) switch { 2 or 3 => null, 4 or 5 => JsonValue.Create(77), 6 => JsonValue.Create("x"), _ => new JsonArray() };

            var loaded = SaveGame.Load(SaveText.Sealed(root), stufen);
            if (loaded.Success)
                continue;
            Assert.StartsWith("Der Spielstand ist beschädigt: ", loaded.Error);
            abgelehnt++;
        }
        Assert.True(abgelehnt > Proben / 2, $"nur {abgelehnt} abgelehnt");
    }

    /// <summary>
    /// Wer eine Liste mit Objekten umrechnet, verwendet deren Knoten weiter; Kopien hätten dieselbe Objektnummer wie das Original
    /// (Anleitung „Format ändern“).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UmgerechneteListeMitObjekten_BrauchtDieUrspruenglichenKnoten(bool kopieren)
    {
        var root = JsonNode.Parse(AktuellerStand())!;
        root["schema"] = Zweite;
        var stufen = new SaveStages(Aktuell, SaveGame.SchemaDescription,
            new SaveStage(Zweite, new ConvertField("Sponsoring", "Contracts", "List<SponsorContract>", Umrechnen)));

        var loaded = SaveGame.Load(SaveText.Sealed(root), stufen);

        if (kopieren)
            Assert.Matches("^Der Spielstand ist beschädigt: Objektnummer [0-9]+ doppelt.$", loaded.Error);
        else
            Assert.Equal(AktuellerStand(), SaveGame.Save(loaded.Game!));

        JsonNode? Umrechnen(JsonNode? feld, SaveTree tree)
        {
            var alt = feld!["items"]!.AsArray();
            var einträge = alt.ToList();
            if (kopieren)
                return tree.NewItems(einträge.Select(n => n!.DeepClone()));
            alt.Clear(); // löst die Knoten aus der alten Liste
            return tree.NewItems(einträge);
        }
    }

    // ---------- Feldliste rückwärts ----------

    /// <summary>Mit einer neuen Klasse einer Schnittstelle fehlen in der alten Feldliste auch deren Felder.</summary>
    [Fact]
    public void NeueKlasse_StehtNichtInDerAltenFeldliste()
    {
        var alt = new SaveStages(Aktuell, SaveGame.SchemaDescription, new SaveStage(Zweite, new AddImplementation("ISeasonCompetition", "WorldCup"))).Describe(Zweite);
        Assert.Equal(["ISeasonCompetition : WorldCup"], SaveGame.SchemaDescription().Except(alt).Where(z => !z.StartsWith("WorldCup.", StringComparison.Ordinal)));
        Assert.DoesNotContain(alt, z => z.StartsWith("WorldCup.", StringComparison.Ordinal));
    }

    [Fact]
    public void SchrittFuerUnbekanntesFeld_NenntDieStufe()
    {
        var stufen = new SaveStages(Aktuell, SaveGame.SchemaDescription, new SaveStage(Zweite, new AddField("Club", "GibtEsNicht", 0)));
        var fehler = Assert.Throws<NotSupportedException>(() => stufen.Describe(Zweite));
        Assert.Equal($"Stufe {Zweite} → {Aktuell}: Feld Club.GibtEsNicht gibt es in dieser Stufe nicht.", fehler.Message);
    }

    [Fact]
    public void EntfallenerAufzaehlungswert_BrauchtEinenNeuenNamen()
    {
        var stufen = new SaveStages(Aktuell, SaveGame.SchemaDescription, new SaveStage(Zweite, new ChangeEnum("League", ["Bundesliga", "ZweiteLiga", "Oberliga", "Regionalliga"])));
        Assert.Contains("Regionalliga", Assert.Throws<NotSupportedException>(() => stufen.Describe(Zweite)).Message);
    }

    [Fact]
    public void LueckeInDerStufenfolge_IstEinFehler() =>
        Assert.Throws<NotSupportedException>(() => new SaveStages(Aktuell, SaveGame.SchemaDescription, new SaveStage(Erste - 1), new SaveStage(Zweite)));

    // ---------- Bekannte Abweichungen im Abdruck ----------

    /// <summary>
    /// Die Bausteine für <see cref="EingefroreneStaende.Abweichungen"/>: Aus dem Abdruck der alten Stufe wird der des umgestellten Stands, auch
    /// wenn ein Objekt aus dem entfallenen Feld an seine spätere Stelle umzieht.
    /// </summary>
    [Fact]
    public void Abweichungen_MachenAusDemAltenAbdruckDenNeuen()
    {
        var neu = WertAbdruck.Von(SaveGame.Load(AktuellerStand()).Game!);
        var ort = neu.First(w => w.Text == "SponsorContract").Ort;
        var block = neu.Where(w => w.Ort == ort || w.Ort.StartsWith(ort + ".", StringComparison.Ordinal)).ToList();
        var alt = neu.Where(w => w.Ort == ort || !block.Contains(w))
            .Select(w => w.Ort == ort ? w with { Text = "= spiel._alt[0].Vertrag" } : w).ToList();
        alt.InsertRange(1,
        [
            new("spiel._alt", "GameState._alt", "1 Einträge"), new("spiel._alt[0]", "GameState._alt", "AltePraemie"), new("spiel._alt[0].Betrag", "AltePraemie.Betrag", "5"),
            .. block.Select((w, i) => new Wert("spiel._alt[0].Vertrag" + w.Ort[ort.Length..], i == 0 ? "AltePraemie.Vertrag" : w.Feld, w.Text)),
        ]);
        alt.RemoveAll(w => w.Feld == "SponsorContract.Cancellable");
        for (var i = 0; i < alt.Count; i++)
            alt[i] = alt[i].Feld switch
            {
                "Club.Strength" => alt[i] with { Text = "S" + alt[i].Text },
                "Stadium.Seats" => alt[i] with { Feld = "Stadium.Plaetze", Ort = alt[i].Ort.Replace(".Seats", ".Plaetze", StringComparison.Ordinal) },
                _ => alt[i],
            };
        Assert.True(WertAbdruck.Unterschiede(alt, neu).Count >= 4);

        WertAbdruck.EntfallenesFeld("GameState._alt")(alt);
        WertAbdruck.UmbenanntesFeld("Stadium.Plaetze", "Stadium.Seats")(alt);
        WertAbdruck.UmgerechnetesFeld("Club.Strength", t => t[1..])(alt);
        Assert.Equal(["SponsorContract.Cancellable"], WertAbdruck.Unterschiede(alt, neu).Select(u => u.Split(' ')[0]));
        WertAbdruck.NeuesFeld("SponsorContract.Cancellable", "False")(alt);
        Assert.Empty(WertAbdruck.Unterschiede(alt, neu));
    }
}
