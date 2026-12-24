using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public static partial class OriginalImport
{
    /// <summary>Plätze der Rekord-, Serien- und Platzsätze im Original (Vereine 0–51, Länder 52–63).</summary>
    public const int TeamSlots = 64;

    /// <summary>Versätze im Block DGROUP 0xAB7B (5524 Byte; Aufteilung an der Blocklänge und den Fundstellen der Felder).</summary>
    public const int HeadToHeadOffset = 0x000, SeriesOffset = 0xA00, ManagerSeriesOffset = 0xF40, RecordOpponentOffset = 0xF94,
        RecordOffset = 0x1194;

    /// <summary>Kopf-an-Kopf-Liste des Originals: vier Managerplätze (0x280 Byte je Manager, 10 je Gegner).</summary>
    public const int HeadToHeadManagers = 4;

    /// <summary>Tabellensatz eines Satzplatzes (DGROUP 0x825A + 0x50 · Satz) im Block 0x8257: Versatz eines DGROUP-Felds.</summary>
    public static int TableField(int dgroup, int slot) => dgroup - 0x8257 + TableRecordLength * slot;

    /// <summary>Länge eines Tabellensatzes (DGROUP 0x825A + 0x50 · Satz).</summary>
    public const int TableRecordLength = 0x50;
}

public sealed partial class GameState
{
    /// <summary>
    /// Sätze der Vereine und Länder 0–63 (Satzplatz → Vereinsindex nach Regel 1): laufende Serien DGROUP 0xB57B + 0x15 · Satz,
    /// Rekordserien der Manager 0xBABB + 0x15 · Manager, Rekorde 0xBD0F + 0x10 · Satz + 2 · Art mit Gegner 0xBB0F + 8 · Satz + Art,
    /// Kopf-an-Kopf-Liste 0xAB7B + 0x280 · Manager + 10 · Satz (alle im Block 0xAB7B); Strafminuten 0x82A1 + 0x50 · Satz (Wort) und
    /// Platzfelder 0x828B + 0x50 · Satz (Halbbytes, Feld i im Byte i / 2, gerades i unten; FILE03 gegen Tabelle 0x5CCB).
    /// [APPROX] Sätze, deren Verein im Remake keinen Index unter 64 hat, entfallen (nicht beobachtet).
    /// </summary>
    private void ApplyTeamTables(OriginalSaveGame save, int[] clubOf)
    {
        var block = save.Block("AB7B");
        var table = save.Block("8257");
        int? Team(int slot) => slot < clubOf.Length && clubOf[slot] < OriginalImport.TeamSlots ? clubOf[slot] : null;

        Array.Fill(National._headToHead, NationalModule.HeadToHeadEmpty);
        // Gegner der Rekorde ohne Wert: Füllwert des Spielstarts (Feld unten).
        _recordOpponentFill = block.AsSpan(OriginalImport.RecordOpponentOffset, 8 * OriginalImport.TeamSlots).ToArray();
        Array.Clear(National._teamRecords);
        Array.Clear(National._teamRecordOpponents);
        for (var slot = 0; slot < OriginalImport.TeamSlots; slot++)
        {
            if (Team(slot) is not { } club)
                continue;
            var target = Clubs[club];
            ApplySeries(target, block, slot);
            for (var kind = 0; kind < TeamRecords.Kinds; kind++)
            {
                var word = BinaryPrimitives.ReadUInt16LittleEndian(block.AsSpan(OriginalImport.RecordOffset + 0x10 * slot + 2 * kind));
                if (word == 0)
                    continue;
                var i = TeamRecords.Index(club, (TeamRecordKind)kind);
                National._teamRecords[i] = word;
                National._teamRecordOpponents[i] = Team(block[OriginalImport.RecordOpponentOffset + 8 * slot + kind]) ?? 0;
            }
            for (var m = 0; m < OriginalImport.HeadToHeadManagers; m++)
                for (var n = 0; n < NationalModule.HeadToHeadLength; n++)
                    National._headToHead[(m * TeamRecords.Teams + club) * NationalModule.HeadToHeadLength + n] =
                        block[OriginalImport.HeadToHeadOffset + 0x280 * m + NationalModule.HeadToHeadLength * slot + n];

            ApplyTableFields(target, table, slot);
        }
        ApplySeriesRecords(block);
    }

    /// <summary>Laufende Serien eines Vereins (Block 0xAB7B, <see cref="OriginalImport.SeriesOffset"/>).</summary>
    private static void ApplySeries(Club club, byte[] block, int slot)
    {
        for (var k = 0; k < Series.Count; k++)
            club.SeriesCurrent[k] = block[OriginalImport.SeriesOffset + Series.Count * slot + k];
    }

    /// <summary>Strafminuten, Platzfelder und Tabellenfeld eines Vereins aus seinem Tabellensatz (Block 0x8257).</summary>
    private static void ApplyTableFields(Club club, byte[] table, int slot)
    {
        club.LeaguePenaltyMinutes = BinaryPrimitives.ReadInt16LittleEndian(table.AsSpan(OriginalImport.TableField(0x82A1, slot)));
        for (var i = 0; i < FinanceModule.RankSlotCount; i++)
        {
            var b = table[OriginalImport.TableField(0x828B, slot) + i / 2];
            club.StoreRankSlot(i, i % 2 == 0 ? b & 0x0F : b >> 4);
        }
        // A046 (Schema 43): Tabellenfeld der Zuschauerformel DGROUP 0x8288 + 0x50 · Satz (0 = Platz 1).
        club.StoreTableRank(table[OriginalImport.TableField(0x8288, slot)]);
    }

    /// <summary>Rekordserien der Manager (Block 0xAB7B, <see cref="OriginalImport.ManagerSeriesOffset"/>).</summary>
    private void ApplySeriesRecords(byte[] block)
    {
        for (var m = 0; m < Math.Min(Managers.Count, OriginalImport.HeadToHeadManagers); m++)
            for (var k = 0; k < Series.Count; k++)
                Managers[m].SeriesRecords[k] = block[OriginalImport.ManagerSeriesOffset + Series.Count * m + k];
    }

    // Gegner der Vereinsrekorde ohne Wert (DGROUP 0xBB0F + 8 · Satz + Art, Block AB7B +0xF94).
    // [ORIGINAL] Der Spielstart füllt alle Gegner mit einem festen Satz (FILE01: 4, FILE09: 2, FILE10: 1); ein Rekord schreibt seinen
    // Gegner, ein Platz ohne Rekord behält den Füllwert oder den Gegner eines früheren Rekords (FILE14, FILE23). Der Füllwert ist eine
    // Satznummer vom Spielstart; wandert der Verein später in einen anderen Satz, bleibt er stehen (FILE10 im Modus „nur Verein“: 1,
    // der Verein mit Datenbankindex 0 steht in Satz 4). Der Import hält die Bytes fest, der Export schreibt sie unter die Rekorde.
    // [APPROX] Remake-eigene Stände füllen mit dem aktuellen Satz des Vereins 0; ein im Remake gelöschter Rekord hinterlässt keinen
    // Gegner.

    /// <summary>Gegnerbytes aller Sätze aus dem importierten Stand (8 · 64); null ohne Import.</summary>
    private byte[]? _recordOpponentFill;
}
