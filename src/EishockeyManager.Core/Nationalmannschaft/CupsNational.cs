using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Spieler im WM-Kader und sein Verein (im Original wird der Verein während der Nominierung gemerkt). In der Kandidatenliste ist
/// <see cref="Player"/> der Spieler selbst; im Kader (<see cref="NationalCoach.Squad"/>) sein Kaderplatz im Satz 5 und
/// <see cref="Source"/> der Spieler im Verein bzw. Pool.
/// <list type="bullet">
/// <item>A412: [ORIGINAL] Die Aufnahme legt einen eigenen Kaderplatz im Satz 5 an (Datei 0x3CABF → 0x42CB1
///   für Manager 5): Werte aus dem Pool +0x15–0x17 (Datei 0x42EC3–0x42F06), Belastung random(80, 120) (Datei 0x42E4C), Tendenz
///   0x4907A, Gehaltswurf random(90, 115) (Datei 0x42F25–0x42F34), Vertrag +0x0B = 1, +0x19 = 0x77, +0x0C = Verein + 0x80, Tore
///   +0x03–0x05 = 0 (Datei 0x3CB2C–0x3CBCE). Bonus, Belastung, Verletzung und Zähler der Länderspiele treffen diesen Platz; der
///   Vereinsplatz bzw. Poolspieler bleibt unberührt, am Saisonende entfällt der Platz (Datei 0x557B0).</item>
/// </list>
/// </summary>
public sealed record NationalSquadMember(Player Player, int Club)
{
    /// <summary>Spieler im Verein bzw. Pool, aus dem der Kaderplatz entstand (in der Kandidatenliste = <see cref="Player"/>).</summary>
    public Player Source { get; init; } = Player;
}

/// <summary>Ein Freundschaftsspiel der „WM Vorbereitung“ (Heim, Gast, Ergebnis) und der Wertebonus für den Kader.</summary>
public sealed record FriendlyMatch(int Home, int Away, int HomeGoals, int AwayGoals, int Bonus);

/// <summary>Ergebnis eines Klicks in „Spieler in WM-Kader“.</summary>
public enum NominationResult
{
    Added,
    Removed,

    /// <summary>[ORIGINAL] Schon 29 Spieler im Kader (Datei 0x3CAD5: Zähler &gt; 28 → abgelehnt, ohne Meldung).</summary>
    SquadFull,

    /// <summary>[ORIGINAL] Ausländer (Pool +0x13 ≠ 0): der Klick bewirkt nichts, ohne Meldung (Datei 0x3C952–0x3C95A).</summary>
    Foreigner,
}

/// <summary>Ergebnis einer Vereinbarung in „WM Vorbereitung“.</summary>
public enum FriendlyResult
{
    Played,

    /// <summary>„Nicht mehr als / 8 Freundschaftsspiele“.</summary>
    TooMany,

    /// <summary>„Sie haben nicht / genug Geld !“</summary>
    NotEnoughMoney,

    /// <summary>Das eigene Land ist gesperrt (kein Spiel, keine Meldung).</summary>
    OwnNation,
}

/// <summary>
/// Bundestrainer: WM-Kader und Freundschaftsspiele („WM Vorbereitung“) eines Managers für ein Nationalteam.
/// </summary>
/// <remarks>
/// Belege aus em.exe (Overlay 0xF8, Datei-Basis 0x399D0; Ablauf Datei 0x54CEE ff.):
/// <list type="bullet">
/// <item>[ORIGINAL] Den Bundestrainer gibt es nur im Spielmodus „nur Weltkugel“ (DGROUP 0xD0B9 = 1). Er spielt als
///   „Manager 5“ mit eigenem Kontostand (DGROUP 0xA055, anfangs 0) und bekommt beim Amtsantritt den Etat DGROUP 0x29C
///   (Datei 0x554A6).</item>
/// <item>[ORIGINAL] Etat: anfangs 1.500.000 Drittel-DM = 500.000 DM; nach jeder WM (Datei 0x31293 ff.) 100.000 DM, für
///   die Plätze 1–8 des eigenen Landes (11 − Platz) · 100.000 DM.</item>
/// <item>[ORIGINAL] Kader „Spieler in WM-Kader“ (Datei 0x3C37C): höchstens 29 Spieler (Datei 0x3CAD5), „auto“ wählt
///   3 Torhüter, 10 Verteidiger, 16 Stürmer (DGROUP 0x4EDE) – je Art den Unverletzten mit der höchsten Summe aus
///   Kondition, Technik und Form (Datei 0x3CC01). Am Saisonende kehren alle zu ihren Vereinen zurück (Datei 0x557B0).</item>
/// <item>[ORIGINAL] „WM Vorbereitung“ (Datei 0x3B8F7): Kosten je Gegner aus DGROUP 0x26C (Drittel-DM, im Spielstand
///   gesichert), Heimspiel doppelt; höchstens 8 Spiele je Saison (DGROUP 0xD0C1, Saisonbeginn 0); das Spiel wird
///   sofort ausgetragen (Datei 0x3C05E). Wertebonus siehe <see cref="FriendlyBonus"/>.</item>
/// <item>[ORIGINAL] Kandidaten: die Ligaplätze des Spielerpools 1 … 0xB3 in Poolfolge ohne Ausländer (Datei 0x3C5C9, A020;
///   <see cref="NationalModule.NationalCandidates"/>).</item>
/// </list>
/// </remarks>
public sealed partial class NationalCoach
{
    public const int MaxSquad = 29;
    public const int MaxFriendlies = 8;

    /// <summary>[ORIGINAL] DGROUP 0x4EDE: Torhüter, Verteidiger, Stürmer bei „auto“.</summary>
    internal static readonly int[] AutoSquad = [3, 10, 16];

    /// <summary>
    /// [ORIGINAL] Belastung (Kaderplatz +0x13 = 0x5DD6 − 0x5DC3) der Kaderspieler zu Beginn der Freundschaftsspiele: Datei
    /// 0x3BB51 (<c>mov byte [bx+0x5DD6],0x46</c>, Schleife über die 29 Plätze ab 0x3BB22); die Spalte E zeigt 70 · 10 / 15 =
    /// 46 (A184, vorher als Energie gelesen). Name aus Kompatibilität. Zeitpunkt siehe
    /// <see cref="NationalModule.PlayFriendly"/>: vor dem ersten Spiel ([APPROX], Öffnen des Bildschirms) und nach jedem Spiel
    /// ([ORIGINAL] Neuzeichnen Datei 0x3C291 → 0x3B929; A551).
    /// </summary>
    public const int FriendlyEnergy = 70;

    /// <summary>[ORIGINAL] Etat beim ersten Amtsantritt (DGROUP 0x29C = 1.500.000 Drittel-DM).</summary>
    public const long FirstBudget = 500_000;

    /// <summary>[ORIGINAL] DGROUP 0x26C: Kosten eines Auswärtsspiels je Nationalteam 52–63 in Drittel-DM.</summary>
    private static readonly long[] FriendlyCostThirds =
        [300000, 165000, 180000, 135000, 120000, 150000, 90000, 60000, 105000, 75000, 45000, 195000];

    /// <summary>
    /// Reihen der Automatik (<see cref="Lineup"/>) und der Reihenwerte der Anzeige: Torhüter, drei Reihen à zwei Verteidiger
    /// und drei Stürmer. [ORIGINAL] Im Spiel zählt mit eigener Aufstellung auch die vierte Reihe (0x8EF2/0x91FF: drei bzw.
    /// mit vierter Reihe vier Reihen, <see cref="MatchEngine.NationalSquad"/>).
    /// </summary>
    public const int Lines = 3;

    private readonly List<NationalSquadMember> _squad = [];
    private readonly List<FriendlyMatch> _friendlies = [];

    public NationalCoach(int manager, int nation)
    {
        Manager = manager;
        Nation = nation;
    }

    /// <summary>Index des Managers, der Bundestrainer ist.</summary>
    public int Manager { get; }

    /// <summary>Nationalteam (Vereinsindex 52–63), im Original DGROUP 0x6AC.</summary>
    public int Nation { get; }

    public IReadOnlyList<NationalSquadMember> Squad => _squad;

    /// <summary>Freundschaftsspiele dieser Saison (höchstens 8), älteste zuerst.</summary>
    public IReadOnlyList<FriendlyMatch> Friendlies => _friendlies;

    /// <summary>Steht der Spieler (Kaderplatz des Satzes 5 oder Spieler im Verein/Pool) im WM-Kader?</summary>
    public bool Contains(Player player) => Member(player) is not null;

    /// <summary>Eintrag des Kaders zum Kaderplatz oder zum Spieler im Verein/Pool, sonst null.</summary>
    public NationalSquadMember? Member(Player player) => _squad.FirstOrDefault(m => m.Player == player || m.Source == player);

    /// <summary>Kaderplatz des Satzes 5 zum Spieler (Platz selbst oder Spieler im Verein/Pool); sonst der Spieler.</summary>
    public Player SlotOf(Player player) => Member(player)?.Player ?? player;

    /// <summary>Spieler im Verein/Pool zum Kaderplatz des Satzes 5; sonst der Spieler.</summary>
    public Player SourceOf(Player player) => Member(player)?.Source ?? player;

    /// <summary>
    /// Länderspiel zählen, vor dem Spiel. [ORIGINAL] Die Vorbereitung des Spieltags 0x84D7(0) (Aufruf Datei 0x36C4F) zählt Pool +0x19 aller
    /// Spieler des Satzes 5 bis 0xFF hoch, ob aufgestellt oder nicht (Datei 0x8676–0x8737; FILE18 → FILE19 und TAG07 → AUTO08: je alle
    /// 29 um eins). Das Remake führt den Wert am Spieler im Verein/Pool und am Kaderplatz.
    /// </summary>
    internal void CountCaps()
    {
        foreach (var member in _squad)
            member.Player.Caps = member.Source.Caps = Math.Min(byte.MaxValue, member.Source.Caps + 1);
    }

    /// <summary>Kosten eines Freundschaftsspiels in DM; Heimspiel doppelt (Datei 0x3BE78).</summary>
    public static long FriendlyCost(int opponent, bool home)
    {
        var i = opponent - NationalTeams.First;
        if ((uint)i >= (uint)FriendlyCostThirds.Length)
            throw new ArgumentOutOfRangeException(nameof(opponent));
        return FriendlyCostThirds[i] / 3 * (home ? 2 : 1);
    }

    /// <summary>Etat für die nächste Saison aus dem WM-Platz des eigenen Landes (null = keine WM gespielt).</summary>
    public static long BudgetFor(int? place) => place is >= 1 and <= 8 ? (11 - place.Value) * 100_000L : 100_000L;

    /// <summary>
    /// Wertebonus eines Freundschaftsspiels (Datei 0x3BFCC–0x3C183, alle Werte ganzzahlig, random mit beiden Grenzen):
    /// x = (Kosten in Drittel-DM / 2000 + random(0, 50)) / 50; b = eigene Tore − Gegentore; auswärts mit x &gt; 0
    /// b += random(1, x), sonst b −= 1; x &lt; 2: b −= 2 − x − (auswärts ? 1 : 0); x &gt; 2: b += x; danach b auf
    /// (x &gt; 2 ? 1 : 0) … (x &lt; 2 ? 1 : 2) begrenzt und bei x &gt; 3 um eins erhöht.
    /// </summary>
    /// <param name="roll">random(0, 50), im Original vor dem Spiel gezogen.</param>
    /// <param name="random">Quelle für random(1, x) nach dem Spiel.</param>
    internal static (int X, int Bonus) FriendlyBonus(long costDm, int roll, bool home, int ownGoals, int opponentGoals, RandomSource random)
    {
        var x = (int)((costDm * 3 / 2000 + roll) / 50);
        var b = ownGoals - opponentGoals;
        if (!home && x != 0)
            b += random.Next(1, x + 1);
        else
            b--;
        if (x < 2)
            b -= 2 - x - (home ? 0 : 1);
        if (x > 2)
            b += x;
        var low = x > 2 ? 1 : 0;
        if (b < low)
            b = low;
        var high = x < 2 ? 1 : 2;
        if (b > high)
            b = high;
        if (x > 3)
            b++;
        return (x, b);
    }

    /// <summary>
    /// Bonus auf die drei Werte jedes Kaderspielers (Datei 0x3C18C): ein Wert bekommt eins weniger – bei x &gt; 2 der
    /// erste, sonst der zweite; höchstens 99. [ORIGINAL] Spielerfelder 0x10–0x12 = Kondition, Technik, Form (A023, Spur
    /// nationalteam <c>docs/archiv/analyse/re-runde-13.md</c>): „Spieler in WM-Kader“ zeigt in KO/TE/FO der Reihe nach
    /// +0x10/+0x11/+0x12 (DOSBox `file18_01`: KÜNAST 79/81/53, MERK 84/81/50 = FILE18, Satz 5, Platz 2/1). Nach einem
    /// Freundschaftsspiel mit x &gt; 2 FILE18 → FILE19 alle Kaderplätze +1/+2/+2; ZERWESZ und SCHINKO bleiben bei
    /// +0x10 = 99.
    /// </summary>
    internal static void ApplyBonus(Player player, int x, int bonus)
    {
        if (bonus <= 0)
            return;
        int Delta(int k) => bonus - ((x > 2 && k == 0) || (x < 3 && k == 1) ? 1 : 0);
        player.Condition = Math.Min(Player.MaxValue, player.Condition + Delta(0));
        player.Technique = Math.Min(Player.MaxValue, player.Technique + Delta(1));
        player.Form = Math.Min(Player.MaxValue, player.Form + Delta(2));
    }

    /// <summary>
    /// Mittel aus Kondition und Technik eines Spielers (nur <see cref="NationalLineup.LineValue"/>, ohne Anzeige). [ORIGINAL] Die
    /// Reihenwerte der Anzeige bildet das Original aus 0x977F (Datei 0x3B65C); die Mannschaftsfelder nehmen dafür
    /// <see cref="NationalModule.NationalPanelLineValue"/> (Beleg re-abweichungen B17).
    /// </summary>
    public static int Value(Player p) => (p.Condition + p.Technique) / 2;

    /// <summary>
    /// Aufstellung für Länderspiele, Spielerzähler und Anzeige: die Torhüter- und Reihenplätze 1–3 der
    /// <see cref="Formation"/>; Verletzte und Gesperrte fallen heraus. Die Spielberechnung nimmt
    /// alle vier Blöcke (<see cref="MatchEngine.NationalSquad"/>).
    /// [ORIGINAL] Ohne die Einstellung „automatisch aufstellen“ spielt eine leere Formation leer (A009, DOSBox FILE48: Einstellung
    /// 0x37F = 0x380 = 0, 0:17 gegen TSCHECHEI, kein Spieler bekommt ein Spiel). Aufgestellt wird über die Einstellung
    /// (<c>CupsNational.AutoLineup.cs</c>).
    /// A024: Mit der Einstellung, aber leerer Formation (Kader gewählt, das Menü seitdem nicht neu
    /// aufgebaut und kein Tag mit Ereignis gelaufen – nur in Abläufen ohne Oberfläche; im Original folgt auf „Spieler in WM-Kader“
    /// immer der Menüaufbau mit Neuaufstellung, Datei 0x450C6 → 0x426BC) gilt die Aufstellung, die diese Neuaufstellung setzen
    /// würde: [ORIGINAL] Regel 0x426BC/0x42838 für Satz 5 (<see cref="StandInFormation"/>, <see cref="AutoLineupRule.Apply"/>:
    /// Torhüter, drei Abwehr- und drei Sturmreihen nach (Kondition + Technik + Form) / 3, Ersatz bis 22 eingesetzt).
    /// [APPROX] Nur der Zeitpunkt: das Remake wendet die Regel beim Lesen an, ohne die Formation zu schreiben.
    /// </summary>
    public NationalLineup Lineup() => FormationLineup(UsesStandInLineup ? StandInFormation().Formation : Formation);

    /// <summary>Ersatz von <see cref="Lineup"/>: leere Formation mit Einstellung „automatisch aufstellen“ (A024).</summary>
    internal bool UsesStandInLineup => Formation.Count == 0 && AutoLineupEnabled;

    /// <summary>
    /// Nimmt einen Spieler in den WM-Kader auf. [ORIGINAL] 0x3CABF (Handaufnahme Datei 0x3C97A, „auto“ Datei 0x3CA4C) ruft
    /// 0x42CB1 für Manager 5 mit Grenze 0x1D (Datei 0x3CAF6–0x3CB09): erster Platz, dessen Spielerart größer als die des Neuen
    /// ist, sonst hinten an – wie <see cref="PlayerFactory.InsertSlot"/>. „auto“ nimmt je Art
    /// nacheinander auf und bleibt damit unverändert.
    /// </summary>
    internal void Add(Player player, int club, Player? slot = null)
    {
        var at = _squad.FindIndex(m => m.Player.Role > player.Role);
        _squad.Insert(at < 0 ? _squad.Count : at, new NationalSquadMember(slot ?? player, club) { Source = player });
    }

    internal void Remove(Player player)
    {
        if (Member(player) is not { } member)
            return;
        _squad.Remove(member);
        ReleaseFromFormation(member.Player);
    }

    internal void ClearSquad()
    {
        _squad.Clear();
        ClearFormationState();
    }

    internal void AddFriendly(FriendlyMatch match) => _friendlies.Add(match);

    internal void ClearFriendlies() => _friendlies.Clear();

    /// <summary>[ORIGINAL] Mindestzahl Kaderspieler, ab der „Tag weiter“ den Tag beginnt (Datei 0x454D6: <c>cmp al,0xA</c>).</summary>
    public const int MinSquad = 10;
}

/// <summary>
/// Aufstellung des Nationalteams (Torhüter, Verteidiger und Stürmer, nach Reihen geordnet). Leere Plätze einer
/// Formation stehen als null in den Listen, damit die Reihen an ihrem Platz bleiben.
/// </summary>
public sealed record NationalLineup(Player? Goalkeeper, IReadOnlyList<Player?> Defenders, IReadOnlyList<Player?> Forwards)
{
    public IEnumerable<Player> Players =>
        (Goalkeeper is null ? Enumerable.Empty<Player>() : [Goalkeeper]).Concat(Defenders.OfType<Player>())
        .Concat(Forwards.OfType<Player>());

    /// <summary>Wert einer Reihe 0–2 (Abwehr bzw. Sturm); fehlende Spieler zählen 0.</summary>
    public int LineValue(int line, bool attack)
    {
        var size = attack ? 3 : 2;
        var list = attack ? Forwards : Defenders;
        return list.Skip(line * size).Take(size).Sum(p => p is null ? 0 : NationalCoach.Value(p)) / size;
    }
}

/// <summary>
/// WM-Kader des Bundestrainers im Tageslauf: Abweisung von „Tag weiter“ und erneute Ernennung beim Laden im Modus „nur Weltkugel“.
/// </summary>
public sealed partial class NationalModule
{
    /// <summary>
    /// Weist das Hauptmenü „Tag weiter“ gerade ab, weil im WM-Kader zu wenige Spieler stehen? [ORIGINAL] Datei 0x454C2–0x454F2: Ist
    /// der Bundestrainer am Zug (DGROUP 0xA70E = 5) und zählt 0x4BE17(5, 0) (Plätze des Satzes 5 mit +0x0F ≠ 0) weniger als 10,
    /// springt die Menüschleife an den Anfang zurück (0x4535B): kein Tag, kein Zufall, kein Schreibzugriff. Den Kader leert der
    /// Saisonwechsel (<see cref="StartNationalSeason"/>; im Original Satz 5 nach dem Saisonwechsel 0 Plätze, davor 29).
    /// Die Prüfung gehört zum Menü und steht deshalb in der Session (<see cref="GameSession.RequestDay"/>), nicht in
    /// <see cref="GameState.Continue"/>.
    /// </summary>
    public bool WorldCupSquadTooSmall =>
        NationalCoachMenu && NationalCoach is { } coach && coach.Squad.Count < NationalCoach.MinSquad;

    /// <summary>
    /// Laden im Modus „nur Weltkugel“: Der Bundestrainer wird erneut ernannt; das sichert den Schalter „WM-Spiele“ neu, schaltet ihn ein
    /// und markiert Deutschland zum Zusehen. Einen Etat gibt es dafür nicht. In den anderen Spielarten und ohne Bundestrainer ohne
    /// Wirkung.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Der Lader ruft die Tagesfunktion (Datei 0x43B09 → 0x54C9F, Argument „geladen“), die im Modus 1 immer über
    /// 0x54CEE läuft: Am WM-Tag zählt sie nicht weiter (Datei 0x54D05–0x54D0E), setzt die Ernennung (0x54D19, DGROUP 0xD0BA = 1) und
    /// geht nach 0x553FF. Dort sichert Datei 0x5541F den Schalter „WM-Spiele“ (0x22C := 0x229, also den schon eingeschalteten Wert:
    /// nach der WM bleibt er an), 0x55457 markiert Deutschland zum Zusehen und 0x5545F schaltet „WM-Spiele“ ein. Der WM-Kader bleibt.
    /// <para>
    /// [ABWEICHUNG] Das Original bucht dabei auch den Etat DGROUP 0x29C noch einmal auf Satz 5 (Datei 0x554A6; gemessen an
    /// <c>verlauf/file80-weltkugel</c>: je Laden + 1.500.000 Drittel-DM), Sichern und Laden vermehrt also das Nationalkonto beliebig.
    /// Das ist ein Fehler des Originals. Das Remake bucht den Etat genau einmal je Ernennung
    /// (<see cref="AppointNationalCoach"/>), beim Laden nie.
    /// </para>
    /// </remarks>
    internal void ReappointNationalCoachAfterLoad()
    {
        if (!WorldOnly || NationalCoach is not { } coach || !NationalCoachPlaysOn(_game.CurrentDay))
            return;
        ImportWorldCupOptionBackup(null); // 0x5541F sichert ohne Bedingung neu
        _game.ShowWorldCupForNationalCoach();
        if (coach.Nation < _game.Clubs.Count)
            _game.SetWatchMode(_game.Clubs[coach.Nation], evict: true, GameState.WatchLive);
    }

    /// <summary>
    /// Byte DGROUP 0x22C (Sicherung des Schalters „WM-Spiele“) über das Amt hinaus. [ORIGINAL] Datei 0x5541F schreibt 0x229 nach 0x22C,
    /// Datei 0x55757 liest es zurück; gelöscht wird es nie, es steht also nach der WM weiter im Spielstand (FILE18–FILE21, FILE47,
    /// FILE48: 1). Die offene Sicherung ist <see cref="WorldCupOptionBackup"/>; hier steht nur das Byte. Spielstart: 0.
    /// </summary>
    internal bool WorldCupOptionSaved => _worldCupOptionSaved;

    private bool _worldCupOptionSaved;

    /// <summary>Offene Sicherung des Schalters „WM-Spiele“ (DGROUP 0x22C) oder null.</summary>
    public bool? WorldCupOptionBackup => _worldCupOptionBackup;

    /// <summary>Sichert den Schalter, falls keine Sicherung offen ist (<see cref="GameState.ShowWorldCupForNationalCoach"/>).</summary>
    internal void SaveWorldCupOption(bool shown)
    {
        _worldCupOptionBackup ??= shown;
        _worldCupOptionSaved = _worldCupOptionBackup.Value; // DGROUP 0x22C bleibt nach der Rückstellung stehen
    }

    /// <summary>Beendet die Sicherung und liefert den gesicherten Schalter oder null (<see cref="GameState.RestoreWorldCupOption"/>).</summary>
    internal bool? TakeWorldCupOptionBackup()
    {
        var saved = _worldCupOptionBackup;
        _worldCupOptionBackup = null;
        return saved;
    }

    /// <summary>Sicherung aus dem HOK übernehmen (A834, <c>OriginalImport.ManagerAreas.cs</c>); null = keine offen.</summary>
    internal void ImportWorldCupOptionBackup(bool? backup) => _worldCupOptionBackup = backup;

    /// <summary>
    /// Sicherung des Schalters „WM-Spiele“ (Option 12, DGROUP 0x229) während der WM mit Bundestrainer: DGROUP 0x22C (Spur
    /// zusehen, A541); null = keine Sicherung offen.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Tagesfunktion 0x54C9F, Eintritt in die WM-Schleife Datei 0x553FF (13. April bzw. Modus 1 über 0x54D38): Datei
    /// 0x5541F sichert 0x229 nach 0x22C vor der Ernennungsschleife, jede Ernennung setzt nach 0x0AE2B(Deutschland, 1, 2) den
    /// Schalter auf 1 (Datei 0x5545F); nach dem letzten Schleifentag stellt Datei 0x55757–0x5575A ihn zurück, bevor das Amt endet
    /// (0x5580E). Die Schleife 0x55570–0x55740 springt nach 0x55570 zurück und, wenn sich der Tagescode im Menü ändert (Laden), mit
    /// 0x555B4 und 0x5566D (<c>jmp 0x54EDC</c>) zum „nächsten Manager“ der Tagesschleife – von dort ist 0x5541F wieder erreichbar;
    /// im normalen Ablauf bis zum Ende der WM läuft die Sicherung je Saison genau einmal, die Rückstellung wirkt. Der HOK-Block 0x0A5D7 (16 Byte ab 0x21D) enthält 0x22C.
    /// [APPROX] Das Remake sichert erst bei der Ernennung (<see cref="AppointNationalCoach"/>): Ohne Ernennung gibt es in der
    /// Schleife kein Menü, in dem der Schalter sich ändern könnte – Sicherung und Rückstellung sind dann wirkungslos.
    /// </remarks>
    private bool? _worldCupOptionBackup;
}
