using System.Reflection;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Datumszeile der Nachrichten im HOK-Stand. [ORIGINAL] 0x4B2F6 stellt jedem Text das um random(0, 3) zurückgesetzte Datum und „^“
/// voran (Datei 0x4B393–0x4B427) und schreibt ihn ab Satz +3 (Datei 0x4B5A5–0x4B5BF); das Remake führt es als
/// <see cref="Message.DateBack"/> und zeigt es über den Zeilen.
/// </summary>
public sealed class HokNachrichtenDatumTests
{
    private const int Seed = 4711;
    private const int RecordLength = OriginalImport.MessageRecordLength;

    private static GameState Import(OriginalSaveGame save) =>
        GameState.ImportOriginal(save, ClubDatabase.Parse(OriginalExportTests.RawDatabase()), Seed, resumeTurn: false);

    private static OriginalSaveGame Export(GameState game) => OriginalSaveGame.Read(OriginalExport.Export(game, OriginalExportTests.RawDatabase()));

    /// <summary>Text eines Satzes bis zum Nullbyte.</summary>
    private static byte[] Text(byte[] block, int k)
    {
        var text = block.AsSpan(k * RecordLength + 3, RecordLength - 3);
        var end = text.IndexOf((byte)0);
        return (end < 0 ? text : text[..end]).ToArray();
    }

    /// <summary>Vom Original geschriebene Stände mit Nachrichten (ohne Exporte des Remakes) samt der Zahl ihrer belegten Sätze.</summary>
    private static List<(string File, OriginalSaveGame Save, List<int> Slots)> OriginalSavesWithMessages()
    {
        var folder = Path.GetDirectoryName(OriginalImportTests.OriginalSave("FILE20.HOK"))!;
        return Directory.EnumerateFiles(folder, "*.HOK", SearchOption.AllDirectories)
            .Where(f => !Path.GetFileName(f).StartsWith("EXPORT", StringComparison.Ordinal)
                && !Path.GetRelativePath(folder, f).Contains("remake-", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(f => (File: Path.GetRelativePath(folder, f), Save: OriginalSaveGame.Read(File.ReadAllBytes(f))))
            .Select(x => (x.File, x.Save, Enumerable.Range(0, FinanceModule.MessageCapacity)
                .Where(k => x.Save.Block("D294")[k * RecordLength] != 0).ToList()))
            .Where(x => x.Item3.Count > 0)
            .ToList();
    }

    /// <summary>
    /// Jede Nachricht jedes Original-Stands: Das Datum steht nicht mehr in den Zeilen, und das angezeigte Datum (Nachrichtenleiste) ist
    /// die Datumszeile des Satzes – auch bei Meldungen der Vorsaison (TAG01: „13. April 1994“ im September 1994) und bei
    /// abgeschnittenem Schlüssel 255 (FILE85: „23. Juni 1994“).
    /// </summary>
    [GameDataFact]
    public void Import_SplitsDateLine_AllOriginalSaves()
    {
        var saves = OriginalSavesWithMessages();
        Assert.True(saves.Sum(x => x.Slots.Count) >= 80, "zu wenige Stände mit Nachrichten gefunden");
        var errors = new List<string>();
        foreach (var (file, save, slots) in saves)
        {
            var game = Import(save);
            var shown = game.Managers.SelectMany(m => game.Finances.Inbox(m))
                .Select(m => string.Join("^", m.Lines.Prepend(SeasonCalendar.FormatShort(m.DateDay, m.Season)))).Order().ToList();
            var stored = slots.Select(k => GameText.Decode(Text(save.Block("D294"), k)).TrimEnd('^')).Order().ToList();
            if (!stored.SequenceEqual(shown))
                errors.Add($"{file}: {string.Join(" | ", stored)} ≠ {string.Join(" | ", shown)}");
        }
        Assert.True(errors.Count == 0, string.Join("\n", errors));
    }

    /// <summary>
    /// Rundreise über die Posteingänge des Remakes (ohne den mitgeführten Block des Imports): Kopf und Text jeder Nachricht sind
    /// bytegleich dem Original, samt Datumszeile und „^“ am Ende.
    /// </summary>
    [GameDataFact]
    public void Export_WithoutImportedBlock_WritesSameRecords_AllOriginalSaves()
    {
        var residue = typeof(FinanceModule).GetField("_messageResidue", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var errors = new List<string>();
        foreach (var (file, save, slots) in OriginalSavesWithMessages())
        {
            var game = Import(save);
            residue.SetValue(game.Finances, null);
            var block = Export(game).Block("D294");
            var written = Enumerable.Range(0, FinanceModule.MessageCapacity).Where(k => block[k * RecordLength] != 0)
                .Select(k => Record(block, k)).Order().ToList();
            var stored = slots.Select(k => Record(save.Block("D294"), k)).Order().ToList();
            if (!stored.SequenceEqual(written))
                errors.Add($"{file}:\n  {string.Join("\n  ", stored)}\n ≠\n  {string.Join("\n  ", written)}");
        }
        Assert.True(errors.Count == 0, string.Join("\n", errors));

        static string Record(byte[] b, int k) =>
            $"{b[k * RecordLength]:X2} {b[k * RecordLength + 1]:X2} {b[k * RecordLength + 2]:X2} {Convert.ToHexString(Text(b, k))}";
    }

    /// <summary>Neues Spiel ohne Import: Der Export stellt das Datum voran, der erneute Import liest Datum und Zeilen zurück.</summary>
    [GameDataFact]
    public void NewGame_ExportImport_KeepsDateAndLines()
    {
        var game = Import(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("FILE05.HOK"))));
        typeof(FinanceModule).GetField("_messageResidue", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game.Finances, null);
        var me = game.Managers[0];
        Assert.Empty(game.Finances.Inbox(me));
        for (var i = 0; i < 12; i++)
            Assert.NotNull(game.Finances.Notify(me, $"Meldung {i}", "Größe: überprüft."));
        Assert.True(game.Finances.Inbox(me).Select(m => m.DateBack).Distinct().Count() > 1, "alle Datumswürfe gleich – Saat wechseln");

        var exported = Export(game);
        var first = game.Finances.Inbox(me)[^1];
        Assert.Equal($"{SeasonCalendar.FormatShort(first.DateDay, first.Season)}^Meldung 0^Größe: überprüft.^",
            GameText.Decode(Text(exported.Block("D294"), 0)));
        var again = Import(exported);
        Assert.Equal(game.Finances.Inbox(me).Select(Print).Order(), again.Finances.Inbox(again.Managers[0]).Select(Print).Order());

        static string Print(Message m) => $"{m.Season}/{m.Day}/{m.DateBack}: {string.Join("^", m.Lines)}";
    }

    /// <summary>
    /// [ORIGINAL] Die Nachrichtenleiste zeigt die Sätze eines Managers in Satzfolge ab dem ersten (0x4B69A → 0x4B9CD), auch ungeordnet:
    /// Folge aller Posteingänge aller Original-Stände (Datum und Text) = Satzfolge. Der Posteingang führt die zuerst gezeigte zuletzt.
    /// </summary>
    [GameDataFact]
    public void Import_ShowsMessagesInRecordOrder_AllOriginalSaves()
    {
        var errors = new List<string>();
        var several = 0;
        foreach (var (file, save, slots) in OriginalSavesWithMessages())
        {
            var game = Import(save);
            var block = save.Block("D294");
            for (var m = 0; m < game.Managers.Count; m++)
            {
                var stored = slots.Where(k => (block[k * RecordLength] & 7) == m).Select(k => GameText.Decode(Text(block, k)).TrimEnd('^')).ToList();
                var shown = Shown(game, m);
                several += stored.Count > 1 ? 1 : 0;
                if (!stored.SequenceEqual(shown))
                    errors.Add($"{file} Manager {m}:\n  {string.Join("\n  ", stored)}\n ≠\n  {string.Join("\n  ", shown)}");
            }
        }
        Assert.True(several >= 23, $"nur {several} Posteingänge mit mindestens zwei Nachrichten");
        Assert.True(errors.Count == 0, string.Join("\n", errors));
    }

    /// <summary>
    /// Gezeigte Folge an vier Ständen: gleiche Schlüssel (TAG02, TAG04: HANEMANN, DOBRYZINSKI, CHAIDAROV) und Stände aus der WM-Schleife,
    /// die das Original noch nicht geordnet hat (FILE44: Schlüssel 203, 210, 217; FILE20: 217, 221).
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file84/TAG02.HOK", "Stadion-Ausbau", "Stadion-Ausbau", "HANEMANN", "DOBRYZINSKI", "CHAIDAROV")]
    [InlineData("verlauf/file84/TAG04.HOK", "HANEMANN", "DOBRYZINSKI", "CHAIDAROV")]
    [InlineData("FILE44.HOK", "HOHENADL", "Stadion-Ausbau", "Stadion-Ausbau")]
    [InlineData("FILE20.HOK", "ABSTREITER", "PURVES")]
    public void Import_ShownOrder(string file, params string[] expected)
    {
        var shown = Shown(Import(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file)))), 0);
        Assert.True(expected.Length == shown.Count && expected.Zip(shown).All(x => x.Second.Contains(x.First)), string.Join("\n", shown));
    }

    /// <summary>
    /// [ORIGINAL] Nach dem Tag stehen die neuen Meldungen schon im ersten Menü an der Stelle des Originals (0x4B127 unmittelbar vor dem
    /// Menü, Datei 0x54EA9): TAG01 → TAG02 hinter den Meldungen vom April, deren Schlüssel höher ist.
    /// </summary>
    [GameDataTheory]
    [InlineData("TAG01.HOK", "TAG02.HOK")]
    [InlineData("TAG02.HOK", "TAG03.HOK")]
    [InlineData("TAG03.HOK", "TAG04.HOK")]
    [InlineData("TAG04.HOK", "TAG05.HOK")]
    public void PlayedDay_ShowsOrderOfOriginal(string from, string to)
    {
        var game = Random.VerlaufFile84NachrichtenTests.PlayDay(from);
        var original = Import(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave("verlauf/file84/" + to))));
        Assert.True(Shown(original, 0).Count >= 3);
        Assert.Equal(Shown(original, 0), Shown(game, 0));
    }

    /// <summary>
    /// Export in einen Stand mit eigener Satzfolge: Import, Export und erneuter Import zeigen dieselbe Folge, auch ohne den Block des
    /// Imports und nach einer neuen Meldung.
    /// </summary>
    [GameDataTheory]
    [InlineData("verlauf/file84/TAG02.HOK")]
    [InlineData("FILE44.HOK")]
    [InlineData("FILE20.HOK")]
    public void Export_KeepsShownOrder(string file)
    {
        foreach (var withBlock in new[] { true, false })
        {
            var game = Import(OriginalSaveGame.Read(File.ReadAllBytes(OriginalImportTests.OriginalSave(file))));
            if (!withBlock)
                typeof(FinanceModule).GetField("_messageResidue", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game.Finances, null);
            Assert.NotNull(game.Finances.Notify(game.Managers[0], "Neue Meldung"));
            Assert.Contains("Neue Meldung", Shown(game, 0)[^1]);
            Assert.Equal(Shown(game, 0), Shown(Import(Export(game)), 0));
        }
    }

    /// <summary>Datum und Zeilen der Nachrichten eines Managers in der gezeigten Folge.</summary>
    private static List<string> Shown(GameState game, int manager) => game.Finances.Inbox(game.Managers[manager]).Reverse()
        .Select(m => string.Join("^", m.Lines.Prepend(SeasonCalendar.FormatShort(m.DateDay, m.Season)))).ToList();
}
