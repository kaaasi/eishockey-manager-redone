using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.Tools;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// <c>emtool hok diff</c> (<see cref="HokDiff"/>): feldweiser Vergleich zweier Original-Spielstände mit Namen aus der Feldkarte
/// (<see cref="HokFieldMap"/>), Toleranzdatei, Rückgabe 0/1 (2 bei falschem Aufruf).
/// </summary>
public sealed class HokDiffTests
{
    private static OriginalSaveWriter Writer(byte key = 0x80, int id = -20251)
    {
        var w = new OriginalSaveWriter { HeaderYear = 1993, HeaderMatchDay = 1, SaveId = id, Filler = 0x11, Key = key };
        w.Managers.Add(new OriginalSaveManagerHeader(1, false, "Joerg", "KÖLNER EC"));
        w.Managers.Add(new OriginalSaveManagerHeader(1, false, "Anna", "EV LANDSHUT"));
        w.Block("0386")[0] = 2;
        return w;
    }

    private static IReadOnlyList<HokDiffEntry> Diff(OriginalSaveWriter a, OriginalSaveWriter b, params string[] tolerances)
    {
        var fileA = a.ToArray();
        var fileB = b.ToArray();
        return HokDiff.Compare(fileA, OriginalSaveGame.Read(fileA), fileB, OriginalSaveGame.Read(fileB), HokDiff.ParseTolerances(tolerances));
    }

    private static void SetAccount(OriginalSaveWriter w, int record, int thirds) =>
        BitConverter.GetBytes(thirds).CopyTo(w.Block("965B"), record * OriginalSaveGame.ManagerRecordLength + OriginalSaveGame.ManagerAccountField);

    /// <summary>Gleicher Inhalt, anderer Startschlüssel, andere Spielstand-ID und anderes Füllbyte: keine Abweichung (gewürfelt beim Sichern).</summary>
    [Fact]
    public void SameContent_DifferentKeyAndId_NoDifference()
    {
        var b = Writer(key: 0xE5, id: -26229);
        b.Filler = 0x99;
        Assert.Empty(Diff(Writer(), b));
    }

    /// <summary>Konto (4 Byte, Drittel-DM) im Managersatz 1: ein Feld mit Satz, Versatz im Satz, Namen und Zahlwert.</summary>
    [Fact]
    public void Account_NamedFieldWithRecordAndValue()
    {
        var a = Writer();
        var b = Writer();
        SetAccount(a, 1, 3000);
        SetAccount(b, 1, 3003);
        var entry = Assert.Single(Diff(a, b));
        Assert.Equal("965B Managersätze, Satz 1 +0x18F–0x192 Konto (Drittel-DM): 3000 → 3003", entry.ToString());
        Assert.False(entry.Tolerated);
    }

    /// <summary>Kaderplätze zählen je Managersatz (30 Plätze); ein Byte ohne Feld heißt „ungedeutet“, Läufe höchstens 16 Byte.</summary>
    [Fact]
    public void SquadSlot_LabelPerManagerRecord_UnnamedRunsSplit()
    {
        var a = Writer();
        var b = Writer();
        b.Block("5DC3")[(4 * OriginalSaveGame.SquadSlotsPerManager + 2) * OriginalSaveGame.SquadSlotLength + 0x0F] = 0x83;
        for (var i = 0; i < 20; i++)
            b.Block("AB7B")[0x10 + i] = 1;
        var entries = Diff(a, b);
        Assert.Equal("5DC3 Kaderplätze, Satz 4 Platz 2 +0xF Poolindex: 00 → 83", entries.Single(e => e.Block == "5DC3").ToString());
        var runs = entries.Where(e => e.Block == "AB7B").ToList();
        Assert.Equal([16, 4], runs.Select(r => r.A.Length));
        Assert.All(runs, r => Assert.Null(r.Field));
        Assert.StartsWith("AB7B Kopf-an-Kopf, Serien, Rekorde +0x10–0x1F ungedeutet: 00 00", runs[0].ToString());
    }

    /// <summary>
    /// Ein Zahlfeld erscheint als Ganzes, auch wenn nur ein Byte abweicht; ein Textfeld als Text mit Hinweis auf Reste hinter dem Nullbyte.
    /// </summary>
    [Fact]
    public void PartialNumberAndTextField_ShownWhole()
    {
        var a = Writer();
        var b = Writer();
        SetAccount(a, 0, 0x01020304);
        SetAccount(b, 0, 0x01020305);
        var pool = 5 * OriginalSaveGame.PoolRecordLength;
        "MEIER\0"u8.CopyTo(a.Block("far:8253").AsSpan(pool));
        "MEIER\0X"u8.CopyTo(b.Block("far:8253").AsSpan(pool));
        var entries = Diff(a, b);
        Assert.Equal("965B Managersätze, Satz 0 +0x18F–0x192 Konto (Drittel-DM): 16909060 → 16909061",
            entries.Single(e => e.Block == "965B").ToString());
        Assert.Equal("far:8253 Spielerpool, Pool 5 +0x0–0x11 Name: „MEIER“ → „MEIER + Rest hinter dem Nullbyte“",
            entries.Single(e => e.Block == "far:8253").ToString());
    }

    /// <summary>Klartextkopf: Name des Managers verglichen, Einträge hinter der Managerzahl (Stapelreste) nicht.</summary>
    [Fact]
    public void Header_ComparesUsedManagerEntriesOnly()
    {
        var b = Writer();
        b.Managers[1] = new OriginalSaveManagerHeader(1, false, "Anne", "EV LANDSHUT");
        var entry = Assert.Single(Diff(Writer(), b));
        Assert.Equal("Kopf Klartextkopf +0x3A–0x4C Manager 1: Name: „Anna“ → „Anne“", entry.ToString());

        var fileA = Writer().ToArray();
        var fileB = Writer().ToArray();
        fileB[0x10 + 0x28 * 3 + 5] = 0x5C; // Stapelrest hinter Managerzahl 2
        Assert.Empty(HokDiff.Compare(fileA, OriginalSaveGame.Read(fileA), fileB, OriginalSaveGame.Read(fileB)));
    }

    /// <summary>Toleranzregel mit Satzbereich: deckt nur die genannten Sätze; ohne Bereich den ganzen Block.</summary>
    [Fact]
    public void Tolerance_RecordAndRange()
    {
        var a = Writer();
        var b = Writer();
        SetAccount(b, 0, 7);
        SetAccount(b, 1, 7);
        b.Block("CAE3")[2] = 1;
        var entries = Diff(a, b, "965B +0x18F-0x192 satz=1  # Rundung", "CAE3 # ungedeutet");
        Assert.Equal([(0, false), (1, true)], entries.Where(e => e.Block == "965B").Select(e => (e.Record, e.Tolerated)));
        Assert.True(entries.Single(e => e.Block == "CAE3").Tolerated);

        var output = new StringWriter();
        HokDiff.Print(entries, all: false, output);
        Assert.Equal(["965B Managersätze, Satz 0 +0x18F–0x192 Konto (Drittel-DM): 0 → 7", "1 Felder (4 Byte) abweichend, 2 toleriert."],
            output.ToString().TrimEnd().Split(Environment.NewLine));
    }

    /// <summary>Fehlerhafte Toleranzzeilen nennen die Zeilennummer.</summary>
    [Theory]
    [InlineData("XXXX", "Zeile 2: Block „XXXX“ unbekannt")]
    [InlineData("965B +0x20-0x10", "Zeile 2: Bereich „+0x20-0x10“ ungültig")]
    [InlineData("CAE3 satz=1", "Zeile 2: Block „CAE3“ hat keine Sätze")]
    [InlineData("965B foo", "Zeile 2: „foo“ unverständlich")]
    public void Tolerance_BadLine_FormatExceptionWithLine(string line, string message)
    {
        var ex = Assert.Throws<FormatException>(() => HokDiff.ParseTolerances(["# Kopfzeile", line]));
        Assert.Contains(message, ex.Message);
    }

    /// <summary>Rückgabe des Befehls: 0 gleich, 1 abweichend, 0 bei voll tolerierter Abweichung, 2 bei falschem Aufruf.</summary>
    [Fact]
    public void Run_ReturnCodes()
    {
        var dir = Directory.CreateTempSubdirectory("hokdiff");
        try
        {
            var a = Path.Combine(dir.FullName, "A.HOK");
            var b = Path.Combine(dir.FullName, "B.HOK");
            var tolerance = Path.Combine(dir.FullName, "toleranz.txt");
            File.WriteAllBytes(a, Writer().ToArray());
            var changed = Writer();
            SetAccount(changed, 0, 1);
            File.WriteAllBytes(b, changed.ToArray());
            File.WriteAllLines(tolerance, ["965B +0x18F-0x192"]);
            var console = Console.Out;
            Console.SetOut(TextWriter.Null);
            try
            {
                Assert.Equal(0, HokDiff.Run([a, a]));
                Assert.Equal(1, HokDiff.Run([a, b]));
                Assert.Equal(0, HokDiff.Run([a, b, "--toleranz", tolerance]));
                var error = Console.Error;
                Console.SetError(TextWriter.Null);
                try
                {
                    Assert.Equal(2, HokDiff.Run([a]));
                    Assert.Equal(2, HokDiff.Run([a, b, "--unbekannt"]));
                    Assert.Equal(2, HokDiff.Run([a, Path.Combine(dir.FullName, "fehlt.HOK")]));
                }
                finally
                {
                    Console.SetError(error);
                }
            }
            finally
            {
                Console.SetOut(console);
            }
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    /// <summary>Feldkarte: Felder je Satz überschneiden sich nicht, liegen im Satz, Blöcke gibt es im Layout.</summary>
    [Fact]
    public void FieldMap_FieldsInsideRecordsWithoutOverlap()
    {
        foreach (var block in OriginalSaveGame.Layout.Where(b => !b.IsChecksum).Select(b => b.Name).Append(HokFieldMap.HeaderBlock))
        {
            if (HokFieldMap.Map(block) is not { } map)
                continue;
            var length = map.RecordLength > 0 ? map.RecordLength
                : block == HokFieldMap.HeaderBlock ? OriginalSaveGame.PlainLength : OriginalSaveGame.Layout.First(b => b.Name == block).Length;
            var fields = map.Fields.OrderBy(f => f.From).ToList();
            for (var i = 0; i < fields.Count; i++)
            {
                Assert.True(fields[i].From <= fields[i].To && fields[i].To < length, $"{block} {fields[i]}");
                if (i > 0)
                    Assert.True(fields[i - 1].To < fields[i].From, $"{block}: {fields[i - 1].Name} überschneidet {fields[i].Name}");
                var width = fields[i].To - fields[i].From + 1;
                Assert.True(fields[i].Type switch { HokFieldType.Int16 => width == 2, HokFieldType.Int32 => width == 4, _ => true }, $"{block} {fields[i]}");
            }
        }
    }

    /// <summary>
    /// [ORIGINAL] FILE05 → FILE06 (spielstand-original.md „Gezielte Änderungen“): BRANDL aus Reihe 3 genommen, DOBRYZINSKI hinein.
    /// Der Diff nennt genau diese Kaderplätze, die Minuten-Vorgabe, „automatisch aufstellen“ und die Automatik-Anzeige des Vereins.
    /// </summary>
    [GameDataFact]
    public void File05ToFile06_LineupChange()
    {
        var a = File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE05.HOK"));
        var b = File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE06.HOK"));
        var entries = HokDiff.Compare(a, OriginalSaveGame.Read(a), b, OriginalSaveGame.Read(b));
        Assert.Equal(
        [
            "CC73 Minuten-Vorgabe umgerechnet +0x0–0x2 ungedeutet: 00 00 00 → 02 03 03",
            "CC73 Minuten-Vorgabe umgerechnet +0x4–0x6 ungedeutet: 00 00 00 → 02 03 03",
            "0375 „automatisch aufstellen“ je Manager +0x0 ungedeutet: 01 → 00",
            "far:9657 Vereinssätze, Verein 2 +0x26 Einsatz des letzten Spiels / AUTOM.-Grundwert: 30 → 37",
            "5DC3 Kaderplätze, Satz 0 Platz 12 +0xA eingesetzt: 01 → 00",
            "5DC3 Kaderplätze, Satz 0 Platz 12 +0x15 Reihe (Bit 0x80 Sturm): 83 → 00",
            "5DC3 Kaderplätze, Satz 0 Platz 19 +0xA eingesetzt: 00 → 01",
            "5DC3 Kaderplätze, Satz 0 Platz 19 +0x15 Reihe (Bit 0x80 Sturm): 00 → 83",
        ], entries.Select(e => e.ToString()));
    }
}
