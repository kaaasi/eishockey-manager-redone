using EishockeyManager.Core;

namespace EishockeyManager.UI;

/// <summary>
/// [ABWEICHUNG] Hinweis im Hauptmenü vor „Tag weiter“: Diese Werbeverträge mit abgelaufener Laufzeit und offener Option verfallen am Zugende
/// (<see cref="FinanceModule.OptionsLapsingThisTurn"/>). Das Original löscht sie ohne ein Wort (em.exe Datei 0x45996–0x45A4F); wer die Nachricht
/// vom Monatsersten übersieht, verliert den Vertrag. „Weiter“ gibt den Zug ab, „Zurück“ führt ins Hauptmenü. Eine Frage für alle Verträge
/// des Zugs; sie zeichnet und fragt nur, den Verfall rechnet der Spielkern.
/// </summary>
/// <remarks>
/// [REMAKE] Aussehen wie die Frage des Originals (<see cref="OriginalDialog"/>, 0x4C246), je Vertrag eine Zeile. Ab dem zweiten Vertrag wächst das
/// Fenster in ganzen Rahmenteilen nach oben; die Knöpfe bleiben an ihrer Stelle. Escape und rechte Maustaste wirken wie „Zurück“ (wie bei
/// <see cref="Screens.QuitQuestion"/>).
/// </remarks>
public sealed class OptionLapseQuestion
{
    public enum Outcome { None, Continue, Back }

    public const string ContinueText = "Weiter";
    public const string BackText = "Zurück";
    public const string Question = "Trotzdem weiter ?";

    private const int FrameRow = 19; // Höhe eines Rahmenteils aus kb\2
    private const int LineStep = 8;
    private const int LastBaseline = 157; // dritte Zeile der Frage des Originals

    public static Rect ContinueButton => OriginalDialog.LeftButton;
    public static Rect BackButton => OriginalDialog.RightButton;

    public OptionLapseQuestion(string managerName, IReadOnlyList<SponsorContract> contracts)
    {
        Title = managerName.Length == 0 ? OriginalDialog.DefaultTitle : managerName;
        Lines =
        [
            contracts.Count == 1 ? "Diese Option verfällt jetzt:" : "Diese Optionen verfallen jetzt:",
            .. contracts.Select(c => $"{Area(c)}: {c.Partner.Name}"),
            Question,
        ];
    }

    /// <summary>Überschrift: Name des Managers am Zug.</summary>
    public string Title { get; }

    /// <summary>Kopfzeile, je Vertrag Fläche und Partner, Frage.</summary>
    public IReadOnlyList<string> Lines { get; }

    /// <summary>Höhe über dem Fenster des Originals (drei Zeilen), in ganzen Rahmenteilen.</summary>
    private int Raised
    {
        get
        {
            var extra = (Lines.Count - 3) * LineStep;
            return (extra + FrameRow - 1) / FrameRow * FrameRow;
        }
    }

    /// <summary>Fenster samt den zusätzlichen Zeilen.</summary>
    public Rect Window => new(OriginalDialog.Window.X, OriginalDialog.Window.Y - Raised, OriginalDialog.Window.W, OriginalDialog.Window.H + Raised);

    /// <summary>Werbefläche in Worten; Banden zählen wie im Werbebildschirm von links ab 1.</summary>
    private static string Area(SponsorContract contract) => contract.Kind switch
    {
        AdSlotKind.Bande => (contract.Boards.Count == 1 ? "Bande " : "Banden ") + string.Join(", ", contract.Boards.Order().Select(b => b + 1)),
        AdSlotKind.Trikot => "Trikot",
        AdSlotKind.Fernsehen => "Fernsehen",
        AdSlotKind.Eisflaeche => "Eistafel 1",
        _ => "Eistafel 2",
    };

    public static Outcome Evaluate(InputState input)
    {
        if (input.Clicked(ContinueButton))
            return Outcome.Continue;
        return input.Clicked(BackButton) || input.RightClick || input.Pressed(Key.Escape) ? Outcome.Back : Outcome.None;
    }

    public void Draw(Surface s, Assets a)
    {
        // Rest der Rahmenteile halb über, halb unter dem Text.
        var bottom = LastBaseline - (Raised - (Lines.Count - 3) * LineStep) / 2;
        var baselines = Enumerable.Range(0, Lines.Count).Select(i => bottom - LineStep * (Lines.Count - 1 - i)).ToArray();
        OriginalDialog.DrawWindow(s, a, OriginalDialogKind.Question, Title, Lines, baselines, Raised);
        OriginalDialog.DrawButtons(s, a, ContinueText, BackText);
    }
}
