using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// „Eingesetzt“ im Vereinskader (Aufstellung unten rechts „Eingesetzt: n“).
/// </summary>
/// <remarks>
/// Das Original benutzt für Verein und Nationalteam denselben Aufstellungsbildschirm mit Kennwert 0 (Datei 0x40364,
/// Belege bei <see cref="NationalCoach"/>):
/// <list type="bullet">
/// <item>[ORIGINAL] „Eingesetzt: n“ zählt die Kaderplätze mit Feld 0x0A ≠ 0 des aktiven Managers (0x120:0x66 Modus 3,
///   Aufruf Datei 0x41D3F), Farbe 16 (Datei 0x41D84).</item>
/// <item>[ORIGINAL] Höchstens 22 eingesetzt; ein weiterer wird beim Aufstellen oder Einsetzen abgewiesen
///   („Schon 22 Mann / im Team !“, Datei 0x40E2A–0x40E61). Aufstellen setzt ein (Datei 0x415B2), Platz leeren nimmt
///   heraus (Datei 0x40CF8–0x40D0D); Rechtsklick nimmt einen eingesetzten, nicht aufgestellten Spieler heraus und setzt einen
///   nicht eingesetzten ein (Datei 0x40F35–0x40F59, 0x411FE). Linksklick: Auswahl nach Reihe (<see cref="ClickPlayer"/>, A010).</item>
/// <item>[ORIGINAL] A166: Beim Spielstart (Datei 0x28165), am Ende der Transferliste (Datei 0x47BB5), im Tageslauf (Datei
///   0x7C07) und am Spieltag (Datei 0x54D9E/0x5530B) setzt Datei 0x426BC die Eingesetzten (<see cref="AutoLineupRule"/>;
///   nachgerechnet gegen FILE01, FILE05, FILE07, FILE16A, FILE22–FILE28, Regressionstest mit dem Kader aus FILE05/FILE07/FILE26).
///   Ohne Einstellung endet 0x426BC sofort (DGROUP 0x375 − 1 = 0xFF, Datei 0x426C4–0x426E4) und lässt +0x0A stehen.
///   [APPROX] Bis zum ersten Lauf gelten im Remake die Aufgestellten und die Ersatzrunde von 0x426BC (Datei 0x427C0–0x4282C,
///   <see cref="AutoDressed"/>) – ein Rückfall für Stände ohne gespeicherte Eingesetzte, nicht der Weg ohne Einstellung.
///   Bei Managervereinen läuft 0x426BC schon beim Spielstart. Computervereine haben im Original keine Kaderplätze und damit kein
///   +0x0A; für sie ist „eingesetzt“ nur ein Remake-Wert.</item>
/// <item>[ORIGINAL] A167: Ein neuer Kaderplatz entsteht leer (Datei 0x42E3A löscht 0x34 Byte, also +0x0A = 0 und +0x15 = 0);
///   eingesetzt wird der neue Spieler nur durch die Auto-Aufstellung beim Verlassen der Transferliste (Datei 0x47BB5, FILE07:
///   DAFFNER) – nach der ersten Änderung von Hand bleibt er nicht eingesetzt. Aufgestellte zählen immer als eingesetzt
///   (Aufstellen setzt ein, Datei 0x415B2; Platz leeren nimmt heraus, FILE06). [ORIGINAL] Auch bei ausgeschalteter
///   Einstellung (DGROUP 0x375 = 0): Kauf KJELLBERG (FILE35) und Leihe VALLIERE (FILE41) ohne „eingesetzt“ und ohne Reihe.
///   A091: Kauf und Leihe hinten in der Art-Gruppe, Verkauf und Transferliste rücken auf (FILE35/37A/41). Ein Verletzter behält im Original seine Reihe +0x15 und verliert nur +0x0A
///   (Datei 0x5C50, FILE24 STEFAN); das Remake nimmt ihn aus der Aufstellung (<see cref="RefillLineup"/>) und führt +0x15 in
///   <see cref="Player.LastLine"/> weiter ([ORIGINAL] A939: Spielabrechnung, Export und Import lesen <see cref="SlotLine"/>).
///   [ORIGINAL] Setzt man ihn nach der Genesung mit dem Rechtsklick ein, löscht das Original die alte Reihe (+0x0A = 1, +0x15 = 0,
///   Datei 0x41208, 0x4120D): Er ist Ersatz und zählt in keiner Reihe mit.</item>
/// <item>Eingesetzt wirkt im Spiel (<c>LiveSquad.Create</c>).</item>
/// </list>
/// </remarks>
public sealed partial class Club
{
    /// <summary>[ORIGINAL] Höchstens 22 eingesetzte Spieler (Datei 0x40E4D: Vergleich mit 0x16).</summary>
    public const int MaxDressed = 22;

    /// <summary>Spieler-IDs der von Hand Eingesetzten (IDs statt Verweise: Abgänge brauchen keine Bereinigung).</summary>
    private readonly HashSet<int> _dressed = [];
    private bool _dressedByHand;

    /// <summary>
    /// Eingesetzte Spieler des Kaders (siehe Klassenbemerkung), nie ein Verletzter: [ORIGINAL] Die Verletzung löscht +0x0A (Datei 0x5C50), auch
    /// solange er im laufenden Spiel noch auf seinem Platz geführt wird.
    /// </summary>
    public IReadOnlyList<Player> Dressed
    {
        get
        {
            var squad = Players.ToList();
            if (!_dressedByHand)
                return AutoDressed(squad).Where(p => p.InjuredGames == 0).ToList();
            return squad.Where(p => p.InjuredGames == 0 && (Lineup.Contains(p) || _dressed.Contains(p.Id))).ToList();
        }
    }

    /// <summary>
    /// Spieler verliert „eingesetzt“ (+0x0A = 0), ohne die Einstellung „automatisch aufstellen“ zu berühren. [ORIGINAL] Transferliste
    /// Datei 0x47093 vor dem Kopieren in den Markt-Platz (A380): Kehrt der Spieler zurück, ist er nicht eingesetzt.
    /// </summary>
    internal void ForgetDressed(Player player) => _dressed.Remove(player.Id);

    /// <summary>Anzahl der Eingesetzten („Eingesetzt: n“).</summary>
    public int DressedCount => Dressed.Count;

    public bool IsDressed(Player player) => Dressed.Contains(player);

    /// <summary>
    /// A166: Eingesetzte, solange niemand von Hand oder über <see cref="ApplyAutoLineup"/> eingesetzt hat – die Aufgestellten,
    /// dann die Ersatzrunde von Datei 0x426BC (<see cref="AutoLineupRule.FillReserves"/>) in Kaderplatzfolge.
    /// </summary>
    private List<Player> AutoDressed(List<Player> squad)
    {
        var dressed = squad.Select(Lineup.Contains).ToArray();
        AutoLineupRule.FillReserves(squad, dressed, 1 + dressed.Count(d => d));
        return squad.Where((_, i) => dressed[i]).ToList();
    }

    /// <summary>Vor jeder Änderung von Hand: die jetzt Eingesetzten festhalten.</summary>
    private void TakeOverDressed()
    {
        ForgetLastLinesOfLineup(); // A939: von Hand Herausgenommene +0x15 = 0 (Squad.LastLine.cs)
        DropInjuredFromDressed();
    }

    /// <summary>
    /// Verletzte verlieren „eingesetzt“ dauerhaft. [ORIGINAL] Die Verletzung löscht +0x0A (Datei 0x5C50), +0x15 bleibt; die Heilung 0x07C12 setzt nur
    /// +0x09 und +0x0D zurück. Erst die Neuaufstellung oder ein Klick setzt den Genesenen wieder ein. Gerufen bei der Verletzung und vor jeder
    /// Änderung von Hand (dort für Spielstände, die einen Verletzten noch als eingesetzt führen). Hält <see cref="Dressed"/> fest, beim ersten Mal
    /// also auch die bisher automatisch Eingesetzten.
    /// </summary>
    internal void DropInjuredFromDressed()
    {
        var current = Dressed;
        _dressed.Clear();
        _dressed.UnionWith(current.Select(p => p.Id));
        _dressedByHand = true;
    }

    /// <summary>Spieler auf einen Platz setzen; er wird dabei eingesetzt (Datei 0x415B2).</summary>
    internal LineupResult AssignToLineup(LineupSlot slot, Player player)
    {
        if (!Players.Contains(player))
            return LineupResult.NotInSquad;
        if (player.InjuredGames > 0)
            return LineupResult.Injured;
        if (player.SuspendedGames > 0)
            return LineupResult.Suspended;
        if (player.Role != slot.Role)
            return LineupResult.WrongRole;
        if (!IsDressed(player) && DressedCount >= MaxDressed)
            return LineupResult.RosterFull;
        TakeOverDressed();
        if (!Lineup.Assign(slot, player))
            return LineupResult.WrongRole;
        _dressed.Add(player.Id);
        DisableAutoLineup();
        return LineupResult.Assigned;
    }

    /// <summary>
    /// Platz leeren; der Spieler ist danach nicht mehr eingesetzt (Datei 0x40CF8–0x40D0D). <paramref name="grid"/>: Gitter des
    /// Bildschirms (A971/A972, <see cref="LineupGrid"/>); ohne Gitter wie bisher.
    /// </summary>
    internal void ClearLineupSlot(LineupSlot slot, LineupGrid? grid = null)
    {
        if ((grid?.PlayerAt(Lineup, slot) ?? Lineup[slot]) is not { } player)
            return;
        TakeOverDressed();
        Lineup.Clear(slot, grid);
        _dressed.Remove(player.Id);
        DisableAutoLineup();
    }

    /// <summary>Alle Plätze leeren („C“); die Aufgestellten sind danach nicht eingesetzt.</summary>
    internal void ClearLineup()
    {
        foreach (var slot in LineupSlot.ClearOrder)
            ClearLineupSlot(slot);
    }

    /// <summary>
    /// Einstellung ein und sofort neu aufstellen (Datei 0x426BC, <see cref="AutoLineupRule"/>); die Kurzform für Spielaufbau, Skripte
    /// und Tests. [ORIGINAL] A681 (A673): Der Weg des Originals ist der Taktikbildschirm, es gibt keine Taste „A“ in der
    /// Aufstellung – Knopf 0 schaltet um (<see cref="SetAutoLineup"/>), beim Verlassen folgt die Neuaufstellung
    /// (<see cref="CloseTactics"/>; Datei 0x47CA0, 0x48E62 Schritt 5, <c>docs/archiv/analyse/re-geld.md</c>).
    /// </summary>
    internal void AutoLineup()
    {
        AutoSetting = true;
        ApplyAutoLineup();
    }

    /// <summary>
    /// Taktikbildschirm, Knopf 0 (oben links, „AUTOM.“/„MANUELL“): schaltet die Einstellung um. [ORIGINAL] A673/A681: Datei
    /// 0x47CA0–0x47CE5 (Zeiger DGROUP 0x375 + 2 · Manager), Aufruf der Neuaufstellung erst beim Verlassen (<see cref="CloseTactics"/>).
    /// </summary>
    internal void SetAutoLineup(bool on) => AutoSetting = on;

    /// <summary>
    /// Verlassen des Taktikbildschirms (Datei 0x48E62 Schritt 5): wurde „automatisch aufstellen“ dort eingeschaltet
    /// (<paramref name="autoAtOpen"/> war aus), folgt sofort die Neuaufstellung (Datei 0x426BC).
    /// </summary>
    internal void CloseTactics(bool autoAtOpen)
    {
        if (AutoSetting && !autoAtOpen)
            ApplyAutoLineup();
    }

    /// <summary>Rechtsklick in der Kaderliste: eingesetzten, nicht aufgestellten Spieler herausnehmen (Datei 0x40F45–0x40F59).</summary>
    internal LineupResult Undress(Player player)
    {
        if (!Players.Contains(player) || Lineup.Contains(player) || !IsDressed(player))
            return LineupResult.Unchanged;
        TakeOverDressed();
        _dressed.Remove(player.Id);
        DisableAutoLineup();
        return LineupResult.Undressed;
    }

    /// <summary>
    /// Neuaufstellung nach Verletzung oder Heilung (<see cref="PlayerInjuries.RefillLineup"/>). [ORIGINAL] Datei 0x5C50
    /// (Verletzung 0x05B1A): der Verletzte verliert +0x0A (nicht mehr eingesetzt). Datei 0x426BC setzt höchstens 22 ein
    /// (Zähler [bp-9] ab 1, Vergleich mit 0x17 bei 0x427C0/0x4282C). [ORIGINAL] A189: Mit der Einstellung „automatisch
    /// aufstellen“ stellt 0x426BC nach dem Spieltag ganz neu auf (Datei 0x54D8C–0x54D9E, 0x552F9–0x5530B; FILE24
    /// „Eingesetzt: 22“, <see cref="ApplyAutoLineup"/>). [ORIGINAL] Ohne die Einstellung endet 0x426BC sofort
    /// (Datei 0x426C4–0x426E4), und im Verletzungsweg schreibt sonst niemand +0x15 (Schreiber nur 0x426BC, Oberfläche, Transfer,
    /// Saisonwechsel): Die Lücke bleibt, niemand rückt nach. Beleg FILE44 → FILE46 (KÖLN, Handbetrieb): 11 Aufgestellte im
    /// Original. Der Verletzte, auch ein Reservist, verliert „eingesetzt“ (Datei 0x5C50); das Remake nimmt ihn zudem aus seinem Platz (Modellabweichung
    /// der Klassenbemerkung). Bis Fortsetzung 3 füllte das Remake die Lücke mit Reservisten (als Näherung).
    /// </summary>
    internal void RefillLineup()
    {
        var removed = Lineup.Players.Where(p => !p.Available || !Players.Contains(p)).ToList();
        var before = LineupPositions();
        Lineup.RemoveUnavailable(Players);
        KeepLastLines(before, reservesZero: false); // A939: der Verletzte behält +0x15 (Datei 0x5C50 löscht nur +0x0A)
        if (ApplyAutoLineup())
            return;
        DropInjuredFromDressed(); // auch der verletzte Reservist
        foreach (var p in removed)
            _dressed.Remove(p.Id);
    }

    /// <summary>Rechtsklick in der Kaderliste: nicht eingesetzten Spieler einsetzen (Datei 0x40E2A, 0x41208).</summary>
    internal LineupResult Dress(Player player)
    {
        if (!Players.Contains(player) || IsDressed(player))
            return LineupResult.Unchanged;
        if (DressedCount >= MaxDressed)
            return LineupResult.RosterFull;
        TakeOverDressed();
        _dressed.Add(player.Id);
        player.SetLastLine(0); // [ORIGINAL] Datei 0x4120D: auch ein Genesener verliert dabei seine alte Reihe +0x15
        DisableAutoLineup();
        return LineupResult.Dressed;
    }

    /// <summary>
    /// Klick auf einen Spieler der Kaderliste im Aufstellungsbildschirm. [ORIGINAL] Derselbe Code wie beim Nationalteam
    /// (Datei 0x40D8D–0x4120D, Menüaufruf mit Kennwert 0, Kaderplatz des aktiven Managers DGROUP 0x5DC3 + 0x618 · Manager;
    /// A010 Regeln <see cref="NationalCoach.ClickPlayer"/>):
    /// <list type="bullet">
    /// <item>[ORIGINAL] Jeder Klick schaltet zuerst „automatisch aufstellen“ ab (Datei 0x40DCD–0x40DE4, DGROUP 0x375 + 2 · Manager).</item>
    /// <item>[ORIGINAL] Verletzte und Gesperrte (+0x09 &amp; 3 ≠ 0): nur die Meldung (Datei 0x40E01–0x40E27). Danach ein nicht
    ///   Eingesetzter bei 22 Eingesetzten: „Schon 22 Mann / im Team !“ (Datei 0x40E2A–0x40E61).</item>
    /// <item>[ORIGINAL] Aufgestellter (+0x15 ≠ 0): aus seinem Platz, seine Reihe wird die gewählte (Datei 0x40F7C–0x411FB);
    ///   Linksklick: danach nicht eingesetzt (+0x0A = Kennwert = 0, Datei 0x4115F–0x4116F), Rechtsklick: eingesetzt (Datei 0x41208).</item>
    /// <item>[ORIGINAL] Rechtsklick sonst: Reservist heraus (Datei 0x40F59), nicht Eingesetzter einsetzen (Datei 0x41208).</item>
    /// <item>[ORIGINAL] Linksklick sonst (auch auf einen Reservisten, Datei 0x40F1E–0x40F32): ohne Reihe „Keine Reihe /
    ///   ausgewählt !“, Torhüter nur in die Torhüterreihe, Feldspieler nicht dorthin („Der darf da / nicht rein !“, Datei
    ///   0x40E77–0x40EB9); dann der erste freie Platz der Art in der Reihe (Datei 0x412A1–0x41381), eingesetzt (Datei 0x415B2).
    ///   Niemand wird verdrängt. [ABWEICHUNG] Ein Genesener trägt im Original noch seine alte Reihe (+0x15 ≠ 0); sein erster Linksklick
    ///   überspringt deshalb beide Prüfungen (Datei 0x40E6A–0x40E75), und ein Torhüter kommt in eine Feldreihe. Das ist ein Fehler: Hier
    ///   gelten Reihe und Art für jeden.</item>
    /// <item>[ORIGINAL] Ist die eigene Hälfte der Reihe voll, versucht das Original die andere Hälfte (Hälfte = 3 − Hälfte, Datei
    ///   0x414D3–0x414ED; A683): ein Stürmer auf einen freien Verteidigerplatz und umgekehrt (<see cref="Lineup.SearchSlots"/>,
    ///   <see cref="Lineup.PlaceSkater"/>). Sonst „Kein / Platz mehr !“ (Datei 0x414BC–0x414C6).</item>
    /// <item>[ORIGINAL] A937: Sind in Reihe 1 beide Hälften voll und ist kein Torhüter aufgestellt (Gitter Torhüterreihe Platz 4
    ///   = 0, <c>[bp−0x2A]</c>, Datei 0x413DD), öffnet das Original den sechsten Feldspielerplatz (Abwehrhälfte Plätze 3–5, Datei
    ///   0x413E8–0x414B4 und 0x412CF–0x412DB; <see cref="Lineup.TryOpenSixthSkater"/>), auch für einen Stürmer; eingesetzt wie sonst
    ///   (Datei 0x41533). Ist er offen, weist ein Linksklick auf einen Torhüter bei gewählter Torhüterreihe mit „Schon 6 Feldspieler /
    ///   auf dem Eis !“ ab (Datei 0x40EC4–0x40EFF, vor dem Herausnehmen).</item>
    /// </list>
    /// </summary>
    /// <param name="player">angeklickter Spieler (muss im Kader stehen).</param>
    /// <param name="line">gewählte Reihe 0–3, <see cref="Lineup.GoalkeeperLine"/> oder null (keine, DGROUP [bp−9] = 0xFF);
    /// nach dem Herausnehmen die Reihe des Spielers.</param>
    /// <param name="right">Rechtsklick (Ereignis 3) statt Linksklick (Ereignis 1).</param>
    /// <param name="grid">Gitter des Bildschirms (Kennzeichen „sechster Platz offen“, A971/A972, <see cref="LineupGrid"/>); ohne
    /// Gitter gilt <see cref="Lineup.SixthSkaterOpen"/>.</param>
    internal LineupResult ClickPlayer(Player player, ref int? line, bool right, LineupGrid? grid = null)
    {
        if (!Players.Contains(player))
            return LineupResult.NotInSquad;
        DisableAutoLineup();
        if (player.InjuredGames > 0)
            return LineupResult.Injured;
        if (player.SuspendedGames > 0)
            return LineupResult.Suspended;
        if (!IsDressed(player) && DressedCount >= MaxDressed)
            return LineupResult.RosterFull;
        // [ORIGINAL] Datei 0x40EC4–0x40EFF: Torhüter (+0x0F), Torhüterreihe gewählt, sechster Platz offen, Linksklick.
        if (!right && player.Role == PlayerRole.Goalkeeper && line == Lineup.GoalkeeperLine && Lineup.SixthOpen(grid))
            return LineupResult.SixSkaters;
        if (Lineup.FindSlot(player) is { } from)
        {
            TakeOverDressed();
            Lineup.Remove(from, grid);
            if (right)
                _dressed.Add(player.Id);
            else
                _dressed.Remove(player.Id);
            line = Lineup.LineOf(from);
            return LineupResult.TakenOut;
        }
        // [ORIGINAL] Datei 0x40F1E–0x40F7C: maßgebend sind +0x0A und +0x15, nicht die gezeichnete Zelle (dritter Verteidiger einer Reihe).
        if (IsFielded(player))
            return TakeOutWithoutCell(player, ref line, dressed: right);
        if (right)
            return IsDressed(player) ? Undress(player) : Dress(player);
        if (line is not { } l)
            return LineupResult.NoLineSelected;
        if ((player.Role == PlayerRole.Goalkeeper) != (l == Lineup.GoalkeeperLine))
            return LineupResult.WrongRole;
        foreach (var slot in Lineup.SearchSlots(l, player.Role))
        {
            if (!Lineup.IsFreeCell(slot, grid))
                continue;
            if (slot.Role == player.Role)
                return AssignToLineup(slot, player);
            // [ORIGINAL] andere Hälfte der Reihe (Datei 0x414D3–0x414ED), sonst wie AssignToLineup: eingesetzt (Datei 0x415B2).
            TakeOverDressed();
            Lineup.PlaceSkater(slot, player);
            _dressed.Add(player.Id);
            return LineupResult.Assigned;
        }
        // [ORIGINAL] A937: sechster Feldspielerplatz (Datei 0x413C9–0x414B4), eingesetzt wie sonst (Datei 0x41533/0x415B2).
        if (Lineup.TryOpenSixthSkater(l, player, grid))
        {
            TakeOverDressed();
            _dressed.Add(player.Id);
            return LineupResult.Assigned;
        }
        return LineupResult.NoRoom;
    }
}
