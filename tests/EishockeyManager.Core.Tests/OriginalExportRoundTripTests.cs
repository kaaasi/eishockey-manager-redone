using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using Xunit.Abstractions;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Rundreise: (1) jeder Original-Stand (<see cref="Saves"/>) → Import → Export gleicht dem Klartext des
/// Originals bis auf die Felder in <see cref="Allowed"/> (Feldkarte: neu berechnet, Status N/U, ungedeutet); (2) Remake →
/// HOK → Remake → HOK ohne Abweichung, auch über vier Saisonwechsel mit passivem und aktivem Manager (Mehrsaisonprobe).
/// </summary>
public sealed class OriginalExportRoundTripTests(ITestOutputHelper output)
{
    private const int Seed = 4711;

    /// <summary>Merkmale eines Original-Stands, an die eine Regel gebunden sein kann.</summary>
    [Flags]
    private enum When
    {
        Always = 0,
        /// <summary>Modus „nur Weltkugel“ (0xD0B9 = 1): Satz und Kader des Managervereins übernimmt der Import nicht (Regel 1).</summary>
        WorldOnly = 1,
        /// <summary>Folgesaison vor dem ersten Spieltag (0x3BD &gt; 0, 0x7A9 = 1): Vorsaisonwerte, die das Remake nicht führt.</summary>
        NewSeason = 2,
        /// <summary>Ab der zweiten Saison (0x3BD &gt; 0): Saisonverlauf und Titel der Vorsaison führt das Remake nach dem Import nicht (History N).</summary>
        LaterSeason = 4,
    }

    /// <summary>Was eine Regel über den Stand wissen darf: Original, Export und Merkmale.</summary>
    private sealed record Stand(OriginalSaveGame Original, OriginalSaveGame Exported, When Flags);

    /// <summary>
    /// Erlaubte Abweichung: Block, Bereich im Satz (Versatz mod Satzlänge), Bedingung, Begründung. <paramref name="Records"/> bindet die
    /// Regel an Satznummern (Versatz / Satzlänge), <paramref name="If"/> an eine Bedingung je Satz (keine Regel
    /// breiter als ihre Begründung).
    /// </summary>
    private sealed record Rule(string Block, int Record, int From, int To, string Reason, When When = When.Always,
        int[]? Records = null, Func<Stand, int, int, bool>? If = null)
    {
        public bool Covers(string block, int offset, Stand stand)
        {
            if (block != Block || (When != When.Always && (stand.Flags & When) == 0))
                return false;
            // Tabellensätze beginnen bei DGROUP 0x825A, also 3 Byte hinter dem Blockanfang 0x8257.
            var at = Block == "8257" ? (offset - 3 + Record) % Record : Record > 0 ? offset % Record : offset;
            if (at < From || at > To)
                return false;
            var record = Record > 0 ? (Block == "8257" ? (offset - 3) / Record : offset / Record) : 0;
            return (Records is null || Records.Contains(record)) && (If is null || If(stand, record, at));
        }
    }

    private static ReadOnlySpan<byte> NameBytes(ReadOnlySpan<byte> field)
    {
        var end = field.IndexOf((byte)0);
        return end < 0 ? field : field[..end];
    }

    /// <summary>
    /// Felder, die der Export nicht wie das Original schreiben kann. Jede Zeile nennt den Grund; die Liste ist die Abnahme von
    /// („nur Abweichungen in Feldern, die die Feldkarte als neu berechnet führt“).
    /// </summary>
    private static readonly Rule[] Allowed =
    [
        // Kopf und Zähler
        // Regel „CC73 Minuten-Vorgabe umgerechnet“ entfällt: Import und Export führen die beim Verlassen des Taktikbildschirms
        // gesicherte Umrechnung (Squad.Tactics.MatchCarryOver.cs).
        // Regel „0375 automatisch aufstellen gesichert 0x376 + 2 · m“ entfällt: im Zug umgeschaltete Einstellung aus dem importierten
        // Stand (SquadResidue.cs).
        // Titelträger der Vorsaison und Tabellenfolge vor dem ersten Spieltag: im Remake nur in History (Feldkarte N)
        // Regel „5CCB Tabellenfolge bei Gleichstand“ entfällt: die Tabelle sortiert ab der Platzliste des Imports weiter
        // (CompetitionModule.ImportedPlaceList, FILE31).
        // Regel „5D7B Paarungen nach Saisonende bzw. in gepatchten Ständen“ entfällt: nach dem 44. Spieltag die letzte Runde der
        // Aufstiegsrunde, gepatchte Stände aus dem Import (CompetitionResidue.cs).
        // Regeln „06AC Satz des Landes“ und „026C Kosten je Satz der Länder“ (Satzfolge ohne WM) entfallen: der Import hält die
        // Satzfolge der Länder fest (CupsWorld.cs).
        // Managersatz
        // Regel „965B +0xF3 ungedeutet“ entfällt: Kennzeichen des Saisonendes aus dem importierten Stand (GameState.SeasonEnd.cs).
        // Regel „+0x197–0x19A zuletzt berechnete Einnahmen“ entfällt: Import und Export übernehmen den Wert, das Remake rechnet ihn am
        // Monatsletzten (FinanceMonthly.cs).
        // Vereinssätze
        // Regeln „Automatik-Anzeige der Computervereine“ (+0x26–0x2B, +0x2D, +0x34–0x3A), „Vereinsfelder vom Spielende in den Sätzen
        // der Länder“ (+0x2C–0x33) und „Feldspieler vom Spielende im Satz des Managervereins (nur Weltkugel)“ entfallen: ihre Treffer
        // lagen in den Sätzen der Länder bzw. dem Satz des Managervereins im Modus „nur Weltkugel“, deren Felder vom letzten Spiel
        // Import und Export führen (NationalTeamResidue.cs); Logo-Bit 0x80 im Satz des Landes des Bundestrainers.
        // Pool und Kaderplätze
        // Regeln „+0x13 ungedeutet“, „+0x19 ungedeutet (Statistik der Poolspieler?)“ und „Name: Reste eines früheren Namens hinter
        // dem Nullbyte“ entfallen: Import und Export übernehmen die Bytes (SquadResidue.cs).
        // A412: Regel „+0x15–0x17 Grundwerte vergebener und gelisteter Poolspieler“ entfällt – seit Satz 5
        // eigene Kaderplätze führt (Import schreibt dessen Werte nicht mehr in den Poolspieler) und die Poolwerte
        // getrennt hält, geben alle Stände die Grundwerte unverändert aus (0 Treffer, die Regel wäre tot).
        // Regel „+0x18 Rollenwert, das Remake führt nur die Art“ entfällt – Import und Export
        // führen den Rollenwert als Feld (Player.RoleValue, Datei 0x5B3BB–0x5B49D), alle Stände geben ihn unverändert aus (0 Treffer).
        // Besitzer +0x1A nicht mehr in der Regel – vorher deckte 0x19–0x1C ihn mit ab, ein falscher
        // Besitzer (Marktzwilling, verlorener Spieler, „nur Weltkugel“) blieb unbemerkt.
        // Tore bzw. Gegentore und Spiele der Poolplätze ohne Managerkader schreibt der
        // Export zurück (ApplyPoolStatistics); offen bleibt der Managerkader (0x25E30 kopiert die Ligatore erst für die Rangliste).
        // Spiele und Tore der Feldspieler im Managerkader schreibt der Export aus dem Kaderplatz (Datei 0x54948, 0x542F0); offen bleiben
        // die Gegentore der Torhüter, die erst die Rangliste 0x25E30 kopiert (Datei 0x25E6E).
        // Regeln „Gegentore der Torhüter im Managerkader“, „Tore/Spiele gelisteter Spieler“ und „ungenutzte Kaderplätze und
        // Marktplätze: Reste der Zähler“ (+0x03–0x08, +0x22–0x27) entfallen: Satz 0 und die Gegentore der Torhüter aus dem importierten
        // Stand (SquadResidue.cs), Zähler des Markt-Platzes vom Listen (Transfer.MarketSlot.cs), freie Kaderplätze
        // (SquadResidue.cs).
        // Regel „far:8253 +0x1D Verein eines Nominierten (Land) bzw. ohne übernommenen Kader“ entfällt: Satzfolge der Länder ohne WM
        // und der Vereine ohne Liga aus dem importierten Stand (CupsWorld.cs).
        // Regel „+0x1E–0x20 offene Meldung, Vorlagen/Minuten der Poolspieler“ entfallen – der Import
        // übernimmt Vorlagen bzw. Torhüterminuten (+0x1F) freier Poolplätze, der Export schreibt sie zurück; keine Treffer mehr.
        // Die Regel „Name: Poolspieler, die beim Import einem Remake-Namen weichen“ ist entfallen; ihre 24 Treffer kamen
        // vom Verdrängen eines fremden Poolsatzes durch einen Kaderspieler, dessen zweiter Poolsatz gleichen Namens auf dem Markt steht.
        // Regeln „Nationalkader: eingespielte Reihe, Vereinswert der Tore“ und im Modus „nur Weltkugel“ „Vertrags- und Leihbyte, Tor- und
        // Spielzähler, Spiele je Wettbewerb des Satzes 5“ entfallen: der Export schreibt Satz 5 wie einen Vereinsplatz (WriteSlot),
        // +0x0C = 0x80 + Satz des Vereins (OriginalExport.National.cs).

        // Torhüter haben dort an keinem Stand Werte (A624, Datei 0xA3F7 zählt nur +0x03); Reste stehen nur
        // in ungenutzten Plätzen, der Vereinswert der Tore im Nationalkader.
        // Regel „+0x0A, aufgestellt, aber nicht eingesetzt“ entfällt – der Import stellt solche
        // Spieler nicht mehr auf (Reihe ohne eingesetzt zählt im Original weder im Spiel noch für 0x952C); ihre Reihe deckt +0x15 unten.
        // Regeln „ungenutzte Marktplätze: Reste“ (+0x28–0x2F, +0x10–0x14), „Tendenzwert 0“ (+0x0E) und „verdeckte Werte der
        // Marktplätze“ (+0x19) entfallen: ihre Treffer waren die Reste freigegebener Markt-Plätze hinter der Liste (0x425B6 mit
        // letztem Platz 10), die Import und Export übernehmen (SquadResidue.cs).
        // Pokale
        // DEB-Pokal hinter dem Endbyte: Reste früherer Runden führt CompetitionResidue.cs (0x34B76/0x3489D); übrig ist der Modus
        // „nur Weltkugel“, in dem das Remake keinen DEB-Pokal führt.
        // Regeln „5CFB DEB-Pokal-Plätze im Modus nur Weltkugel“, „Plätze des Europapokals und der Play-offs/Aufstiegsrunde außerhalb
        // des laufenden Wettbewerbs“ und „K.-o.-Plätze der WM vor dem fünften WM-Termin“ entfallen: Import und Export führen die Plätze
        // als Rest unter den laufenden Wettbewerben (CompetitionResidue.cs).
        // Regeln der Gruppentabellen (CED8, CDB8, CD88, CD58, CD28, CCF8, CFFC, CCA4: Reste abgeschlossener Gruppen und Runden)
        // entfallen: Import und Export führen die Blöcke als Rest unter den laufenden Wettbewerben (CompetitionResidue.cs).
        // Regel „5C4B Pokaltore des laufenden Tages (Reste)“ entfällt: Zeile 3 führen WorldCup (K.-o.-Termine) und
        // NationalTeamResidue.cs (Freundschaftsspiel).
        // Rest
        // Die Regel „Werbeangebote: Rundung Drittel-DM“ (+0–3) entfällt: Angebote führen ihren Betrag in Drittel-DM. Die Regeln
        // „Werbeangebote hinter der Partnerliste der Art“ und „Werbeangebote mit Betrag 0“ entfallen: Import und Export führen die
        // Bytes der Plätze ohne Angebot als Rest (ManagerResidue.cs).
        // Regel „D294 Reste gelöschter Nachrichten hinter freiem Satz“ entfällt: Nachrichtenspeicher des Imports, solange die
        // Posteingänge unverändert sind (MessageResidue.cs).
        // Regel „AB7B Serien, Rekorde, Ewige Tabelle: Vorsaison und ungedeutete Teile“ entfällt: Serien, Rekorde und Kopf-an-Kopf der
        // Vereine ohne Liga stimmen mit deren Satzfolge (CupsWorld.cs), die Gegner ohne Rekord führt der Import
        // (OriginalImport.Records.cs).
        // Regel „5DC3 +0x15 Reihe verletzter, gelisteter oder nicht eingesetzter Spieler“ entfällt: Reihenbyte der Markt-Plätze und
        // des Nationalkaders aus dem importierten Stand (SquadResidue.cs).
        // Regel „Verletzungsart nach der Heilung, Anfrage-Verein ohne Kennzeichen“ (+0x16–0x17) entfällt: Import und Export führen
        // die Art (Player.InjuryKind, Heilung 0x7C12 lässt sie stehen) und den Verein des erloschenen Angebots (SquadResidue.cs).
        // Regel „Kadersatz des Managers bzw. Vertragslose (+0x0B = 0xFF) am Saisonstart“ (+0x09–0x0D) entfällt: Laufzeit der
        // Markt-Plätze am Angebot (Transfer.MarketSlot.cs).
        // Modus „nur Weltkugel“: Satz 0 trägt das Land (Regel 1). Kader von Satz 0 mit Import und Export
        // wie in den übrigen Modi; die Regel „Kader des Managervereins“ (0x00–0x33 aller Kaderplätze) entfällt und mit ihr die beiden
        // Regeln „zweiter Poolsatz gleichen Namens“ (trafen nur im Modus 1) und „Poolsätze des Managervereins“; was
        // sie am Nationalkader (Satz 5) mitgedeckt hat, schreibt der Export (OriginalExport.National.cs).
        // A671: Der Import übernimmt Kondition und Technik des Managersatzes auch im Modus 1 (Grundeinnahmen
        // 0x3E657, Beleg FILE92 → FILE93); der Export schreibt sie zurück, die Regel „Satz des Managervereins … +0x16–0x1D“ entfällt.
        // Regel „Über-/Unterzahl des Nationalteams (Satz 5)“ entfällt: Import und Export übernehmen die Zähler auch ohne Amt
        // (CupsNational.ManagerRecord.cs).
        // Regel „WM-Gruppentabellen in den Ländersätzen“ (Modus „nur Weltkugel“) entfällt: Tabellensätze der Länder samt Bilanz der
        // WM-Gruppe aus dem importierten Stand (CompetitionResidue.cs).
        // Folgesaison vor dem ersten Spieltag
        // Tabellensätze der Ligavereine stimmen vor dem ersten Spieltag (Bilanz 0, Ewige Werte, Platzfolgen übernommen); übrig bleiben
        // Reste der Vorsaison in Sätzen ohne Liga (FILE17 Satz 36: Punkte und Tore auswärts).
        // Regel „Sätze ohne Liga (36–63): Bilanzreste der Vorsaison“ (NewSeason) entfällt: Tabellensätze der Vereine ohne Liga aus dem
        // importierten Stand (CompetitionResidue.cs).
        // Regel „+0xFE–0x13A Zuschauerkurve der Vorsaison“ (LaterSeason) entfällt: StadiumStatistics behält die Verlaufswerte über den
        // Saisonwechsel wie das Original (0x55A86), Import und Export übernehmen alle 22 Plätze (HokImportZuschauerkurveTests).
        // Regel „+0x18–0xE3 Saisonverlauf der Vorsaisons“ entfällt: Import und Export übernehmen den Verlauf (HokImportEwigeTabelleTests).
        // Regeln „Vorjahressieger DEB-Pokal/Europapokal, Vorjahresmeister nur in History“ (0387, D0E6, 0388) entfallen: der Import
        // übernimmt die drei Titelbytes (CompetitionModule.PreviousTitleHolder, HokImportTitelTests).
        // Regel „+0x4D–0x4E ungedeutet (Wort hinter den Strafminuten)“ entfällt: +0x4C–0x4F sind die Ewigen Punkte (DGROUP 0x82A3,
        // em.exe Datei 0x2E3AE), Import und Export übernehmen sie (HokImportEwigeTabelleTests).
    ];

    /// <summary>
    /// Im Menü des Markierungstags gesicherte Stände (FILE22, FILE44, FILE84A = FILE44 gepatcht): (1) vergleicht sie wie alle anderen
    /// ohne den Tageswechsel des Ladens (<c>resumeTurn: false</c>, GameState.LoadQuirk.cs). Dass der Export des geladenen Stands
    /// (Tageswechsel gelaufen) wieder importierbar ist und einen Tag weiter zählt, prüft <see cref="MarkerDay_ExportAfterLoad_CountsOneDayOn"/>.
    /// </summary>
    private static readonly string[] MarkerDaySaves = ["FILE22.HOK", "FILE44.HOK", "FILE84A.HOK"];

    /// <summary>
    /// Alle Originalstände in <c>original/spielstaende/</c>, der Verlauf FILE52 TAG01–TAG08 und FILE84 TAG01–TAG06. Nicht dabei: die vom Remake erzeugten
    /// <c>EXPORT*.HOK</c> (keine Originalstände, älterer Exporter) und <c>KAPUTT.HOK</c> (absichtlich beschädigt).
    /// </summary>
    public static TheoryData<string> Saves()
    {
        var data = new TheoryData<string>();
        foreach (var file in new[]
                 {
                     "A706", "A706B", "A706BN", "A706N", "F85TAG", "FILE01", "FILE02", "FILE03", "FILE05", "FILE06", "FILE07",
                     "FILE08", "FILE09", "FILE10", "FILE11", "FILE12", "FILE13", "FILE14", "FILE15", "FILE16", "FILE16A", "FILE17",
                     "FILE18", "FILE19", "FILE20", "FILE21", "FILE22", "FILE23", "FILE24", "FILE25", "FILE26", "FILE27", "FILE28",
                     "FILE29", "FILE30", "FILE31", "FILE32", "FILE33", "FILE34", "FILE35", "FILE36", "FILE37", "FILE37A", "FILE38",
                     "FILE39", "FILE40", "FILE41", "FILE43", "FILE43A", "FILE44", "FILE44A", "FILE44B", "FILE46", "FILE47",
                     "FILE48", "FILE49", "FILE49A", "FILE50", "FILE51", "FILE52", "FILE53", "FILE54", "FILE61", "FILE63", "FILE64",
                     "FILE65", "FILE66", "FILE67", "FILE68", "FILE69", "FILE70", "FILE71", "FILE72", "FILE73", "FILE74", "FILE75",
                     "FILE76", "FILE76A", "FILE77", "FILE78", "FILE80", "FILE81", "FILE84", "FILE84A", "FILE84B", "FILE85",
                     "FILE89", "FILE90", "FILE92", "FILE92A", "FILE93",
                 })
            data.Add(file + ".HOK");
        for (var day = 1; day <= 8; day++)
            data.Add($"verlauf/file52/TAG{day:00}.HOK");
        // Verlauf über den Saisonwechsel (FILE84 → 10.–24.09.1994, zwei Manager); TAG05: DEB-Pokalrunde 0x7AD nach dem ersten Termin.
        for (var day = 1; day <= 6; day++)
            data.Add($"verlauf/file84/TAG{day:00}.HOK");
        return data;
    }

    /// <summary>
    /// Export nach dem Laden eines im Menü des Markierungstags gesicherten Stands: Er ist importierbar (ein früherer Fehler lautete
    /// „Tagesindex 217 … vor Zähler 218 außerhalb des 13. April“). Wie im Original zählt das erneute Laden einen Tag weiter
    /// (Versatz 2, 16. April); der Tag des Remakes bleibt 216.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(MarkerDayData))]
    public void MarkerDay_ExportAfterLoad_CountsOneDayOn(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        Assert.True(OriginalImport.SavedOnMarkerDay(original));
        var game = GameState.ImportOriginal(original, database, Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.True(exported.ChecksumsValid);
        var again = GameState.ImportOriginal(exported, database, Seed);
        Assert.Equal(game.CurrentDay, again.CurrentDay);
        Assert.Equal(game.LoadCounterOffset + 1, again.LoadCounterOffset);
        Assert.Equal(game.Counter(game.CurrentDay) + 1, again.Counter(again.CurrentDay));
        Assert.Equal(game.Finances.FinanceDay + 1, again.Finances.FinanceDay);
    }

    public static TheoryData<string> MarkerDayData() => new(MarkerDaySaves);

    /// <summary>(1) Original → Remake → HOK: jede Abweichung vom Klartext des Originals ist ein erlaubtes Feld.</summary>
    [GameDataTheory]
    [MemberData(nameof(Saves))]
    public void OriginalStand_ExportMatchesOriginal_ExceptAllowedFields(string file)
    {
        var hits = new Dictionary<Rule, int>();
        var (total, differing, uncovered) = Compare(file, hits);
        output.WriteLine($"{file}: {total - differing} von {total} Byte gleich, {differing} in erlaubten Feldern");
        foreach (var (rule, count) in hits.OrderByDescending(h => h.Value))
            output.WriteLine($"  Regel {rule.Block} +0x{rule.From:X}–0x{rule.To:X} ({rule.Reason}): {count}");
        foreach (var u in uncovered)
            output.WriteLine($"UNCOVERED {file} {u}");
        Assert.True(uncovered.Count == 0, $"{file}: {uncovered.Count} Abweichungen außerhalb der Liste, z. B. " +
                                          string.Join("; ", uncovered.Take(12)));
    }

    /// <summary>
    /// Der gekaufte VALLIERE steht in FILE41/43/43A/44 auf Kaderplatz 24 mit Poolindex 179, der
    /// Poolsatz 179 bleibt Marktsatz (Besitzer 4). Der Export behält beides; ohne die Marktzwilling-Regel in
    /// <c>TransferModule.WriteSquadsAndPool</c> schrieb er Besitzer 0 (Mutation `marketTwins` → rot, vorher von der Regel 0x19–0x1C
    /// verdeckt).
    /// </summary>
    [GameDataTheory]
    [InlineData("FILE41.HOK")]
    [InlineData("FILE43.HOK")]
    [InlineData("FILE43A.HOK")]
    [InlineData("FILE44.HOK")]
    public void MarketTwin_KeepsPoolSlot179AndMarketOwner(string file)
    {
        var raw = OriginalExportTests.RawDatabase();
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)));
        var game = GameState.ImportOriginal(original, ClubDatabase.Parse(raw), Seed);
        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.Equal(OriginalImport.PoolOwnerMarket, OriginalImport.PoolEntry(original, 179)[0x1A]);
        Assert.Equal(OriginalImport.PoolOwnerMarket, OriginalImport.PoolEntry(exported, 179)[0x1A]);
        Assert.Equal(179, OriginalImport.SquadSlot(original, 0, 24)[0x0F]);
        Assert.Equal(179, OriginalImport.SquadSlot(exported, 0, 24)[0x0F]);
        // Kein Spieler außerhalb der 199 Plätze: jeder Kaderplatz des Managers verweist im Export auf denselben Poolindex wie im Original.
        for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
            Assert.Equal(OriginalImport.SquadSlot(original, 0, k)[0x0F], OriginalImport.SquadSlot(exported, 0, k)[0x0F]);
    }

    /// <summary>
    /// Eine im Remake geschlossene Leihe vom Computermarkt behält im Export Besitzer 4 (Datei 0x479B9–0x479C5 überspringt das Schreiben), ein Kauf
    /// trägt den Manager ein; der Import liest daraus wieder, wem der Spieler gehört.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void MarketPurchase_ExportsPoolOwner(bool loan)
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 20 });
        var game = NewGame.Create(database, setup, seed: 5);
        var manager = game.Managers[0];
        manager.SetMoney(100_000_000);
        var market = game.Transfers.TransferMarket;
        var listing = market.Listings.First(l => l.FromPool);
        Assert.Equal(TransferResult.Accepted, market.Buy(game, manager, listing, (loan ? listing.LoanFee : listing.Price) * 2, loan));
        var index = market.Pool.Single(s => s.Player == listing.Player).Index;

        var exported = OriginalSaveGame.Read(OriginalExport.Export(game, raw));

        Assert.Equal(loan ? OriginalImport.PoolOwnerMarket : 0, OriginalImport.PoolEntry(exported, index)[0x1A]);
        var again = GameState.ImportOriginal(exported, database, Seed, resumeTurn: false);
        var player = Assert.Single(again.Clubs[again.Managers[0].ClubIndex].Players, p => p.Name == listing.Player.Name);
        Assert.Equal((loan, loan), (player.OnLoan, player.Loan?.FromMarket ?? false));
    }

    /// <summary>
    /// Gegentore bzw. Tore (+0x1B) und Spiele (+0x1C) der Poolplätze ohne Managerkader überstehen die
    /// HOK-Rundreise. [ORIGINAL] FILE84 Pool 12 DIETZSCH (frei, ES WEIßWASSER): 103 Gegentore, 42 Spiele, 2640 Minuten – bester
    /// Torhüter der 2. Liga vor DE RAAF (221 Gegentore, 38 Spiele). Vorher schrieb der Export +0x1B/+0x1C als 0: nach Export und
    /// Import standen beide mit 0 Gegentoren und 0 Spielen, DE RAAF auf Platz 1.
    /// </summary>
    [GameDataFact]
    public void File84_ExportReimport_KeepsGoalieRankingZweiteLiga()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var original = OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE84.HOK")));
        var game = GameState.ImportOriginal(original, database, Seed);
        var again = GameState.ImportOriginal(OriginalSaveGame.Read(OriginalExport.Export(game, raw)), database, Seed, resumeTurn: false);

        static List<string> Goalies(GameState g) =>
            [.. PlayerStatistics.Ranking(g, League.ZweiteLiga, SkaterRanking.Scorer).Where(e => e.IsGoalie)
                .Select(e => $"{e.Player.Name}/{e.Club.Name} {e.Player.GoalsAgainst} GA {e.Player.GoalieMinutes} min {e.Games} Sp")];
        var before = Goalies(game);
        Assert.Equal("DIETZSCH/ES WEIßWASSER 103 GA 2640 min 42 Sp", before[0]);
        Assert.Equal(before, Goalies(again));
        var skaters = PlayerStatistics.Ranking(game, League.ZweiteLiga, SkaterRanking.Scorer).Where(e => !e.IsGoalie)
            .Select(e => (e.Player.Name, e.Goals, e.Player.Assists, e.Games));
        Assert.Equal(skaters, PlayerStatistics.Ranking(again, League.ZweiteLiga, SkaterRanking.Scorer).Where(e => !e.IsGoalie)
            .Select(e => (e.Player.Name, e.Goals, e.Player.Assists, e.Games)));
    }

    /// <summary>
    /// Trefferzahl je Regel über alle Stände; eine Regel ohne Treffer ist tot (zu breit gebunden oder überholt)
    /// und macht den Test rot.
    /// </summary>
    [GameDataFact]
    public void AllowedRules_EachCoversADifference()
    {
        var hits = Allowed.ToDictionary(r => r, _ => 0);
        foreach (string file in Saves())
        {
            Compare(file, hits);
        }
        foreach (var (rule, count) in hits)
            output.WriteLine($"{count,7}  {rule.Block} +0x{rule.From:X}–0x{rule.To:X} {rule.When} {rule.Reason}");
        var dead = hits.Where(h => h.Value == 0).Select(h => $"{h.Key.Block} +0x{h.Key.From:X}–0x{h.Key.To:X} ({h.Key.Reason})").ToList();
        Assert.True(dead.Count == 0, $"Regeln ohne Treffer: {string.Join("; ", dead)}");
    }

    /// <summary>Import und Export eines Original-Stands, Vergleich mit dem Klartext.</summary>
    private static (int Total, int Differing, List<string> Uncovered) Compare(string file, Dictionary<Rule, int> hits)
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var originalFile = File.ReadAllBytes(OriginalImportTests.OriginalSave(file));
        var original = OriginalSaveGame.Read(originalFile);
        // Stand des HOK ohne den Wiedereintritt in den Managerzug (Wurf des Listenwechsels 0x54E71 kann die Liste ändern) und ohne den
        // Tageswechsel nach dem Laden eines im Menü des Markierungstags gesicherten Stands (GameState.LoadQuirk.cs).
        var game = GameState.ImportOriginal(original, database, Seed, resumeTurn: false);
        var exportedFile = OriginalExport.Export(game, raw);
        var exported = OriginalSaveGame.Read(exportedFile);
        Assert.True(exported.ChecksumsValid);
        var flags = (OriginalImport.Mode(original) == GameMode.WorldOnly ? When.WorldOnly : When.Always)
                    | (OriginalImport.Season(original) > GameState.FirstSeason && OriginalImport.NextMatchDay(original, League.Bundesliga) == 1
                        ? When.NewSeason : When.Always)
                    | (OriginalImport.Season(original) > GameState.FirstSeason ? When.LaterSeason : When.Always);
        var stand = new Stand(original, exported, flags);
        // Sätze mit einem anderen Verein als im Original (Satzfolge der deutschen Vereine ohne Liga ab der zweiten Saison, der Länder
        // ohne WM): alle Felder dieser Sätze sind erlaubt (die Satzfolge außerhalb der Ligen führt das Remake nicht).
        var moved = Enumerable.Range(0, OriginalExport.ClubSlots)
            .Where(slot => OriginalImport.ClubName(original.Block("far:9657"), slot) != OriginalImport.ClubName(exported.Block("far:9657"), slot))
            .ToHashSet();

        var uncovered = new List<string>();
        var differing = 0;
        foreach (var (block, _, data) in original.Blocks)
        {
            var other = exported.Block(block.Name);
            for (var i = 0; i < data.Length; i++)
            {
                if (data[i] == other[i])
                    continue;
                differing++;
                if (MovedSlotField(block.Name, i, moved))
                    continue;
                var covered = false;
                foreach (var rule in Allowed.Where(r => r.Covers(block.Name, i, stand)))
                {
                    covered = true;
                    hits[rule] = hits.GetValueOrDefault(rule) + 1;
                }
                if (!covered)
                    uncovered.Add($"{block.Name}+0x{i:X}: Original 0x{data[i]:X2}, Export 0x{other[i]:X2}");
            }
        }
        // Kopf: Managerzahl, Jahr, je Manager Liga-Stufe, Weltkugel-Kennzeichen, Name und Vereinsname byte-gleich (B2: Umlaute).
        Assert.Equal(original.HeaderManagerCount, exported.HeaderManagerCount);
        Assert.Equal(original.HeaderYear, exported.HeaderYear);
        for (var m = 0; m < original.HeaderManagerCount; m++)
        {
            var at = 0x10 + 0x28 * m;
            Assert.Equal(originalFile.AsSpan(at, 2).ToArray(), exportedFile.AsSpan(at, 2).ToArray());
            Assert.Equal(NameBytes(originalFile.AsSpan(at + 2, 0x13)).ToArray(), NameBytes(exportedFile.AsSpan(at + 2, 0x13)).ToArray());
            // [ORIGINAL] Vereinsname samt Rest hinter dem Nullbyte (0x13 Byte aus dem Vereinssatz, Datei 0x5B5FF–0x5B632).
            Assert.Equal(originalFile.AsSpan(at + 0x15, 0x13).ToArray(), exportedFile.AsSpan(at + 0x15, 0x13).ToArray());
        }
        return (original.Blocks.Sum(b => b.Data.Length), differing, uncovered);
    }

    private static bool MovedSlotField(string block, int offset, HashSet<int> moved) => block switch
    {
        "far:9657" => moved.Contains(offset / OriginalSaveGame.ClubRecordLength),
        "8257" => offset >= 3 && moved.Contains((offset - 3) / 0x50),
        _ => false,
    };

    /// <summary>(2) Remake → HOK → Remake → HOK ohne Abweichung: Spielstart, nach 3, 22 und 44 Spieltagen (Play-offs), zwei Manager.</summary>
    [GameDataFact]
    public void RemakeStand_SecondRoundTrip_IsIdentical()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = OriginalExportTests.NewGameForExport(database);
        foreach (var days in new[] { 0, 3, 22, 44 })
        {
            while (game.Cups.PlayedMatchDays < days && !game.RegularSeasonOver)
                TestSeason.PlayMatchDay(game);
            AssertSecondRoundTrip(game, raw, database, $"nach {days} Spieltagen");
        }
        var two = new GameSetup();
        two.AddManager(new ManagerSetup { Name = "Joerg", Head = 6, ClubIndex = 5 });
        two.AddManager(new ManagerSetup { Name = "Anna", Head = 3, ClubIndex = 20 });
        var pair = NewGame.Create(database, two, Seed);
        for (var d = 0; d < 5; d++)
            TestSeason.PlayMatchDay(pair);
        AssertSecondRoundTrip(pair, raw, database, "zwei Manager");
    }

    /// <summary>
    /// Gehalt und Versicherungsprämie sind im HOK Drittel-DM (Kaderplatz +0x28, +0x30). Werte, die nicht durch 3 teilbar sind,
    /// bleiben über Export und Import erhalten (kein Runden auf ganze DM); die Probe schützt Import und Export.
    /// </summary>
    [GameDataFact]
    public void SalaryAndPremiumThirds_NotDivisibleByThree_SurviveRoundTrip()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = OriginalExportTests.NewGameForExport(database);
        var club = game.Clubs[game.Managers[0].ClubIndex];
        var expected = new List<(string Name, int Salary, int Premium)>();
        var i = 0;
        foreach (var p in club.Players)
        {
            p.SetMonthlySalaryThirds(30_001 + 3 * i + i % 3);
            p.SetInsurancePremiumThirds(i % 2 == 0 ? 0 : 1_000 + 3 * i + 1);
            expected.Add((p.Name, p.MonthlySalaryThirds, p.InsurancePremiumThirds));
            i++;
        }
        Assert.Contains(expected, e => e.Salary % 3 != 0);
        Assert.Contains(expected, e => e.Premium % 3 != 0);
        var again = GameState.ImportOriginal(OriginalSaveGame.Read(OriginalExport.Export(game, raw)), database, Seed, resumeTurn: false);
        var actual = again.Clubs[again.Managers[0].ClubIndex].Players
            .Select(p => (p.Name, p.MonthlySalaryThirds, p.InsurancePremiumThirds)).OrderBy(e => e).ToList();
        Assert.Equal(expected.OrderBy(e => e).ToList(), actual);
    }

    /// <summary>
    /// Mehrsaisonprobe (AGENTS.md §5): vier Saisonwechsel, passiver und aktiver Manager (Verträge verlängert); an jedem Saisonstart und
    /// am Ende der Hauptrunde ist die zweite Rundreise ohne Abweichung, und das Spiel läuft weiter.
    /// </summary>
    [GameDataTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiSeason_SecondRoundTrip_IsIdentical(bool active)
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = OriginalExportTests.NewGameForExport(database);
        var manager = game.Managers[0];
        for (var season = GameState.FirstSeason; season < GameState.FirstSeason + 4; season++)
        {
            if (active)
                TestSeason.KeepSquad(game, manager, extendExpired: true);
            TestSeason.PlayRegularSeason(game);
            AssertSecondRoundTrip(game, raw, database, $"Saison {season}, Ende der Hauptrunde");
            var checkpoints = new[] { SeasonCalendar.DaysOf(DayEvents.Playoffs)[6], SeasonCalendar.ClubSeasonEnd + 6 };
            for (var guard = 0; game.Season == season && !game.Seasons.IsGameOver; guard++)
            {
                Assert.True(guard < 2000, "Saisonwechsel bleibt hängen.");
                if (game.Seasons.Phase == SeasonPhase.SeasonOver)
                {
                    game.Seasons.StartNextSeason();
                    continue;
                }
                var day = game.CurrentDay;
                game.Continue();
                if (game.Season == season && checkpoints.Any(c => day < c && c <= game.CurrentDay))
                    AssertSecondRoundTrip(game, raw, database, $"Saison {season}, Tag {game.CurrentDay}");
            }
            Assert.Equal(season + 1, game.Season);
            AssertSecondRoundTrip(game, raw, database, $"Saison {season + 1}, Saisonstart");
        }
    }

    /// <summary>
    /// Nachrichten über den Saisonwechsel: eine Meldung vom Saisonende (Schlüssel 232) steht neben einer vom Saisonbeginn
    /// (Schlüssel 1); die zweite Rundreise schreibt die Sätze in derselben Reihenfolge. Sichert die Reihenfolge ab, seit der Block
    /// D294 nicht mehr von <see cref="KnownLoss"/> ausgenommen ist.
    /// </summary>
    [GameDataFact]
    public void MessagesAcrossSeasonChange_SecondRoundTrip_IsIdentical()
    {
        var raw = OriginalExportTests.RawDatabase();
        var database = ClubDatabase.Parse(raw);
        var game = OriginalExportTests.NewGameForExport(database);
        var manager = game.Managers[0];
        TestSeason.PlayRegularSeason(game);
        for (var guard = 0; game.Seasons.Phase != SeasonPhase.SeasonOver; guard++)
        {
            Assert.True(guard < 2000, "Saisonende bleibt aus.");
            game.Continue();
        }
        game.Finances.NotifyUndated(manager, "Verletzung außerhalb des Spieles:", "Test Spieler");
        game.Seasons.StartNextSeason();
        game.Finances.NotifyUndated(manager, "Neue Saison:", "Beginn");
        Assert.True(game.Finance(manager).Inbox.Count >= 2);
        AssertSecondRoundTrip(game, raw, database, "Nachrichten über den Saisonwechsel");
    }

    /// <summary>
    /// Was der Import bekannt nicht zurückholt (Feldkarte): „eingesetzt“ (+0x0A) im Kader eines Managers mit gesperrtem Spieler
    /// (Sperre: Feldkarte U; die Automatik setzt ihn nach dem Import ein und lässt dafür den letzten Ersatzspieler weg).
    /// </summary>
    private static bool KnownLoss(GameState game, string block, int offset)
    {
        // Ab der zweiten Saison: Titel der Vorsaison (0x387, 0xD0E6, 0x388) und die Startordnung der Tabelle (Platzliste der Vorsaison,
        // LeagueTable.SuccessorOrder) kommen aus History, die der Import leer lässt (Feldkarte GameState.History N).
        if (game.Seasons.History.Count > 0 && (block is "0387" or "D0E6" or "0388" || (block == "5CCB" && game.Cups.PlayedMatchDays == 0)))
            return true;
        if (block != "5DC3" || offset % OriginalSaveGame.SquadSlotLength != 0x0A)
            return false;
        var record = offset / 0x618;
        return record < game.Managers.Count && game.Clubs[game.Managers[record].ClubIndex].Players.Any(p => p.SuspendedGames > 0);
    }

    private void AssertSecondRoundTrip(GameState game, byte[] raw, ClubDatabase database, string label)
    {
        var first = OriginalSaveGame.Read(OriginalExport.Export(game, raw));
        Assert.True(first.ChecksumsValid);
        var again = GameState.ImportOriginal(first, database, Seed, resumeTurn: false);
        var second = OriginalSaveGame.Read(OriginalExport.Export(again, raw));
        var diff = new List<string>();
        foreach (var (block, _, data) in first.Blocks)
        {
            var other = second.Block(block.Name);
            for (var i = 0; i < data.Length; i++)
                if (data[i] != other[i] && !KnownLoss(game, block.Name, i))
                    diff.Add($"{block.Name}+0x{i:X}: 0x{data[i]:X2}/0x{other[i]:X2}");
        }
        output.WriteLine($"{label}: {game.DateText}, {diff.Count} Abweichungen");
        Assert.True(diff.Count == 0, $"{label}: {string.Join("; ", diff.Take(40))}");
        Assert.Equal(game.Managers.Select(m => (m.Name, m.Head, m.ClubIndex, m.Money)),
            again.Managers.Select(m => (m.Name, m.Head, m.ClubIndex, m.Money)));
    }
}
