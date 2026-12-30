using EishockeyManager.Formats;

namespace EishockeyManager.Core;

/// <summary>
/// Strafbanksätze der Managervereine DGROUP 0xD095 + 6 · Manager + 3 · Platz, soweit sie auf leere Kaderplätze wirken: +1 „eingesetzt“
/// (0xD096) und +2 Kaderplatz + 1 (0xD097) des zuletzt eingetragenen Spielers.
/// </summary>
/// <remarks>
/// [ORIGINAL] Eine Strafe trägt nur einen Feldspieler ein (Datei 0x35B73–0x35BF6); für einen Torhüter oder ohne Spieler (0x378C5 = 100)
/// läuft die Zeit auf der Strafbank ohne Eintrag. 0x35691 prüft das beim Freiwerden nicht (Datei 0x35733–0x3579A): Mit Kaderplatz + 1
/// = 0 schreibt es auf Platz −1 des Managersatzes, also auf den 30. Platz (Index 29) des Satzes davor: +0x0A = altes 0xD096, +0x09 Bit 0
/// und +0x0D gelöscht. Danach ist 0xD097 = 0, und bei Platz 0 wird der Satz von Platz 1 dorthin kopiert, ohne ihn zu löschen
/// (Datei 0x357B8–0x35806; ebenso beim Nachrücken Datei 0x3563A–0x35686). Beleg: Verlauf FILE84 Tag 4, zwei Freigaben ohne Eintrag bei
/// Manager 1 (die einzigen der Verläufe FILE52 Tag 1–8 und FILE84 Tag 2–5) → Satz 0 Platz 29 +0x0A = 1; ebenso FILE77, FILE78, A706.
/// 0xD096 überlebt das Tagesende: Die nächste Freigabe ohne Eintrag schreibt den Wert des zuletzt eingetragenen Spielers. Im HOK
/// stehen die Sätze nicht, nach dem Programmstart sind sie 0; der Import beginnt deshalb mit 0. Der Spielstand des Remakes trägt sie
/// (<see cref="SquadModule.PenaltyBoxDressed"/>), damit ein geladener Stand wie der laufende weiterläuft.
/// [ABWEICHUNG] Bei Manager 0 liegt Platz −1 vor den Kadersätzen (DGROUP 0x5D98, 0x5D99 und 0x5D9C) in den Paarungen der Oberliga des
/// Spieltags (0x5D7B + 24): Das Original überschreibt dort Vereine laufender Paarungen (Gast der dritten, Heim der vierten, Gast der fünften);
/// sie spielen den Rest des Spieltags mit den Werten von Vereinssatz 0 oder 1. Das ist ein Fehler des Originals, das Remake lässt sie stehen.
/// Beleg: Mitschnitt FILE73 Tag 1, 6 und 12. Für den Verlaufsvergleich schaltet <see cref="OriginalPairOverwrite"/> das Überschreiben ein.
/// [APPROX] Steht auf dem 30. Platz ein Spieler (nur nach einer Rückkehr bei 29 Spielern), schreibt das Original auf ihn; das Remake nicht.
/// </remarks>
internal sealed class PenaltyBoxRecord
{
    /// <summary>Plätze je Manager (0xD095 + 6 · Manager + 3 · Platz).</summary>
    internal const int Slots = 2;

    private readonly SquadModule _squads;
    private readonly int _manager;

    private PenaltyBoxRecord(SquadModule squads, int manager) => (_squads, _manager) = (squads, manager);

    private Span<bool> Entered => _squads.PenaltyBoxEntered.AsSpan(Slots * _manager, Slots);

    private Span<bool> Dressed => _squads.PenaltyBoxDressed.AsSpan(Slots * _manager, Slots);

    private static readonly ComparisonSwitch s_originalPairOverwrite = new();

    /// <summary>
    /// [REMAKE] Vergleichsschalter „Paarungen der Oberliga wie im Original überschreiben“ (<see cref="ComparisonSwitch"/>, siehe Klasse). Er wirkt auf
    /// die Rechnung der Minuten (<see cref="LiveMatchDay"/>); Tabelle und Statistik schreibt das Remake weiter den angesetzten Vereinen gut.
    /// </summary>
    public static ComparisonScope OriginalPairOverwrite() => s_originalPairOverwrite.Begin();

    /// <summary>Gilt der Vergleichsschalter <see cref="OriginalPairOverwrite"/> im laufenden Ablauf?</summary>
    public static bool IsOriginalPairOverwrite => s_originalPairOverwrite.IsOn;

    /// <summary>Freiwerden ohne Eintrag bei Manager 0 mit altem 0xD096; nur mit <see cref="OriginalPairOverwrite"/> gesetzt.</summary>
    internal Action<bool>? PairOverwrite { get; set; }

    /// <summary>Satz von Manager <paramref name="manager"/> (0–3) im laufenden Spiel.</summary>
    internal static PenaltyBoxRecord Of(GameState game, int manager) => new(game.Squads, manager);

    /// <summary>Feldspieler auf Platz <paramref name="slot"/> eingetragen (bis dahin eingesetzt, Datei 0x35BAB–0x35BD4).</summary>
    internal void Enter(int slot) => Entered[slot] = Dressed[slot] = true;

    /// <summary>Freiwerden von Platz <paramref name="slot"/> (0x35691).</summary>
    internal void Return(int slot)
    {
        if (!Entered[slot] && _manager > 0)
            _squads.WriteBeforeFirstSlot(_manager, Dressed[slot]);
        else if (!Entered[slot])
            PairOverwrite?.Invoke(Dressed[slot]);
        Entered[slot] = false;
        if (slot == 0)
            MoveUp();
    }

    /// <summary>Satz von Platz 1 nach Platz 0 kopieren; Platz 1 bleibt stehen.</summary>
    internal void MoveUp() => (Entered[0], Dressed[0]) = (Entered[1], Dressed[1]);

    /// <summary>Tagesende: noch eingetragene Spieler wieder eingesetzt, 0xD097 = 0 (Datei 0x550DE–0x55194).</summary>
    internal void EndDay() => Entered.Clear();
}

public sealed partial class SquadModule
{
    private readonly bool[] _penaltyBoxEntered = new bool[SquadResidueRecords * PenaltyBoxRecord.Slots];
    private readonly bool[] _penaltyBoxDressed = new bool[SquadResidueRecords * PenaltyBoxRecord.Slots];

    /// <summary>0xD097 ≠ 0 je Manager und Platz: Feldspieler eingetragen (<see cref="PenaltyBoxRecord"/>).</summary>
    internal bool[] PenaltyBoxEntered => _penaltyBoxEntered;

    /// <summary>0xD096 je Manager und Platz: „eingesetzt“ des zuletzt eingetragenen Spielers (<see cref="PenaltyBoxRecord"/>).</summary>
    internal bool[] PenaltyBoxDressed => _penaltyBoxDressed;

    /// <summary>
    /// 0x35691 auf Platz −1 des Satzes <paramref name="manager"/> = 30. Platz des Satzes davor (<see cref="PenaltyBoxRecord"/>), in die
    /// Reste des importierten Stands (<see cref="_squadResidue"/>), die der Export auf freie Plätze schreibt.
    /// </summary>
    internal void WriteBeforeFirstSlot(int manager, bool dressed)
    {
        var at = manager * 0x618 - OriginalSaveGame.SquadSlotLength;
        if (!_poolResidueKept || _squadResidue[at + 0x0F] != 0)
            return;
        _squadResidue[at + 0x0A] = (byte)(dressed ? 1 : 0);
        _squadResidue[at + 0x09] &= 0xFE;
        _squadResidue[at + 0x0D] = 0;
    }

    // Kaderplätze ohne Spieler (+0x0F = 0) der Managersätze 0–3 (DGROUP 0x5DC3 + 0x618 · Satz + 0x34 · Platz) aus dem zuletzt
    // importierten Original-Stand.
    // [ORIGINAL] Das Spiel schreibt Tore auch Plätzen ohne Spieler gut: im Verlauf FILE52 (ein Manager) zählt Satz 1 Platz 18 und 24 an
    // Tag 3 +0x03 und den Vereinswert +0x22 auf 1, ebenso FILE36–FILE46 Satz 1 Platz 16, 17, 20: Tore des Vereinssatzes 0 in einer
    // Managerpaarung landen auf dem ersten freien Managersatz (Torschütze 0x541D9, ScorerRegister); das Remake zählt sie
    // hier (CountVacantGoal). Den 30. Platz schreibt auch die Strafbank (PenaltyBoxRecord).
    // [APPROX] Die Reste rücken beim Freigeben eines Platzes (0x425B6) nicht nach; der Export schreibt auf Plätze, die in Remake und
    // Import frei sind, die gelesenen bzw. gezählten Bytes.

    private const int SquadResidueRecords = 4;

    /// <summary>Kadersätze 0–3 des importierten Stands; nur gültig mit <see cref="_poolResidueKept"/>.</summary>
    private readonly byte[] _squadResidue = new byte[SquadResidueRecords * 0x618];

    /// <summary>Import: Kadersätze 0–3 des Originals festhalten (Block 5DC3).</summary>
    internal void KeepSquadResidue(ReadOnlySpan<byte> squad)
    {
        squad[.._squadResidue.Length].CopyTo(_squadResidue);
        Array.Clear(_penaltyBoxEntered); // nicht im HOK (PenaltyBoxRecord)
        Array.Clear(_penaltyBoxDressed);
    }

    /// <summary>Export: freie Plätze, die auch im importierten Stand frei waren, mit dessen Bytes füllen.</summary>
    internal void WriteSquadResidue(Span<byte> squad)
    {
        if (!_poolResidueKept)
            return;
        for (var at = 0; at < _squadResidue.Length; at += OriginalSaveGame.SquadSlotLength)
        {
            if (at % 0x618 + OriginalSaveGame.SquadSlotLength > 0x618)
                continue;
            if (squad[at + 0x0F] != 0 || _squadResidue[at + 0x0F] != 0 || squad.Slice(at, OriginalSaveGame.SquadSlotLength).ContainsAnyExcept((byte)0))
                continue;
            _squadResidue.AsSpan(at, OriginalSaveGame.SquadSlotLength).CopyTo(squad[at..]);
        }
    }

    // Reihenbyte +0x15 der Markt-Plätze (Satz 4) und des Nationalkaders (Satz 5) sowie der Preis +0x2C des Nationalkaders aus dem
    // importierten Stand.
    // [ORIGINAL] Kaderplatz +0x15 = Teil (Bit 7) und Reihe + 1. Markt-Plätze und Plätze des Nationalkaders behalten es, auch wenn der
    // Spieler dort nicht aufgestellt ist (FILE26: Markt-Platz 7 = 0x82; FILE19: Nationalkader Platz 25 = 0x83, nicht in der
    // Aufstellung). Wer es dort schreibt, ist nicht belegt (der Markt-Platz entsteht in 0x42CB1 auf einem freien Platz, dessen Reste
    // bleiben, TransferMarket unten). [APPROX] Das Remake führt dort keine Reihe; der Import hält das Byte je Platz mit dem
    // Poolindex fest, der Export schreibt es, solange derselbe Spieler auf dem Platz steht und das Remake keine Reihe schreibt.
    // [APPROX] Ebenso der Preis +0x2C–0x2F eines Platzes im Nationalkader (FILE77, FILE78, A706, A706B, A706BN, A706N: freier Platz 7 =
    // 0x124F80, Rest eines früheren Spielers); das Remake führt dort keinen Preis, wer ihn schreibt, ist nicht gelesen.

    /// <summary>Versatz im Block 5DC3 → (Poolindex +0x0F, Byte +0x15) der Sätze 4 und 5.</summary>
    private readonly Dictionary<int, (byte Pool, byte Line)> _lineResidue = [];

    /// <summary>Versatz im Block 5DC3 → (Poolindex +0x0F, Preis +0x2C) des Nationalkaders (Satz 5).</summary>
    private readonly Dictionary<int, (byte Pool, uint Price)> _nationalPriceResidue = [];

    /// <summary>Import: Reihenbyte der Markt-Plätze und des Nationalkaders festhalten.</summary>
    internal void KeepLineResidue(ReadOnlySpan<byte> squad)
    {
        _lineResidue.Clear();
        for (var record = OriginalImport.MarketRecord; record <= OriginalImport.NationalRecord; record++)
            for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
            {
                var at = record * 0x618 + k * OriginalSaveGame.SquadSlotLength;
                if (at + OriginalSaveGame.SquadSlotLength <= squad.Length && squad[at + 0x15] != 0 && squad[at + 0x0F] != 0)
                    _lineResidue[at] = (squad[at + 0x0F], squad[at + 0x15]);
            }
        _nationalPriceResidue.Clear();
        for (var k = 0; k < OriginalSaveGame.SquadSlotsPerManager; k++)
        {
            var at = OriginalImport.NationalRecord * 0x618 + k * OriginalSaveGame.SquadSlotLength;
            if (at + OriginalSaveGame.SquadSlotLength > squad.Length)
                continue;
            var price = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(squad[(at + 0x2C)..]);
            if (price != 0)
                _nationalPriceResidue[at] = (squad[at + 0x0F], price);
        }
    }

    /// <summary>Export: Reihenbyte zurückschreiben, wo derselbe Spieler steht und das Remake 0 schreibt.</summary>
    internal void WriteLineResidue(Span<byte> squad)
    {
        foreach (var (at, (pool, line)) in _lineResidue)
            if (squad[at + 0x0F] == pool && squad[at + 0x15] == 0)
                squad[at + 0x15] = line;
        foreach (var (at, (pool, price)) in _nationalPriceResidue)
            if (squad[at + 0x0F] == pool && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(squad[(at + 0x2C)..]) == 0)
                System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(squad[(at + 0x2C)..], price);
    }

    // Bytes der Poolsätze far:8253 (33 Byte je Platz), die das Remake nicht führt, aus dem zuletzt importierten Original-Stand: Reste
    // eines früheren Namens hinter dem Nullbyte (+0x00–0x11) und Satz 0. Ausländerkennung (+0x13) und Länderspiele (+0x19) führt der
    // Spieler (Player.IsForeigner, Player.Caps); der Export schreibt sie von dort.
    // [ORIGINAL] Name: Das Original setzt einen neuen Namen mit Kopieren bis zum Nullbyte ein; die Bytes dahinter bleiben vom
    //   früheren Namen stehen (TAG01 Pool 31 und 110, FILE10, FILE12–FILE14). Der Export schreibt den Namen und dahinter den Rest des
    //   importierten Satzes – das ist das Kopieren über den gelesenen Satz. [APPROX] Benennt das Remake einen Platz mehrmals um, steht
    //   dahinter weiter der gelesene Rest, nicht der des Zwischennamens.
    // Satz 0 ganz: [ORIGINAL] Das Spiel schreibt Tore eines Platzes ohne Spieler dem Poolindex 0 gut (TAG03–TAG08
    //   +0x1B = 2, FILE36–FILE46): Tore des Vereinssatzes 0 auf dem ersten freien Managersatz (CountVacantGoal). Der
    //   Export schreibt den gelesenen und so fortgezählten Satz.

    /// <summary>Poolsätze des importierten Stands (Platz × Byte); nur gültig mit <see cref="_poolResidueKept"/>.</summary>
    private readonly byte[,] _poolResidue = new byte[TransferPoolRules.Size, OriginalSaveGame.PoolRecordLength];

    /// <summary>Stammt der Spielstand aus einem Original-Stand (Import)? Remake-eigene Stände haben keine Reste.</summary>
    private bool _poolResidueKept;

    /// <summary>Import: Poolsätze des Originals festhalten (Block far:8253).</summary>
    internal void KeepPoolResidue(ReadOnlySpan<byte> pool)
    {
        for (var i = 0; i < TransferPoolRules.Size; i++)
            for (var b = 0; b < OriginalSaveGame.PoolRecordLength; b++)
                _poolResidue[i, b] = pool[i * OriginalSaveGame.PoolRecordLength + b];
        _poolResidueKept = true;
    }

    /// <summary>Byte <paramref name="offset"/> des Poolsatzes <paramref name="index"/> im importierten Stand, ohne Import 0.</summary>
    private byte KeptPoolByte(int index, int offset) => _poolResidueKept ? _poolResidue[index, offset] : (byte)0;

    /// <summary>Export: Reste in die geschriebenen Poolsätze eintragen (nach Namen und Werten, siehe Klasse).</summary>
    internal void WritePoolResidue(Span<byte> pool)
    {
        if (!_poolResidueKept)
            return;
        // Satz 0 gehört keinem Spieler (Platz ohne Spieler: Poolindex 0); das Original zählt dort Tore, die 0x541D9 einem Platz ohne
        // Spieler gutschreibt (Verlauf FILE52 Tag 3, docs/analyse/dosbox-debug.md §4, 8253[0]+1B; CountVacantGoal).
        for (var b = 0; b < OriginalSaveGame.PoolRecordLength; b++)
            pool[b] = _poolResidue[0, b];
        for (var i = 1; i < TransferPoolRules.Size; i++)
        {
            var e = pool.Slice(i * OriginalSaveGame.PoolRecordLength, OriginalSaveGame.PoolRecordLength);
            var end = e[..0x12].IndexOf((byte)0);
            for (var b = end + 1; end >= 0 && b < 0x12; b++)
                e[b] = _poolResidue[i, b];
        }
    }

    /// <summary>
    /// [ORIGINAL] Saisonwechsel: Poolsatz +0x1B der Torhüter in Managerkadern (Gegentore aus der Rangliste) wird im letzten Managerzug 0
    /// (Datei 0x276D1; Beleg FILE84 → TAG01, Verlauf Tag 1), also nicht im Modus „nur Weltkugel“.
    /// </summary>
    internal void ClearGoalsAgainstResidue()
    {
        for (var i = 1; i < TransferPoolRules.Size && !_game.National.WorldOnly; i++)
            _poolResidue[i, 0x1B] = 0;
    }

    /// <summary>
    /// Poolplatz <paramref name="index"/> hat einen neuen Namen: [ORIGINAL] 0x5ACA0 schreibt 0x14 Byte (Datei 0x5AED6–0x5AEFC), hinter dem
    /// Nullbyte bleibt kein Rest des früheren Namens (Beleg FILE84 → TAG01, Verlauf Tag 1).
    /// </summary>
    internal void ClearPoolNameResidue(int index)
    {
        if (index < TransferPoolRules.Size)
            for (var b = 0; b < 0x12; b++)
                _poolResidue[index, b] = 0;
    }

    // „Automatisch aufstellen“ im gesicherten Zug umgeschaltet (DGROUP 0x375 + 2 · Satz ≠ 0x376 + 2 · Satz).
    // [ORIGINAL] 0x375 + 2 · Satz ist die aktuelle Einstellung, 0x376 + 2 · Satz die vom Spieltag gesicherte (Datei 0x54FDC); der
    // Tageslauf holt am Ereignistag vor den Managerzügen 0x375 := 0x376 zurück (Datei 0x54D84–0x54D9E). Ein Stand, in dessen Zug die
    // Einstellung umgeschaltet wurde, trägt beide Werte (FILE06, FILE24, FILE32, FILE33: Satz 0 = 0/1; FILE47: Satz 5 = 0/1). Das
    // Remake führt einen Wert je Manager und übernimmt beim Import den gesicherten (OriginalImport.Tactics.cs). Der Import hält den
    // aktuellen Wert fest; der Export schreibt ihn, solange der Tag des Imports läuft und das Remake den gesicherten Wert führt.
    // Das Laden am Ereignistag (ResumeTurnAfterLoad) verwirft ihn wie das Original. [APPROX] Nach dem Laden an einem Tag
    // ohne Ereignis zeigt das Original 0x375 bis zum nächsten Ereignistag; das Remake schreibt es nur bis zum Tageswechsel.

    /// <summary>Aktueller und gesicherter Wert je Satz (0–5) mit 0x375 ≠ 0x376 aus dem importierten Stand.</summary>
    private readonly Dictionary<int, (byte Current, byte Saved)> _autoLineupResidue = [];

    /// <summary>Saison und Tag, für die <see cref="_autoLineupResidue"/> gilt.</summary>
    private (int Season, int Day) _autoLineupResidueAt;

    /// <summary>Import: Sätze mit umgeschalteter Einstellung festhalten.</summary>
    internal void KeepAutoLineupResidue(byte[] block)
    {
        _autoLineupResidue.Clear();
        for (var r = 0; 2 * r + 1 < block.Length; r++)
            if (block[2 * r] != block[2 * r + 1])
                _autoLineupResidue[r] = (block[2 * r], block[2 * r + 1]);
        _autoLineupResidueAt = (_game.Season, _game.CurrentDay);
    }

    /// <summary>
    /// Laden am Ereignistag: 0x375 := 0x376 (Datei 0x54D84–0x54D9E); nach dem Tageswechsel des Markierungstags nur für die Sätze der
    /// Manager (Datei 0x552E3–0x55329, <paramref name="managersOnly"/>).
    /// </summary>
    internal void DropAutoLineupResidue(bool managersOnly = false)
    {
        foreach (var r in _autoLineupResidue.Keys.Where(r => !managersOnly || r < _game.Managers.Count).ToList())
            _autoLineupResidue.Remove(r);
    }

    /// <summary>Export: aktuellen Wert der umgeschalteten Sätze schreiben (nach den Einstellungen des Remakes).</summary>
    internal void WriteAutoLineupResidue(byte[] block)
    {
        if (_autoLineupResidueAt != (_game.Season, _game.CurrentDay))
            return;
        foreach (var (r, (current, saved)) in _autoLineupResidue)
            if (2 * r + 1 < block.Length && block[2 * r + 1] == saved && block[2 * r] == saved)
                block[2 * r] = current;
    }

    /// <summary>
    /// Tor auf dem freien Managersatz <paramref name="goal"/>.Record, Kaderplatz [0xE2A7]. [ORIGINAL] Datei 0x542AC–0x54333: Kaderplatz
    /// +0x22 (Wort) und +0x03 je Wettbewerb (Grenze 0xFF), in Wettbewerb 0 auch Poolsatz +0x1B des Platzes (Grenze 0xFF); der Platz
    /// hat keinen Spieler (+0x0F = 0), es zählt also Poolsatz 0. Geschrieben in die Reste des importierten Stands
    /// (<see cref="_squadResidue"/>, <see cref="_poolResidue"/>), die der Export auf freie Plätze bzw. Poolsatz 0 schreibt.
    /// [APPROX] Ohne importierten Stand (Spielstart im Remake) zählt nichts; ein freier Satz mit Spielerresten zählt wie ein leerer.
    /// </summary>
    internal void CountVacantGoal(VacantGoal goal, CompetitionSlot competition)
    {
        if (!_poolResidueKept || goal.Record >= SquadResidueRecords || goal.Slot is < 0 or >= OriginalSaveGame.SquadSlotsPerManager)
            return;
        var at = goal.Record * 0x618 + goal.Slot * OriginalSaveGame.SquadSlotLength;
        var c = (int)competition;
        var pool = _squadResidue[at + 0x0F];
        if (competition == CompetitionSlot.League && _poolResidue[pool, 0x1B] < 0xFF)
            _poolResidue[pool, 0x1B]++;
        var word = at + 0x22 + 2 * c;
        var value = _squadResidue[word] | (_squadResidue[word + 1] << 8);
        if (value < 0xFF)
        {
            value++;
            _squadResidue[word] = (byte)value;
            _squadResidue[word + 1] = (byte)(value >> 8);
        }
        if (_squadResidue[at + 0x03 + c] < 0xFF)
            _squadResidue[at + 0x03 + c]++;
    }
}

/// <summary>
/// Reste im Markt-Satz 4 hinter dem letzten Angebot: Kaderplätze DGROUP 0x7623 + k · 0x34 mit +0x0F = 0, k = Listenlänge … 10.
/// </summary>
/// <remarks>
/// [ORIGINAL] 0x425B6 (Stub 0x108:0x48; Argumente Platz k, Schalter, letzter Platz) gibt einen Kaderplatz frei: Ist k nicht der
/// letzte Platz, verschiebt es die Plätze k + 1 … letzter nach k … letzter − 1 (memmove 0x0B830, Länge (letzter − k) · 0x34, Datei
/// 0x4263C–0x42696); danach setzt es nur +0x0F des letzten Platzes auf 0 (Datei 0x426B2). Alle übrigen Bytes des letzten Platzes
/// bleiben stehen. Für den Markt ist der letzte Platz immer 10 (Kauf Datei 0x474A7, Rücknahme Datei 0x4794A, Gebot angenommen
/// über den Kaufzweig, Listenwechsel 0x494EF Datei 0x49516, neuer Manager Datei 0x29B12). Belege: FILE41 Platz 10 = Platz 9 mit
/// +0x0F = 0; FILE43/FILE43A Plätze 8–10, FILE44A/FILE46 Plätze 7–10 dieselbe Kopie (jede weitere Freigabe zieht den Rest einen
/// Platz nach vorn). Ein neues Angebot belegt den ersten freien Platz ganz und verdeckt den Rest.
/// </remarks>
public sealed partial class TransferMarket
{
    /// <summary>Letzter Platz des Markt-Satzes, den 0x425B6 verschiebt (Argument 10).</summary>
    internal const int LastMarketSlot = MaxListings - 1;

    /// <summary>Bytes der Markt-Plätze 0 … 10, gültig ab der Listenlänge (darunter verdeckt durch die Angebote).</summary>
    private readonly byte[,] _marketResidue = new byte[MaxListings, OriginalSaveGame.SquadSlotLength];

    /// <summary>Rest auf Markt-Platz <paramref name="slot"/> (Export, nur hinter der Liste).</summary>
    internal void CopyMarketResidue(int slot, Span<byte> target)
    {
        for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
            target[i] = _marketResidue[slot, i];
    }

    /// <summary>Import: Platz <paramref name="slot"/> ohne Spieler (+0x0F = 0) übernimmt seine Bytes.</summary>
    internal void SetMarketResidue(int slot, ReadOnlySpan<byte> bytes)
    {
        for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
            _marketResidue[slot, i] = bytes[i];
    }

    /// <summary>
    /// Bild des letzten Markt-Platzes vor einer Freigabe, solange er belegt ist (sonst <c>null</c>). Aufrufer, die den Spieler vor
    /// der Freigabe verändern (Kauf), holen es vorher.
    /// </summary>
    internal byte[]? LastMarketSlotImage(GameState? game) =>
        _listings.Count > LastMarketSlot && game is not null ? game.Transfers.MarketSlotImage(_listings[LastMarketSlot]) : null;

    /// <summary>
    /// [ORIGINAL] 0x425B6(k, ·, 10) für den Markt, vor dem Entfernen eines Angebots aufgerufen (siehe Klasse): Ist Platz 10 belegt,
    /// bleibt sein Bild mit +0x0F = 0 stehen; sonst rücken die Reste hinter der Liste einen Platz nach vorn, Platz 10 bleibt.
    /// [APPROX] Ohne Spielzustand (Rücknahme ohne <see cref="GameState"/>) bleibt Platz 10 leer.
    /// </summary>
    private void ShiftMarketResidue(GameState? game, byte[]? lastImage = null)
    {
        var count = _listings.Count;
        if (count > LastMarketSlot)
        {
            var image = lastImage ?? LastMarketSlotImage(game) ?? new byte[OriginalSaveGame.SquadSlotLength];
            image[0x0F] = 0;
            SetMarketResidue(LastMarketSlot, image);
            return;
        }
        for (var j = Math.Max(count - 1, 0); j < LastMarketSlot; j++)
            for (var i = 0; i < OriginalSaveGame.SquadSlotLength; i++)
                _marketResidue[j, i] = _marketResidue[j + 1, i];
    }
}

/// <summary>
/// Verein des letzten unaufgeforderten Angebots im Kaderplatz +0x16, auch nachdem das Angebot erloschen ist.
/// </summary>
/// <remarks>
/// [ORIGINAL] Verfall (Datei 0x07626–0x07673), Anklicken (Datei 0x46E04–0x46ED2) und Saisonende (Datei 0x274EB) löschen nur
/// Bit 0x40 von +0x09 und die Meldung; der Verein in +0x16 bleibt stehen (FILE44A, FILE44B, FILE46 Satz 0 Platz 10: 0x1E bzw.
/// 0x14 ohne Angebot). Ein neuer Kaderplatz beginnt leer (memset Datei 0x42E3A, <see cref="ApplyNewSlot"/>).
/// </remarks>
public sealed partial class Player
{
    /// <summary>Verein des zuletzt gesetzten Angebots (+0x16), null ohne Angebot seit dem Beginn des Kaderplatzes.</summary>
    public Club? OfferClubResidue { get; private set; }

    internal void SetOfferClubResidue(Club? value) => OfferClubResidue = value;
}

public sealed partial class SquadModule
{
    /// <summary>0x84D7(0): Felder des letzten Spiels aller Vereinssätze (Datei 0x84F7–0x857D, <see cref="Tactics.BeginMatchDay"/>).</summary>
    internal void PrepareMatchDayRecords()
    {
        var nation = _game.National.NationalCoach?.Nation;
        foreach (var club in _game.Clubs)
            MatchEngine.FieldTactics(_game, club).BeginMatchDay(managed: club.LineupOwner is not null || club.Index == nation);
    }

    /// <summary>
    /// Steht der Verein in einem der sechs Managersätze (965B +0x14)? [ORIGINAL] Sätze 0–3 mit Manager dessen Verein, ohne Manager 0, also
    /// Vereinssatz 0 (FILE01, FILE52, FILE84); Satz 4 0xFD; Satz 5 das Land des Bundestrainers, ohne Amt 0xFD.
    /// </summary>
    internal bool InManagerRecord(Club club) => club.LineupOwner is not null || club.Index == _game.National.NationalCoach?.Nation
        || (_game.Managers.Count < GameSetup.MaxManagers && club.League == League.Bundesliga
            && _game.Seasons.LeagueSlots(League.Bundesliga) is [var first, ..] && first == club.Index);

    /// <summary>Saisonwechsel: Kaderplatz +0x16 behält die Satznummer (<see cref="GameState.MoveSlotNumbers"/>).</summary>
    internal void MoveOfferClubs(int[] successor)
    {
        foreach (var player in _game.Clubs.Where(c => c.LineupOwner is not null).SelectMany(c => c.Players))
            if (player.OfferClubResidue is { } club && player.UnsolicitedOffer is null)
                player.SetOfferClubResidue(_game.Clubs[successor[club.Index]]);
    }
}
