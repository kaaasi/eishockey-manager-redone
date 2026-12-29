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

    /// <summary>Saisonverlauf im Managersatz: 50 Einträge zu 4 Byte ab 965B+0x18 (Liga, Liga-Stufe, DEB-Pokal, Europapokal).</summary>
    public const int HistoryOffset = 0x18, HistoryEntries = 50;

    /// <summary>Eintrag ohne Saison (Ligabyte 0xFF).</summary>
    public const byte HistoryEmpty = 0xFF;

    /// <summary>WM-Platzfolge eines Landes: Bytes DGROUP 0x828B + 0x50 · Satz (0 beendet die Folge), höchstens 16 WMs.</summary>
    public const int WorldCupPlacesField = 0x828B;

    /// <summary>Platz der Länder, die keinen der Plätze 1–8 erreichen (em.exe Datei 0x31266–0x31291).</summary>
    public const byte WorldCupUnplaced = 11;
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
/// abgeschlossenen Saisons, und <see cref="StatisticsModule.RecordSeasonStatistics"/> zählt die laufende später wie das Original dazu.
/// </summary>
public sealed partial class StatisticsModule
{
    internal void ApplyEternalStatistics(OriginalSaveGame save, int[] clubOf)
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
        for (var m = 0; m < _game.Managers.Count; m++)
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
        ApplyManagerHistory(save);
        KeepHistoryEmpty(save); // leere Einträge hinzugekommener Manager (ManagerResidue.cs)
        _game.Cups.KeepTableBackupCurrent(save); // Sicherung der Tabelle nach einem hinzugekommenen Manager (MatchDayTables.cs)
        _game.National.ApplyWorldCupRankings(save, clubOf);
    }

    /// <summary>
    /// Saisonverlauf je Manager (Statistiken → Verein) aus dem Managersatz.
    /// <list type="bullet">
    /// <item>[ORIGINAL] Schreiber am Saisonende Datei 0x55AE1–0x55DBD: Eintrag i = Saisonzähler DGROUP 0x3BD (ab 50 Saisons rücken
    ///   die Einträge um eins nach vorn und der neue steht auf 49), je 4 Byte ab 965B+0x18: +0 Platz + DGROUP 0x7C0[Liga] bzw.
    ///   Play-off-Stufe 0x33–0x35, Meister Bit 7; +1 Liga-Stufe 965B+0xEB (0 Bundesliga, 1 2. Liga, 2 Oberliga); +2 DEB-Pokal
    ///   (Runde, Sieger Bit 7, 0x1E nicht im Wettbewerb); +3 Europapokal (8 + Stufe: 10 Gruppe, 12 Endrunde, 0x8D Sieger, 0 nicht im Wettbewerb).</item>
    /// <item>[ORIGINAL] FILE85 Manager 1: 0x0D 0x01 0x1E 0x00 = „1993 1. Platz der Zweite Liga“, DEB-Pokal nicht im Wettbewerb.</item>
    /// <item>[APPROX] Der Verein einer Saison steht nicht im Eintrag; das Remake setzt den heutigen Verein des Managers. Rang bei
    ///   Meister und Play-off-Aus 0 (die Anzeige nennt dort keinen Platz). Einträge mit Ligabyte 0xFF (Manager kam später dazu)
    ///   entfallen.</item>
    /// </list>
    /// </summary>
    private void ApplyManagerHistory(OriginalSaveGame save)
    {
        var records = save.Block("965B");
        var completed = _game.Season - GameState.FirstSeason;
        var count = Math.Min(completed, OriginalImport.HistoryEntries);
        _managerHistory.Clear();
        for (var m = 0; m < _game.Managers.Count; m++)
        {
            var list = new List<ManagerSeasonHistory>();
            for (var i = 0; i < count; i++)
            {
                var at = m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * i;
                if (records[at] == OriginalImport.HistoryEmpty)
                    continue;
                list.Add(HistoryEntry(GameState.FirstSeason + completed - count + i, _game.Managers[m].ClubIndex, records.AsSpan(at, 4)));
            }
            if (list.Count > 0)
                _managerHistory[m] = list;
        }
    }

    private static ManagerSeasonHistory HistoryEntry(int season, int club, ReadOnlySpan<byte> code)
    {
        var league = (League)Math.Clamp((int)code[1], 0, 2);
        var outcome = (code[0] & 0x80) != 0 ? LeagueOutcome.GermanChampion : code[0] switch
        {
            0x33 => LeagueOutcome.PlayoffQuarterFinal,
            0x34 => LeagueOutcome.PlayoffSemiFinal,
            0x35 => LeagueOutcome.PlayoffFinal,
            _ => LeagueOutcome.Rank,
        };
        var rank = outcome == LeagueOutcome.Rank ? code[0] - 12 * (int)league : 0;
        var deb = code[2] == SeasonCodes.DebNotParticipating ? CupOutcome.NotParticipating
            : (code[2] & 0x80) != 0 ? CupOutcome.Winner : CupOutcome.Eliminated;
        var debRound = deb == CupOutcome.NotParticipating ? 0 : Math.Max(0, (code[2] & 0x7F) - 1);
        var europe = code[3] switch
        {
            0 => CupOutcome.NotParticipating,
            SeasonCodes.EuropeWinner => CupOutcome.Winner,
            _ => CupOutcome.Eliminated,
        };
        return new ManagerSeasonHistory(season, club, league, rank, outcome, deb, debRound, europe, europe == CupOutcome.Eliminated && code[3] - 8 >= EuropeanCup.FinalRoundStage);
    }

    /// <summary>
    /// Gegenstück zu <see cref="ApplyEternalStatistics"/>: Ewige Punkte und Titel der Satzplätze 0–41, Saisonverlauf und Bilanz je
    /// Manager.
    /// </summary>
    internal void WriteEternalStatistics(OriginalSaveWriter w, int[] slotOf)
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

        _game.National.WriteWorldCupRankings(table, slotOf);

        var records = w.Block("965B");
        WriteHistoryEmpty(records); // (ManagerResidue.cs)
        foreach (var (m, list) in _managerHistory)
        {
            if (m >= _game.Managers.Count)
                continue;
            var completed = _game.Season - GameState.FirstSeason;
            var count = Math.Min(completed, OriginalImport.HistoryEntries);
            foreach (var h in list)
            {
                var i = h.Season - (GameState.FirstSeason + completed - count);
                if (i < 0 || i >= count)
                    continue;
                var codes = SeasonCodes.Of(h);
                var at = m * OriginalSaveGame.ManagerRecordLength + OriginalImport.HistoryOffset + 4 * i;
                records[at] = codes.League;
                records[at + 1] = (byte)h.League;
                records[at + 2] = codes.Deb;
                records[at + 3] = codes.Europe;
            }
        }
        foreach (var (m, (home, away)) in _managerBalance)
        {
            if (m >= _game.Managers.Count)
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

    /// <summary>[ORIGINAL] Über-/Unterzahl 965B+0x177 (DGROUP 0x97D2 + 2 · k), Wörter.</summary>
    internal static void ApplyPowerPlayCounts(Manager manager, ReadOnlySpan<byte> record)
    {
        for (var k = 0; k < manager.PowerPlayCounts.Count; k++)
            manager.WritablePowerPlayCounts[k] = BinaryPrimitives.ReadInt16LittleEndian(record[(0x177 + 2 * k)..]);
    }

    /// <summary>Laufende Serien eines Vereins (Block 0xAB7B, <see cref="OriginalImport.SeriesOffset"/>).</summary>
    internal static void ApplySeries(Club club, byte[] block, int slot)
    {
        for (var k = 0; k < Series.Count; k++)
            club.WritableSeriesCurrent[k] = block[OriginalImport.SeriesOffset + Series.Count * slot + k];
    }

    /// <summary>Strafminuten, Platzfelder und Tabellenfeld eines Vereins aus seinem Tabellensatz (Block 0x8257).</summary>
    internal static void ApplyTableFields(Club club, byte[] table, int slot)
    {
        club.SetLeaguePenaltyMinutes(BinaryPrimitives.ReadInt16LittleEndian(table.AsSpan(OriginalImport.TableField(0x82A1, slot))));
        for (var i = 0; i < FinanceModule.RankSlotCount; i++)
        {
            var b = table[OriginalImport.TableField(0x828B, slot) + i / 2];
            club.StoreRankSlot(i, i % 2 == 0 ? b & 0x0F : b >> 4);
        }
        // A046 (Schema 43): Tabellenfeld der Zuschauerformel DGROUP 0x8288 + 0x50 · Satz (0 = Platz 1).
        club.StoreTableRank(table[OriginalImport.TableField(0x8288, slot)]);
    }

    /// <summary>Rekordserien der Manager (Block 0xAB7B, <see cref="OriginalImport.ManagerSeriesOffset"/>).</summary>
    internal void ApplySeriesRecords(byte[] block)
    {
        for (var m = 0; m < Math.Min(_game.Managers.Count, OriginalImport.HeadToHeadManagers); m++)
            for (var k = 0; k < Series.Count; k++)
                _game.Managers[m].WritableSeriesRecords[k] = block[OriginalImport.ManagerSeriesOffset + Series.Count * m + k];
    }
}
