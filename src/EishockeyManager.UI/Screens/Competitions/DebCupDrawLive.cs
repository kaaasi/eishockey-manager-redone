using EishockeyManager.Core;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.Screens.Competitions;

/// <summary>
/// DEB-Pokal-Auslosung im Spielablauf: wann sie erscheint und was danach kommt.
/// </summary>
/// <remarks>
/// Belege aus em.exe (Overlay „DEB-Pokal-Auslosung“, Dateioffsets):
/// <list type="bullet">
/// <item>[ORIGINAL] Die Anzeige 0x33B83 läuft innerhalb der Auslosung: erste Runde 0x341AB beim Spielstart (Aufruf 0x43A8C,
///   Video „Die Oberfläche von EM“ 3:40 direkt nach „Los jetzt!“) und beim Saisonwechsel (0x56609, zwischen
///   WM-Gruppen 0x5644E und Bestenliste 0x56647); Runden 2–5 in 0x3489D, aufgerufen nach dem dritten Termin der
///   vorigen Runde (0x34F64).</item>
/// <item>[ORIGINAL] Keine Anzeige ohne DEB-Pokal: Spielmodus „nur Weltkugel“ (DGROUP 0xD0B9 = 1) oder DEB-Pokal aus
///   (DGROUP 0x227 = 0), Datei 0x33BAB (<see cref="CompetitionModule.DebCupDrawShown"/>).</item>
/// <item>[ORIGINAL] Weniger als vier Plätze (Endspiel): kein Fenster und keine Frage, die Auslosung gilt als „live“
///   (0x33BC3 → 0x33E54); am Ende folgt die Übersicht „DEB-Pokalspiele“ (0x340C7 → 0x32E23).</item>
/// <item>[ORIGINAL] Im Durchlauf ohne Halt (DGROUP 0x1DB ≠ 0, 0x33D60) entfällt die Frage – das Remake hat diesen
///   Durchlauf nicht.</item>
/// </list>
/// </remarks>
public static class DebCupDrawFlow
{
    /// <summary>[ORIGINAL] Mindestzahl der Plätze für Fenster und Frage (Datei 0x33BC3: <c>cmp n, 4; jnc</c>).</summary>
    public const int MinSlotsForWindow = DebCup.MinSlotsForQuestion;

    /// <summary>
    /// Bildschirm nach dem Ziehen der ersten Runde (Spielstart, Saisonwechsel) oder <paramref name="next"/>, wenn es keinen
    /// DEB-Pokal gibt oder die Auslosung nicht angezeigt wird. Ändert nichts am Spielstand.
    /// </summary>
    public static Screen AtSeasonStart(ScreenHost host, Screen next) =>
        host.View.GameOrNull?.Cups.DebCup is { CurrentRound: 0 } cup ? Create(host, 0, cup.Draw.ToList(), next) : next;

    /// <summary>Bildschirm für eine ausgeloste Runde (<see cref="CupDrawStep"/>); danach geht es zu <paramref name="next"/>.</summary>
    public static Screen Create(ScreenHost host, int round, IReadOnlyList<int> slots, Screen next)
    {
        if (host.View.GameOrNull is not { Cups.DebCupDrawShown: true } || slots.Count == 0)
            return next;
        if (slots.Count < MinSlotsForWindow)
            return new DebCupGamesScreen(host, next);
        return new DebCupDrawLiveScreen(host, round, slots, next);
    }
}

/// <summary>
/// „DEB-Pokal Auslosung“ mit der Frage an alle Manager, ob sie die Auslosung live verfolgen wollen.
/// „Aber klar“: Plätze werden einzeln aufgedeckt, danach „TASTE DRÜCKEN“ und die Übersicht „DEB-Pokalspiele“.
/// „Kein Gedanke“: zurück, ohne Anzeige und ohne Übersicht. Die Paarungen stehen vorher fest
/// (<see cref="CupDrawStep.Slots"/> bzw. <see cref="DebCup.Draw"/>). Öffnen ändert nichts am Spielstand; die Antwort
/// „Aber klar“ löst das Ereignis <see cref="CompetitionModule.OnDebCupDrawLive"/> aus, das die Aufdeckreihenfolge zieht.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>[ORIGINAL] Ablauf 0x33B83: Fenster mit leeren Streifen (kb\25) für alle Plätze, dann Frage 0x120:0x7A mit den
///   Texten DGROUP 0x12F1 „Sind Ihre Nerven stark genug,“, 0x12F5 „um die DEB-Pokal-Auslosung“, 0x1329 „live zu verfolgen
///   ?“ und den Knöpfen 0x132D „Aber klar“ / 0x1331 „Kein Gedanke“; Video 3:40–3:46 mit Überschrift „An Alle:“.</item>
/// <item>[APPROX] Lage vermessen am Video 3:46 (<c>oberflaeche_0346</c>): Rahmen wie das Fragefenster der Talentsuche
///   (x 77–240, y 109–181 orange), Texte um x = 157 zentriert, „?“-Felder bei x + 9 / rechts − 30, Knöpfe 1 px höher als
///   dort. Grafik der „?“-Felder nicht gefunden, gezeichnet.</item>
/// <item>[ORIGINAL] Antwort ≠ 0 → live (DGROUP 0xE068 = 1), sonst Fenster schließen ohne Übersicht (0x33DB1 → 0x340C7).</item>
/// <item>[ORIGINAL] Live: Plätze in zufälliger Reihenfolge einzeln aufdecken (0x34521 ff., 0x349E3 ff.), danach „TASTE
///   DRÜCKEN“, Tastendruck, Übersicht „DEB-Pokalspiele“ (0x340C7: 0x34141 ff., 0x34188).</item>
/// <item>[ORIGINAL] Die Aufdeckreihenfolge kommt aus dem gemeinsamen rand-Strom (<see cref="DebCup.RevealOrder"/>, Datei
///   0x3452C, 0x34A20); mit und ohne Anzeige laufen die Spiele danach also verschieden.</item>
/// <item>[ORIGINAL] Aufdecken eines Platzes (0x33E5E): Pause, dann in <see cref="SlideFrames"/> Schritten, je Strahlrücklauf einer (60 Hz,
///   Datei 0x10282), schiebt sich der grüne Streifen Zeile für Zeile nach unten aus dem Feld und gibt darüber den Namen frei
///   (0x34007–0x340A7: Schritt n zeigt die Zeilen 0 … n des Namens, darunter die oberen 9 − n Zeilen des Streifens), dann dieselbe Pause.
///   Der zweite Aufruf 0x34071 wartet nicht noch einmal, weil 0x10AA5 nur auf den laufenden Rücklauf prüft.</item>
/// <item>[APPROX] Jede Pause dauert 13 Takte der BIOS-Uhr (0x130EE mit 40, 18,2 Hz), umgerechnet in <see cref="PauseFrames"/> Bilder; im
///   Original ist sie um bis zu einen Takt kürzer, je nachdem, wann im Takt sie beginnt. Zusammen rund 1,6 s je Platz (Video 3:50–3:53:
///   drei Plätze).</item>
/// <item>[ORIGINAL] Ein Linksklick wird bis zum Ende des laufenden Platzes gemerkt (0x34591, 0x34A88), danach kommt je Bild ein Platz ohne
///   Pause und Bewegung (0x34002: n beginnt bei 9). [APPROX] Rechte Maustaste und Tasten wirken ebenso (im Original ohne Wirkung).</item>
/// <item>[APPROX] Tasten im Fragefenster: Enter wie „Aber klar“ (keine Leertaste), Escape und rechte Maustaste wie „Kein
///   Gedanke“ (Tastenbelegung von 0x120:0x7A nicht geprüft).</item>
/// </list>
/// </remarks>
public sealed class DebCupDrawLiveScreen : Screen
{
    public enum Phase { Ask, Reveal, Done }

    public const string DialogTitle = "An Alle:";
    public static readonly string[] DialogLines = ["Sind Ihre Nerven stark genug,", "um die DEB-Pokal-Auslosung", "live zu verfolgen ?"];
    public const string YesText = "Aber klar";
    public const string NoText = "Kein Gedanke";

    public static Rect DialogBox => OriginalDialog.Window;
    public static Rect YesButton => OriginalDialog.LeftButton;
    public static Rect NoButton => OriginalDialog.RightButton;

    /// <summary>Pause vor und nach der Bewegung eines Platzes: 13 Takte zu 18,2 Hz in Bildern.</summary>
    public const int PauseFrames = 43;

    /// <summary>Bilder der Bewegung, je Zeile des Streifens eines.</summary>
    public const int SlideFrames = DebCupDrawScreen.StripHeight;

    /// <summary>Bilder je aufgedecktem Platz.</summary>
    public const int RevealFrames = PauseFrames + SlideFrames + PauseFrames;

    private readonly IReadOnlyList<int> _slots;
    private readonly Screen _next;
    private IReadOnlyList<int> _order = [];
    private int _frame;
    private bool _hurry, _hurried;
    private Surface? _open;

    public DebCupDrawLiveScreen(ScreenHost host, int round, IReadOnlyList<int> slots, Screen next) : base(host)
    {
        Round = round;
        _slots = slots.ToList();
        _next = next;
    }

    /// <summary>Runde der Auslosung (0 = Erste Runde).</summary>
    public int Round { get; }

    public Phase Current { get; private set; } = Phase.Ask;

    /// <summary>Anzahl der fertig aufgedeckten Plätze; der laufende zählt erst nach seiner zweiten Pause.</summary>
    public int Revealed { get; private set; }

    /// <summary>Plätze der Anzeige: aufgedeckte mit Verein, übrige null (grüner Streifen).</summary>
    public IReadOnlyList<int?> Slots
    {
        get
        {
            var shown = new int?[_slots.Count];
            for (var i = 0; i < Revealed; i++)
                shown[_order[i]] = _slots[_order[i]];
            return shown;
        }
    }

    /// <summary>Reihenfolge des Aufdeckens (Plätze), gezogen mit „Aber klar“ (<see cref="CompetitionModule.OnDebCupDrawLive"/>).</summary>
    public IReadOnlyList<int> Order => _order;

    public override void Update(InputState input, GameActions actions)
    {
        switch (Current)
        {
            case Phase.Ask:
                if (input.Clicked(NoButton) || input.RightClick || input.Pressed(Key.Escape))
                    Host.Show(_next);
                else if (input.Clicked(YesButton) || input.Pressed(Key.Enter))
                {
                    _order = actions.Cups.DrawDebCupLive(_slots.Count);
                    Current = Phase.Reveal;
                }
                return;

            case Phase.Reveal:
                _hurry |= input.LeftClick || input.RightClick || input.Keys.Count > 0;
                if (_hurried || ++_frame >= RevealFrames)
                {
                    _frame = 0;
                    Revealed++;
                    _hurried = _hurry;
                }
                if (Revealed >= _slots.Count)
                    Current = Phase.Done;
                return;

            case Phase.Done:
                if (input.LeftClick || input.RightClick || input.Keys.Count > 0)
                    Host.Show(new DebCupGamesScreen(Host, _next));
                return;
        }
    }

    public override void Draw(Surface s, GameView view)
    {
        DebCupDrawScreen.DrawBoard(s, Assets, view.GameOrNull, Slots);
        if (Current == Phase.Ask)
            DrawQuestion(s, Assets);
        else if (Current == Phase.Reveal && _frame >= PauseFrames)
            DrawSlide(s, view, _order[Revealed], Math.Min(_frame - PauseFrames, SlideFrames - 1));
    }

    /// <summary>Der laufende Platz: oben die Zeilen 0 … <paramref name="step"/> des Namens, darunter der nach unten geschobene Streifen.</summary>
    private void DrawSlide(Surface s, GameView view, int slot, int step)
    {
        var slots = Slots.ToArray();
        slots[slot] = _slots[slot];
        DebCupDrawScreen.DrawBoard(_open ??= new Surface(), Assets, view.GameOrNull, slots);
        var (x, y) = DebCupDrawScreen.SlotPosition(slot, slots.Length);
        var rows = step + 1;
        s.Blit(_open.Pixels, Surface.Width, new Rect(x, y, DebCupDrawScreen.StripWidth, rows), x, y);
        s.Blit(Assets.Image(DebCupDrawScreen.StripGraphic), new Rect(0, 0, DebCupDrawScreen.StripWidth, SlideFrames - rows), x, y + rows);
    }

    /// <summary>
    /// Fragefenster als Baustein <see cref="OriginalDialog"/> (A270, A273). [ORIGINAL] Aufbau
    /// und Lage der Frage 0x4C246 (<c>re-meldungen.md</c> §C); Überschrift „An Alle:“ (<see cref="DialogTitle"/>, Video 3:40–3:46).
    /// </summary>
    private void DrawQuestion(Surface s, Assets a) => Dialog().Draw(s, a);

    private OriginalDialog Dialog() => new(OriginalDialogKind.Question, DialogTitle,
        DialogLines[0], DialogLines[1], DialogLines[2], YesText, NoText);
}
