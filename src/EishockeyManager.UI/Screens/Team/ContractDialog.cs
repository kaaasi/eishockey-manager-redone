using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.UI.Screens.Team;

/// <summary>
/// Fenster „Vertragsverhandlung“ (em.exe 0x4A1DB, Stubeintrag 0x118:0x75): Laufzeit, Gehalt, Versicherung, „Mach' ich!“ und
/// „Abbruch“. Gemeinsam für den Bildschirm „Verträge“ (Aufruf 0x40208), den Kauf (0x4786A) und das Saisonende (0x27D91).
/// Der Dialog hält nur die Felder (<see cref="ContractFields"/>); die Verhandlung führt der Aufrufer (<see cref="SquadActions.NegotiateContract"/>,
/// <see cref="TransferActions.Sign"/>, <see cref="TransferActions.NegotiateRenewal"/>).
/// </summary>
/// <remarks>
/// [ORIGINAL] Lage: Argument y des Dialogs (Datei 0x4A2F3: Titel bei y + 0x33 …): Verträge und Saisonende y = 80 für Zeilen
/// &lt; 12, sonst 0 (0x401D6, 0x27D74); der Kauf ruft immer mit y = 0 (Datei 0x4785D).
/// </remarks>
public sealed class ContractDialog
{
    public enum Outcome { None, Offer, Cancel }

    private enum Field { None, Years, Salary }

    private readonly Func<ContractFields, int?, ContractFields> _enterYears;
    private readonly Func<int> _insuranceOffer;
    private readonly Func<NegotiationResult?> _availability;
    private Field _edit;
    private string _editText = "";

    /// <param name="player">verhandelter Spieler.</param>
    /// <param name="rect">Rahmen (<see cref="ContractsScreen.DialogRect"/>, <see cref="Top"/>).</param>
    /// <param name="fields">Felder beim Öffnen (<see cref="Contracts.OpenFields(Core.Player)"/>).</param>
    /// <param name="insurance">Versicherungsprämie beim Öffnen in DM (Kaderplatz +0x30), 0 = keine.</param>
    /// <param name="insuranceOffer">Prämie beim Einschalten (<see cref="Contracts.InsuranceOffer"/>).</param>
    /// <param name="enterYears">Eingabe der Laufzeit (<see cref="Contracts.EnterYears(GameState, Manager, Core.Player, ContractFields, int?)"/>).</param>
    /// <param name="availability">Prüfung beim Anklicken von Laufzeit und Gehalt (0x4A692) oder null = frei.</param>
    public ContractDialog(Player player, Rect rect, ContractFields fields, int insurance, Func<int> insuranceOffer,
        Func<ContractFields, int?, ContractFields> enterYears, Func<NegotiationResult?> availability)
    {
        Player = player;
        Rect = rect;
        Fields = fields;
        Insurance = insurance;
        _insuranceOffer = insuranceOffer;
        _enterYears = enterYears;
        _availability = availability;
    }

    /// <summary>Lage beim Kauf: immer oben (y = 0, Datei 0x4785D).</summary>
    public static Rect Top => ContractsScreen.DialogRect(12);

    public Player Player { get; }

    public Rect Rect { get; }

    /// <summary>Laufzeit und Gehalt im Fenster.</summary>
    public ContractFields Fields { get; private set; }

    /// <summary>Angezeigte Laufzeit.</summary>
    public int Years => Fields.Years;

    /// <summary>Angezeigtes Gehalt in DM (Drittel-DM abgerundet wie 0x38:0x2D8).</summary>
    public int Salary => Fields.SalaryThirds / FinanceRules.ThirdsPerMark;

    /// <summary>Versicherungsprämie im Fenster in DM, 0 = „keine“.</summary>
    public int Insurance { get; private set; }

    public bool Insured => Insurance > 0;

    /// <summary>Meldung nach einem abgewiesenen Klick auf Laufzeit oder Gehalt (der Aufrufer zeigt sie an).</summary>
    public NegotiationResult? Refusal { get; private set; }

    public Rect YearsField => ContractsScreen.YearsField(Rect);
    public Rect SalaryField => ContractsScreen.SalaryField(Rect);
    public Rect InsuranceField => ContractsScreen.InsuranceField(Rect);
    public Rect AcceptButton => ContractsScreen.AcceptButton(Rect);
    public Rect CancelButton => ContractsScreen.CancelButton(Rect);

    public Outcome Update(InputState input)
    {
        Refusal = null;
        if (_edit != Field.None)
        {
            // [ORIGINAL] Zahleneingabe 0x0BAFB mit höchstens 1 (Laufzeit) bzw. 6 Ziffern (Gehalt, Datei 0x4AA0F).
            foreach (var ch in input.Text)
                if (char.IsAsciiDigit(ch) && _editText.Length < (_edit == Field.Years ? 1 : 6))
                    _editText += ch;
            if (input.Pressed(Key.Backspace) && _editText.Length > 0)
                _editText = _editText[..^1];
            if (input.Pressed(Key.Enter))
            {
                CommitEdit();
                return Outcome.None;
            }
            if (input.Pressed(Key.Escape))
            {
                _edit = Field.None;
                return Outcome.None;
            }
            if (input.LeftClick)
                CommitEdit(); // Klick daneben übernimmt die Eingabe und wirkt weiter
            else
                return Outcome.None;
        }

        if (input.Pressed(Key.Escape) || input.RightClick || input.Clicked(CancelButton))
            return Outcome.Cancel;
        // [ABWEICHUNG] Hinausziehen aus einem Knopf bricht hier nur ab. Im Original steht das Mausereignis danach wieder auf 1 (0x4BFB2), und 0x4A62A–0x4A68D
        // prüft damit die Felder: Steht die Maus beim ersten Mal außerhalb des Knopfs auf Laufzeit, Gehalt oder Versicherung, gilt das als Klick darauf,
        // noch bei gehaltener Taste (nachgebildet und in DOSBox gemessen; langsames Ziehen trifft vorher den Streifen ohne Feld, y + 0x4E).
        // Das ist ein Fehler des Originals: Wer einen Knopf durch Wegziehen abbricht, will kein Feld anwählen und keine Versicherung umschalten.
        if (input.Clicked(YearsField) || input.Clicked(SalaryField))
        {
            if (_availability() is { } refusal)
            {
                // [ABWEICHUNG] Der versteckte Klick entfällt: Steht die Maus nach „nicht verhandlungsbereit“ genau auf (0 | 0), lässt das
                // Original die Eingabe trotz Sperre zu (Datei 0x4A74E–0x4A770).
                Refusal = refusal;
                return Outcome.None;
            }
            _edit = input.Clicked(YearsField) ? Field.Years : Field.Salary;
            _editText = "";
        }
        else if (input.Clicked(InsuranceField))
        {
            // [ORIGINAL] 0x4AA74–0x4AAD4: nur ohne Abschluss (+0x2C Bit 31) und nicht bei Verletzung; ein → Wert(Gehalt) / 2.
            if (Contracts.CanChangeInsurance(Player))
                Insurance = Insured ? 0 : _insuranceOffer();
        }
        else if (input.Clicked(AcceptButton) || input.Pressed(Key.Enter))
            return Outcome.Offer;
        return Outcome.None;
    }

    /// <summary>
    /// Eingabe übernehmen. [ORIGINAL] Laufzeit 0x4A7C5 (<c>ContractFields.EnterYears</c>), Gehalt 0x4A9F5
    /// (<see cref="ContractFields.EnterSalary"/>); eine leere Eingabe heißt „wie bisher“, „0“ bleibt als 0 im Feld stehen (Bild file76_11 „0 DM“,
    /// A117). Werte über 4 Jahre scheitern erst bei „Mach' ich!“.
    /// </summary>
    private void CommitEdit()
    {
        int? value = int.TryParse(_editText, out var number) ? number : null;
        Fields = _edit == Field.Years ? _enterYears(Fields, value) : Fields.EnterSalary(value);
        _edit = Field.None;
    }

    public void Draw(Surface s, Assets assets)
    {
        var mini = assets.Mini;
        var p = Player;
        var d = Rect;
        s.Buttons.Cover();
        TeamUi.DialogFrame(s, d);
        TeamUi.DialogTitle(s, assets, 84, d.Y + 5, "Vertragsverhandlung");
        // [ORIGINAL] Trennlinie x 6–163, Doppelpunkte x 76: DOSBox-Bild file46_3 (A362).
        s.HLine(6, d.Y + 14, 158, Colors.White);
        s.TextCentered(mini, 80, d.Y + 18, $"{p.Name}, {p.Age} Jahre alt", Colors.White); // Video: Mitte bei x = 79–80

        const byte label = Colors.White;
        s.Text(mini, 7, d.Y + 27, "Vertragsdauer", label);
        s.Text(mini, 7, d.Y + 35, "Gehalt / Monat", label);
        s.Text(mini, 7, d.Y + 43, "Versicherung", label);
        for (var i = 0; i < 3; i++)
            s.Text(mini, 76, d.Y + 27 + 8 * i, ":", Colors.White);

        // [ORIGINAL] Mehrzahl erst ab 2 (Datei 0x4A4BB): Die Eingabe „0“ zeigt „0 Jahr“.
        DrawValue(s, mini, Field.Years, d.Y + 27, Years == 0 ? "0 Jahr" : Core.Player.YearsText(Years));
        DrawValue(s, mini, Field.Salary, d.Y + 35, GameState.FormatMoney(Salary));
        // [ORIGINAL] 0x4AAD4–0x4AB1C: +0x30 = 0 → „keine“, sonst der Betrag mit „ DM“ (0x38:0x2D8).
        s.Text(mini, 81, d.Y + 43, Insured ? GameState.FormatMoney(Insurance) : "keine", Colors.White);

        // [ORIGINAL] Das fünfte Argument von 0x120:0x75 (0x12 bei „Mach' ich!“, sonst 1) liest die Funktion nicht; der hellere „Mach' ich!“ im
        // Video ist der gedrückte Knopf.
        TeamUi.DialogButton(s, assets, AcceptButton.X, AcceptButton.Y, "Mach' ich!");
        TeamUi.DialogButton(s, assets, CancelButton.X, CancelButton.Y, "Abbruch");
    }

    private void DrawValue(Surface s, BitmapFont mini, Field field, int y, string text)
    {
        if (_edit != field)
        {
            s.Text(mini, 81, y, text, Colors.White);
            return;
        }
        var x = s.Text(mini, 81, y, _editText, Colors.White);
        s.Fill(new Rect(x + 1, y, 3, 5), 1); // Eingabemarke wie im Video
    }
}
