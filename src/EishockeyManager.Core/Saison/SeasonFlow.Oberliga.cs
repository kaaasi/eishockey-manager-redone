namespace EishockeyManager.Core;

/// <summary>
/// Austausch der Oberliga mit den Vereinen ohne Liga wie em.exe
/// (Tauschgruppe 2, Datei 0x56238–0x5636D).
/// </summary>
/// <remarks>
/// [ORIGINAL] em.exe führt die Vereine auf festen Plätzen (Strukturindex): 0–11 Bundesliga, 12–23 2. Liga, 24–35 Oberliga,
/// 36–47 ohne Liga. Auf- und Abstieg vertauscht ganze Vereinssätze zwischen zwei Plätzen (Datei 0x36169), der Absteiger
/// übernimmt also den Platz seines Nachrückers. Nachrücker der Oberliga ist der Verein auf Platz random(36, 41) (Datei
/// 0x56238–0x56282, `0x38:0x847(a, a + 5)`); die Plätze 42–47 rücken nie nach (docs/archiv/analyse/re-saisonwechsel.md §3,
/// „Auswertung DOSBox-Beleg“: Wedemark 35 → 40, Miesbach 40 → Oberliga, Vereine 42–47 unverändert draußen).
/// Das Remake vertauscht keine Vereinssätze (der Vereinsindex bleibt fest); die Plätze der Vereine ohne Liga werden daher aus
/// der ersten Saison und den Paaren der Saisonrückblicke (<see cref="SeasonRecord.LeftOberliga"/> mit
/// <see cref="SeasonRecord.PromotedInto"/> der Oberliga) abgeleitet. Das ist kein neuer Zustand und braucht kein Schemafeld.
/// </remarks>
public sealed partial class SeasonModule
{
    /// <summary>Erster Platz der Vereine ohne Liga (em.exe DGROUP 0x7C2 + 0x7B3 = 24 + 12).</summary>
    public const int FirstOutsidePlace = 3 * GameState.ClubsPerLeague;

    /// <summary>Plätze, aus denen der Oberliga-Nachrücker gezogen wird (36–41, `random(a, a + 5)`).</summary>
    public const int OutsideDrawPlaces = 6;

    /// <summary>Konto eines Managers, dessen Verein als Letzter oder Vorletzter in der Oberliga bleibt.</summary>
    /// <remarks>[ORIGINAL] Datei 0x562D8/0x562DE: 0x00124F80 Drittel = 400.000 DM, gesetzt, nicht gebucht (DOSBox-Beleg
    /// `file13_15`: −491.221 DM → 400.000 DM). Ohne Kontoprüfung (E5, Datei 0x5629D–0x562DE): auch ein Guthaben wird gekürzt.</remarks>
    public const long OberligaKeptMoney = 400_000;

    /// <summary>
    /// Vereine ohne Liga nach Platz: Eintrag i ist der Verein auf Platz 36 + i (12 Einträge). Die ersten
    /// <see cref="OutsideDrawPlaces"/> sind die möglichen Nachrücker der Oberliga.
    /// </summary>
    /// <remarks>
    /// Start: Platz = Datenbankindex. Hat ein Manager beim Spielstart einen Verein ohne Liga gewählt, tauscht er mit einem
    /// Zufallsplatz seiner Start-Liga (<see cref="NewGame.PlaceInStartLeague"/>, U15-a); der Verdrängte (aus Bundesliga,
    /// 2. Liga oder Oberliga, je nach Start-Liga) nimmt den Platz des gewählten Vereins ein. Danach je Saison: Der
    /// Oberliga-Absteiger übernimmt den Platz seines Nachrückers.
    /// [ORIGINAL] Tausch Datei 0x29C78–0x29CF7 mit 0x36169(v, r, 0x80): r erhält den alten Platz von v, auch ohne Liga
    /// (docs/archiv/analyse/re-nachtrag.md §8). [APPROX] Das Remake hält die Paare (gewählter Verein, Verdrängter) nicht fest und
    /// leitet sie hier ab: aus den Vereinen der ersten Saison, bei mehreren gewählten Vereinen ohne Liga werden gewählte und
    /// Verdrängte beide aufsteigend nach Vereinsindex gepaart. Bei einem Manager ist die Paarung eindeutig; bei mehreren
    /// kann nur die Platzzuordnung (nicht die Menge der Verdrängten) vom Original abweichen – das beeinflusst allein, welcher
    /// Verein auf Platz 36–41 (Nachrücker-Kandidaten) liegt. Ein eigenes Schemafeld lohnt dafür nicht.
    /// </remarks>
    /// <param name="before">Rückblick, dessen Oberliga-Austausch noch nicht zählt (Satzfolge vor diesem Saisonwechsel); sonst zählen alle.</param>
    public IReadOnlyList<int> OutsidePlaces(SeasonRecord? before = null)
    {
        // [ORIGINAL] Importierter Stand: Plätze 36–47 aus dem Stand (CupsWorld.cs), danach die Saisonwechsel ab dem Import.
        if (_game.National._outsideSlotOrder is { Length: NewGame.SelectableClubs - FirstOutsidePlace } imported)
        {
            var kept = imported.ToArray();
            foreach (var record in History.Where(r => r.Season >= _game.National._outsideSlotOrderSeason && r != before))
                ApplyOberligaPairs(record, kept);
            return kept;
        }
        var firstSeason = History.Count > 0
            ? History[0].FinalTables.Values.SelectMany(t => t).ToHashSet()
            : _game.Clubs.Where(c => c.League is not null).Select(c => c.Index).ToHashSet();
        var places = Enumerable.Range(FirstOutsidePlace, NewGame.SelectableClubs - FirstOutsidePlace).ToArray();
        var chosen = Enumerable.Range(0, places.Length).Where(i => firstSeason.Contains(places[i])).ToList();
        var displaced = Enumerable.Range(0, FirstOutsidePlace).Where(c => !firstSeason.Contains(c)).ToList();
        for (var k = 0; k < chosen.Count && k < displaced.Count; k++)
            places[chosen[k]] = displaced[k];

        foreach (var record in History.Where(r => r != before))
            ApplyOberligaPairs(record, places);
        return places;
    }

    private static void ApplyOberligaPairs(SeasonRecord record, int[] places)
    {
        var arriving = record.PromotedInto[League.Oberliga];
        for (var k = 0; k < record.LeftOberliga.Count && k < arriving.Count; k++)
        {
            var index = Array.IndexOf(places, arriving[k]);
            if (index >= 0 && record.LeftOberliga[k] != arriving[k])
                places[index] = record.LeftOberliga[k];
        }
    }

    /// <summary>
    /// Tauschgruppe 2 am 29. April: Paare (Letzter, Nachrücker) und (Vorletzter, Nachrücker).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] Datei 0x56238–0x56284: aus = Platzliste 0x5CCB + 24 + 11 − k (k = 0 Letzter, k = 1 Vorletzter), ein =
    /// Verein auf Platz random(36, 41), neu gewürfelt, solange der Zug dem vorigen gleicht. Datei 0x562C6–0x5636D: Gehört der
    /// Absteiger einem Manager, tauscht em.exe zweimal – der Verein bleibt in der Oberliga, der gezogene Verein bleibt draußen,
    /// der Platz wird nicht nachbesetzt (DOSBox-Beleg Krefelder EV bleibt als Letzter, nur ein Verein rückt nach). Die
    /// Listen enthalten das Paar trotzdem; das Remake trägt den Managerverein dafür als Absteiger und als Nachrücker ein
    /// (Fenster „Saisonende“ zeigt ihn grün in der Spalte Oberliga, `file13_14`). Gezogen wird auch für dieses Paar.
    /// [APPROX] Wie bisher zählen alle Manager, auch entlassene; ob em.exe deren Vereinsfeld +0x16 löscht, ist nicht gelesen.
    /// [ORIGINAL] T03/A661: gezogen am 29. April aus <see cref="FinishSeason"/> nach dem Zwangsabstieg, mit
    /// <c>random(36, 41)</c> aus dem gemeinsamen Strom (<see cref="TransferRules.Random16"/>; Datei 0x56275, Aufruf
    /// <c>0x38:0x847</c>). April (Ende der Vereinssaison) mit <c>OriginalRandom.Next(6)</c>.
    /// </remarks>
    private void ExchangeOberliga(IReadOnlyList<int> oberligaTable, SeasonRecord record)
    {
        var managerClubs = _game.Managers.Select(m => m.ClubIndex).ToHashSet();
        var draw = OutsidePlaces().Take(OutsideDrawPlaces).ToArray();
        var previous = -1;
        for (var k = 0; k < 2; k++)
        {
            var leaving = oberligaTable[oberligaTable.Count - 1 - k];
            int pick;
            do pick = draw[TransferRules.Random16(_game.OriginalRandom, FirstOutsidePlace, FirstOutsidePlace + OutsideDrawPlaces - 1) - FirstOutsidePlace];
            while (pick == previous);
            previous = pick;
            record.LeftOberliga.Add(leaving);
            record.PromotedInto[League.Oberliga].Add(managerClubs.Contains(leaving) ? leaving : pick);
        }
    }

    /// <summary>
    /// Ereignisse, nach denen die Saisonprämie berechnet wird: ohne Aufstieg, wenn auch der Abstieg vermerkt ist (Verein in der Oberliga
    /// geblieben, doppelter Platz einer Aufstiegsrunde).
    /// </summary>
    /// <remarks>[ORIGINAL] Aufstiegsprämie nur mit Bit 0x01 ohne Bit 0x02 (Datei 0x270A8–0x27124; DOSBox-Beleg `file13_15`: nur
    /// 100.000 DM Fair-Play-Prämie, nichts für den Aufstieg). Die Prämie rechnet <c>FinanceMonthly.cs</c>, der Ausschluss steht hier.</remarks>
    public static IReadOnlyCollection<SeasonEvent> PremiumEvents(SeasonRecord record, int club, IReadOnlyCollection<SeasonEvent> events) =>
        events.Contains(SeasonEvent.Relegation) ? events.Where(e => e != SeasonEvent.Promotion).ToList() : events;

    /// <summary>Verein eines Managers ist als Letzter oder Vorletzter in der Oberliga geblieben (Doppeltausch).</summary>
    public static bool KeptInOberliga(SeasonRecord record, int club) =>
        record.LeftOberliga.Contains(club) && record.PromotedInto[League.Oberliga].Contains(club);
    /// <summary>
    /// Abschlusstabelle einer Liga im Modus „nur Weltkugel“ ohne Rückblick auf die Vorsaison: die ungespielte Platzliste DGROUP
    /// 0x5CCB, in der ein beim Spielstart getauschter Managerverein den Platz seines Tauschpartners einnimmt; sonst <c>null</c>.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] A671: Beim Spielstart steht die Platzliste in Vereinsreihenfolge (0x2F1A2; Bundesliga mit
    /// Tausch der Plätze 1 und 3, Datei 0x43A08), die Mischung 0x43A17 (Tausch 0x36169 mit Schalter 1) behält dabei die Vereine der
    /// Liste. Der Platztausch des Managervereins (Datei 0x29CF2, 0x36169(v, r, 0x80)) lässt die Liste dagegen stehen: Der gewählte
    /// Verein steht danach dort, wo der Verdrängte stand. Ohne Ligaspiele (Modus 1) sortiert 0x50B45 nie, die Liste ist am
    /// 29. April die Abschlusstabelle der Oberliga-Prüfung (Datei 0x56238–0x56334). Beleg FILE92A (neues Spiel, Start-Liga
    /// Oberliga, SC PREUSSEN BERLIN): Oberliga in Vereinsreihenfolge, PREUSSEN auf Platz 11 = Platz des Verdrängten (Index 34),
    /// Bundesliga 2, 34, 0, 3 … (Index 34 auf dem Platz von PREUSSEN). <see cref="LeagueTable"/> setzt den gewählten Verein nach
    /// seinem Index (Platz 1) – das zählt nur bei vollem Gleichstand, im Modus 1 also immer; deshalb hier.
    /// [APPROX] Das Remake hält die Paare (gewählter Verein, Verdrängter) nicht fest: abgeleitet wie <see cref="OutsidePlaces"/> aus
    /// der Liga der Vereine (gewählt = Verein außerhalb seiner Herkunftsliga, Verdrängter = Herkunftsverein außerhalb der Liga,
    /// beide aufsteigend gepaart); dieselbe Ableitung gilt in der ersten Saison aller Modi (<see cref="FirstSeasonPlaceList"/>). Ein Tausch innerhalb der Liga (Start-Liga Bundesliga, U15-c) bleibt unsichtbar; ein importierter
    /// Stand behält seine gepatchte Platzliste nicht (FILE92: Managersatz auf Platz 12 statt 11 – beide Plätze lösen A671 aus,
    /// nur die Reihenfolge der zwei Züge 0x56275 tauscht). Importe ab der zweiten Saison ohne Rückblick gelten wie die erste.
    /// </remarks>
    public IReadOnlyList<int>? WorldOnlyStartTable(League league) =>
        _game.National.WorldOnly ? FirstSeasonPlaceList(league) : null;

    /// <summary>
    /// Platzliste DGROUP 0x5CCB ohne Rückblick auf die Vorsaison: Vereinsreihenfolge, Bundesliga mit Tausch 1/3, ein beim
    /// Spielstart getauschter Managerverein auf dem Platz des Verdrängten; <c>null</c>, sobald die Vorsaison in <c>History</c> steht.
    /// Gleiche Ableitung wie <see cref="WorldOnlyStartTable"/> (alle Modi). Die Grenze „erste Saison“ zieht nur
    /// <see cref="LeagueTable"/> (Startordnung); <see cref="WorldOnlyStartTable"/> gilt auch für Importe ab der zweiten Saison
    /// (FILE93, Managerverein auf Oberliga-Platz 12).
    /// </summary>
    internal IReadOnlyList<int>? FirstSeasonPlaceList(League league)
    {
        if (History.Any(r => r.Season == _game.Season - 1))
            return null;
        var first = (int)league * GameState.ClubsPerLeague;
        var members = _game.LeagueClubs(league).Select(c => c.Index).ToHashSet();
        var native = Enumerable.Range(first, GameState.ClubsPerLeague).ToList();
        if (league == League.Bundesliga)
            (native[0], native[2]) = (native[2], native[0]); // Datei 0x43A08/0x43A0D (LeagueTable.StartOrder)
        var chosen = members.Where(c => c < first || c >= first + GameState.ClubsPerLeague).Order().ToList();
        var displaced = native.Where(c => !members.Contains(c)).Order().ToList();
        var order = native.ToList();
        for (var k = 0; k < chosen.Count && k < displaced.Count; k++)
            order[order.IndexOf(displaced[k])] = chosen[k];
        order.RemoveAll(c => !members.Contains(c));
        order.AddRange(chosen.Skip(displaced.Count));
        return order;
    }
}
