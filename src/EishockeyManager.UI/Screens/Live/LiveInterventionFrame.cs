using EishockeyManager.Core;

namespace EishockeyManager.UI.Screens.Live;

/// <summary>
/// [REMAKE] Rahmen um die Bildschirme eines Eingriffs über Kopf/Logo (Aufstellung bzw. Taktik „im Spiel“ samt deren Meldungen):
/// reicht Eingabe und Zeichnen an den Bildschirm des Eingriffs (<see cref="Inner"/>) weiter. Kehrt dieser zum Live-Bildschirm
/// zurück, endet der Eingriff noch in derselben Eingabe (<see cref="LiveMatchScreen.ReturnFromIntervention"/>), also vor dem ersten
/// Bild des Live-Bildschirms und nicht beim Öffnen (AGENTS.md §4). [ORIGINAL] Datei 0x5438D–0x54419: erst Feldspieler neu zählen
/// und die Aufstellung übernehmen, dann den Live-Bildschirm neu aufbauen (0x5353C).
/// Wechselt der Bildschirm des Eingriffs zu einem anderen (Aufstellung ↔ Taktik, Meldung), bekommt der neue einen eigenen Rahmen;
/// so bleibt jeder Wechsel ein Wechsel von <see cref="ScreenHost.Current"/> wie ohne Rahmen (Zwischenbild
/// <see cref="ScreenTransition"/>).
/// </summary>
internal sealed class LiveInterventionFrame : Screen
{
    private readonly LiveMatchScreen _live;
    private readonly bool _enterInner;

    /// <param name="enterInner">
    /// Ruft <see cref="Screen.Enter"/> des Eingriffsbildschirms beim Zeigen des Rahmens (erster Bildschirm des Eingriffs); bei einem
    /// Wechsel hat <see cref="ScreenHost.Show"/> den neuen Bildschirm schon betreten.
    /// </param>
    public LiveInterventionFrame(ScreenHost host, LiveMatchScreen live, Screen inner, bool enterInner) : base(host)
    {
        _live = live;
        Inner = inner;
        _enterInner = enterInner;
    }

    /// <summary>Der Bildschirm des Eingriffs.</summary>
    public Screen Inner { get; }

    public override void Enter()
    {
        if (_enterInner)
            Inner.Enter();
    }

    public override void Update(InputState input, GameActions actions)
    {
        Inner.Update(input, actions);
        var current = Host.Current;
        if (ReferenceEquals(current, this) || current is null || current is LiveInterventionFrame)
            return;
        if (ReferenceEquals(current, _live))
            _live.ReturnFromIntervention();
        else if (_live.Session.Run.Intervening)
            Host.Show(new LiveInterventionFrame(Host, _live, current, enterInner: false));
    }

    public override void Draw(Surface surface, GameView view) => Inner.Draw(surface, view);
}
