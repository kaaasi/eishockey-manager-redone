using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Mehrsaisonprobe: Abdruck des Spielzustands (alle einfachen Eigenschaften samt Zustand der Zufallsquellen) nach vier
/// Saisonwechseln, passiv und aktiv, mit der synthetischen Datenbank (Seeds 3 und 11) und mit der Originaldatenbank. Die
/// Sollwerte sind interne Abdrücke, keine Originalsollwerte: Sie belegen, dass ein Lauf mit dem serialisierbaren Generator
/// <see cref="GameRandom"/> reproduzierbar ist und dass spätere Generator- oder Formatänderungen den Verlauf nicht verschieben.
/// </summary>
/// <remarks>
/// Jede Regel, die Spielverlauf, Zufallsverbrauch oder Zustandsfelder berührt, ändert die Abdrücke. Wer eine solche Regel
/// ändert, ermittelt die Werte neu (Vergleichslauf mit Zustand und allen Zufallsquellen nach jedem Schritt, Gegenprobe mit der
/// alten Regel) und begründet die Ursache in der Änderung. Die Abdrücke bestimmen derzeit:
/// <list type="bullet">
/// <item>Spielberechnung des Originals (<c>MatchEngine.PlayWithEvents</c>): Minutenzüge, Lader der Teamwerte 0x2EF1B und
///   Wanderung 0x9D1B, Spielvorbereitung 0x8365 mit Heim- vor Gastverein, Werte der Managerspieler 0x98F8 und Vereinsfelder
///   0x18–0x1D (0x977F, 0x952C, A080), Energie 0x87F7, Reihenwechsel 0x8EF2/0x80CB, Strafspieler 0x378C5, Verletzungszug
///   0x38B8F, Schützenwahl 0x386D1, Penaltyschießen 0x3901B, 5-Minuten-Strafe aus lrandom (Datei 0xBFD5), Ligaspieltag
///   und weitere Termine je Minute für alle Paarungen (0x37A62, Datei 0x37DB7–0x3853E), Minutenweg der Pokalspiele ohne Manager
///   (0x3702E), schneller Weg der Play-offs 0x3731F, Spielwertung 0x36DC5.</item>
/// <item>Finanzen: Zuschauerformel 0x3F63C, Saisonprämien 0x55CD3/0x2723C und Einzelprämien 0x27184, Werbebewertung mit Ø-Platz
///   0x3F915, Werbeangebote 0x3FB47, Monatseinnahme 0x3E657 (A888), Preis der Talentsuche 0x3EEAB, Börse 0x5784A,
///   Tagesabschluss 0x3ED01 mit Baufirmen 0x3ED19–0x3ED48 (A512), Sommerpause je Manager (A526, Datei 0x564D2–0x56593),
///   Stadionschäden 0x3CFA0, Strafen „Weniger als neun Spieler“ 0x54420, Jugendteams 0x39DEC.</item>
/// <item>Kader und Transfermarkt: Startwerte der Kaderspieler 0x29DA4, 25 Spieler in der Bundesliga (A170, 0x29A3F),
///   Startbelastung random(80, 120) (A130, Datei 0x42E4C), Spielerpool 0x5AF50/0x5B0BB–0x5B2BE, Kaufpreis und Gehalt (0x42CB1,
///   0x42F11), Listenwechsel 0x494EF, Tagesablauf 0x07169 mit Verträgen und Angeboten (Datei 0x07402–0x07AEF), Ruhestand (Datei
///   0x0754D/0x076FA), Tendenz (0x4907A, 0x4981E; F113/A209), Kaderplatz +0x19 (A185/A186), Feldspieler im Tor (A672), Jugend
///   am Saisonende (A134, 0x26F20), Ablöse bei Vertragsende (0x27DF3), Poolschleife des Saisonendes (A945, Datei
///   0x2769E–0x279EA), Ruhestand ohne Kaderplatz (Datei 0x27897).</item>
/// <item>Saisonwechsel und Wettbewerbe: Oberliga-Nachrücker (Datei 0x56238–0x5636D), Satzfolge des Spielplans (A113/A142, Datei
///   0x4E7C7), Aufstiegsrunde nach Tabelle DGROUP 0x324, Play-offs nach Tabelle DGROUP 0x144, Übertrag der Spiele über den
///   Saisonwechsel (A226, Datei 0x27A0C–0x27AA8), WM-Schleife des Originals (Datei 0x55570–0x55740) mit Tageszähler 0x3B7 und
///   Takttagen des Hauptwegs, Nationalteams mit eigenen Teamwerten (A011), Land des Bundestrainers (A541, Datei 0x5545F),
///   Spielstart in der Reihenfolge des Originals aus dem gemeinsamen Strom (Datei 0x5B0BB–0x5B2BE, 0x29C91, 0x29DA4,
///   0x43A83/0x43A9F).</item>
/// <item>Nachrichten: Datumswurf random(0, 3) beim Anlegen jeder Nachricht (0x4B2F6, Datei 0x4B33E), Meldung beim Gebot auf
///   einen Marktspieler des Managers (Datei 0x073AB), Verfall des Gebots nur mit offener Meldung (Datei 0x07227–0x0726A).</item>
/// <item>DEB-Pokal: Das Endspiel deckt seine zwei Plätze ohne Frage aus dem gemeinsamen Strom auf (Datei 0x33BC3 → 0x349E3).</item>
/// </list>
/// </remarks>
public class RngTwinProbeTests
{
    private const int SeasonChanges = 4;

    [Theory]
    // Sollwerte: Länder- und Ligamischung des Programmstarts aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17);
    // Spielrechnung (MatchEngine*), Wanderung 0x9D1B und alle übrigen Zugstellen aus den Original-Strömen; Computerkader aus
    // eigenen Original-Strömen statt aus System.Random; Bestenliste beim Saisonwechsel aus dem rand-Strom (Datei 0x56647 → 0x5D90D).
    // Pokale nach der Sommerpause (Datei 0x56512 → 0x565FF → 0x56609 → 0x56647).
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    // aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe in der Folge des Originals).
    // Verlängerung mit erstem Tor entschieden (Datei 0x383DF), Strafbank nach Gegentor (0x35691), Poolstatistik nur an Ligaterminen
    // (Datei 0x385E0).
    // Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der
    // WM-Schleife führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April.
    // Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), Zusatzwurf der ersten WM-Paarung je
    // K.-o.-Termin, Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364); anderer
    // Zufallsverlauf ab der ersten WM bzw. dem ersten Gebot.
    // Werbebewertung ohne die Aufstiegsrunde nach deren letztem Termin (0x44A48 über 0x31CD5); anderer Zufallsverlauf ab dem ersten
    // Saisonende mit einem Managerverein in der Aufstiegsrunde.
    // Saisonende je Manager mit Poolschleifen vor den Verhandlungen (0x26F20), neue Namen 0x5ACA0, Umverteilung nach den Auslosungen
    // (Datei 0x56631), Vereinssätze statt Indizes; anderer Zufallsverlauf ab dem Spielstart bzw. dem ersten Saisonende.
    // Neuer Markt-Platz nach Spielerart (0x42CB1, Datei 0x42D55–0x42E22); im Listenwechsel zieht der Ersatzverein über den Vereinssatz der
    // heutigen Liga (Datei 0x49683–0x496EB), der Durchgangszähler bleibt dabei erhalten ([ABWEICHUNG], TransferMarket.ChangeList).
    // Werbebewertung am Anfang des ersten Tageslaufs und Platzwahl ohne Meisterplatz beim Spielstart (Datei 0x54CC2, 0x29CCC), Teamwerte
    // Deutschlands am Eintrittstag der WM, WM-Schleife ohne Züge der Vereinsmanager; anderer Zufallsverlauf ab dem Spielstart.
    // Verlängerungsangebote und Vereinsangebote hängen an der offenen Meldung (Datei 0x0784E, 0x076AA; Pool +0x1E); im aktiven Lauf dazu die
    // Verhandlung mit leeren Feldern (0x4A1DB). Anderer Zufallsverlauf ab dem ersten Angebot.
    // Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); anderer Zufallsverlauf ab der ersten Verletzung.
    // Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf
    // ab dem ersten Angebot.
    // Play-offs und Aufstiegsrunden in einer Minutenschleife (Datei 0x31A3C) ohne Züge bei der Auslosung der Aufstiegsrunden
    // (0x30427), Torhüterwert ohne Gegentore ([ABWEICHUNG], PlayerValueRule), Ernennung und
    // Würfe Deutschlands nach den Menüs des 13. April (Datei 0x553A2); anderer Zufallsverlauf ab der ersten Saison.
    // Alle Paarungen eines Termins mit Managerverein Minute für Minute (Merker Datei 0x36FEA–0x37028), beide Europapokalgruppen in einer Schleife
    // (Datei 0x31404–0x314B1); anderer Zufallsverlauf ab dem ersten Pokaltermin des Managervereins.
    [InlineData(false, 3, "41EFB00CE9CC7EC7")]
    // Aktiv: Neuzählung in 0x952C (Datei 0x9567) löscht „Torhüter draußen“ vor dem nächsten Spiel; anderer Zufallsverlauf ab dem ersten Spiel danach.
    [InlineData(true, 3, "B090AC9BBD49EF24")]
    // WM-Schleife: das Menü des Bundestrainers zieht je WM-Tag random(85, 115) (Datei 0x555A3 → 0x44E22, 0x44E3F).
    // Würfe Deutschlands nur am 13. April (siehe oben).
    // Schritt (c), WM-Paarung, Bieter 0x059B8 (siehe oben).
    // Werbebewertung ohne die beendete Aufstiegsrunde (siehe oben).
    // Saisonende je Manager, Markt-Platz nach Spielerart (siehe oben).
    // Angebote und offene Meldung (siehe oben).
    // Verletzung mit Live-Anzeige (siehe oben).
    [InlineData(false, 11, "94C1CB2B2747C815")]
    [InlineData(true, 11, "6820F22BE189D76E")]
    public void FourSeasonChanges_FingerprintUnchangedBySerializableGenerator(bool active, int seed, string expected)
    {
        var game = TestGames.Create(seed);
        Assert.Equal(expected, Run(game, active));
    }

    [GameDataTheory]
    // Sollwerte: Länder- und Ligamischung des Programmstarts aus lrandom nach srand(time(0)) Nr. 2 (Datei 0x439F5–0x43A17);
    // Spielrechnung (MatchEngine*), Wanderung 0x9D1B und alle übrigen Zugstellen aus den Original-Strömen; Computerkader aus
    // eigenen Original-Strömen statt aus System.Random; Bestenliste beim Saisonwechsel aus dem rand-Strom (Datei 0x56647 → 0x5D90D).
    // Pokale nach der Sommerpause (Datei 0x56512 → 0x565FF → 0x56609 → 0x56647).
    // Zugfolge des Spieltags und des Tagesabschlusses wie im Mitschnitt FILE52 (Tagesform je Liga vor der Statistik, Datenbankkader
    // aus eigener Quelle, Zuschauer-, Werbe- und Börsenwürfe in der Folge des Originals).
    // Würfe Deutschlands nur am 13. April, nicht mehr am 29. April (Datei 0x553BB → 0x554CF; die Markierung am Ende der
    // WM-Schleife führt bei Datei 0x55743 in den Saisonwechsel); anderer Zufallsverlauf ab dem ersten 29. April.
    // Verletzungswurf in Schritt (c) der WM-Schleife (Ereignisbyte des WM-Tags), Zusatzwurf der ersten WM-Paarung je
    // K.-o.-Termin, Bieter aus 0x059B8 als Satznummer mit dem Pooleintrag des Markt-Platzes (Datei 0x0735D–0x07364); anderer
    // Zufallsverlauf ab der ersten WM bzw. dem ersten Gebot.
    // Saisonende je Manager mit Poolschleifen vor den Verhandlungen (0x26F20), neue Namen 0x5ACA0, Umverteilung nach den Auslosungen
    // (Datei 0x56631), Vereinssätze statt Indizes; anderer Zufallsverlauf ab dem Spielstart bzw. dem ersten Saisonende.
    // Neuer Markt-Platz nach Spielerart (0x42CB1, Datei 0x42D55–0x42E22); im Listenwechsel zieht der Ersatzverein über den Vereinssatz der
    // heutigen Liga (Datei 0x49683–0x496EB), der Durchgangszähler bleibt dabei erhalten ([ABWEICHUNG], TransferMarket.ChangeList).
    // Ausländerkennung der Poolplätze (Datei 0x5B137, 0x5AED6, CupsNational.GameState.cs).
    // Neuzählung der Feldspieler nach einer Verletzung mit Live-Anzeige (Datei 0x543D8); anderer Zufallsverlauf ab der ersten Verletzung.
    // Bieter beim unaufgeforderten Angebot nach der Platznummer (Datei 0x07A81), anderer Zufallsverlauf
    // ab dem ersten Angebot.
    // Nationalspieler des Pools beim Spielstart nach der gemischten Länderfolge, der Satz Deutschlands wird neu gezogen (Datei
    // 0x5AD9B–0x5ADC0); anderer Zufallsverlauf ab dem Spielstart.
    [InlineData(false, "1B72AC9BA9679645")]
    // Aktiv: Angebote nach der offenen Meldung (Datei 0x0784E, 0x076AA) und Verhandlung mit leeren Feldern (0x4A1DB).
    [InlineData(true, "7F047EF80179F7EC")]
    public void FourSeasonChanges_OriginalDatabase_FingerprintUnchanged(bool active, string expected)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 42, StartLeague = League.Oberliga });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 3);
        Assert.Equal(expected, Run(game, active));
    }

    /// <summary>Spielt <see cref="SeasonChanges"/> Saisonwechsel über <see cref="GameState.Continue"/> und bildet den Abdruck.</summary>
    internal static string Run(GameState game, bool active, Action<GameState>? afterStep = null, int changes = SeasonChanges,
        Action<GameState>? beforeChange = null)
    {
        for (var change = 0; change < changes; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                foreach (var manager in game.Managers)
                    manager.SetMoney(Math.Max(manager.Money, 10_000_000)); // keine Entlassung
                if (active)
                    ExtendOffers(game);
                game.Continue();
                afterStep?.Invoke(game);
            }
            Assert.Equal(SeasonPhase.SeasonOver, game.Seasons.Phase);
            beforeChange?.Invoke(game);
            game.Seasons.StartNextSeason();
            if (active)
                SignFreeAgents(game);
            afterStep?.Invoke(game);
        }
        return Fingerprint(game);
    }

    private static Club OwnClub(GameState game) => game.Clubs[game.Managers[0].ClubIndex];

    private static void ExtendOffers(GameState game)
    {
        foreach (var p in OwnClub(game).Players.Where(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1).ToArray())
            Contracts.Negotiate(game, game.Managers[0], p, 0, 0, false, demandFilled: false);
    }

    private static void SignFreeAgents(GameState game)
    {
        var manager = game.Managers[0];
        while (OwnClub(game).Players.Count < 20
               && game.Transfers.TransferMarket.Listings.FirstOrDefault(l => l.IsFreeAgent) is { } listing)
        {
            if (game.Transfers.TransferMarket.Buy(game, manager, listing, 0, loan: false) != TransferResult.Accepted)
                break;
        }
    }

    /// <summary>
    /// Abdruck über Manager, Vereine, Kader, Pool, Laufbahnende und den Stand aller vier Zufallsquellen
    /// (je ein weiterer Wert, danach ist der Spielstand verbraucht).
    /// </summary>
    internal static string Fingerprint(GameState game)
    {
        var sb = Dump(game);
        sb.Append(game.OriginalRandom.Next()).Append('|')
          .Append(game.Transfers.ComputerSquadRandom.Next());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())))[..16];
    }

    /// <summary>Abdruck ohne Zufallsverbrauch (Zustand plus Zufallsabbild).</summary>
    internal static (string State, RngSnapshot Random) Snapshot(GameState game) =>
        (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Dump(game).ToString())))[..16], game.CaptureRng());

    private static StringBuilder Dump(GameState game)
    {
        var sb = new StringBuilder();
        sb.Append(game.Season).Append('|').Append(game.Seasons.Phase).Append('|').Append(game.CurrentDay).Append('\n');
        foreach (var manager in game.Managers)
            Dump(sb, manager);
        foreach (var club in game.Clubs)
        {
            Dump(sb, club);
            foreach (var p in club.Players)
                Dump(sb, p);
        }
        sb.Append("pool\n");
        foreach (var p in game.Transfers.TransferMarket.FreeAgents)
            Dump(sb, p);
        sb.Append("retired\n");
        foreach (var p in game.Transfers.RetiredPlayers)
            Dump(sb, p);
        return sb;
    }

    /// <summary>
    /// Nicht im Abdruck stehen Felder, die den Spielverlauf nicht verändern; so bleiben die Abdrücke vergleichbar:
    /// <c>Player.Id</c> (gehört nur zum Spielstandformat), <c>Club.DressedCount</c> (abgeleitete Anzeige „Eingesetzt: n“),
    /// <c>Club.LeaguePenaltyMinutes</c> (Zähler für die Fair-Play-Prämie, deren Wirkung im Kontostand steht),
    /// <c>Player.InsurancePremium</c> und <c>Player.InsuranceLocked</c> („versichert“ steht weiter als <c>Insured</c> im Abdruck,
    /// die Prämie wirkt über den Kontostand), <c>Player.PurchasePrice</c>, <c>Player.InjuryKind</c> und
    /// <c>Player.InjuryName</c> (reine Anzeigefelder des Spielerdaten-Fensters und der Hinweiszeile) sowie
    /// <c>Manager.HasNewMessage</c> (Kennzeichen der Nachrichtenleiste im Hauptmenü; auch der Gehaltsfaktor je Managerzug
    /// verschiebt die Abdrücke nicht).
    /// </summary>
    // Club.WatchMode/WatchedLive (Markierung zum Zusehen, neu im Zustand) stehen nicht im Abdruck, damit
    // die Abdrücke vergleichbar bleiben; die Spielwirkung (Reihen der Live-Anzeige) prüft ZusehenWatchTests.
    // Manager.OneSeasonFlag (A847, Managerbyte 0x9744, nur Bestenliste) und Manager.Scrolling (reine Anzeige) stehen nicht im Abdruck.
    // Manager.DebCupStage (+0xE6, nur Verlauf und Bestenliste) und Manager.SeasonEndFlags (+0xF3) ebenso wenig.
    // Player.PlayoffGames und PoolLeagueGames (Spiele in Play-offs und Aufstiegsrunde, Pool +0x1C) stehen nicht im Abdruck: Teil der
    // Ligaspiele, die als Games schon darin stehen; der Spielverlauf liest sie nur beim neuen Kaderplatz (Squad.SlotValues.cs).
    private static readonly HashSet<string> Excluded =
        ["Id", "DressedCount", "LeaguePenaltyMinutes", "InsurancePremiumThirds", "InsuranceLocked", "PurchasePrice", "InjuryKind",
         "InjuryName", "HasNewMessage", "WatchMode", "WatchedLive", "OneSeasonFlag", "Scrolling", "PlayoffGames", "PoolLeagueGames",
         "DebCupStage", "SeasonEndFlags"];

    /// <summary>
    /// Umbenannte Felder stehen unter ihrem alten Namen im Abdruck, damit die Abdrücke vergleichbar bleiben:
    /// <c>Player.NegotiationLock</c> (Sperre in Tagen) ersetzt <c>RejectedOfferDay</c>
    /// (Spieltag der letzten Ablehnung, sonst leer); 0 erscheint wie früher <c>null</c> als leerer Wert.
    /// </summary>
    private static readonly Dictionary<string, (string Name, Func<object?, object?> Value)> Renamed = new()
    {
        ["NegotiationLock"] = ("RejectedOfferDay", v => v is 0 ? null : v),
    };

    private static void Dump(StringBuilder sb, object value)
    {
        foreach (var property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.GetIndexParameters().Length == 0 && IsSimple(p.PropertyType) && !Excluded.Contains(p.Name))
                     .OrderBy(p => Renamed.TryGetValue(p.Name, out var r) ? r.Name : p.Name, StringComparer.Ordinal))
        {
            var (name, map) = Renamed.TryGetValue(property.Name, out var renamed) ? renamed : (property.Name, v => v);
            // Unabhängig von der Spracheinstellung: Kommazahlen wie Club.ReferenceRating sonst mit Dezimalkomma (de-DE).
            sb.Append(name).Append('=').Append(Convert.ToString(map(property.GetValue(value)), CultureInfo.InvariantCulture)).Append(';');
        }
        sb.Append('\n');
    }

    private static bool IsSimple(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal);
    }
}
