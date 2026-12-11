using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public static partial class OriginalImport
{
    /// <summary>Ewige Punkte eines Satzplatzes: Doppelwort DGROUP 0x82A3 + 0x50 · Satz (Tabellensatz +0x49).</summary>
    public const int EternalPointsField = 0x82A3;

    /// <summary>Titel eines Satzplatzes: drei Bytes DGROUP 0x8257 + 0x50 · Satz + k (Meister, DEB-Pokal, Europapokal).</summary>
    public const int EternalTitlesField = 0x8257;

    /// <summary>Ewige Bilanz im Managersatz: acht Wortpaare (Heim, Auswärts) ab 965B+0x13B.</summary>
    public const int ManagerBalanceOffset = 0x13B;

    /// <summary>Plätze der Ewigen Tabelle: Satzplätze 0–41 (em.exe Datei 0x2E382, 0x2E78D).</summary>
    public const int EternalSlots = 42;
}

/// <summary>
/// Ewige Tabelle und Ewige Bilanz der Manager aus dem HOK (Statistiken → Früher).
/// <list type="bullet">
/// <item>[ORIGINAL] Liste em.exe Datei 0x2E356: Satzplätze 0–41, Punkte = Doppelwort DGROUP 0x82A3 + 0x50 · Satz (Anzeige modulo
///   100.000, Datei 0x2E6E4–0x2E709), Titel k = Byte DGROUP 0x8257 + 0x50 · Satz + k (Meister, DEB-Pokal, Europapokal, Datei
///   0x2E730–0x2E75E). Fortgeschrieben am Saisonende (Datei 0x567A9: Punkte), angelegt mit 0 beim Spielstart (Datei 0x2F139).</item>
/// <item>[ORIGINAL] Bilanz des Managers am Zug (Datei 0x2E7C7–0x2E99D): Wortpaare Heim/Auswärts im Managersatz +0x13B Punkte+,
///   +0x13F Tore, +0x143 Gegentore, +0x147 Punkte− (angezeigt, solange DGROUP 0x6B0 = 0), +0x14B Spiele, +0x14F Siege, +0x153
///   Niederlagen, +0x157 Unentschieden. Fortgeschrieben am Saisonende aus dem Tabellensatz des Managervereins (Datei 0x558A5–0x55A76,
///   Punkte− = 2 · Spiele − Punkte+).</item>
/// <item>Probe FILE85: ESV KAUFBEUREN 100 Punkte mit Meister und DEB-Pokal, ES WEIßWASSER und KREFELDER EV je 52; Manager 1 (ES
///   WEIßWASSER) 74:14 Punkte, 229:103 Tore, 35 Siege, 5 Niederlagen, 4 Unentschieden.</item>
/// </list>
/// Das HOK liegt immer vor dem Saisonende seiner Saison (das Nachspielen bricht sonst ab); die Werte sind also die der
/// abgeschlossenen Saisons, und <see cref="RecordSeasonStatistics"/> zählt die laufende später wie das Original dazu.
/// </summary>
public sealed partial class GameState
{
    private void ApplyEternalStatistics(OriginalSaveGame save, int[] clubOf)
    {
        var table = save.Block("8257");
        _eternal.Clear();
        for (var slot = 0; slot < Math.Min(OriginalImport.EternalSlots, clubOf.Length); slot++)
        {
            var club = clubOf[slot];
            if (club >= NewGame.SelectableClubs)
                continue;
            var points = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(OriginalImport.TableField(OriginalImport.EternalPointsField, slot)));
            var titles = table.AsSpan(OriginalImport.TableField(OriginalImport.EternalTitlesField, slot), 3);
            if (points == 0 && titles.IndexOfAnyExcept((byte)0) < 0)
                continue;
            _eternal[club] = new EternalEntry
            {
                Club = club, Points = points, Championships = titles[0], CupWins = titles[1], EuropeanCupWins = titles[2],
            };
        }

        var records = save.Block("965B");
        _managerBalance.Clear();
        for (var m = 0; m < Managers.Count; m++)
        {
            var record = records.AsSpan(m * OriginalSaveGame.ManagerRecordLength + OriginalImport.ManagerBalanceOffset, 0x20).ToArray();
            int Word(int field, int side) => BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(4 * field + 2 * side));
            MatchBalance Side(int side) => new()
            {
                PointsPlus = Word(0, side), GoalsFor = Word(1, side), GoalsAgainst = Word(2, side), PointsMinus = Word(3, side),
                Wins = Word(5, side), Losses = Word(6, side), Draws = Word(7, side),
            };
            if (record.AsSpan().IndexOfAnyExcept((byte)0) >= 0)
                _managerBalance[m] = (Side(0), Side(1));
        }
    }

    /// <summary>Gegenstück zu <see cref="ApplyEternalStatistics"/>: Ewige Punkte und Titel der Satzplätze 0–41, Bilanz je Manager.</summary>
    private void WriteEternalStatistics(OriginalSaveWriter w, int[] slotOf)
    {
        var table = w.Block("8257");
        foreach (var (club, entry) in _eternal)
        {
            if (club >= slotOf.Length || slotOf[club] >= OriginalImport.EternalSlots)
                continue;
            var slot = slotOf[club];
            OriginalExport.Write32(table, OriginalImport.TableField(OriginalImport.EternalPointsField, slot), entry.Points);
            var titles = OriginalImport.TableField(OriginalImport.EternalTitlesField, slot);
            table[titles] = OriginalExport.Byte(entry.Championships);
            table[titles + 1] = OriginalExport.Byte(entry.CupWins);
            table[titles + 2] = OriginalExport.Byte(entry.EuropeanCupWins);
        }

        var records = w.Block("965B");
        foreach (var (m, (home, away)) in _managerBalance)
        {
            if (m >= Managers.Count)
                continue;
            var at = m * OriginalSaveGame.ManagerRecordLength + OriginalImport.ManagerBalanceOffset;
            MatchBalance[] sides = [home, away];
            for (var side = 0; side < 2; side++)
            {
                var b = sides[side];
                int[] words = [b.PointsPlus, b.GoalsFor, b.GoalsAgainst, b.PointsMinus, b.Wins + b.Losses + b.Draws, b.Wins, b.Losses, b.Draws];
                for (var field = 0; field < words.Length; field++)
                    OriginalExport.Write16(records, at + 4 * field + 2 * side, words[field]);
            }
        }
    }
}
