using System.Reflection;
using System.Reflection.Emit;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.SaveLoad;

namespace EishockeyManager.UI.Tests;

/// <summary>
/// Die Schriften des Spiels kennen nur ASCII ohne Klammern <c>[]{}</c> und die deutschen Umlaute; alles andere erscheint als „?“. Kein Text, den das
/// Spiel damit zeichnet, darf solche Zeichen enthalten.
/// </summary>
public sealed class OriginalschriftZeichenTests : IDisposable
{
    private static readonly Dictionary<ushort, OpCode> OpCodesByValue = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => (ushort)o.Value);

    /// <summary>
    /// Texte mit solchen Zeichen, die das Spiel nicht mit seinen Schriften zeichnet (Klasse oder Klasse.Methode → Grund). Texte von Ausnahmen
    /// stehen hier nicht: Der Laden-Dialog und die Startmeldung ersetzen ihre Zeichen (<see cref="LoadErrors_UseOnlyGlyphsOfTheFont"/>).
    /// </summary>
    private static readonly Dictionary<string, string> NotDrawn = new()
    {
        ["BugReportCapture"] = "Textdatei",
        ["BugReportText"] = "Textdatei und Suchmuster",
        ["BugReportWindow.Paste"] = "Zeilenumbruch der Zwischenablage",
        ["CrashReport"] = "Textdatei und Meldung des Systems",
        ["InputRecorder"] = "Textdatei",
        ["EmergencyFont"] = "Zeichenliste der eingebauten Schrift",
        ["GameFolderCheck"] = "Meldung in der eingebauten Schrift",
        ["MenuTiles..cctor"] = "Name der Kachel, steht im Bild",
        ["MainMenuScreen.InfoBarDate"] = "Ziffernabstand",
        ["ClubStatisticsScreen.SeriesValue"] = "Ziffernabstand",
        ["SetupScreen.IsAllowed"] = "Liste erlaubter Zeichen",
        ["SaveContext"] = "Laufwerkswurzel",
        ["SaveLoadScreen.EnterDirectory"] = "Pfad für das System",
        ["SaveLoadScreen.InfoPathLine"] = "Pfad, gezeichnet über SaveFiles.Glyphs",
        ["FinanceModule.InboxPrint"] = "Trennzeichen, wird zerlegt",
        ["FinanceModule.WriteMessageText"] = "Endezeichen der Nachricht im HOK",
        ["GameState.FormatMoney"] = "Zahlenformat",
        ["ManagerText.Pieces"] = "Zahlenformat",
        ["StadiumDamage.get_Lines"] = "Zahlenformat",
        ["StadiumScreen.Number"] = "Zahlenformat",
        ["BugReportWriter"] = "Name des Ordners",
        ["GameFolderSearch"] = "Meldung in der eingebauten Schrift",
        ["OriginalSaveGame..cctor"] = "Beschreibung der Blöcke für emtool",
        ["OriginalSaveGame.Read"] = "Kennung der Datei",
        ["OriginalSaveHeader.TryRead"] = "Kennung der Datei",
        ["OriginalSaveWriter.Header"] = "Kennung der Datei",
        ["OriginalSavePatcher"] = "Meldungen von emtool",
        ["SaveGame"] = "Feldnamen und Suchmuster",
        ["SaveSchema"] = "Suchmuster",
        ["ScreenDriver"] = "Testhilfe",
    };

    /// <summary>Texte mit Zeichen, die nur der Schrift Flow fehlen (Klasse.Methode → wo sie in der Schrift mini erscheinen).</summary>
    private static readonly Dictionary<string, string> DrawnInMini = new()
    {
        ["FinanceModule.RequestLoan"] = "Zeile im Posteingang (InboxScreen.Draw)",
        ["FinanceScreen.Hints"] = "Hinweis der Seite (FinanceScreen.SideText)",
        ["StadiumScreen.ConstructionDiscountLine"] = "Zeile der Ausbau-Frage (OriginalDialog)",
        ["TableScreen.Numbers"] = "Punkt vor der Tordifferenz 0",
        ["ClubStatisticsScreen.Layout"] = "Werte der Über- und Unterzahl",
        ["SeasonEndScreen.Draw"] = "Pfeile für Auf- und Abstieg",
    };

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "em-zeichen-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    /// <summary>Zeichen mit leerem Bild je Schrift, außer dem Leerzeichen (das Prozentzeichen der Schrift mini liegt auf „#“).</summary>
    private static readonly Dictionary<FontKind, string> BlankGlyphs = new()
    {
        [FontKind.Mini] = "%",
        [FontKind.Flow] = "#%&@^_`",
        [FontKind.NewBold] = "%",
    };

    private static bool IsDrawable(char c) => IsDrawable(c, FontKind.Mini) && IsDrawable(c, FontKind.Flow) && IsDrawable(c, FontKind.NewBold);

    private static bool IsDrawable(char c, FontKind kind) =>
        !BlankGlyphs[kind].Contains(c) && (c == '?' || !(char.IsSurrogate(c) || GameText.Encode(c.ToString()) is [(byte)'?']));

    /// <summary>Die Liste der leeren Zeichen stimmt mit den Schriften in em.exe überein.</summary>
    [GameDataTheory]
    [InlineData(FontKind.Mini)]
    [InlineData(FontKind.Flow)]
    [InlineData(FontKind.NewBold)]
    public void BlankGlyphs_AreThoseOfTheFont(FontKind kind)
    {
        var assets = new Assets(TestGameData.Load());
        var font = kind switch { FontKind.Mini => assets.Mini, FontKind.Flow => assets.Flow, _ => assets.Bold };
        var blank = Enumerable.Range(0x21, 0x7F - 0x21).Where(code => !font[(byte)code].Pixels.Contains(true)).Select(code => (char)code)
            .Where(c => GameText.Encode(c.ToString()) is [var b] && b == c);
        Assert.Equal(BlankGlyphs[kind], string.Concat(blank));
    }

    [Fact]
    public void TextsInCode_UseOnlyGlyphsOfTheFont()
    {
        var found = new List<string>();
        var used = new HashSet<string>();
        var count = 0;
        foreach (var type in CoreAssemblies.Types.Concat(typeof(GameText).Assembly.GetTypes()).Concat(typeof(Surface).Assembly.GetTypes()))
        {
            if (type.FullName!.StartsWith("System.Text.RegularExpressions.", StringComparison.Ordinal))
                continue; // erzeugter Code der Suchmuster
            foreach (var method in type.GetMembers((BindingFlags)62 /* alle, auch geerbte nicht */).OfType<MethodBase>())
            {
                if (method.Name is "ToString" or "PrintMembers")
                    continue; // Anzeige im Debugger
                foreach (var text in DrawnTexts(method))
                {
                    count++;
                    if (text.All(IsDrawable))
                        continue;
                    var (owner, name) = Source(type, method);
                    var key = new[] { owner, $"{owner}.{name}" }.FirstOrDefault(NotDrawn.ContainsKey);
                    if (key is null && text.All(c => IsDrawable(c, FontKind.Mini)) && DrawnInMini.ContainsKey($"{owner}.{name}"))
                        key = $"{owner}.{name}";
                    if (key is null)
                        found.Add($"{owner}.{name}: {text}");
                    else
                        used.Add(key);
                }
            }
        }
        Assert.True(count > 1500, $"nur {count} Texte gefunden");
        Assert.True(found.Count == 0, string.Join("\n", found));
        Assert.Equal(NotDrawn.Keys.Concat(DrawnInMini.Keys).Order(), used.Order()); // keine überholte Ausnahme
    }

    /// <summary>Klasse und Methode im Quelltext: Lambdas und lokale Funktionen zählen zu ihrer Methode.</summary>
    private static (string Owner, string Name) Source(Type type, MethodBase method)
    {
        var name = method.Name;
        if (name.StartsWith('<'))
            name = name[1..name.IndexOf('>')];
        while (type.DeclaringType is { } outer)
            type = outer;
        return (type.Name, name);
    }

    /// <summary>Alle Texte einer Methode, außer denen, auf die ohne Verzweigung dazwischen ein <c>throw</c> folgt (Texte von Ausnahmen).</summary>
    private static IEnumerable<string> DrawnTexts(MethodBase method)
    {
        if (method.GetMethodBody()?.GetILAsByteArray() is not { } il)
            yield break;
        var open = new List<string>();
        for (var i = 0; i < il.Length;)
        {
            var code = il[i] == 0xFE ? OpCodesByValue[(ushort)(0xFE00 | il[i + 1])] : OpCodesByValue[il[i]];
            i += code.Size;
            if (code == OpCodes.Ldstr)
                open.Add(method.Module.ResolveString(BitConverter.ToInt32(il, i)));
            else if (code == OpCodes.Throw)
                open.Clear();
            else if (code.FlowControl is FlowControl.Branch or FlowControl.Cond_Branch or FlowControl.Return)
            {
                foreach (var text in open)
                    yield return text;
                open.Clear();
            }
            i += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, i),
                _ => 4,
            };
        }
        foreach (var text in open)
            yield return text;
    }

    /// <summary>Jeder Ladefehler, dessen Text aus einer Ausnahme kommt, erscheint ohne „?“.</summary>
    [GameDataTheory]
    [InlineData("leer")]
    [InlineData("kennung")]
    [InlineData("kennung2")]
    [InlineData("laenge")]
    [InlineData("import")]
    public void LoadErrors_UseOnlyGlyphsOfTheFont(string fault)
    {
        Directory.CreateDirectory(_directory);
        var data = new byte[OriginalSaveGame.FileLength + (fault == "laenge" ? 1 : 0)];
        if (fault is not ("leer" or "kennung"))
            System.Text.Encoding.ASCII.GetBytes(OriginalSaveGame.Magic).CopyTo(data, 0);
        if (fault is "laenge" or "import")
            OriginalSaveGame.Version.CopyTo(data.AsSpan(0xB0));
        File.WriteAllBytes(Path.Combine(_directory, "KAPUTT.HOK"), fault == "leer" ? [] : data);

        var d = FlowTests.CreateDriver();
        var context = SaveContext.For(d.Host);
        context.Directory = _directory;
        context.AutoSaveOverride = false;
        if (fault == "import")
            context.Importer = (_, _, _) => new OriginalImportResult(null, false, "Vereinssatz 3 „Köln“ – [x] × {1}… ist kein Datenbankverein.");
        d.StartNewGame();
        d.OpenTile("Laden");
        d.Type("kaputt");
        d.Press(Key.Enter);

        var screen = Assert.IsType<SaveLoadScreen>(d.Host.Current);
        Assert.Equal("KAPUTT.HOK", screen.MessageLines[1]);
        Assert.All(screen.MessageLines, line => Assert.True(line.All(IsDrawable) && !line.Contains('?'), line));
    }
}
