namespace EishockeyManager.Core;

/// <summary>Kader, Aufstellung und Spielstärke eines Vereins.</summary>
public sealed partial class Club
{
    public Lineup Lineup { get; } = new();

    /// <summary>
    /// Teamwert der Auto-Aufstellung bei Spielbeginn (<see cref="TeamStrength.Rating"/>). Wird geschrieben und gespeichert
    /// (Teil des Spielstands, Schema 65), aber nicht mehr gelesen: der frühere Ergebnisweg, der ihn als Bezugspunkt nahm, ist
    /// entfallen (Konzept K3, Aufräumkonzept).
    /// </summary>
    public double ReferenceRating { get; private set; }

    internal void UpdateReferenceRating() => ReferenceRating = TeamStrength.Rating(Lineup);

    /// <summary>Status-Spalte eines Kaderspielers.</summary>
    public PlayerStatus StatusOf(Player player) =>
        player.InjuredGames > 0 ? PlayerStatus.Injured
        : player.SuspendedGames > 0 ? PlayerStatus.Suspended
        : Lineup.Contains(player) ? PlayerStatus.InTeam
        : PlayerStatus.Reserve;

    /// <summary>
    /// Kader nach Rolle (Torhüter, Verteidiger, Stürmer), je nach Nr. (= Kaderplatz + 1, <see cref="RenumberPlayers"/>).
    /// [REMAKE] Nur für Listen der Oberfläche; Spiel und Auto-Aufstellung nehmen die Kaderplatzfolge (<see cref="Players"/>, A091).
    /// </summary>
    public IEnumerable<Player> SortedPlayers => Players.OrderBy(p => p.Role).ThenBy(p => p.Number);

    /// <summary>
    /// A091: Nr. = Kaderplatz + 1. [ORIGINAL] Das Original kennt keine eigene Rückennummer; die „Nr.“ ist der Kaderplatz + 1
    /// (FILE26: nach dem Verkauf von Platz 13 heißen die Plätze 14–24 dann 13–23). Die Kaderplätze sind die Reihenfolge von
    /// <see cref="Players"/>: Kauf nach Spielerart einsortiert (Datei 0x42D55,
    /// Stürmer hinten FILE07: Platz 25), Verkauf rückt auf (Datei 0x425B6, FILE05 → FILE26),
    /// Saisonwechsel unverändert (A085, FILE22/FILE23: alle 22 Plätze behalten ihren Poolindex).
    /// </summary>
    internal void RenumberPlayers()
    {
        for (var i = 0; i < Players.Count; i++)
            Players[i].Number = i + 1;
    }

    /// <summary>
    /// Spieler verlässt den Kader: Platz entfällt, die folgenden Plätze rücken auf (Datei 0x425B6, A091), Aufstellung ohne ihn.
    /// </summary>
    internal void RemovePlayer(Player player)
    {
        WritablePlayers.Remove(player);
        Lineup.Remove(player);
        RenumberPlayers();
    }

    // Energie der Reihen im Vereinssatz (Vereinsfelder 0x1E–0x25: 0x1E + 4 · Teil + Reihe; Abwehr = Teil null, Sturm = eins; Reihe 0–3).
    // [ORIGINAL] Die Bytes gehören zum Vereinsplatz und bleiben zwischen den Spielen stehen:
    // Spielstart: 0 (FILE01, FILE02, FILE09 vor dem ersten Spieltag).
    // Spieltagsablauf 0x36B5D ruft zu Beginn 0x84D7(0) für alle 150 Vereinsplätze (Datei 0x36C4F; Schleife bis 0x96, Datei
    //   0x8654): je Byte 0x5B (Datei 0x85B4), dann herunterzählen, solange der alte Wert über 0x5B liegt (Datei 0x860B–0x8637),
    //   also 90 (MatchEngine.PreparedEnergy).
    // Drittelpause 0x84D7(1) (Datei 0x37A86): + 20, höchstens 90 (MatchEngine.RecoveredEnergy); nur in
    //   Managerpaarungen weicht ein Wert von 90 ab, sonst bleibt er 90.
    // Managerpaarung: die Minuten ändern die Energie der Reihen auf dem Eis (0x87F7); sie bleibt nach dem Spiel im Satz
    //   stehen (FILE03: Managerverein Satz 2 0x1F–0x25 = 48/89/30/69/39/87/0, Gegner Satz 9).
    // Wanderung der Teamwerte 0x9D1B: die Schleife der Form läuft bis k < 3 und schreibt den dritten Wurf
    //   random(45, 55) nach 0x1C + 2 = 0x1E (Datei 0x09F02–0x09F3C, Schreiber 0x09F31), also in die Energie der ersten Abwehrreihe. Auf den Plätzen ab
    //   64 (Europapokal-Gegner, ohne Wanderung) steht dort darum nach dem ersten Spieltag 90.
    // Das Remake rechnet die Minuten weiter mit LiveTeam; hier steht nur, was im Satz zwischen den Spielen bleibt.

    /// <summary>Anzahl der Energiebytes je Vereinssatz (2 Teile · 4 Reihen).</summary>
    public const int LineEnergyFields = 8;

    private readonly int[] _lineEnergy = new int[LineEnergyFields];

    /// <summary>Energiebyte <paramref name="field"/> (0–7, Vereinsfeld 0x1E + field).</summary>
    public int StoredLineEnergy(int field) => _lineEnergy[field];

    /// <summary>Setzt ein Energiebyte (Import, Wanderung).</summary>
    internal void SetStoredLineEnergy(int field, int value) => _lineEnergy[field] = value & 0xFF;

    /// <summary>[ORIGINAL] 0x84D7(0) zu Beginn eines Spieltagsablaufs: alle Bytes 90 (siehe Klasse).</summary>
    internal void PrepareLineEnergy() => Array.Fill(_lineEnergy, MatchEngine.PreparedEnergy);

    /// <summary>[ORIGINAL] Energie der Reihen nach dem Spiel bleibt im Satz stehen (siehe Klasse).</summary>
    internal void KeepLineEnergy(LiveTeam team)
    {
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < 4; line++)
                _lineEnergy[4 * part + line] = team.LineEnergy(part, line) & 0xFF;
    }

    /// <summary>Platztausch: die Energiebytes bleiben am Vereinsplatz (wie die Teamwerte 0x17–0x33).</summary>
    internal static void SwapLineEnergy(Club a, Club b) => SwapContents(a._lineEnergy, b._lineEnergy);

    /// <summary>[ORIGINAL] 0x84D7(0) für alle Vereinsplätze (Datei 0x36C4F, Schleife bis 0x96).</summary>
    internal static void PrepareLineEnergy(GameState game)
    {
        foreach (var club in game.Clubs)
            club.PrepareLineEnergy();
    }
}

/// <summary>
/// Teamwert aus der Aufstellung (A174).
/// <list type="bullet">
/// <item>[ORIGINAL] Das Original kennt keine eigene Stärkeformel der Aufstellung: 0x952C bildet aus den eingesetzten Spielern der
///   Reihen 0–2 je Teil (Abwehr, Sturm) Kondition, Technik und Form (Reihenwerte 0x98F8 ohne Spiel, Summe der drei Reihen / 3,
///   Datei 0x095A0–0x09666) und schreibt sie in die Vereinsfelder 0x18–0x1D (Datei 0x09721–0x09771); die Stärke 0x368B1 liest
///   über 0x977F diese Felder (Datei 0x097F3–0x0984F) bzw. in der Managerpaarung die Spieler auf dem Eis (0x98F8,
///   <see cref="LiveSquad"/>). Rechnung: <see cref="MatchEngine.LineupTeamValues"/>, <see cref="MatchEngine.ClubLineupTeamValues"/>.</item>
/// <item><see cref="FieldValue"/>: eine Zahl im Maßstab der Datenbankstärke aus den vier Feldern Kondition und Technik – für die
///   Stellen, an denen das Remake Vereine über einen Teamwert vergleicht (<see cref="MatchEngine.TeamValue"/>).</item>
/// </list>
/// </summary>
public static class TeamStrength
{
    /// <summary>
    /// Spielwert eines Spielers: Stärke, gemindert bei wenig Energie. [REMAKE] Nur Reihenfolge beim Auffüllen freier Plätze
    /// (<see cref="Lineup.FillGaps"/>); in keinen Teamwert geht er ein.
    /// </summary>
    public static double PlayerValue(Player p) => p.Strength * (0.75 + 0.25 * Math.Clamp(p.Energy, 0, 100) / 100.0);

    /// <summary>
    /// Teamwert einer Aufstellung im Maßstab der Vereinsfelder: Mittel aus Kondition und Technik von Abwehr und Sturm, wie 0x952C
    /// sie aus den Reihen 0–2 bildet (siehe Klasse). Leere Plätze zählen 0.
    /// </summary>
    public static double Rating(Lineup lineup)
    {
        var (defense, attack, _) = MatchEngine.LineupTeamValues(lineup);
        return Mean(defense, attack);
    }

    /// <summary>
    /// Teamwert eines Vereins aus seinen Vereinsfeldern 0x18–0x1B (Kondition und Technik von Abwehr und Sturm,
    /// <see cref="MatchEngine.ClubFieldValues"/>), begrenzt auf 0 … 100. [ORIGINAL] Die Felder: bei Managervereinen von 0x952C aus
    /// der Aufstellung geschrieben (Tage mit Ereignis, Datei 0x54DAA und 0x54FBF, <see cref="GameState.UpdateManagerTeamValues"/>,
    /// und beim Verlassen der Vereinsaufstellung, Datei 0x41513–0x4151A, <see cref="GameState.OnLineupLeft"/>), dazwischen bewegt
    /// von der Wanderung 0x9D1B. [REMAKE] Das Mittel der vier Felder als eine Zahl gibt es im Original nicht;
    /// das Remake braucht sie nur, wo es Vereine im Maßstab der Datenbankstärke vergleicht (Spiele gegen Nationalteams ohne
    /// Spielvorbereitung 0x8365, siehe <see cref="MatchEngine.TeamValue"/>).
    /// </summary>
    public static int FieldValue(Club club)
    {
        var (defense, attack) = MatchEngine.ClubFieldValues(club);
        return Math.Clamp((int)Math.Round(Mean(defense, attack)), 0, 100);
    }

    private static double Mean(PartValues defense, PartValues attack) =>
        (defense.Condition + defense.Technique + attack.Condition + attack.Technique) / 4.0;
}
