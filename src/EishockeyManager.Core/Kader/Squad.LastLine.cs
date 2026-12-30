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
        var position = Lineup.PositionOf(player);
        return position != 0 ? position : player.LastLine;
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

    /// <summary>Plätze der Aufgestellten vor einer Neuaufstellung oder Bereinigung (für <see cref="KeepLastLines"/>).</summary>
    private Dictionary<Player, int> LineupPositions() =>
        Lineup.Players.Distinct().ToDictionary(p => p, Lineup.PositionOf);

    /// <summary>
    /// Nach Neuaufstellung oder Bereinigung: wer seinen Platz verloren hat, behält die alte Reihe ([ORIGINAL] Datei 0x426BC schreibt
    /// nur Ausgewählte, die Verletzung Datei 0x5C50 nur +0x0A); Eingesetzte ohne Platz sind Ersatz der Neuaufstellung (+0x15 = 0,
    /// Datei 0x427FD–0x42816), wenn <paramref name="reservesZero"/>.
    /// </summary>
    private void KeepLastLines(Dictionary<Player, int> before, bool reservesZero)
    {
        foreach (var (player, position) in before)
            if (Players.Contains(player) && !Lineup.Contains(player))
                player.SetLastLine(position);
        if (!reservesZero)
            return;
        foreach (var player in Dressed)
            if (!Lineup.Contains(player))
                player.SetLastLine(0);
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
        var before = LineupPositions();
        Lineup.RemoveUnavailable(Players);
        KeepLastLines(before, reservesZero: false);
    }
}
