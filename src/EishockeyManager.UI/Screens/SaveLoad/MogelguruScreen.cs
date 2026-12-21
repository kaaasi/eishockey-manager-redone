using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.SaveLoad;

/// <summary>
/// „Der kleine Mogelguru verabscheut Ihre Taten !“ – Bildschirm beim Laden eines Original-Spielstands mit falscher Prüfsumme.
/// </summary>
/// <remarks>
/// [ORIGINAL] Texte em.exe DGROUP 0x2664 („SOLLTE ES IHNEN ETWA PASSIERT SEIN, DAß SIE OHNE JEGLICHE“), 0x269A („BÖSE ABSICHT
/// MIT EINEM MONITOR MANIPULIEREN WOLLTEN ?“), 0x26AF („DER KLEINE MOGELGURU“) und die folgende Zeile „VERABSCHEUT IHRE TATEN !“;
/// Fehlercode 5, Anzeige ab Datei 0x5CEFA (<c>docs/formate/spielstand-original.md</c>). Rahmen: drei Rechtecke (0,0)–(319,53),
/// (1,1)–(318,52), (2,2)–(317,51) in Farbe 0x12, im Wechsel mit Farbe 0 alle 6 BIOS-Takte (Datei 0x5CFFE–0x5D03A, Pause 0x130EE(20);
/// <c>tools/reverse-engineering/abgleich/a599_mogelguru.py</c>). Lage, Schriften und Farben pixelgleich zu
/// <c>kaputt_1_mogelguru_ohne_rand.png</c> und <c>kaputt_2_mogelguru_roter_rand.png</c> (Referenz-Repo
/// <c>original/spielstaende/bilder/</c>, Template-Matching im Bildschirmfoto-Ablauf <c>mogelguru</c>, Mauszeiger ausgenommen).
/// [ABWEICHUNG] Das Original hängt danach endlos ohne Eingabe (A599, Klasse E); das Remake kehrt mit Klick oder Taste zum
/// Laden-Dialog zurück und behält den laufenden Stand.
/// </remarks>
public sealed class MogelguruScreen(ScreenHost host, Screen back) : Screen(host)
{
    /// <summary>Zeilen der Überschrift. [ORIGINAL] DGROUP 0x26AF ff.</summary>
    public static readonly string[] Title = ["DER KLEINE MOGELGURU", "VERABSCHEUT IHRE TATEN !"];

    /// <summary>Zeilen darunter. [ORIGINAL] DGROUP 0x2664, 0x269A; das Ö steht dort als Byte 0x7C (Glyph „ö“ der kleinen Schrift, Bild kaputt_1).</summary>
    public static readonly string[] Text =
        ["SOLLTE ES IHNEN ETWA PASSIERT SEIN, DAß SIE OHNE JEGLICHE", "BöSE ABSICHT MIT EINEM MONITOR MANIPULIEREN WOLLTEN ?"];

    /// <summary>Rahmenwechsel alle 6 BIOS-Takte (18,2065 Hz) bei 60 Bildern je Sekunde ≈ 20 Bilder. [ORIGINAL] Pause 0x130EE(20).</summary>
    public const int BlinkFrames = 20;

    private int _frame;

    public override void Update(InputState input, GameActions actions)
    {
        _frame++;
        if (input.LeftClick || input.RightClick || input.Keys.Count > 0)
            Host.Show(back);
    }

    public override void Draw(Surface s, GameView view)
    {
        s.Palette = Assets.Palette;
        s.Clear(Colors.Black);
        s.TextCentered(Assets.Bold, TitleCenterX, 10, Title[0], Colors.Red);
        s.TextCentered(Assets.Bold, TitleCenterX, 30, Title[1], Colors.Red);
        var frame = _frame / BlinkFrames % 2 == 0 ? Colors.Red : Colors.Black;
        for (var i = 0; i < 3; i++)
            s.Outline(new Rect(i, i, 320 - 2 * i, 54 - 2 * i), frame);
        s.TextCentered(Assets.Mini, 159, 86, Text[0], SmallText);
        s.TextCentered(Assets.Mini, 159, 96, Text[1], SmallText);
    }

    /// <summary>Mitte der Zeilen (Bild: Überschrift 41..276 und 31..286, kleine Zeilen 48..268 und 50..266).</summary>
    private const int TitleCenterX = 159;

    /// <summary>Farbe der kleinen Zeilen, Palettenindex 1 (146, 178, 195).</summary>
    private const byte SmallText = 1;
}
