namespace EishockeyManager.Core;

public sealed partial class Player
{
    /// <summary>
    /// Kaderplatz +0x15 eines Spielers außerhalb der Aufstellung des Remakes (A939): die Reihe, die er zuletzt hatte, als ihn die
    /// Neuaufstellung oder die Verletzung aus seinem Platz nahm; 0 nach dem Leeren von Hand, als Ersatz der Neuaufstellung und auf
    /// einem neuen Kaderplatz. Steht der Spieler in der Aufstellung, gilt deren Platz (<see cref="Club.SlotLine"/>), dieses Feld nicht.
    /// [ORIGINAL] Datei 0x426BC schreibt +0x15 nur für ausgewählte Spieler (Reihe = Block + 1, Bit 0x80 Sturm; Ersatz 0, Datei
    /// 0x42744–0x42777, 0x427FD–0x42816); nicht Ausgewählte behalten ihr altes +0x15 (Beleg <c>k07_automatik.py</c>,
    /// <c>docs/archiv/analyse/re-abweichungen.md</c> K07). Die Verletzung (Datei 0x5C50) löscht nur +0x0A. Das Leeren eines Platzes von Hand
    /// schreibt +0x15 = 0 (Datei 0x40B69–0x40C98, Beleg <c>k07_sechster.py</c> a/b). Ein neuer Kaderplatz beginnt mit 0 (memset
    /// Datei 0x42E3A; der Kauf von einem Manager übernimmt +0x15 nicht, Datei 0x4787D–0x478CB).
    /// </summary>
    public int LastLine { get; private set; }

    internal void SetLastLine(int value) => LastLine = value;
}

public sealed partial class Club
{
    /// <summary>
    /// Kaderplatz +0x15 des Spielers (A939): Platz der Aufstellung, außerhalb der Aufstellung die zuletzt gehaltene Reihe
    /// (<see cref="Player.LastLine"/>). [ORIGINAL] Die Spielabrechnung liest +0x15 jedes Kaderplatzes, auch ohne +0x0A (Datei
    /// 0x548A8–0x548E7, <see cref="SquadSlotRules.RollPlayedLines"/>): ein Verletzter spielt seine alte Reihe ein.
    /// </summary>
    public int SlotLine(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return Lineup.SlotLine(player);
    }

    /// <summary>
    /// Zählt der Spieler als eingesetzt und aufgestellt? [ORIGINAL] Spiel, Teamwerte 0x952C und die Neun-Spieler-Regel lesen nur +0x0A ≠ 0 und
    /// +0x15 ≠ 0 des Kaderplatzes (Datei 0x09958–0x099D4, 0x388F6): Auch ein Spieler ohne eigene Zelle im Gitter spielt in seiner Reihe mit, z. B. ein
    /// dritter Verteidiger der Reihe 3 (FILE73, Manager 1: SEYLLER, DENISIUK und T.STERFLING mit +0x15 = 3).
    /// </summary>
    internal bool IsFielded(Player player) =>
        player.Available && (Lineup.Contains(player) || (player.LastLine != 0 && IsDressed(player)));

    /// <summary>
    /// Kaderplatz +0x15 für den Spielkader (<see cref="LiveSquad"/>): zu Spielbeginn und nach jedem Eingriff im Spiel gleich gelesen, damit ein Spieler
    /// ohne eigene Zelle (<see cref="IsFielded"/>) seine Reihe behält.
    /// </summary>
    internal int MatchPosition(Player player) => IsFielded(player) ? SlotLine(player) : Lineup.PositionOf(player);

    /// <summary>
    /// Klick auf einen Spieler, der eingesetzt ist und eine Reihe hat, aber keine Zelle im Gitter des Remakes (<see cref="IsFielded"/>): Er verliert
    /// seine Reihe. [ORIGINAL] Datei 0x40F61–0x41210: +0x15 = 0, gewählt wird die Reihe der Zelle, in der ihn das Gitter führt. Das ist für den dritten
    /// Verteidiger der Reihen 2–4 die nicht gezeichnete Zelle 5 (Datei 0x40478–0x404D7); ohne Zelle (vierter Verteidiger der Reihe 1,
    /// zweiter Torhüter, beide +0x15 = 1) bleibt die gewählte Reihe. Nachbildung
    /// <c>tools/reverse-engineering/abweichungen/r35_dritter_verteidiger.py</c>.
    /// </summary>
    private LineupResult TakeOutWithoutCell(Player player, ref int? line, bool dressed)
    {
        TakeOverDressed();
        if (player.LastLine is > 1 and <= Lineup.Blocks)
            line = player.LastLine - 1;
        player.SetLastLine(0);
        if (dressed)
            _dressed.Add(player.Id);
        else
            _dressed.Remove(player.Id);
        return LineupResult.TakenOut;
    }

    /// <summary>
    /// Eingriff von Hand in die Aufstellung (vor jeder Änderung, <see cref="TakeOverDressed"/>): Aufgestellte führen ihre Reihe im Platz;
    /// wer jetzt von Hand herausgenommen wird, hat danach +0x15 = 0 ([ORIGINAL] Datei 0x40B69–0x40C98).
    /// </summary>
    private void ForgetLastLinesOfLineup()
    {
        foreach (var player in Lineup.Players)
            player.SetLastLine(0);
    }

    /// <summary>
    /// Bereinigung des Tageslaufs (<c>SquadModule.CleanLineups</c>): Verletzte und Abgänge aus der Aufstellung nehmen; der Verletzte behält
    /// +0x15 (A939, [ORIGINAL] Datei 0x5C50 löscht nur +0x0A).
    /// </summary>
    internal void RemoveUnavailableFromLineup()
    {
        var before = Lineup.Positions();
        var squad = Players;
        Lineup.RemoveUnavailable(squad);
        foreach (var (player, position) in before)
            if (squad.Contains(player) && !Lineup.Contains(player))
                player.SetLastLine(position);
        MoveFieldedIntoFreeCells();
    }

    /// <summary>
    /// Eingesetzte mit Reihe, aber ohne Zelle (<see cref="IsFielded"/>, z. B. der dritte Verteidiger der Reihe 3), rücken in eine frei gewordene
    /// Zelle ihrer Reihe; die Hälfte steht danach in Kaderfolge. [ORIGINAL] Jeder Aufbau des Gitters ordnet alle Kaderplätze nach +0x15 in die erste
    /// freie Zelle ihrer Hälfte (Datei 0x40478–0x404D7), einen Torhüter nur in die Torzelle (Datei 0x4048A); +0x15 und +0x0A bleiben. Bis zum
    /// Verlassen bleibt die geleerte Zelle leer (<see cref="Lineup.OrderCells"/>). Das Remake zieht mit 0x952C (Verlassen der Aufstellung, Tageslauf) und beim Bereinigen nach, nicht
    /// beim Öffnen (AGENTS.md §4); dabei ändert sich nur die Zelle, nicht die Reihe. Nachbildung <c>r36_aufstellung_reste.py</c>, Abschnitt 5.
    /// </summary>
    internal void MoveFieldedIntoFreeCells()
    {
        var squad = Players;
        foreach (var player in squad)
            if (player.LastLine != 0 && !Lineup.Contains(player) && IsFielded(player) && Lineup.TryPlaceByLine(player, player.LastLine, squad))
                player.SetLastLine(0);
    }

    /// <summary>
    /// Verletzung im Spiel: Der Verletzte ist nicht mehr eingesetzt (<see cref="DropInjuredFromDressed"/>), seine Reihe +0x15 bleibt. [ORIGINAL] Der
    /// Aufbau des Gitters überspringt ihn (Datei 0x403FA–0x4041F): Öffnet der Manager im Halt die Aufstellung, stehen die übrigen lückenlos, und wer
    /// bisher keine Zelle hatte, z. B. der dritte Verteidiger der Reihe 3, steht schon in einer. Das gehört zum Ereignis, nicht zum Öffnen (AGENTS.md
    /// §4). Der Verletzte steht unsichtbar in der letzten Zelle seiner Hälfte (<see cref="LineupGrid.PlayerAt"/>), solange sie niemand braucht.
    /// </summary>
    internal void OnInjuredInMatch()
    {
        DropInjuredFromDressed();
        var waiting = Players.Where(p => !Lineup.Contains(p) && IsFielded(p)).Select(p => p.LastLine).ToHashSet();
        Lineup.TakeInjuredOut(waiting.Contains);
        OrderLineupCells();
    }

    /// <summary>Wie der nächste Aufbau des Gitters: Nachrücken (<see cref="MoveFieldedIntoFreeCells"/>), dann <see cref="Lineup.OrderCells"/>.</summary>
    internal void OrderLineupCells()
    {
        MoveFieldedIntoFreeCells();
        Lineup.OrderCells(Players);
    }
}

public sealed partial class Lineup
{
    /// <summary>
    /// Ordnet jede Hälfte jeder Reihe lückenlos in Kaderfolge. [ORIGINAL] Jeder Aufbau des Gitters verteilt die Kaderplätze nach +0x15 in die erste
    /// freie Zelle ihrer Hälfte (Datei 0x40478–0x404D7; Nachbildung <c>k07_sechster.py</c>, Abschnitt d): Eine geleerte Zelle bleibt nur bis zum
    /// Verlassen leer. +0x15 ändert sich nicht. Das Remake ordnet beim Verlassen und mit 0x952C, nicht beim Öffnen (AGENTS.md §4). [APPROX] Ein Torhüter
    /// in einer Feldreihe steht hinter den Feldspielern; im Original zeigt ihn das Gitter in der Torzelle oder gar nicht (Datei 0x4048A).
    /// </summary>
    internal void OrderCells(IReadOnlyList<Player> squad)
    {
        var order = squad.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i);
        for (var line = 0; line < Blocks; line++)
            foreach (var half in new[] { Formats.PlayerRole.Forward, Formats.PlayerRole.Defender })
            {
                var cells = SlotsOfLine(line, half).ToList();
                if (line == 0 && half == Formats.PlayerRole.Defender)
                    cells.Add(LineupSlot.SixthSkater);
                var players = cells.Select(c => this[c]).OfType<Player>()
                    .OrderBy(p => p.InjuredGames > 0 || p.Role == Formats.PlayerRole.Goalkeeper)
                    .ThenBy(p => order.GetValueOrDefault(p, int.MaxValue)).ToList();
                for (var i = 0; i < cells.Count; i++)
                    this[cells[i]] = i < players.Count ? players[i] : null;
            }
    }

    /// <summary>Kaderplatz +0x15: Platz dieser Aufstellung, sonst die zuletzt gehaltene Reihe (<see cref="Player.LastLine"/>).</summary>
    internal int SlotLine(Player player) => PositionOf(player) is not 0 and var position ? position : player.LastLine;

    /// <summary>Kaderplatz +0x15 der Aufgestellten.</summary>
    internal Dictionary<Player, int> Positions() => Players.Distinct().ToDictionary(p => p, PositionOf);

    /// <summary>
    /// Stellt einen Spieler mit Kaderplatz +0x15 = <paramref name="position"/> in die erste freie Zelle seiner Hälfte und ordnet sie nach
    /// Kaderplätzen (<see cref="Club.MoveFieldedIntoFreeCells"/>); false, wenn keine frei ist.
    /// </summary>
    internal bool TryPlaceByLine(Player player, int position, IReadOnlyList<Player> squad)
    {
        if (player.Role == Formats.PlayerRole.Goalkeeper)
        {
            if (position != 1 || _goalkeeper is not null)
                return false;
            _goalkeeper = player;
            return true;
        }
        var line = (position & 0x7F) - 1;
        if (line is < 0 or >= Blocks)
            return false;
        var cells = SlotsOfLine(line, (position & 0x80) != 0 ? Formats.PlayerRole.Forward : Formats.PlayerRole.Defender).ToList();
        if (position == 1)
            cells.Add(LineupSlot.SixthSkater);
        if (cells.All(c => this[c] is not null))
            return false;
        var order = squad.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i);
        var players = cells.Select(c => this[c]).OfType<Player>().Append(player).OrderBy(p => order.GetValueOrDefault(p, int.MaxValue)).ToList();
        for (var i = 0; i < cells.Count; i++)
            this[cells[i]] = i < players.Count ? players[i] : null;
        return true;
    }
}
