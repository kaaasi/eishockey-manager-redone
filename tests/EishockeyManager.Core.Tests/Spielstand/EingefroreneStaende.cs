using System.IO.Compression;
using System.Text;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests.Spielstand;

/// <summary>
/// Eingefrorene Dateien je Stufe des Spielstandformats (Ordner <c>Spielstand/Stufen</c>): die Feldliste, zwei Spielstände aus erfundenen
/// Daten und zu jedem der Abdruck seiner Werte. Dateien einer veröffentlichten Stufe werden nie geändert; für eine neue Stufe schreibt
/// <see cref="Entwurf"/> sie (Anleitung: <c>docs/formate/spielstand.md</c>, „Format ändern“).
/// </summary>
internal static class EingefroreneStaende
{
    public const string Saisonmitte = "saisonmitte", Weltkugel = "weltkugel";
    public static readonly string[] Arten = [Saisonmitte, Weltkugel];

    /// <summary>
    /// Was die Schritte von dieser Stufe zur nächsten an den Werten ändern, je Feld einzeln (<see cref="WertAbdruck.NeuesFeld"/> usw.). Alles
    /// andere muss nach dem Laden so dastehen wie beim Einfrieren.
    /// </summary>
    public static readonly Dictionary<int, Action<List<Wert>>[]> Abweichungen = new()
    {
        [81] = [WertAbdruck.NeuesFeld("Tactics._tabLoaded", "False"), WertAbdruck.NeuesFeld("ScorerRegister.AssistSlot", "0")],
        [82] = [WertAbdruck.EntfallenesFeld("GameOptions.ManagerDayMinuteLoop")],
    };

    public static string Ordner { get; } = Path.Combine(AppContext.BaseDirectory, "Spielstand", "Stufen");

    public static string Feldliste(int stufe) => $"stufe-{stufe}.felder.txt";
    public static string Stand(int stufe, string art) => $"stufe-{stufe}-{art}.ems.br";
    public static string Werte(int stufe, string art) => $"stufe-{stufe}-{art}.werte.br";

    public static string[] LiesFeldliste(int stufe) => File.ReadAllLines(Path.Combine(Ordner, Feldliste(stufe)));

    public static byte[] LiesStand(int stufe, string art) => Entpacken(Stand(stufe, art));

    /// <summary>Werte beim Einfrieren, mit den bekannten Abweichungen aller Stufen seither.</summary>
    public static List<Wert> LiesSollwerte(int stufe, string art)
    {
        var werte = Encoding.UTF8.GetString(Entpacken(Werte(stufe, art))).TrimEnd('\n').Split('\n')
            .Select(z => z.Split('\t')).Select(t => new Wert(t[0], t[1], t[2])).ToList();
        for (var s = stufe; s < SaveGame.SchemaVersion; s++)
            foreach (var abweichung in Abweichungen.GetValueOrDefault(s, []))
                abweichung(werte);
        return werte;
    }

    private static byte[] Entpacken(string datei)
    {
        using var packed = new BrotliStream(File.OpenRead(Path.Combine(Ordner, datei)), CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        packed.CopyTo(buffer);
        return buffer.ToArray();
    }

    // ---------- Einfrieren ----------

    /// <summary>Schreibt alle Dateien der aktuellen Stufe in einen eigenen Ordner neben den Tests und liefert ihn.</summary>
    public static string Entwurf()
    {
        var ziel = Path.Combine(AppContext.BaseDirectory, "Spielstand", "Entwurf");
        Directory.CreateDirectory(ziel);
        var stufe = SaveGame.SchemaVersion;
        File.WriteAllText(Path.Combine(ziel, Feldliste(stufe)), string.Join('\n', SaveGame.SchemaDescription()) + "\n");
        foreach (var (art, game) in new[] { (Saisonmitte, SpieleSaisonmitte()), (Weltkugel, SpieleWeltkugel()) })
        {
            Packen(Path.Combine(ziel, Stand(stufe, art)), SaveGame.Save(game));
            var werte = string.Concat(WertAbdruck.Von(game).Select(w => $"{w.Ort}\t{w.Feld}\t{w.Text}\n"));
            Packen(Path.Combine(ziel, Werte(stufe, art)), Encoding.UTF8.GetBytes(werte));
        }
        return ziel;
    }

    private static void Packen(string datei, byte[] inhalt)
    {
        using var packed = new BrotliStream(File.Create(datei), CompressionLevel.SmallestSize);
        packed.Write(inhalt);
    }

    /// <summary>
    /// Zweite Saison, zwei Manager, Liga, DEB-Pokal und Europapokal laufen; belegt sind auch Bank, Kredit zwischen Managern, Aktien, Werbung,
    /// Bauauftrag, Talentsuche, Transferliste, eine Nachricht ohne Spieler und Bundestrainer.
    /// </summary>
    internal static GameState SpieleSaisonmitte()
    {
        var game = GameModeTests.Create(13, flag: true, globe: true, 2, 30);
        while (game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
            Tag();
        game.Seasons.StartNextSeason();
        var (first, second) = (game.Managers[0], game.Managers[1]);
        game.National.AppointNationalCoach(first);
        game.National.AutoNominate();
        while (game.Cups.PlayedMatchDays < 18)
        {
            Tag();
            var ads = game.Finances.Ads(second);
            if (ads.Contracts.Count < 4 && ads.Offers.Keys.FirstOrDefault(k => ads.IsFree(new AdSlot(k)) && ads.Offers[k].Count > 0) is var kind
                && ads.Offers.TryGetValue(kind, out var offers) && offers.Count > 0)
                game.Finances.AcceptOffer(second, new AdSlot(kind), offers.Keys.First());
        }
        game.Finances.DepositToBank(first, 200_000);
        game.Finances.PayToManager(0, 1, 50_000);
        game.Finances.BuyStock(first, 1, 20);
        game.Finances.BuyStock(second, 2, 30);
        first.SetMoney(20_000_000);
        Assert.Contains(Enum.GetValues<StadiumFeature>(), f =>
            game.Finances.QuoteConstruction(first, StadiumProject.Feature, f, game.Finance(first).Stadium.Level(f) + 1) is { } quote
            && game.Finances.AnswerConstruction(first, quote, true));
        Assert.Equal(TalentSearchStart.Started, TalentScout.Search(game, first));
        Assert.Equal(TransferResult.Accepted, game.Transfers.TransferMarket.Offer(game, second, game.Clubs[second.ClubIndex].Players[^1]));
        Assert.Contains(game.Transfers.TransferMarket.Listings.ToArray(), l =>
            l.Seller is null && !l.IsFreeAgent && game.Transfers.TransferMarket.Buy(game, first, l, l.Price, loan: true) == TransferResult.Accepted);
        Assert.Equal(FriendlyResult.Played, game.National.PlayFriendly(NationalTeams.First + 3, home: true));
        Tag();
        Tag();
        Assert.NotNull(game.Finances.Notify(first, "NACHRICHT OHNE SPIELER"));
        Assert.Empty(game.Transfers.RetiredPlayers); // KuenstlicheStufenTests fügt diese Liste als neues Feld hinzu
        return game;

        void Tag()
        {
            foreach (var manager in game.Managers)
            {
                manager.SetMoney(Math.Max(manager.Money, 10_000_000)); // keine Entlassung
                TestSquadKeeper.KeepPlayable(game, manager);
            }
            game.Continue();
        }
    }

    /// <summary>Modus „nur Weltkugel“ in der zweiten Saison am ersten WM-Tag, mit nominiertem Kader, Freundschaftsspielen und einer Nachricht zu einem Spieler.</summary>
    internal static GameState SpieleWeltkugel()
    {
        var game = GameModeTests.Create(7, flag: false, globe: true, 5);
        while (game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver)
            game.Continue();
        game.Seasons.StartNextSeason();
        game.Continue(); // Sprung zum ersten WM-Tag, Ernennung
        game.National.AutoNominate();
        game.National.PlayFriendly(NationalTeams.First + 3, home: true);
        game.National.PlayFriendly(NationalTeams.First + 5, home: false);
        Assert.NotNull(game.Finances.NotifyAbout(game.Managers[0], game.Clubs[game.Managers[0].ClubIndex].Players[0], "NACHRICHT ZU EINEM SPIELER"));
        return game;
    }
}
