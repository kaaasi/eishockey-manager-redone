namespace EishockeyManager.Core;

/// <summary>Status eines Spielers in den Listen „Aufstellung“, „Verträge“ (Spalte STATUS).</summary>
public enum PlayerStatus
{
    /// <summary>„IM TEAM“ – in der Aufstellung.</summary>
    InTeam,

    /// <summary>„RESERVE“ – im Kader, aber nicht aufgestellt.</summary>
    Reserve,

    /// <summary>„VERL.“ – verletzt.</summary>
    Injured,

    /// <summary>„GESP.“ – gesperrt.</summary>
    Suspended,
}

/// <summary>Tendenz eines Spielers („Fallend.“, „Konstant.“, „Steigend.“).</summary>
public enum PlayerTrend
{
    Falling,
    Constant,
    Rising,
}

/// <summary>
/// Spielerwerte nach der Spielerstruktur des Originals (33 Byte, siehe docs/reverse-engineering.md):
/// Talent 0–9, Alter, Kondition, Technik, Form, dazu die in den Listen sichtbaren Spalten
/// SP (Spiele), TO (Tore), 2m/5m (Strafen), STATUS, E (Energie), V.DAUER und Gehalt.
/// </summary>
public sealed partial class Player
{
    public const int MaxValue = 99;

    /// <summary>Rückennummer (Spalte NR).</summary>
    public int Number { get; private set; }

    internal void SetNumber(int value) => Number = value;

    public int Age { get; private set; }

    internal void SetAge(int value) => Age = value;

    /// <summary>Saisonwechsel: ein Jahr älter.</summary>
    internal void AgeOneYear() => Age++;

    /// <summary>Verstecktes Talent 0–9 (Spielerfeld 0x12, random(0..9)).</summary>
    public int Talent { get; private set; }

    internal void SetTalent(int value) => Talent = value;

    /// <summary>Kondition (KO) – erste Zahl unter STÄRKEN.</summary>
    public int Condition { get; private set; }

    internal void SetCondition(int value) => Condition = value;

    /// <summary>Technik (TE) – zweite Zahl unter STÄRKEN.</summary>
    public int Technique { get; private set; }

    internal void SetTechnique(int value) => Technique = value;

    /// <summary>Form (FO) – dritte Zahl unter STÄRKEN (Kaderplatz +0x12).</summary>
    public int Form { get; private set; }

    internal void SetForm(int value) => Form = value;

    /// <summary>Setzt die drei Stärken; Poolwerte (<see cref="PoolCondition"/>, <see cref="PoolTechnique"/>, <see cref="PoolForm"/>) bleiben.</summary>
    internal void SetStrengths(int condition, int technique, int form)
    {
        Condition = condition;
        Technique = technique;
        Form = form;
    }

    /// <summary>
    /// Form im Spielerpool (Pool +0x17), solange sie von <see cref="Form"/> abweicht; null = gleich. [ORIGINAL] Die Verletzung senkt
    /// nur die Poolform (Datei 0x05B1A–0x05B7C, <see cref="PlayerInjuries.Inflict"/>), die Form des Kaderplatzes bleibt; ein neuer
    /// Kaderplatz übernimmt die Poolwerte (Datei 0x42EFF–0x42F06, <see cref="AdoptPoolForm"/>). Beleg A066: FILE24 STEFAN Platz 52 /
    /// Pool 42, CHAIDAROV 55 / 40; FILE36 → FILE44 MENDE Platz 60, Pool 45 → 34 nach zwei Verletzungen, nach der Heilung unverändert.
    /// </summary>
    public int? PoolForm { get; private set; }

    internal void SetPoolForm(int? value) => PoolForm = value;

    /// <summary>
    /// Neuer Kaderplatz: Form aus dem Pool. [ORIGINAL] Datei 0x42EFF–0x42F06 (in 0x42CB1): Kaderplatz +0x12 = Pool +0x17 (A066).
    /// </summary>
    internal void AdoptPoolForm()
    {
        if (PoolForm is { } form)
            Form = form;
        PoolForm = null;
    }

    /// <summary>
    /// Belastung (Kaderplatz +0x13, ein Byte; 50 = frisch … 150 = erschöpft). [ORIGINAL] Schreiber in em.exe: neuer
    /// Kaderplatz random(80, 120) (Datei 0x42E4C–0x42E5E), Training − Erholung, danach 50 … 150 (Datei 0x6B08–0x6B1A),
    /// Spielminute + 1 bei lrandom(0, 4 + (Kondition &gt; Technik)) = 0 (Datei 0x8C82, Byte), nach dem Spiel eines
    /// Managervereins 50 … 150 (Datei 0x549A2–0x549BB), „WM Vorbereitung“ 70 (Datei 0x3BB51), Transferliste − 10 über 56
    /// (Datei 0x71BB). Leser: Spielvorbereitung 0x84D7 (101 − Belastung/8), Trainingswirkung 0x659C, Spalte E der Listen
    /// (Belastung · 10 / 15, Datei 0x4235E), Hinweiszeile „Erschöpfung“ (Datei 0x41B29). A184.
    /// </summary>
    public int Strain { get; private set; } = TrainingRules.DefaultStrain;

    internal void SetStrain(int value) => Strain = value;

    /// <summary>
    /// Energie 0–100 des Remakes, aus der Belastung abgeleitet (150 − <see cref="Strain"/>). [REMAKE] Übergang bis die
    /// Aufrufer in fremden Dateien (Anzeigen, neue Kaderplätze) die Belastung direkt lesen und schreiben (A184, Liste im
    /// PR der); wird nicht gespeichert.
    /// </summary>
    public int Energy
    {
        get => Math.Clamp(150 - Strain, 0, 100);
        private set => Strain = 150 - value;
    }

    internal void SetEnergy(int value) => Energy = value;

    /// <summary>Spiele gesamt (Liga und Pokal), Spalte SP.</summary>
    public int Games { get; private set; }

    internal void SetGames(int value) => Games = value;

    /// <summary>Tore gesamt (Liga und Pokal), Spalte TO (beim Torhüter „–“).</summary>
    public int Goals { get; private set; }

    internal void SetGoals(int value) => Goals = value;

    /// <summary>Vorlagen (für Scorerlisten).</summary>
    public int Assists { get; private set; }

    internal void SetAssists(int value) => Assists = value;

    /// <summary>Anzahl 2-Minuten-Strafen.</summary>
    public int Penalties2 { get; private set; }

    /// <summary>Anzahl 5-Minuten-Strafen.</summary>
    public int Penalties5 { get; private set; }

    internal void SetPenalties(int two, int five)
    {
        Penalties2 = two;
        Penalties5 = five;
    }

    /// <summary>Eine Strafe zählen: 5 Minuten in <see cref="Penalties5"/>, sonst in <see cref="Penalties2"/>.</summary>
    internal void CountPenalty(int minutes)
    {
        if (minutes == 5)
            Penalties5++;
        else
            Penalties2++;
    }

    /// <summary>
    /// Gegentore als Torhüter. [ORIGINAL] Beim Torhüter zählt das Original im Spielerfeld 0x1B (bei Feldspielern die
    /// Tore) die Gegentore, Torhüter-Rangliste Datei 0x25FC7 (docs/spielberechnung.md).
    /// </summary>
    public int GoalsAgainst { get; private set; }

    internal void SetGoalsAgainst(int value) => GoalsAgainst = value;

    /// <summary>
    /// Spielminuten als Torhüter. [ORIGINAL] Spielerfeld 0x1F (Wort; bei Feldspielern die Vorlagen), Rangliste nur ab
    /// 400 Minuten (Datei 0x25FC7: Vergleich mit 0x18F).
    /// </summary>
    public int GoalieMinutes { get; private set; }

    internal void SetGoalieMinutes(int value) => GoalieMinutes = value;

    /// <summary>Verbleibende Spiele, die der Spieler verletzt fehlt (0 = gesund).</summary>
    public int InjuredGames { get; private set; }

    internal void SetInjuredGames(int value) => InjuredGames = value;

    /// <summary>Verbleibende Spiele einer Sperre (0 = spielberechtigt).</summary>
    public int SuspendedGames { get; private set; }

    internal void SetSuspendedGames(int value) => SuspendedGames = value;

    /// <summary>Länderspiele (Detailansicht „Länderspiele:“, Spalte „Lä-Sp.“). [ORIGINAL] Pool +0x19 (<see cref="NationalCoach.CountCaps"/>).</summary>
    public int Caps { get; private set; }

    internal void SetCaps(int value) => Caps = value;

    /// <summary>Ein Länderspiel zählen, höchstens bis 0xFF (Datei 0x8676–0x8737).</summary>
    /// <returns>Neuer Stand.</returns>
    internal int CountCap() => Caps = Math.Min(byte.MaxValue, Caps + 1);

    /// <summary>
    /// Stufe der Tendenz („Fallend.“, „Konstant.“, „Steigend.“). Eine Stufe, die nicht zu <see cref="TrendScore"/> passt, löscht
    /// den Wert (von Hand gesetzte Stufe gilt).
    /// </summary>
    public PlayerTrend Trend
    {
        get;
        private set
        {
            field = value;
            if (TrendScore != 0 && TrendOf(TrendScore) != value)
                TrendScore = 0;
        }
    } = PlayerTrend.Constant;

    internal void SetTrend(PlayerTrend value) => Trend = value;

    /// <summary>
    /// Stärke = Mittel aus Kondition, Technik und Form, abgerundet. Belegt im Video:
    /// 33/30/41 → ST 34 (Verträge), 16/20/53 → „Stärke:29“ (Transferliste).
    /// </summary>
    public int Strength => (Condition + Technique + Form) / 3;

    /// <summary>Kann der Spieler eingesetzt werden?</summary>
    public bool Available => InjuredGames == 0 && SuspendedGames == 0;

    /// <summary>Kurzbezeichnung der Spalte ART: „TOR“, „ABW“, „STU“.</summary>
    public string RoleShort => Role switch
    {
        Formats.PlayerRole.Goalkeeper => "TOR",
        Formats.PlayerRole.Defender => "ABW",
        _ => "STU",
    };

    /// <summary>Ein Buchstabe wie in der Transferliste: „T“, „A“, „S“.</summary>
    public char RoleLetter => RoleShort[0] == 'A' ? 'A' : RoleShort[0] == 'T' ? 'T' : 'S';

    public static int Clamp(int value) => Math.Clamp(value, 1, MaxValue);
}
