using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Aufstellung während eines Live-Spiels (Eingriff über Kopf/Logo B3; <c>docs/archiv/analyse/re-livespiel.md</c>
/// §10 und §15). Die Aufstellung 0x40364 bekommt im Spiel als Kennwert DGROUP 0x2D6 + Manager (≠ 0) und prüft ihn an acht
/// Stellen; ohne Kennwert gelten die Regeln von <see cref="ClickPlayer"/>.
/// <list type="bullet">
/// <item>[ORIGINAL] Datei 0x41287–0x4129E: Im Spiel lässt sich nur aufstellen, wer eingesetzt ist (+0x0A ≠ 0). Ein nicht Eingesetzter
///   bleibt mit beiden Tasten unverändert, ohne Meldung. Eingesetzt sind die vor dem Spiel Eingesetzten; wer im Spiel herausgenommen
///   wird, bleibt es und lässt sich wieder aufstellen.</item>
/// <item>[ORIGINAL] Datei 0x40E2A: die Grenze „22 eingesetzte Spieler“ prüft das Original nur außerhalb des Spiels; im Spiel kommt
///   niemand hinzu, sie wird also nie überschritten.</item>
/// <item>[ORIGINAL] Datei 0x4115F–0x4116F (Kaderliste) und 0x40CFD (Platz leeren): Ein aus seinem Platz genommener Spieler bleibt
///   im Spiel eingesetzt (+0x0A = Kennwert ≠ 0 → 1).</item>
/// <item>[ORIGINAL] Datei 0x40F35–0x40F42: im Spiel geht die rechte Taste nicht in den Ein-/Aussetz-Zweig 0x40F45, sondern in den
///   Aufstellweg 0x41273; dort Datei 0x41287–0x4129E: ein eingesetzter Aufgestellter (+0x0A ≠ 0, +0x15 ≠ 0) bleibt im Spiel
///   unverändert. Rechtsklick auf einen Aufgestellten ändert also nichts, Rechtsklick auf einen eingesetzten Reservisten stellt ihn
///   wie der Linksklick in die gewählte Reihe.</item>
/// <item>[ORIGINAL] Datei 0x4135E und 0x413E8 reichen den Kennwert an das Aufstellen 0x41533 weiter: im Spiel bekommt ein neu
///   Aufgestellter ohne Kennzeichen „hat gespielt“ (Spielerfeld +0x1A Bit 7) das Kennzeichen und sofort ein Spiel im
///   laufenden Wettbewerb (+0x06 + k, +0x1C + 2k nach DGROUP 0xD0C2, Datei 0x415B7–0x41622). [ORIGINAL] S07 (A898): Das Remake zählt
///   ebenso sofort (<see cref="MatchEngine.CountPlacedInMatch"/>; die Aufgestellten beim Spielbeginn vor den Minuten, Datei 0x5494C,
///   <c>MatchEngine.LiveCredit.cs</c>); wer danach herausgenommen wird, behält sein Spiel.</item>
/// <item>A808: [ORIGINAL] Datei 0x40DAF–0x40E2A: ein Spieler auf der Strafbank (Status +0x09 &amp; 3 = 1, Datei 0x35C02) ergibt für
///   beide Tasten nur die Meldung „Spieler ist“ / „Gesperrt.“ (<see cref="LineupResult.Suspended"/>, Abfrage
///   <see cref="MatchEngine.PenaltyBoxMinutes"/>); er bleibt draußen, bis die Strafbank ihn freigibt.</item>
/// <item>[ORIGINAL] (A937): Der sechste Feldspielerplatz gilt im Spiel wie außerhalb. Die Abweisung „Schon 6 Feldspieler / auf
///   dem Eis !“ (Datei 0x40EC4–0x40EFF: Torhüter, Torhüterreihe, Platz offen, linke Taste) prüft den Kennwert nicht, und das Öffnen
///   (Datei 0x413C9–0x414B4) reicht ihn nur an das Aufstellen 0x41533 weiter (Datei 0x413E8). Danach zählt die Neuzählung 0x38A36
///   den sechsten Feldspieler über +0x15 = 1 als dritten Verteidiger der Reihe 1 (<see cref="MatchEngine.RecountSkaters"/>).</item>
/// <item>[ORIGINAL] A678: Bei Rechtsklick ohne gewählte Reihe meldet das Original nichts (Meldung „Keine Reihe“ nur für die
///   linke Taste, Datei 0x40E63; rechts Datei 0x4127E–0x41284). Die Art-Prüfung „Der darf da / nicht rein !“ gilt nur für die linke
///   Taste (Datei 0x40E63–0x40EB9); rechts geht es ohne sie in den Aufstellweg 0x41273 (Datei 0x40F35–0x40F42): Verteidiger ins freie
///   Tor, Torhüter in eine Feldzelle, Stürmer in der Torreihe still nichts (<see cref="Lineup.PlaceInMatchRight"/>, Beleg
///   <c>abgleich/a899_spiel.py</c>, <c>a899_tor.py</c>; FILE89 → FILE90 MAYR „TW 4“). Passt die Art, wie beim Linksklick.</item>
/// <item>[ORIGINAL] „Automatisch aufstellen“ ist während der Spiele aus: Nach den Managerzügen sichert der Tageslauf 0x375 + 2 · Manager für alle
///   Manager nach 0x376 + 2 · Manager und setzt es auf 0 (Datei 0x54FCE–0x54FE8), vor den nächsten Zügen kommt es zurück (0x54D8C–0x54D9A,
///   0x552F9–0x55307). Ein Eingriff findet deshalb 0 vor, schreibt nichts und meldet nichts (Datei 0x40ACF, 0x40DD5). Im Remake hält
///   <see cref="Manager.AutoLineupEnabled"/> durchgehend den gesicherten Wert; die Wege im Spiel fassen ihn nicht an. So steht er auch in jedem
///   Spielstand und Rückfallpunkt.</item>
/// </list>
/// </summary>
public sealed partial class Club
{
    /// <summary>
    /// Klick auf einen Spieler der Kaderliste im Spiel (siehe Klasse; ohne Spiel <see cref="ClickPlayer"/>, dort auch
    /// <paramref name="grid"/>).
    /// </summary>
    internal LineupResult ClickPlayerInMatch(Player player, ref int? line, bool right, LineupGrid? grid = null)
    {
        if (!Players.Contains(player))
            return LineupResult.NotInSquad;
        if (player.InjuredGames > 0)
            return LineupResult.Injured;
        if (player.SuspendedGames > 0)
            return LineupResult.Suspended;
        // A808: [ORIGINAL] Status 1 (Strafbank, +0x09 Bit 0) meldet nur „Gesperrt.“ und bricht ab (Datei 0x40DAF–0x40E2A).
        if (MatchEngine.PenaltyBoxMinutes(this, player) > 0)
            return LineupResult.Suspended;
        // [ORIGINAL] Datei 0x40EC4–0x40EFF, ohne Blick auf den Kennwert (siehe Klasse).
        if (!right && player.Role == PlayerRole.Goalkeeper && line == Lineup.GoalkeeperLine && Lineup.SixthOpen(grid))
            return LineupResult.SixSkaters;
        if (Lineup.FindSlot(player) is { } from)
        {
            if (right)
                return LineupResult.Unchanged; // [ORIGINAL] Datei 0x41287–0x4129E
            TakeOverDressed();
            Lineup.Remove(from, grid);
            _dressed.Add(player.Id); // [ORIGINAL] Datei 0x4115F: +0x0A = Kennwert ≠ 0
            line = Lineup.LineOf(from);
            return LineupResult.TakenOut;
        }
        // [ORIGINAL] Datei 0x40F1E–0x40F7C bzw. 0x41287–0x4129E: ebenso ein Aufgestellter ohne gezeichnete Zelle (+0x0A und +0x15 ≠ 0).
        if (IsFielded(player))
            return right ? LineupResult.Unchanged : TakeOutWithoutCell(player, ref line, dressed: true);
        if (line is not { } l)
            return right ? LineupResult.Unchanged : LineupResult.NoLineSelected;
        var fits = (player.Role == PlayerRole.Goalkeeper) == (l == Lineup.GoalkeeperLine);
        if (!fits && !right)
            return LineupResult.WrongRole; // A678: [ORIGINAL] Art-Prüfung nur für die linke Taste (Datei 0x40E63–0x40EB9)
        // [ORIGINAL] Datei 0x41287–0x4129E: Im Spiel endet der Aufstellweg 0x41273 beider Tasten hier, wenn der Spieler nicht eingesetzt ist.
        if (!IsDressed(player))
            return LineupResult.Unchanged;
        TakeInjuredOut();
        if (!fits)
            return PlaceInMatchRight(player, l, grid);
        foreach (var slot in Lineup.SearchSlots(l, player.Role))
        {
            if (!Lineup.IsFreeCell(slot, grid))
                continue;
            // [ORIGINAL] Datei 0x41533: Platz +0x15 und eingesetzt +0x0A = 1, ohne Grenze 22 (Datei 0x40E2A); andere Hälfte der
            // Reihe wie beim Linksklick (Datei 0x414D3, A683).
            TakeOverDressed();
            if (!(slot.Role == player.Role ? Lineup.Assign(slot, player) : Lineup.PlaceSkater(slot, player)))
                return LineupResult.WrongRole;
            _dressed.Add(player.Id);
            MatchEngine.CountPlacedInMatch(this, player); // S07: [ORIGINAL] Datei 0x415B7–0x41622, sofort
            return LineupResult.Assigned;
        }
        // [ORIGINAL] A937: sechster Feldspielerplatz (Datei 0x413C9–0x414B4), Kennwert an 0x41533 (Datei 0x413E8): eingesetzt.
        if (Lineup.TryOpenSixthSkater(l, player, grid))
        {
            TakeOverDressed();
            _dressed.Add(player.Id);
            MatchEngine.CountPlacedInMatch(this, player); // S07
            return LineupResult.Assigned;
        }
        return LineupResult.NoRoom;
    }

    /// <summary>
    /// Vor dem Aufstellen im Spiel: Der Platz eines im Spiel Verletzten ist frei (<see cref="LineupGrid.PlayerAt"/>). Er selbst behält seine
    /// alte Reihe +0x15 (<see cref="Player.LastLine"/>) und ist nicht mehr eingesetzt ([ORIGINAL] Datei 0x5C50 löscht nur +0x0A).
    /// </summary>
    private void TakeInjuredOut()
    {
        if (!Lineup.HasInjured)
            return;
        TakeOverDressed();
        foreach (var (injured, line) in Lineup.TakeInjuredOut())
            injured.SetLastLine(line);
    }

    /// <summary>
    /// A678: Rechtsklick im Spiel auf einen Nichtaufgestellten, dessen Art nicht zur gewählten Reihe passt (Torhüter in eine Feldreihe,
    /// Feldspieler in die Torhüterreihe): ohne Art-Prüfung in den Aufstellweg (<see cref="Lineup.PlaceInMatchRight"/>); aufgestellt wie
    /// sonst im Spiel (eingesetzt, sofort gezählt, Datei 0x41533).
    /// </summary>
    private LineupResult PlaceInMatchRight(Player player, int line, LineupGrid? grid)
    {
        switch (Lineup.PlaceInMatchRight(line, player, grid))
        {
            case RightClickPlacement.Ignored:
                return LineupResult.Unchanged;
            case RightClickPlacement.NoRoom:
                return LineupResult.NoRoom;
        }
        TakeOverDressed();
        _dressed.Add(player.Id);
        MatchEngine.CountPlacedInMatch(this, player); // S07: [ORIGINAL] Datei 0x415B7–0x41622, sofort
        return LineupResult.Assigned;
    }

    /// <summary>Platz leeren im Spiel: der Spieler bleibt eingesetzt ([ORIGINAL] Datei 0x40CFD); Gitter wie <see cref="ClearLineupSlot"/>.</summary>
    internal void ClearLineupSlotInMatch(LineupSlot slot, LineupGrid? grid = null)
    {
        if ((grid?.PlayerAt(Lineup, slot) ?? Lineup[slot]) is not { } player)
            return;
        TakeOverDressed();
        Lineup.Clear(slot, grid);
        _dressed.Add(player.Id);
    }
}

/// <summary>Ergebnis von <see cref="Lineup.PlaceInMatchRight"/>.</summary>
internal enum RightClickPlacement
{
    Placed,
    NoRoom,
    Ignored,
}

/// <summary>
/// A678: Aufstellweg der rechten Taste im Spiel ohne Art-Prüfung. [ORIGINAL] Im Spiel (Kennwert DGROUP 0x2D6 + Manager ≠ 0) geht
/// das Mausereignis 3 an der Art-Prüfung „Der darf da / nicht rein !“ vorbei (nur Ereignis 1, Datei 0x40E63–0x40EB9) in den Aufstellweg
/// 0x41273 (Datei 0x40F35–0x40F42). Dort zählt nur die Rollengruppe 0x04180 (Datei 0x412A1–0x412C2), und 0x41533 schreibt +0x15 nach
/// der Zelle (Datei 0x41569–0x415AB: Torreihe 1, sonst Reihe + 1, Sturmzellen 0–2 mit Bit 7). Beleg
/// <c>tools/reverse-engineering/abgleich/a899_spiel.py</c> und <c>a899_tor.py</c>; DOSBox Nr. 4 (FILE89 → FILE90,
/// MAYR „TW 4“, Bild <c>file90_3</c>).
/// <list type="bullet">
/// <item>Feldspieler in die Torhüterreihe: Stürmer still nichts; Verteidiger in die Torzelle <c>[bp−0x2A]</c>, falls frei, sonst
///   „Kein / Platz mehr !“; +0x15 = 1. Das Remake führt ihn wie das Original nach dem nächsten Aufbau (Datei 0x40478: Feldspieler nach
///   +0x15 in die Abwehrhälfte der Reihe 1) auf dem ersten freien Abwehrplatz der Reihe 1, sonst auf dem sechsten Platz
///   (<see cref="GoalieStandIn"/>, A672). [APPROX] Sind beide belegt, hat das Remake keinen vierten Platz mit +0x15 = 1 („Kein / Platz
///   mehr !“; im Original zählt die Neuzählung dann vier Verteidiger, Datei 0x9B42).</item>
/// <item>Torhüter in eine Feldreihe: erst die Abwehrzellen 3–4 (+0x15 = Reihe + 1), dann die Sturmzellen 0–2 (+0x15 = 0x80 | Reihe + 1),
///   in Reihe 1 bei voller Reihe, leerer Torzelle und geschlossenem sechstem Platz Zelle 5 (+0x15 = 1, Datei 0x413C9–0x414B4); sonst
///   „Kein / Platz mehr !“. Die Spielrechnung nimmt ihn nur mit +0x15 = 1 als Torhüter (Datei 0x9966–0x999A), sonst als Feldspieler
///   seiner Zelle (<c>RechtsklickSpielrechnungTests</c>).</item>
/// </list>
/// </summary>
public sealed partial class Lineup
{
    /// <summary>Hält noch ein Verletzter seinen Platz?</summary>
    internal bool HasInjured => Players.Any(p => p.InjuredGames > 0);

    /// <summary>
    /// Leert die Plätze der Verletzten; das Gitter zeigt sie schon leer (<see cref="LineupGrid.PlayerAt"/>). Liefert sie mit ihrer Reihe
    /// +0x15.
    /// </summary>
    internal IReadOnlyList<(Player Player, int Line)> TakeInjuredOut()
    {
        var injured = Players.Where(p => p.InjuredGames > 0).Select(p => (Player: p, Line: PositionOf(p))).ToList();
        foreach (var (player, _) in injured)
            Remove(player);
        return injured;
    }

    internal RightClickPlacement PlaceInMatchRight(int line, Player player, LineupGrid? grid)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (line == GoalkeeperLine)
        {
            if (player.Role == PlayerRole.Forward)
                return RightClickPlacement.Ignored; // [ORIGINAL] Datei 0x412B6–0x412C2
            if (!IsFreeCell(LineupSlot.Goalkeeper, grid))
                return RightClickPlacement.NoRoom;
            foreach (var slot in SlotsOfLine(0, PlayerRole.Defender))
            {
                if (IsFreeCell(slot, grid))
                {
                    this[slot] = player;
                    grid?.ShowInGoal(slot, player);
                    return RightClickPlacement.Placed;
                }
            }
            if (_sixthSkater is not null)
                return RightClickPlacement.NoRoom; // [APPROX] siehe Klasse
            _sixthSkater = player;
            grid?.ShowInGoal(LineupSlot.SixthSkater, player);
            return RightClickPlacement.Placed;
        }
        foreach (var slot in SlotsOfLine(line, PlayerRole.Defender).Concat(SlotsOfLine(line, PlayerRole.Forward)))
        {
            if (IsFreeCell(slot, grid))
            {
                this[slot] = player;
                return RightClickPlacement.Placed;
            }
        }
        // [ORIGINAL] Datei 0x413C9–0x414B4: Zelle 5 nur in Reihe 1, Kennzeichen [bp−0xE] = 0, Torzelle leer – ohne Blick auf die Art.
        if (line != 0 || _goalkeeper is not null || _sixthSkater is not null || SixthOpen(grid)
            || grid?.ShowsInGoal(this, out _) == true
            || grid?.SixthShownAt is { } shown && grid.ShowsSixthAt(this, shown))
            return RightClickPlacement.NoRoom;
        _sixthSkater = player;
        if (grid is not null)
            grid.SixthOpen = true;
        return RightClickPlacement.Placed;
    }
}

/// <summary>
/// A678: Anzeige im Live-Gitter. [ORIGINAL] Der Aufstellweg 0x41273 legt den Verteidiger, den die rechte Taste in die
/// Torhüterreihe stellt, in die Torzelle <c>[bp−0x2A]</c> des Gitters (Datei 0x41569–0x415AB; DOSBox Nr. 4, Bild
/// <c>file90_3</c>: „TW 4“). Die Zelle ist damit belegt – ein Torhüter danach (linke Taste) bekommt „Kein / Platz mehr !“, Zelle 5
/// öffnet nicht (Datei 0x413C9–0x414B4: Torzelle leer) –, bis der nächste Aufbau (Datei 0x40478) Feldspieler nach +0x15 in die
/// Abwehrhälfte der Reihe 1 ordnet (Bild <c>file90_4</c>: Torplatz leer). Das Remake führt ihn auf dem Abwehrplatz bzw. sechsten Platz
/// (<see cref="Lineup.PlaceInMatchRight"/>) und hält nur die Anzeige im Gitter, wie <see cref="SixthShownAt"/>.
/// [APPROX] Steht er im Remake auf einem Abwehrplatz der Reihe 1, zeigt das Gitter diese Zelle leer, sie bleibt aber belegt (im
/// Original ist sie frei; ein weiterer Verteidiger dort hätte nach dem Aufbau drei mit +0x15 = 1 in Reihe 1).
/// </summary>
public sealed partial class LineupGrid
{
    private (LineupSlot Slot, Player Player)? _inGoal;

    /// <summary>Platz der Aufstellung, dessen Feldspieler das Gitter in der Torzelle zeigt (A678), sonst null.</summary>
    public LineupSlot? ShownInGoalFrom => _inGoal?.Slot;

    internal void ShowInGoal(LineupSlot slot, Player player) => _inGoal = (slot, player);

    internal void ForgetInGoal() => _inGoal = null;

    /// <summary>Gilt die Anzeige in der Torzelle noch (er steht weiter auf seinem Platz, kein Torhüter)?</summary>
    internal bool ShowsInGoal(Lineup lineup, out LineupSlot slot)
    {
        slot = default;
        if (_inGoal is not { } shown)
            return false;
        if (lineup.Goalkeeper is not null || !ReferenceEquals(lineup[shown.Slot], shown.Player))
        {
            _inGoal = null;
            return false;
        }
        slot = shown.Slot;
        return true;
    }
}
