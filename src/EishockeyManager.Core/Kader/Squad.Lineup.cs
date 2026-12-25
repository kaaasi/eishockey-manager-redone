using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Platz in der Aufstellung: Block 0–3 mit drei Stürmern und zwei Verteidigern, dazu der Torhüter und der sechste Feldspielerplatz
/// in der Abwehrhälfte von Block 0 (<see cref="SixthSkater"/>).
/// </summary>
public readonly record struct LineupSlot(int Block, PlayerRole Role, int Index)
{
    public static LineupSlot Goalkeeper => new(0, PlayerRole.Goalkeeper, 0);

    /// <summary>
    /// Sechster Feldspielerplatz (A937): dritter Platz der Abwehrhälfte in Reihe 1. [ORIGINAL] Das Gitter der Aufstellung hat je
    /// Reihe sechs Zellen, die Abwehrhälfte die Zellen 3–5 (Datei 0x40478–0x404D7: Einordnen nach +0x15 in die erste freie Zelle der
    /// Hälfte); sichtbar und belegbar ist Zelle 5 nur in Reihe 1 ohne Torhüter (Datei 0x404E8–0x404FD, 0x412CF–0x412DB, 0x413E8).
    /// Kaderplatz +0x15 = 1 wie die übrigen Verteidiger der Reihe 1 (<see cref="LiveSquad.PositionOf"/>).
    /// </summary>
    public static LineupSlot SixthSkater => new(0, PlayerRole.Defender, Lineup.DefendersPerBlock);

    /// <summary>Ist das der <see cref="SixthSkater"/>-Platz?</summary>
    public bool IsSixthSkater => this == SixthSkater;

    /// <summary>
    /// <see cref="All"/> mit dem sechsten Feldspielerplatz zuerst: zum Leeren aller Plätze, damit der sechste Feldspieler nicht in einen
    /// eben geleerten Abwehrplatz nachrückt (<see cref="Lineup.Clear"/>).
    /// </summary>
    public static IEnumerable<LineupSlot> ClearOrder => All.OrderByDescending(s => s.IsSixthSkater);

    public static LineupSlot Forward(int block, int index) => new(block, PlayerRole.Forward, index);

    public static LineupSlot Defender(int block, int index) => new(block, PlayerRole.Defender, index);

    /// <summary>
    /// Alle 22 Plätze: je Block erst die Stürmer, dann die Verteidiger (in Block 0 danach der <see cref="SixthSkater"/>), zuletzt der
    /// Torhüter.
    /// </summary>
    public static IEnumerable<LineupSlot> All
    {
        get
        {
            for (var b = 0; b < Lineup.Blocks; b++)
            {
                for (var i = 0; i < Lineup.ForwardsPerBlock; i++)
                    yield return Forward(b, i);
                for (var i = 0; i < Lineup.DefendersPerBlock; i++)
                    yield return Defender(b, i);
                if (b == 0)
                    yield return SixthSkater;
            }
            yield return Goalkeeper;
        }
    }
}

public sealed partial class SquadModule
{
    /// <summary>
    /// Bereinigung gehört zur Simulation; Ansichten dürfen weder Kader noch Aufstellung verändern. Managervereine stellt
    /// mit der Einstellung „automatisch aufstellen“ der Tageslauf neu auf (<see cref="ApplyAutoLineups"/>).
    /// </summary>
    internal void CleanLineups()
    {
        foreach (var club in _game.Clubs)
        {
            club.RemoveUnavailableFromLineup();
            if (!_game.Seasons.IsClubManaged(club.Index))
                club.Lineup.FillGaps(club.Players);
        }
    }
}

/// <summary>
/// Aufstellung wie im Original: vier Blöcke (3 Stürmer, 2 Verteidiger) und ein Torhüter (TW).
/// Ein Spieler steht höchstens auf einem Platz; Plätze nehmen nur Spieler der passenden Art an.
/// </summary>
public sealed partial class Lineup
{
    public const int Blocks = 4;
    public const int ForwardsPerBlock = 3;
    public const int DefendersPerBlock = 2;

    /// <summary>
    /// Blöcke, die die Auto-Aufstellung füllt. Im Video bleibt Block 4 bei 8 Verteidigern und
    /// 10 Stürmern leer (zwei Verteidiger und ein Stürmer auf RESERVE).
    /// </summary>
    public const int AutoBlocks = 3;

    private readonly Player?[,] _forwards = new Player?[Blocks, ForwardsPerBlock];
    private readonly Player?[,] _defenders = new Player?[Blocks, DefendersPerBlock];
    private Player? _goalkeeper;
    private Player? _sixthSkater;

    /// <summary>Spieler auf dem sechsten Feldspielerplatz (<see cref="LineupSlot.SixthSkater"/>).</summary>
    public Player? SixthSkater => _sixthSkater;

    /// <summary>
    /// Feldspieler im Tor. [ORIGINAL] A672: Ohne freien Torhüter schreibt die Auto-Aufstellung dem Feldspieler aus der Torhütersuche
    /// +0x15 = 1 (Datei 0x42718–0x42777): er steht in der Abwehrhälfte der Reihe 1. [ORIGINAL] Das Original unterscheidet ihn
    /// nicht von einem dritten Verteidiger der Reihe 1 (Gitteraufbau nach +0x15, Datei 0x40478–0x404D7); er steht deshalb auf dem
    /// sechsten Feldspielerplatz (<see cref="LineupSlot.SixthSkater"/>), solange kein Torhüter aufgestellt ist.
    /// </summary>
    public Player? GoalieStandIn => _goalkeeper is null ? _sixthSkater : null;

    /// <summary>A672: Feldspieler aus der Torhütersuche der Auto-Aufstellung auf den sechsten Feldspielerplatz (+0x15 = 1).</summary>
    internal void PlaceGoalieStandIn(Player player) => _sixthSkater = player;

    /// <summary>
    /// Ist der sechste Feldspielerplatz offen (drei Abwehrplätze in Reihe 1)? [ORIGINAL] Kennzeichen <c>[bp−0xE]</c> des
    /// Aufstellungsbildschirms: beim Aufbau gesetzt, wenn Reihe 1 sechs Spieler hat und die Torhüterzelle leer ist (Datei
    /// 0x404E8–0x404FD), beim Öffnen durch einen Klick (Datei 0x414B4), gelöscht beim Leeren eines Platzes der Abwehrhälfte (Datei
    /// 0x40B69–0x40C98, 0x41032–0x41049). [ORIGINAL] A971: Die Vereinsaufstellung führt es als Bildschirmzustand
    /// (<see cref="LineupGrid"/>, Beleg <c>k07_sechster.py</c>). Dieser Wert ist die Ableitung aus dem Zustand (Platz belegt, kein
    /// Torhüter) für Aufrufe ohne Gitter. [APPROX] Die Nationalaufstellung (<c>CupsNational.Lineup.cs</c>, außerhalb der Dateigrenze
    /// der) nutzt weiter die Ableitung; verschieden nur, wenn in Reihe 1 nach dem Öffnen ein Stürmer
    /// herausgenommen wird (Original: Kennzeichen 0, Spieler in der Sturmzelle; Remake: offen).
    /// </summary>
    public bool SixthSkaterOpen => _sixthSkater is not null && _goalkeeper is null;

    /// <summary>Kaderplatz +0x15 des Spielers: Platz der Aufstellung (<see cref="LiveSquad.PositionOf"/>), sonst 0 (Reserve).</summary>
    public int PositionOf(Player player) => FindSlot(player) is { } slot ? LiveSquad.PositionOf(slot) : 0;

    public Player? this[LineupSlot slot]
    {
        get => slot.Role switch
        {
            PlayerRole.Goalkeeper => _goalkeeper,
            PlayerRole.Defender when slot.IsSixthSkater => _sixthSkater,
            PlayerRole.Defender => _defenders[slot.Block, slot.Index],
            _ => _forwards[slot.Block, slot.Index],
        };
        private set
        {
            switch (slot.Role)
            {
                case PlayerRole.Goalkeeper: _goalkeeper = value; break;
                case PlayerRole.Defender when slot.IsSixthSkater: _sixthSkater = value; break;
                case PlayerRole.Defender: _defenders[slot.Block, slot.Index] = value; break;
                default: _forwards[slot.Block, slot.Index] = value; break;
            }
        }
    }

    public Player? Goalkeeper => _goalkeeper;

    /// <summary>Alle aufgestellten Spieler.</summary>
    public IEnumerable<Player> Players => LineupSlot.All.Select(s => this[s]).OfType<Player>();

    /// <summary>Anzahl der aufgestellten Spieler.</summary>
    public int Count => Players.Count();

    public bool Contains(Player player) => FindSlot(player) is not null;

    public LineupSlot? FindSlot(Player player)
    {
        foreach (var slot in LineupSlot.All)
            if (ReferenceEquals(this[slot], player))
                return slot;
        return null;
    }

    /// <summary>Spieler eines Blocks (Stürmer und Verteidiger).</summary>
    public IEnumerable<Player> Block(int block)
    {
        for (var i = 0; i < ForwardsPerBlock; i++)
            if (_forwards[block, i] is { } f)
                yield return f;
        for (var i = 0; i < DefendersPerBlock; i++)
            if (_defenders[block, i] is { } d)
                yield return d;
    }

    /// <summary>Darf der Spieler auf diesen Platz? Nur passende Art und nur einsatzfähige Spieler.</summary>
    public static bool Fits(LineupSlot slot, Player player) => player.Role == slot.Role && player.Available;

    /// <summary>
    /// Setzt einen Spieler auf einen Platz. Steht er schon woanders, tauscht er mit dem bisherigen
    /// Inhaber des Zielplatzes (sofern dieser dort hinpasst), sonst wird sein alter Platz frei.
    /// </summary>
    internal bool Assign(LineupSlot slot, Player player)
    {
        if (!Fits(slot, player))
            return false;
        var previous = FindSlot(player);
        var occupant = this[slot];
        if (previous is { } p)
            this[p] = occupant is not null && Fits(p, occupant) ? occupant : null;
        this[slot] = player;
        if (previous is { } q && this[q] is null)
            MoveSixthSkaterInto(q);
        return true;
    }

    internal void Clear(LineupSlot slot)
    {
        this[slot] = null;
        MoveSixthSkaterInto(slot);
    }

    /// <summary>
    /// Ein Abwehrplatz der Reihe 1 ist frei geworden: der sechste Feldspieler rückt hinein, der sechste Platz schließt. [ORIGINAL]
    /// Datei 0x40B95–0x40B9B (Platz geleert) und 0x41043–0x41049 (aus der Kaderliste herausgenommen): Zelle 5 wandert in die frei
    /// gewordene Zelle, <c>[bp−0xE]</c> = 0; +0x15 bleibt 1. Ohne offenen Platz baut der nächste Aufbau das Gitter nach +0x15 in
    /// Kaderfolge neu (Datei 0x40478), auch dann rückt der dritte Spieler der Abwehrhälfte in die freie Zelle.
    /// [ORIGINAL] A972: Leert man in Reihe 1 bei offenem Platz einen Sturmplatz, zeigt das Original den sechsten Feldspieler in der
    /// Sturmzelle (Datei 0x40B95 für jede Zelle der Reihe 1), sein +0x15 bleibt Abwehr; das führt das Gitter des Bildschirms
    /// (<see cref="Clear(LineupSlot, LineupGrid?)"/>), der Spieler bleibt auf dem sechsten Platz.
    /// </summary>
    private void MoveSixthSkaterInto(LineupSlot freed)
    {
        if (_sixthSkater is null || freed.Role != PlayerRole.Defender || freed.Block != 0 || freed.IsSixthSkater
            || this[freed] is not null)
            return;
        this[freed] = _sixthSkater;
        _sixthSkater = null;
    }

    /// <summary>
    /// Öffnet den sechsten Feldspielerplatz für einen Feldspieler (A937). [ORIGINAL] Datei 0x413C9–0x414B4: nur nach dem
    /// zweiten vergeblichen Versuch (beide Hälften der Reihe voll), nur in Reihe 1, nur wenn der Platz nicht schon offen ist
    /// (<c>[bp−0xE]</c> = 0) und die Torhüterzelle leer ist (<c>[bp−0x2A]</c> = 0); dann Zelle 5 (x 0x12A, y 0x2A) und die Abwehrhälfte
    /// mit drei Zellen neu zeichnen. Die Art des Spielers zählt nicht: auch ein Stürmer kommt dorthin (+0x15 = 1, Abwehr).
    /// </summary>
    /// <returns>false, wenn der Platz nicht geöffnet werden kann.</returns>
    internal bool TryOpenSixthSkater(int line, Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (line != 0 || player.Role == PlayerRole.Goalkeeper || _goalkeeper is not null || _sixthSkater is not null || !player.Available)
            return false;
        foreach (var slot in SlotsOfLine(0, PlayerRole.Forward).Concat(SlotsOfLine(0, PlayerRole.Defender)))
            if (this[slot] is null)
                return false;
        Remove(player);
        _sixthSkater = player;
        return true;
    }

    /// <summary>
    /// Reihe des Torhüterplatzes bei der Auswahl nach Reihe (im Original Block 4 neben den Reihen 0–3, Datei 0x40E8F);
    /// gleich <see cref="NationalCoach.GoalkeeperLine"/>.
    /// </summary>
    public const int GoalkeeperLine = Blocks;

    /// <summary>
    /// Plätze einer Reihe für eine Art in der Reihenfolge der Suche des Originals (Datei 0x412C9–0x41386): Sturm Plätze 0–2,
    /// Abwehr 3–4, in der Torhüterreihe nur der Torhüterplatz.
    /// </summary>
    public static IEnumerable<LineupSlot> SlotsOfLine(int line, PlayerRole role)
    {
        if (line == GoalkeeperLine)
        {
            yield return LineupSlot.Goalkeeper;
            yield break;
        }
        var count = role == PlayerRole.Forward ? ForwardsPerBlock : DefendersPerBlock;
        for (var i = 0; i < count; i++)
            yield return role == PlayerRole.Forward ? LineupSlot.Forward(line, i) : LineupSlot.Defender(line, i);
    }

    /// <summary>
    /// Plätze, die ein Klick in Reihe <paramref name="line"/> nacheinander versucht (A683, A490). [ORIGINAL] Datei 0x412A1–0x41386:
    /// erst die eigene Hälfte (Sturm Plätze 0–2, Abwehr 3–4); ist sie voll, Hälfte = 3 − Hälfte und ein zweiter Versuch (Datei
    /// 0x414D3–0x414ED): Ein Stürmer kommt auf einen freien Verteidigerplatz und umgekehrt. Die Torhüterreihe hat keine andere
    /// Hälfte (Datei 0x413C0). Der sechste Feldspielerplatz in Reihe 1 ist nie ein freier Platz der Suche: offen ist er nur belegt
    /// (<see cref="SixthSkaterOpen"/>), geöffnet wird er erst nach beiden Versuchen (<see cref="TryOpenSixthSkater"/>).
    /// </summary>
    public static IEnumerable<LineupSlot> SearchSlots(int line, PlayerRole role)
    {
        var own = SlotsOfLine(line, role);
        if (line == GoalkeeperLine || role == PlayerRole.Goalkeeper)
            return own;
        return own.Concat(SlotsOfLine(line, role == PlayerRole.Forward ? PlayerRole.Defender : PlayerRole.Forward));
    }

    /// <summary>
    /// Setzt einen Feldspieler auf einen freien Feldspielerplatz, auch der anderen Art (andere Hälfte der Reihe, Datei 0x414D3;
    /// im Original bestimmt +0x15 den Platz, nicht die Rolle). Steht er schon woanders, wird sein alter Platz frei.
    /// </summary>
    /// <returns>false bei besetztem Platz, Torhüter auf einer Seite oder nicht einsatzfähigem Spieler.</returns>
    internal bool PlaceSkater(LineupSlot slot, Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (slot.Role == PlayerRole.Goalkeeper || player.Role == PlayerRole.Goalkeeper || !player.Available || this[slot] is not null)
            return false;
        Remove(player);
        this[slot] = player;
        return true;
    }

    /// <summary>Reihe eines Platzes (0–3, Torhüter <see cref="GoalkeeperLine"/>).</summary>
    public static int LineOf(LineupSlot slot) => slot.Role == PlayerRole.Goalkeeper ? GoalkeeperLine : slot.Block;

    /// <summary>
    /// Setzt einen Spieler ohne Prüfung der Art auf einen Platz (automatische Aufstellung, Ausweichrollen Datei 0x42838:
    /// im Original bestimmt +0x15 den Platz, nicht die Rolle).
    /// </summary>
    internal void Place(LineupSlot slot, Player player) => this[slot] = player;

    internal void Remove(Player player)
    {
        if (FindSlot(player) is { } slot)
            Clear(slot);
    }

    internal void ClearAll()
    {
        foreach (var slot in LineupSlot.All)
            this[slot] = null;
    }

    /// <summary>
    /// Auto-Aufstellung („A“): bester Torhüter, dann je Block die stärksten freien Verteidiger und Stürmer.
    /// [ORIGINAL] A165: Für Managervereine folgt nach dem Kaderaufbau die Neuaufstellung 0x426BC (Spielvorbereitung 0x28165, Aufruf
    /// Datei 0x2A067; 0x426BC setzt zuerst +0x0A aller 29 Plätze auf 0, Datei 0x426E7–0x42706), das Ergebnis hängt also nicht von
    /// dieser Reihenfolge ab (Beleg `k07_automatik.py`). [REMAKE] Computervereine: Ergänzung des Remakes – das Original führt für
    /// sie keine Kaderplätze (Sätze nur für die Manager 0–3, Markt 4, Bundestrainer 5); Reihenfolge nach Spielwert (Stärke und
    /// Energie).
    /// </summary>
    internal void AutoFill(IEnumerable<Player> squad, int blocks = AutoBlocks)
    {
        ClearAll();
        FillGaps(squad, blocks);
        SortBlocksByNumber();
    }

    /// <summary>Innerhalb eines Blocks stehen die Rückennummern aufsteigend (Video: „15 18 20 / 5 8“).</summary>
    internal void SortBlocksByNumber()
    {
        for (var b = 0; b < Blocks; b++)
        {
            Sort(_forwards, b, ForwardsPerBlock);
            Sort(_defenders, b, DefendersPerBlock);
        }

        static void Sort(Player?[,] grid, int block, int count)
        {
            var sorted = Enumerable.Range(0, count).Select(i => grid[block, i])
                .OrderBy(p => p is null).ThenBy(p => p?.Number ?? 0).ToList();
            for (var i = 0; i < count; i++)
                grid[block, i] = sorted[i];
        }
    }

    /// <summary>Füllt leere Plätze der ersten <paramref name="blocks"/> Blöcke mit den besten freien Spielern.</summary>
    internal void FillGaps(IEnumerable<Player> squad, int blocks = AutoBlocks)
    {
        var free = squad.Where(p => p.Available && !Contains(p))
            .OrderByDescending(TeamStrength.PlayerValue)
            .ThenBy(p => p.Number)
            .ToList();

        Player? Take(PlayerRole role)
        {
            var p = free.FirstOrDefault(x => x.Role == role);
            if (p is not null)
                free.Remove(p);
            return p;
        }

        if (_goalkeeper is null)
            _goalkeeper = Take(PlayerRole.Goalkeeper);
        for (var b = 0; b < blocks; b++)
        {
            for (var i = 0; i < ForwardsPerBlock; i++)
                _forwards[b, i] ??= Take(PlayerRole.Forward);
            for (var i = 0; i < DefendersPerBlock; i++)
                _defenders[b, i] ??= Take(PlayerRole.Defender);
        }
    }

    /// <summary>Entfernt Spieler, die nicht (mehr) im Kader oder nicht einsatzfähig sind.</summary>
    internal void RemoveUnavailable(IReadOnlyCollection<Player> squad)
    {
        foreach (var slot in LineupSlot.All)
            if (this[slot] is { } p && (!p.Available || !squad.Contains(p)))
                this[slot] = null;
        foreach (var slot in SlotsOfLine(0, PlayerRole.Defender))
            MoveSixthSkaterInto(slot);
    }
}
