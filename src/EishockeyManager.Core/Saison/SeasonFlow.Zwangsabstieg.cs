namespace EishockeyManager.Core;

/// <summary>
/// Zwangsabstieg wegen Schulden wie em.exe (Datei 0x55F17–0x560DB, Statusbit 0x04) und
/// Austausch der Aufstiegsrunden über die Gruppentabelle (Datei 0x56157–0x5636D).
/// </summary>
/// <remarks>
/// [ORIGINAL] DOSBox-Beleg FILE16 → FILE17 (re-saisonwechsel.md, „Auswertung D3“): Zweitligist mit
/// Konto −1.234.094 DM am 14. April steigt zwangsweise ab, Ereignisse zeigen Symbol 0 ohne Pfeile und keine Aufstiegsprämie
/// (`file16_9`). [ORIGINAL] Die Einzelheiten stammen aus dem Disassembly (Datei 0x55F22–0x55F87, ohne DOSBox-Beleg): genaue Grenze, Ausnahme Meister/Europacupsieger,
/// höchstens zwei je Liga, Bundesligist als Zwangsabsteiger, Reihenfolge der Plätze beim Einschub. Am 29. April
/// (Saisonwechsel, Datei 0x54C9F) prüft em.exe vor dem Austausch je Manager in Managerreihenfolge:
/// Konto &lt; −2.000.000 Drittel-DM (Datei 0x55F22–0x55F34, Grenze FFE1 7B80 hex, „gleich“ zählt nicht), weder Deutscher
/// Meister noch Europacupsieger (Statusbits 0x28, Datei 0x55F59), Bundesliga oder 2. Liga (Datei 0x55F74) und höchstens zwei je
/// Liga (Zähler im Rahmen, Datei 0x55F6B). Dann setzt es Bit 0x04 (Datei 0x55F87) und schreibt den Verein in die Gruppentabelle
/// der Aufstiegsrunde seiner Liga (Datei 0x55F93–0x560C5, <see cref="InsertForcedRelegation"/>). Der Austausch (<see
/// cref="RelegationExchange"/>) findet ihn dort als Absteiger. Bit 0x04 unterdrückt die Pfeile (Datei 0x56287–0x56334) und
/// zeigt im Fenster „Ereignisse“ Symbol 0 (Tabelle DGROUP 0x4B2E); auf die Prämien wirkt es nicht (Datei 0x270A8–0x270B2 prüft
/// nur Bit 0x01 und 0x02). docs/archiv/analyse/re-saisonwechsel.md §2.
/// </remarks>
public sealed partial class SeasonModule
{
    /// <summary>Grenze des Zwangsabstiegs in Drittel-DM (em.exe rechnet in Drittel): −2.000.000 Drittel = −666.666,67 DM.</summary>
    public const long ForcedRelegationLimitThirds = -2_000_000;

    /// <summary>Höchstens so viele Zwangsabsteiger je Liga (Zähler [bp−0x18 + Liga], Datei 0x55F6B).</summary>
    public const int MaxForcedRelegationsPerLeague = 2;

    /// <summary>Konto unter der Grenze des Zwangsabstiegs (echt kleiner als −666.666,67 DM)?</summary>
    public static bool BelowForcedRelegationLimit(long money) => money * 3 < ForcedRelegationLimitThirds;

    /// <summary>Deutscher Meister oder Europacupsieger der Saison: kein Zwangsabstieg (Statusbits 0x08/0x20, Datei 0x55F59).</summary>
    public static bool ExemptFromForcedRelegation(SeasonRecord record, int club) =>
        record.Titles.TryGetValue(Title.GermanChampion, out var champion) && champion == club
        || record.Titles.TryGetValue(Title.EuropeanCupWinner, out var europe) && europe == club;

    /// <summary>
    /// Schreibt einen Zwangsabsteiger in die Gruppentabelle einer Aufstiegsrunde (Plätze 1–4, Index 0–3).
    /// </summary>
    /// <param name="places">Vereine der Gruppentabelle nach Platz; wird verändert.</param>
    /// <param name="count">Zwangsabsteiger dieser Liga vor diesem (0 oder 1).</param>
    /// <param name="club">Verein des Managers.</param>
    /// <param name="isUpper">Verein gehört zur oberen Liga der Gruppe (em.exe: Vereinsindex &lt; Ligagrenze DGROUP 0x7C1 + Liga).</param>
    /// <remarks>
    /// [ORIGINAL] Disassembly ohne DOSBox-Beleg (K3), Datei 0x55FC8–0x560B4: Ab Platz <c>count + 3</c> (Index q = count + 2)
    /// sucht em.exe den nächsten Verein der oberen Liga bis Platz 4 und überschreibt ihn mit dem Zwangsabsteiger – der
    /// überschriebene Verein fehlt danach in der Tabelle und bleibt oben. Findet es keinen (q = 4), schreibt es den Verein von
    /// Platz <c>count + 3</c> auf Platz <c>count + 1</c> und den Zwangsabsteiger auf Platz <c>count + 3</c> (Datei
    /// 0x55FD6–0x5604D). Ein Verein der oberen Liga zählt auch dann als „oben“, wenn er selbst schon Zwangsabsteiger ist: Der
    /// zweite kann den ersten überschreiben, der dann trotz Bit 0x04 oben bleibt.
    /// </remarks>
    internal static void InsertForcedRelegation(int[] places, int count, int club, Func<int, bool> isUpper)
    {
        var q = count + 2;
        int slot;
        while (true)
        {
            if (q == 4)
            {
                places[count] = places[count + 2];
                slot = count + 2;
                break;
            }
            slot = q++;
            if (isUpper(places[slot]))
                break;
        }
        places[slot] = club;
    }

    /// <summary>
    /// Austausch einer Aufstiegsrunde nach der Gruppentabelle: Aufsteiger (in die obere Liga) und Absteiger (in die untere),
    /// beide in Paarreihenfolge.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Datei 0x56157–0x56235: je Paar der nächste Verein der unteren Liga
    /// unter den Plätzen 1–2 (Zeiger [bp−4]) und der nächste Verein der oberen Liga unter den Plätzen 3–4 (Zeiger [bp−5]);
    /// fehlt einer, endet die Gruppe. Datei 0x5636D tauscht die beiden Vereinsplätze (0x36169). Ohne Zwangsabstieg ist das „die
    /// ersten beiden spielen oben“. [ORIGINAL] (K3, Disassembly Datei 0x56157–0x56235, Tausch 0x5636D mit call 0x36169, ohne DOSBox-Beleg) Mit Zwangsabstieg kann derselbe Platz zweimal vorkommen
    /// (Zwangsabsteiger auf Platz 3 und 4); dann wirken beide Tausche nacheinander auf die Plätze, wie in em.exe. Das Ergebnis
    /// ist die Wanderung zwischen den Ligen. Das Remake hält keine Vereinsplätze, bildet den Platztausch aber nach (A665, <see cref="InnerMoves"/>); die Startordnung der Folgesaison
    /// (<see cref="LeagueTable.SuccessorOrder"/>) paart Auf- und Absteiger in Listenreihenfolge. Nur im Fall mit doppeltem Platz
    /// verschiebt sie auch einen Verein innerhalb der unteren Liga (Datei 0x5636D, call 0x36169).
    /// </remarks>
    public static (List<int> Promoted, List<int> Relegated) RelegationExchange(IReadOnlyList<int> places, Func<int, bool> isUpper)
    {
        var at = RelegationPlaces(places, isUpper);
        int At(int place) => at.TryGetValue(place, out var c) ? c : place;
        var promoted = at.Keys.Where(isUpper).Select(At).Where(c => !isUpper(c)).ToList();
        var relegated = at.Keys.Where(c => !isUpper(c)).Select(At).Where(isUpper).ToList();
        return (promoted, relegated);
    }

    /// <summary>
    /// Platzabbildung des Austauschs einer Aufstiegsrunde: Platz (= Verein, der dort vor dem Austausch stand) → Verein nach allen
    /// Tauschen der Gruppe. Enthält nur getauschte Plätze in Paarreihenfolge (siehe <see cref="RelegationExchange"/>).
    /// </summary>
    public static Dictionary<int, int> RelegationPlaces(IReadOnlyList<int> places, Func<int, bool> isUpper)
    {
        var up = places.Take(2).Where(c => !isUpper(c)).ToList();
        var down = places.Skip(2).Take(2).Where(isUpper).ToList();
        var pairs = Math.Min(up.Count, down.Count);
        var at = new Dictionary<int, int>();
        int At(int place) => at.TryGetValue(place, out var c) ? c : place;
        for (var k = 0; k < pairs; k++)
        {
            var (upper, lower) = (down[k], up[k]);
            var club = At(upper);
            at[upper] = At(lower);
            at[lower] = club;
        }
        return at;
    }

    /// <summary>
    /// Platzverschiebungen innerhalb der unteren Liga (A665): Steht der Zwangsabsteiger schon auf Platz 3/4 (oder doppelt), tauscht
    /// <see cref="RelegationPlaces"/> einen Verein der unteren Liga auf den Platz eines anderen (Datei 0x5636D, zweiter Tausch auf
    /// demselben Platz). Liefert (Platz, Verein, der ihn einnimmt) aller Plätze der unteren Liga, aber nur, wenn mindestens einer
    /// davon wieder von einem Verein der unteren Liga eingenommen wird; sonst leer (die Paare aus Auf-/Absteigerlisten genügen).
    /// </summary>
    public static List<(int Slot, int Club)> InnerMoves(IReadOnlyList<int> places, Func<int, bool> isUpper)
    {
        var at = RelegationPlaces(places, isUpper);
        var lower = at.Where(kv => !isUpper(kv.Key)).Select(kv => (Slot: kv.Key, Club: kv.Value)).ToList();
        return lower.Any(m => !isUpper(m.Club)) ? lower : [];
    }

    /// <summary>Auf- und Absteiger einer Aufstiegsrunde in den Saisonrückblick eintragen (ersetzt frühere Einträge der Gruppe).</summary>
    private void RecordRelegationGroup(SeasonRecord record, RelegationGroup group, IReadOnlyList<int> places)
    {
        var (promoted, relegated) = RelegationExchange(places, c => _game.Clubs[c].League == group.Upper);
        record.PromotedInto[group.Upper].Clear();
        record.PromotedInto[group.Upper].AddRange(promoted);
        record.RelegatedInto[group.Lower].Clear();
        record.RelegatedInto[group.Lower].AddRange(relegated);
        record.InnerMoves.RemoveAll(m => m.Lower == group.Lower);
        record.InnerMoves.AddRange(InnerMoves(places, c => _game.Clubs[c].League == group.Upper).Select(m => new InnerMove(group.Lower, m.Slot, m.Club)));
    }

    /// <summary>
    /// 29. April, vor den Ereignissen: Zwangsabstieg wegen Schulden. Liefert die Manager (Index) mit Statusbit 0x04.
    /// </summary>
    /// <remarks>
    /// [REMAKE] Nur aktive Manager: Ausgeschiedene (<see cref="Manager.Dismissed"/>, nur aus älteren Spielständen, 
    /// keine Entlassung wegen Schulden in em.exe) haben kein laufendes Konto mehr und würden ihren früheren Verein jede Saison
    /// absteigen lassen. [ORIGINAL] Der letzte Tagesabschluss vor dem Saisonwechsel ist der des 29. April (Zähler 232, WM-Schleife
    /// Datei 0x55670–0x5569F), danach folgt ohne weiteren Tag der Saisonwechsel (Datei 0x55724–0x55743) – das Remake prüft
    /// ebenso nach dem Tageswechsel des 29. April (<c>OpenDay</c>).
    /// </remarks>
    private HashSet<int> ApplyForcedRelegation(SeasonRecord record)
    {
        var forced = new HashSet<int>();
        if (_game.National.WorldOnly)
            return forced;
        var tables = RelegationGroups.ToDictionary(g => g.Upper, g => g.Table(_game.Clubs).Select(r => r.Club.Index).ToArray());
        var counts = new Dictionary<League, int>();
        for (var i = 0; i < _game.Managers.Count; i++)
        {
            var manager = _game.Managers[i];
            var club = manager.ClubIndex;
            if (manager.Dismissed || !BelowForcedRelegationLimit(manager.Money) || ExemptFromForcedRelegation(record, club))
                continue;
            if (_game.Clubs[club].League is not { } league || league == League.Oberliga || !tables.TryGetValue(league, out var places))
                continue;
            var count = counts.GetValueOrDefault(league);
            if (count >= MaxForcedRelegationsPerLeague)
                continue;
            forced.Add(i);
            InsertForcedRelegation(places, count, club, c => _game.Clubs[c].League == league);
            counts[league] = count + 1;
        }
        // [ORIGINAL] em.exe leert am 29. April alle Auf-/Absteigerlisten (Datei 0x560EB–0x5612E) und füllt sie im Austausch
        // aller Gruppen aus den Gruppentabellen dieses Tages (Datei 0x56137–0x563A4; re-saisonwechsel.md §1 Schritte 5–7).
        // Es werden alle Gruppen neu eingetragen, nicht nur die mit Zwangsabsteiger; sonst behielte die Gruppe
        // Bundesliga/2. Liga die Listen vom 13. April, während ResolveDoubleMoves ihre Tabelle vom 29. April nähme.
        // Wich die Tabelle ab, ginge ein Bundesligist in die Oberliga, ohne als Absteiger gezählt zu sein (Ligen 11/13/12).
        // Ohne Zwangsabsteiger bleibt alles beim 13. April (gleiche Tabelle, solange die Ergebnisse unverändert sind).
        if (counts.Count > 0)
            foreach (var group in RelegationGroups.Where(g => tables.ContainsKey(g.Upper)))
                RecordRelegationGroup(record, group, tables[group.Upper]);
        if (tables.TryGetValue(League.Bundesliga, out var upperPlaces))
            ResolveDoubleMoves(record, upperPlaces, c => _game.Clubs[c].League == League.Bundesliga);
        return forced;
    }

    /// <summary>
    /// Zwangsabsteiger der 2. Liga, der zugleich über die Aufstiegsrunde in die Bundesliga aufsteigt (SW-01):
    /// Er bleibt in der Bundesliga; sein Tauschpartner aus der Bundesliga geht statt seiner in die Oberliga.
    /// </summary>
    /// <param name="record">Saisonrückblick mit den Listen beider Aufstiegsrunden; wird verändert.</param>
    /// <param name="upperPlaces">Gruppentabelle der Aufstiegsrunde Bundesliga/2. Liga (nach dem Zwangsabstieg).</param>
    /// <param name="isBundesliga">Verein spielt in der Bundesliga.</param>
    /// <remarks>
    /// [ORIGINAL] Fall ohne doppelten Platz belegt: DOSBox-Lauf FILE16 → FILE17 (D3; `file16_6`,
    /// `file16_8`, `file17_2`–`file17_4`): SV Bayreuth (2. Liga, Zwangsabsteiger) wird Zweiter der Aufstiegsrunde und spielt in der
    /// Bundesliga, der Bundesligist auf Platz 3 (EV Landshut, Paarpartner) in der Oberliga, Ligen 12/12/12
    /// (SaisonwechselDoppelwechselOriginalTests). Hergeleitet aus dem Disassembly (Datei 0x55F93 ff. Gruppe nach
    /// Liga-Stufe 1, Austausch Gruppe 0 vor Gruppe 1, Datei 0x56137–0x5636D): em.exe tauscht Vereinsplätze (0x36169), nicht
    /// Vereine. Der erste Tausch (Bundesliga/2. Liga) setzt den Zwangsabsteiger auf den Bundesligaplatz seines Partners und den
    /// Partner auf seinen Zweitligaplatz; der zweite Tausch (2. Liga/Oberliga) bewegt diesen Platz – also den Partner – in die
    /// Oberliga. Vorher stand der Verein in beiden Listen, <see cref="SeasonRecord.NextLeague"/> nahm die Bundesliga, und die
    /// Ligen hatten 12/13/11 Vereine. Jetzt bleiben 12/12/12, und jeder Verein steht in höchstens einer Liste.
    /// SW-06: Welcher Verein in die Oberliga geht, folgt der Platzabbildung des ersten Tauschs
    /// (<see cref="RelegationPlaces"/>): der Verein, der danach auf dem Platz des Zweitligisten steht. Ohne doppelten Platz ist
    /// das der Absteiger mit demselben Paarindex. [ORIGINAL] Mit doppeltem Platz (Bundesliga-Zwangsabsteiger
    /// auf Platz 3 und 4) ist es ein Zweitligist, der in der 2. Liga nur den Platz wechselt (EC KASSEL → Oberliga), der
    /// Bundesliga-Zwangsabsteiger (KÖLNER EC) bleibt in der 2. Liga: FILE84 → FILE85, Ligen Original = Nachbildung = Remake
    /// (A667, `docs/analyse/abgleich-a667.md`, `file85_01`, `file85_16`–`file85_18`). [ORIGINAL] Anzeige und Startordnung (D5): siehe
    /// <see cref="ShownRelegatedInto"/> und <see cref="FirstExchangeRelegatedInto"/> – die betroffenen Vereine erhalten den Platz
    /// ihres Partners (`file16_8`, `file17_3`).
    /// </remarks>
    internal static void ResolveDoubleMoves(SeasonRecord record, IReadOnlyList<int> upperPlaces, Func<int, bool> isBundesliga)
    {
        var at = RelegationPlaces(upperPlaces, isBundesliga);
        var down = record.RelegatedInto[League.ZweiteLiga];
        var oberliga = record.RelegatedInto[League.Oberliga];
        for (var i = 0; i < oberliga.Count; i++)
        {
            if (!at.TryGetValue(oberliga[i], out var moved) || moved == oberliga[i])
                continue;
            oberliga[i] = moved; // der Platz des Zweitligisten geht in die Oberliga, mit dem Verein, der jetzt dort steht
            down.Remove(moved);  // ein Bundesligist geht damit zwei Ligen tiefer
        }
    }

    /// <summary>
    /// Doppelwechsel des Saisonrückblicks: Bundesligist <c>Club</c>, der nach <see cref="ResolveDoubleMoves"/> in die Oberliga
    /// geht, sein Eintrag in <see cref="SeasonRecord.RelegatedInto"/> der Oberliga (<c>OberligaIndex</c>) und sein Paarindex im
    /// ersten Tausch Bundesliga/2. Liga (<c>PairIndex</c>, −1 = unbekannt).
    /// </summary>
    /// <remarks>
    /// Paarindex: Der erste Tausch paart <c>down[k]</c> mit <c>up[k]</c> (<see cref="RelegationPlaces"/>); <c>up[k]</c> ist der
    /// Zwangsabsteiger, erkennbar am Ereignis <see cref="SeasonEvent.ForcedRelegation"/> seines Managers. [ORIGINAL] Managerreihenfolge wie die Prüfschleife je Manager (Datei 0x55F17 ff., DGROUP 0xA70E). Ohne
    /// Ereignis (synthetische Rückblicke) oder bei zwei Zwangsabsteigern in einer Gruppe in Reihenfolge der Manager.
    /// </remarks>
    private static List<(int Club, int OberligaIndex, int PairIndex)> DoubleMoves(SeasonRecord record)
    {
        var moves = new List<(int, int, int)>();
        if (!record.FinalTables.TryGetValue(League.Bundesliga, out var bundesliga))
            return moves;
        var up = record.PromotedInto[League.Bundesliga];
        var pairs = record.Managers.Where(m => m.Events.Contains(SeasonEvent.ForcedRelegation))
            .Select(m => up.IndexOf(m.Club)).Where(k => k >= 0).Distinct().ToList();
        var oberliga = record.RelegatedInto[League.Oberliga];
        for (var i = 0; i < oberliga.Count; i++)
        {
            if (!bundesliga.Contains(oberliga[i]))
                continue;
            var k = pairs.Count > 0 ? pairs[0] : -1;
            if (pairs.Count > 0)
                pairs.RemoveAt(0);
            moves.Add((oberliga[i], i, k));
        }
        return moves;
    }

    private static IReadOnlyList<int> WithDoubleMoves(SeasonRecord record, League league, Func<(int Club, int OberligaIndex, int PairIndex), int?> entry)
    {
        var list = record.RelegatedInto[league];
        if (league != League.ZweiteLiga)
            return list;
        var moves = DoubleMoves(record);
        if (moves.Count == 0)
            return list;
        var result = list.ToList();
        foreach (var move in moves.OrderBy(m => m.PairIndex < 0 ? int.MaxValue : m.PairIndex))
            if (entry(move) is { } club)
                result.Insert(move.PairIndex < 0 ? result.Count : Math.Min(move.PairIndex, result.Count), club);
        return result;
    }

    /// <summary>
    /// Absteiger in die Liga, wie das Fenster „Saisonende“ sie zeigt (rot, Pfeil nach unten).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] (DOSBox-Beleg `file16_8_saisonende`): em.exe zeigt Plätze, nicht Vereine.
    /// Der Eintrag „Absteiger in die 2. Liga“ ist der Platz, auf den der erste Tausch den Bundesligisten gesetzt hat; der zweite
    /// Tausch (2. Liga/Oberliga) belegt ihn mit dem Aufsteiger aus der Oberliga, der mit diesem Bundesligisten gepaart ist
    /// (<see cref="SeasonRecord.PromotedInto"/> der 2. Liga, gleicher Index wie in <see cref="SeasonRecord.RelegatedInto"/> der
    /// Oberliga). So steht SC Riessersee in der Spalte „Zweite Liga“ rot und grün, EV Landshut nur in der Oberliga.
    /// Ohne Doppelwechsel und für die übrigen Ligen gleich <see cref="SeasonRecord.RelegatedInto"/>.
    /// [ORIGINAL] Doppelter Platz (A667, DOSBox-Beleg `file85_01`): Hat der Tausch Vereine innerhalb der unteren Liga
    /// verschoben (<see cref="SeasonRecord.InnerMoves"/>), zeigt em.exe je Tausch k den Satz der unteren Liga (DGROUP 0xD0E7 + 2g + k,
    /// Datei 0x56339–0x5636D) mit dem Verein, der nach allen Tauschen darauf steht (Anzeige Datei 0x4CBD5–0x4CC59 → 0x4CCB4).
    /// Siehe <see cref="ShownSlotsOfLowerLeague"/>.
    /// </remarks>
    public static IReadOnlyList<int> ShownRelegatedInto(SeasonRecord record, League league)
    {
        if (league != League.Bundesliga && ShownSlotsOfLowerLeague(record, league) is { } slots)
            return slots;
        return WithDoubleMoves(record, league, m => record.PromotedInto[League.ZweiteLiga] is var p && m.OberligaIndex < p.Count ? p[m.OberligaIndex] : null);
    }

    /// <summary>
    /// Aufsteiger in die Liga, wie das Fenster „Saisonende“ sie zeigt (grün, Pfeil nach oben): je Tausch der Verein auf dem Satz
    /// der oberen Liga (DGROUP 0xD0ED + 2g + k).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] (A667, DOSBox-Beleg `file85_01`, Datei 0x56339–0x5636D und 0x4CBD5–0x4CC59): Mit doppeltem Platz
    /// (Zwangsabsteiger der oberen Liga auf Platz 3 und 4 der Aufstiegsrunde) tauscht em.exe zweimal mit demselben Satz der oberen
    /// Liga; das Fenster zeigt diesen Satz zweimal, mit dem Verein des zweiten Tauschs (ES WEIßWASSER zweimal grün). Die Liste
    /// <see cref="SeasonRecord.PromotedInto"/> führt Vereine und enthält ihn nur einmal. Erkennbar ist der doppelte Platz daran,
    /// dass die Gruppe mehr Tausche hat (Sätze der unteren Liga in <see cref="SeasonRecord.InnerMoves"/>) als Aufsteiger. Sonst und
    /// für die Oberliga (Neulinge aus der Regionalliga) gleich <see cref="SeasonRecord.PromotedInto"/>.
    /// </remarks>
    public static IReadOnlyList<int> ShownPromotedInto(SeasonRecord record, League league)
    {
        var promoted = record.PromotedInto[league];
        if (league == League.Oberliga || promoted.Count != 1)
            return promoted;
        var exchanges = record.InnerMoves.Count(m => m.Lower == league + 1);
        return exchanges > 1 ? Enumerable.Repeat(promoted[0], exchanges).ToList() : promoted;
    }

    /// <summary>
    /// Sätze der unteren Liga einer Aufstiegsrunde in Tauschreihenfolge mit dem Verein, der nach allen Tauschen darauf steht; null,
    /// wenn die Gruppe keinen Verein innerhalb der unteren Liga verschoben hat (dann gelten die Listen des Rückblicks).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Datei 0x56339–0x5636D: Tausch k der Gruppe g ruft 0x36169(a, b) und merkt a (Satz der oberen Liga) und b (Satz der
    /// unteren Liga); <see cref="SeasonRecord.InnerMoves"/> hält genau die Sätze b in dieser Reihenfolge mit dem Verein nach der
    /// Gruppe (<see cref="RelegationPlaces"/>). Gruppe 0 (Bundesliga/2. Liga) läuft vor Gruppe 1 (2. Liga/Oberliga, Datei 0x56137):
    /// Ist ein Satz b der 2. Liga zugleich Satz der oberen Liga in Gruppe 1, steht danach deren Aufsteiger darauf – erkennbar daran,
    /// dass <see cref="ResolveDoubleMoves"/> den Verein des Satzes in <see cref="SeasonRecord.RelegatedInto"/> der Oberliga
    /// eingetragen hat (FILE84: Satz 16 trägt nach Gruppe 0 EC KASSEL, nach Gruppe 1 EC BAD NAUHEIM). Umgekehrt trägt ein Satz der
    /// Oberliga, der in Gruppe 1 einen Satz der 2. Liga übernommen hat, den Verein, den Gruppe 0 dorthin gesetzt hat.
    /// [ORIGINAL] Doppelter Platz in Gruppe 1 nur aus dem Disassembly (gleicher Code wie Gruppe 0), ohne DOSBox-Beleg.
    /// </remarks>
    private static List<int>? ShownSlotsOfLowerLeague(SeasonRecord record, League lower)
    {
        var moves = record.InnerMoves.Where(m => m.Lower == lower).ToList();
        if (moves.Count == 0)
            return null;
        var oberliga = record.RelegatedInto[League.Oberliga];
        if (lower == League.ZweiteLiga)
            return moves.Select(m =>
            {
                var next = m.Club != m.Slot ? oberliga.IndexOf(m.Club) : -1;
                return next >= 0 && next < record.PromotedInto[League.ZweiteLiga].Count ? record.PromotedInto[League.ZweiteLiga][next] : m.Club;
            }).ToList();
        var first = record.InnerMoves.Where(m => m.Lower == League.ZweiteLiga).ToDictionary(m => m.Slot, m => m.Club);
        return moves.Select(m => first.TryGetValue(m.Club, out var club) ? club : m.Club).ToList();
    }

    /// <summary>
    /// Absteiger in die Liga nach dem ersten Tausch (vor <see cref="ResolveDoubleMoves"/>): für die 2. Liga mit dem Bundesligisten,
    /// der danach weiter in die Oberliga geht. Grundlage der Platzpaare (Startordnung, Satzfolge): Der Aufsteiger in die Bundesliga
    /// übernimmt dessen Bundesligaplatz (Datei 0x36169; Beleg `file17_2`).
    /// </summary>
    public static IReadOnlyList<int> FirstExchangeRelegatedInto(SeasonRecord record, League league) =>
        WithDoubleMoves(record, league, m => m.Club);
}

/// <summary>Ausgeschiedener Manager (Saisonablauf).</summary>
/// <remarks>
/// [ORIGINAL] Keine Entlassung wegen Schulden (vorher Remake-Regel „acht Wochen unter −1,5 Mio. DM“ aus
/// <c>docs/anforderungen/bildschirme.md</c>, nie belegt). Selbst nachgelesen (<c>disasm.py … --xref 0x97EA 0x97ED</c>): Alle
/// Vergleiche des Kontos (DGROUP 0x97EA + 0x1AF · Manager) in em.exe sind Vermögensrechnung im Bildschirm „Totale“ (Datei
/// 0x2E20C), Prüfung im Stadionaufbau (0x3E11A), Stadionauftrag (0x3EADB), Sollzinsen im Tagesabschluss (0x3EE05), Kauf
/// (0x42A8F), Zwangsabstieg am 29. April (0x55F22–0x55F34, <see cref="SeasonModule.BelowForcedRelegationLimit"/>), Börse
/// (0x596F2/0x597A6/0x598EA) und die Kontogrenze ±500.000.000 Drittel im Monatsabschluss (0x3F10E–0x3F165,
/// <see cref="FinanceRules.BalanceLimit"/>); keiner setzt ein Statusbit. Das Spielende hängt nur
/// am Endjahr (DGROUP 0x5A14, Datei 0x5641A–0x56444). Schulden führen also zum Zwangsabstieg (<c>SeasonFlow.Zwangsabstieg.cs</c>),
/// nie zur Entlassung.
/// </remarks>
public sealed partial class Manager
{
    /// <summary>
    /// Ausgeschieden – spielt nicht mehr mit. Kein Weg des Spiels setzt das Kennzeichen mehr; es bleibt für ältere
    /// Spielstände und für den Hot-Seat-Ablauf (<c>SeasonFlow.CheckDismissed</c>: Zug an den nächsten aktiven Manager, Spielende,
    /// wenn keiner mehr aktiv ist).
    /// </summary>
    public bool Dismissed { get; private set; }

    internal void SetDismissed(bool value) => Dismissed = value;
}
