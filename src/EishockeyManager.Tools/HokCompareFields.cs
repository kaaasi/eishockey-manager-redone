using EishockeyManager.Formats;

namespace EishockeyManager.Tools;

/// <summary>Darstellung eines Felds im Diff: Byte, 16- oder 32-Bit-Wert (Little Endian, mit Vorzeichen) oder Text.</summary>
public enum HokFieldType
{
    Bytes,
    Int16,
    Int32,
    Text,
}

/// <summary>Benanntes Feld eines Blocks bzw. Satzes: Bereich <paramref name="From"/>–<paramref name="To"/> (einschließlich).</summary>
public sealed record HokField(int From, int To, string Name, HokFieldType Type = HokFieldType.Bytes);

/// <summary>
/// Aufbau eines Blocks: Sätze ab <paramref name="RecordStart"/> mit <paramref name="RecordLength"/> Byte (0 = ein Satz, Versatz absolut),
/// Name eines Satzes und Felder im Satz. <paramref name="GroupSize"/> &gt; 0 fasst Sätze zu Gruppen zusammen (Kaderplätze je Managersatz).
/// </summary>
public sealed record HokBlockMap(string Block, string Name, int RecordStart, int RecordLength, string RecordName, IReadOnlyList<HokField> Fields,
    int GroupSize = 0, string GroupName = "")
{
    /// <summary>Bezeichnung eines Satzes, z. B. <c>Platz 7</c> oder <c>Satz 4 Platz 22</c>.</summary>
    public string RecordLabel(int record) =>
        GroupSize > 0 ? $"{GroupName} {record / GroupSize} {RecordName} {record % GroupSize}" : $"{RecordName} {record}";
}

/// <summary>Lage eines Bytes: Satz (−1 ohne Satzaufbau oder vor dem ersten Satz), Versatz im Satz, Feld (oder <c>null</c>).</summary>
public readonly record struct HokFieldPosition(int Record, int At, HokField? Field);

/// <summary>
/// Namen der Blöcke und Felder eines Original-Spielstands für <c>emtool hok diff</c>; Auszug aus der Feldkarte
/// <c>docs/formate/spielstand-original.md</c> (Abschnitte „Blöcke im verschlüsselten Strom“, „Kader, Spieler, Training, Taktik“,
/// „Saisonwechsel und Kader“, „Export Remake → HOK“). Felder ohne Eintrag gelten als ungedeutet.
/// </summary>
public static class HokFieldMap
{
    /// <summary>Name des Klartextkopfs (Datei 0x00–0xB9) im Diff.</summary>
    public const string HeaderBlock = "Kopf";

    private static HokField F(int from, int to, string name, HokFieldType type = HokFieldType.Bytes) => new(from, to, name, type);
    private static HokField F(int at, string name) => new(at, at, name);
    private static HokField W(int at, string name) => new(at, at + 1, name, HokFieldType.Int16);
    private static HokField D(int at, string name) => new(at, at + 3, name, HokFieldType.Int32);

    /// <summary>
    /// [ORIGINAL] Klartextkopf (spielstand-original.md „Klartextteil“). Spielstand-ID, Füllbyte und Startschlüssel würfelt jedes Sichern
    /// neu (em.exe 0x5BB51, 0x5BC07, 0x5BBF8); <see cref="HokDiff"/> vergleicht sie nicht, ebenso wenig Kopfeinträge hinter der
    /// Managerzahl (nicht initialisierter Stapel).
    /// </summary>
    private static readonly HokBlockMap Header = new(HeaderBlock, "Klartextkopf", 0, 0, "", [
        F(0x00, 0x09, "Kennung KRON_0.99", HokFieldType.Text),
        D(0x0A, "Jahr (0x5A18)"),
        F(0x0E, "Zahl der Manager (0x386)"),
        F(0x0F, "nächster Spieltag 1. Liga (0x7A9)"),
        .. Enumerable.Range(0, 4).SelectMany(m => new[]
        {
            F(0x10 + 0x28 * m, $"Manager {m}: Liga-Stufe (0x9746)"),
            F(0x11 + 0x28 * m, $"Manager {m}: Modus „nur Weltkugel“"),
            F(0x12 + 0x28 * m, 0x24 + 0x28 * m, $"Manager {m}: Name", HokFieldType.Text),
            F(0x25 + 0x28 * m, 0x37 + 0x28 * m, $"Manager {m}: Vereinsname", HokFieldType.Text),
        }),
        F(0xB0, 0xB3, "Kennung EH0", HokFieldType.Text),
    ]);

    /// <summary>[ORIGINAL] Managersatz 965B + 0x1AF · Satz (0–3 Manager, 4 Bank/Transfermarkt, 5 Bundestrainer); OriginalExport.Managers.cs.</summary>
    private static readonly HokField[] ManagerFields =
    [
        F(0x00, 0x12, "Name", HokFieldType.Text),
        F(0x13, "Managerkopf (Kopie 0x178)"),
        F(0x14, "Verein (Satzplatz; Bundestrainer: Land)"),
        F(0x18, 0xE3, "Saisonverlauf (Highscore)"),
        F(0xE4, "Eintrittspreis (DM)"),
        F(0xE5, "vorbelegt 16"),
        F(0xE6, "erreichte DEB-Pokalrunde"),
        F(0xE7, "Europapokalstufe (2 Gruppe, 4 Endrunde, sonst 30)"),
        F(0xE8, "vorbelegt 30"),
        F(0xE9, "1 bei „eine Saison, ein Manager“, sonst 30"),
        F(0xEA, "vorbelegt 30"),
        F(0xEB, "Liga-Stufe der Kosten (Bundestrainer: Manager)"),
        F(0xEC, "Talentsuche (Restdauer)"),
        F(0xED, "Zuschauerstatistik: Heimspiele"),
        F(0xFE, 0x113, "Zuschauerkurve"),
        F(0x114, "Zuschauerstatistik: Rekordgegner"),
        F(0x115, "Zuschauerstatistik: Gegner mit den wenigsten Zuschauern"),
        .. Enumerable.Range(0, 9).Select(i => F(0x116 + 2 * i, 0x117 + 2 * i, $"Stadion Bereich {i}: Stufe/Ziel")),
        F(0x128, 0x132, "Stadion: Restwochen je Projekt"),
        W(0x133, "Stadion: Sitzplätze"),
        W(0x135, "Stadion: Sitzplätze Ziel"),
        W(0x137, "Stadion: Stehplätze"),
        W(0x139, "Stadion: Stehplätze Ziel"),
        W(0x173, "Werbebewertung"),
        .. Enumerable.Range(0, 6).Select(k => W(0x177 + 2 * k, $"Über-/Unterzahl {k}")),
        D(0x183, "Zuschauer gesamt"),
        D(0x187, "Zuschauerrekord"),
        D(0x18B, "Zuschauerminimum"),
        D(0x18F, "Konto (Drittel-DM)"),
        D(0x197, "zuletzt berechnete Einnahmen"),
        .. Enumerable.Range(0, 5).Select(i => D(0x19B + 4 * i, i < 4 ? $"Darlehen mit Manager {i} (Drittel-DM)" : "Darlehen der Bank (Drittel-DM)")),
    ];

    /// <summary>[ORIGINAL] Vereinssatz far:9657 + 0x3D · Satz (OriginalImport, Feldkarte „Vereine, Teamwerte, Taktik, Aufstellung“).</summary>
    private static readonly HokField[] ClubFields =
    [
        F(0x00, 0x15, "Name", HokFieldType.Text),
        F(0x16, "Manager + 1 bzw. 6 = Land mit Bundestrainer"),
        F(0x17, "Tagesform"),
        F(0x18, 0x1D, "Teamwerte"),
        F(0x26, "Einsatz des letzten Spiels / AUTOM.-Grundwert"),
        F(0x27, 0x2B, "Zuschläge Einsatz (AUTOM.)"),
        F(0x2C, "Angriff des letzten Spiels (Bits 4–6)"),
        F(0x2D, "Kopie Einsatz"),
        F(0x34, "Logo"),
        F(0x35, 0x3A, "Zuschläge Angriff (AUTOM.)"),
        F(0x3B, 0x3C, "Farbcode"),
    ];

    /// <summary>[ORIGINAL] Tabellensatz DGROUP 0x825A + 0x50 · Satz (reverse-engineering.md „Ligatabelle“; je Feld Heim, Auswärts).</summary>
    private static readonly HokField[] TableFields =
    [
        F(0x00, 0x01, "Punkte (Heim/Auswärts)"),
        F(0x02, 0x03, "Punkte Sicherung"),
        F(0x04, 0x0C, "Bilanz", HokFieldType.Text),
        F(0x0D, 0x15, "Bilanz Sicherung", HokFieldType.Text),
        F(0x16, 0x17, "Tore"),
        F(0x18, 0x19, "Tore Sicherung"),
        F(0x1A, 0x1B, "Gegentore"),
        F(0x1C, 0x1D, "Gegentore Sicherung"),
        F(0x1E, 0x1F, "Spiele"),
        F(0x26, 0x27, "Siege"),
        F(0x28, 0x29, "Siege Sicherung"),
        F(0x2A, 0x2B, "Niederlagen"),
        F(0x2C, 0x2D, "Niederlagen Sicherung"),
        F(0x2E, "Platz (0x8288)"),
        F(0x31, "Platzfelder (0x828B)"),
        F(0x47, "Strafminuten (0x82A1)"),
        F(0x49, "Wert je Land"),
    ];

    /// <summary>[ORIGINAL] Poolsatz far:8253 + 33 · Satz (OriginalImport.Market.cs).</summary>
    private static readonly HokField[] PoolFields =
    [
        F(0x00, 0x11, "Name", HokFieldType.Text),
        F(0x12, "Talent"),
        F(0x14, "Alter"),
        F(0x15, 0x17, "Grundwerte"),
        F(0x18, "Rollenwert"),
        F(0x1A, "Besitzer (0–3 Manager, 4 Markt, 6 frei)"),
        F(0x1B, "Tore bzw. Gegentore"),
        F(0x1C, "Spiele"),
        F(0x1D, "Verein (Satzplatz)"),
        W(0x1F, "Vorlagen bzw. Torhüterminuten"),
    ];

    /// <summary>[ORIGINAL] Kaderplatz 5DC3 + 0x34 · Platz (spielstand-original.md „Kader, Spieler, Training, Taktik“, „Saisonwechsel und Kader“).</summary>
    private static readonly HokField[] SquadFields =
    [
        F(0x00, "5-Minuten-Strafen"),
        F(0x01, "2-Minuten-Strafen"),
        F(0x02, "eingespielte Reihe"),
        F(0x03, 0x05, "Tore je Wettbewerb"),
        F(0x06, 0x08, "Spiele je Wettbewerb"),
        F(0x09, "Kennzeichen (Bit 0x02 verletzt)"),
        F(0x0A, "eingesetzt"),
        F(0x0B, "Vertragsdauer (Jahre)"),
        F(0x0C, "Leihe (Verleiher + 0x80)"),
        F(0x0D, "Verletzung: Restdauer"),
        F(0x0E, "Tendenzwert"),
        F(0x0F, "Poolindex"),
        F(0x10, 0x12, "Stärken"),
        F(0x13, "Belastung (Spalte E)"),
        F(0x15, "Reihe (Bit 0x80 Sturm)"),
        F(0x17, "Verletzungsart"),
        F(0x19, "verdeckte Werte (Markt)"),
        F(0x1A, "Sperre (Markt)"),
        .. Enumerable.Range(0, 3).Select(k => W(0x1C + 2 * k, $"Spiele beim Verein, Wettbewerb {k}")),
        .. Enumerable.Range(0, 3).Select(k => W(0x22 + 2 * k, $"Tore beim Verein, Wettbewerb {k}")),
        D(0x28, "Gehalt (Drittel-DM)"),
        D(0x2C, "Preis (Drittel-DM)"),
        D(0x30, "Versicherung"),
    ];

    private static readonly HokBlockMap[] Maps =
    [
        Header,
        new("965B", "Managersätze", 0, OriginalSaveGame.ManagerRecordLength, "Satz", ManagerFields),
        new("far:9657", "Vereinssätze", 0, OriginalSaveGame.ClubRecordLength, "Verein", ClubFields),
        new("8257", "Tabellensätze", OriginalSaveGame.TableRecordStart, OriginalSaveGame.TableRecordLength, "Satz", TableFields),
        new("far:8253", "Spielerpool", 0, OriginalSaveGame.PoolRecordLength, "Pool", PoolFields),
        new("5DC3", "Kaderplätze", 0, OriginalSaveGame.SquadSlotLength, "Platz", SquadFields, OriginalSaveGame.SquadSlotsPerManager, "Satz"),
        new("D294", "Nachrichten", 0, 0x71, "Satz", []),
        new("C313", "Werbeangebote", 0, 10, "Angebot", [D(0, "Betrag (Drittel-DM)")]),
        new("C15B", "Werbeflächen", 0, 10, "Fläche", [D(0, "Betrag (Drittel-DM)")]),
        new("A0CB", "Ergebnisse (3 Ligen × 0x210)", 0, 2, "Paarung", [F(0, "Heimtore"), F(1, "Gasttore")]),
    ];

    /// <summary>
    /// Blocknamen aus der Feldkarte, wo <see cref="OriginalSaveGame.Layout"/> keine Deutung führt (spielstand-original.md, Tabelle
    /// „Blöcke im verschlüsselten Strom“).
    /// </summary>
    private static readonly Dictionary<string, string> BlockNames = new()
    {
        ["020D"] = "Talentpreis je Manager (Drittel-DM)",
        ["D214"] = "Aktienbesitz",
        ["D0F4"] = "Kursverlauf",
        ["01FD"] = "Basiswert je Aktie",
        ["A891"] = "Restdauer der Kurstendenz",
        ["A895"] = "Kurstendenz",
        ["0178"] = "Managerkopf je Manager",
        ["A701"] = "Reihenwechsel-Modus je Manager",
        ["CCB2"] = "Play-offs: Tore je Spiel",
        ["CCA4"] = "Play-offs: Siege je Platz",
        ["CC73"] = "Minuten-Vorgabe umgerechnet",
        ["CC43"] = "Minuten-Vorgabe",
        ["CD28"] = "Gruppentabellen: Tore",
        ["CCF8"] = "Gruppentabellen: Gegentore",
        ["D074"] = "DEB-Pokal: Spiel der Runde",
        ["D014"] = "DEB-Pokal: Tore je Spiel",
        ["D075"] = "DEB-Pokal: Siege je Platz",
        ["CFFC"] = "Gruppenteilnehmer",
        ["CFF8"] = "Anfang der Play-off-Runde (+2)",
        ["CED8"] = "Gruppenpaarungen",
        ["CDB8"] = "Gruppentore",
        ["CD88"] = "Gruppentabellen: Platzliste",
        ["CD58"] = "Gruppentabellen: Punkte",
        ["D0BA"] = "Ernennung zum Bundestrainer steht an",
        ["D0DB"] = "Freundschaftsspiele: Heim",
        ["D0D3"] = "Freundschaftsspiele: Gast",
        ["D0CB"] = "Freundschaftsspiele: Heimtore",
        ["D0C3"] = "Freundschaftsspiele: Gasttore",
        ["A075"] = "Jugend je Manager (0x15)",
        ["0375"] = "„automatisch aufstellen“ je Manager",
        ["8257"] = "Tabellensätze",
        ["5CFB"] = "Pokalplätze",
        ["5C4B"] = "Pokaltore des laufenden Tages",
        ["AB7B"] = "Kopf-an-Kopf, Serien, Rekorde",
        ["C313"] = "Werbeangebote",
        ["D294"] = "Nachrichten",
        ["5A50"] = "Kennzeichen „neue Nachricht“ je Manager",
    };

    /// <summary>Aufbau des Blocks oder <c>null</c> (ein Satz ohne benannte Felder).</summary>
    public static HokBlockMap? Map(string block) => Maps.FirstOrDefault(m => m.Block == block);

    /// <summary>Lesbarer Name des Blocks: Feldkarte bzw. Deutung im Layout, sonst leer.</summary>
    public static string BlockName(string block)
    {
        if (Map(block) is { } map)
            return map.Name;
        if (BlockNames.TryGetValue(block, out var name))
            return name;
        return OriginalSaveGame.Layout.FirstOrDefault(b => b.Name == block)?.Meaning ?? "";
    }

    /// <summary>Satz, Versatz im Satz und Feld eines Bytes.</summary>
    public static HokFieldPosition Locate(string block, int offset)
    {
        var map = Map(block);
        if (map is null)
            return new(-1, offset, null);
        if (map.RecordLength == 0 || offset < map.RecordStart)
            return new(-1, offset, map.RecordLength == 0 ? FieldAt(map, offset) : null);
        var record = (offset - map.RecordStart) / map.RecordLength;
        var at = (offset - map.RecordStart) % map.RecordLength;
        return new(record, at, FieldAt(map, at));
    }

    private static HokField? FieldAt(HokBlockMap map, int at) => map.Fields.FirstOrDefault(f => f.From <= at && at <= f.To);
}
