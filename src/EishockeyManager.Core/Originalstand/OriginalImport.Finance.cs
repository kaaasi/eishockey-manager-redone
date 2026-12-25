using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public static partial class OriginalImport
{
    /// <summary>Werbefläche des Originals (0–6 Banden, 7 Trikot, 8 Fernsehen, 9/10 Eis) → Art des Remakes.</summary>
    public static AdSlotKind AreaKind(int area) => area switch
    {
        < Sponsoring.BoardCount => AdSlotKind.Bande,
        7 => AdSlotKind.Trikot,
        8 => AdSlotKind.Fernsehen,
        9 => AdSlotKind.Eisflaeche,
        _ => AdSlotKind.Eisflaeche2,
    };

    /// <summary>Art k der Angebotstabelle 0xC313 (0 Bande, 1 Trikot, 2 Fernsehen, 3/4 Eis) → Art des Remakes.</summary>
    public static AdSlotKind OfferKind(int k) => k switch
    {
        0 => AdSlotKind.Bande,
        1 => AdSlotKind.Trikot,
        2 => AdSlotKind.Fernsehen,
        3 => AdSlotKind.Eisflaeche,
        _ => AdSlotKind.Eisflaeche2,
    };
}

public sealed partial class FinanceModule
{
    /// <summary>
    /// Darlehensliste 965B+0x19B: fünf 32-Bit-Werte je Satz, Eintrag i = Stand mit Manager i (0–3) bzw. der Bank (i = 4), negativ =
    /// Schuld, Drittel-DM. [ORIGINAL] Bank an FILE08 (Manager 0 Eintrag 4 = −2.103.000, Satz 4 Eintrag 0 = +2.103.000).
    /// [ORIGINAL] Ein positiver Bankeintrag ist das Sparbuch, Darlehen zwischen Managern (Eintrag i = 0–3) haben dasselbe Muster
    /// (Gläubiger +, Schuldner −): FILE76 (Sparbuch 100.000 DM, Darlehen 105.000 DM an Manager 2, Bild `file76_01`; A613,
    /// `docs/archiv/analyse/abgleich-dosbox-22.md` Abschnitt 4, nachgezogen in `docs/analyse/abgleich-dosbox-22b.md`).
    /// </summary>
    internal void ApplyLoans(int m, ReadOnlySpan<byte> record)
    {
        var bank = _game.Finance(_game.Managers[m]).Bank;
        long balance = BinaryPrimitives.ReadInt32LittleEndian(record[(0x19B + 4 * 4)..]);
        bank.CreditThirds = Math.Max(0, -balance);
        bank.SavingsThirds = Math.Max(0, balance);
        for (var lender = 0; lender < _game.Managers.Count; lender++)
        {
            var value = BinaryPrimitives.ReadInt32LittleEndian(record[(0x19B + 4 * lender)..]);
            if (lender != m && value < 0)
                ManagerLoans.Add(new ManagerLoan { Lender = lender, Borrower = m, AmountThirds = -(long)value });
        }
    }

    /// <summary>
    /// [ORIGINAL] Börse: Kursverlauf DGROUP 0xD0F4 + 0x48 · Aktie (36 Wörter, Drittel-DM, letztes = Kurs), Basiswert 0x1FD + 4 · Aktie,
    /// Restdauer 0xA891 + Aktie, Tendenz 0xA895 + Aktie (Stock); FILE01: Kurse 84 / 119 / 135 / 147 DM wie im Bild.
    /// </summary>
    internal void ApplyStocks(OriginalSaveGame save)
    {
        var history = save.Block("D0F4");
        var stocks = StockMarket.Defaults.Select((d, i) =>
        {
            var stock = new Stock
            {
                Name = d.Name,
                Base = BinaryPrimitives.ReadInt32LittleEndian(save.Block("01FD").AsSpan(4 * i)),
                Countdown = save.Block("A891")[i],
                Direction = save.Block("A895")[i],
            };
            for (var k = 0; k < Stock.HistoryLength; k++)
                stock.WritableHistory.Add(BinaryPrimitives.ReadUInt16LittleEndian(history.AsSpan(0x48 * i + 2 * k)) / 3);
            stock.Price = stock.History[^1];
            return stock;
        }).ToList();
        _game.Stocks = new StockMarket { Stocks = stocks };
    }

    /// <summary>[ORIGINAL] Aktienbesitz DGROUP 0xD214 + 32 · Manager + 8 · Aktie: +0 Kaufpreis (Drittel-DM), +4 Stückzahl.</summary>
    internal void ApplyHoldings(OriginalSaveGame save, int m)
    {
        var block = save.Block("D214");
        var holdings = _game.Finance(_game.Managers[m]).Holdings;
        for (var i = 0; i < holdings.Count; i++)
        {
            holdings[i].PurchaseCostThirds = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(32 * m + 8 * i));
            holdings[i].Count = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(32 * m + 8 * i + 4));
        }
    }

    /// <summary>
    /// Werbung: Verträge DGROUP 0xC15B + 0x6E · Manager (11 Flächen zu 10 Byte: +0 Betrag Drittel-DM, +4 Partner, +5 Restmonate,
    /// +6 Option, Bit 0x80 = „Kündbar.“ nach Aufstieg (A582, finanzen-rekonstruktion.md); +7 Logo, +8 Bewertung), Angebote 0xC313 + 0x1F4 · Manager + 0x64 · Art + 10 · Partner (+0 Betrag, +4 Banden,
    /// +5 Laufzeit, +6 Option, +7 Logo, +8 Bewertung). [ORIGINAL] Aufbau em.exe 0x3FB47/0x3FD52, 0x2A9AD (FinanceSponsors.cs), Angebote an
    /// FILE05 (Logo +7 = Partnerindex, Fernsehen nur Partner 0–4). [ORIGINAL] Ein Angebot mit Betrag 0 ist kein Angebot (Belegstelle im Schleifenrumpf unten).
    /// [ORIGINAL] A614 (FILE76): Der Werbebildschirm kopiert das Angebot über die Fläche, der Partner steht damit in +7
    /// (Logo); bei Banden ist +4 die Vertragsnummer DGROUP 0x17C (Datei 0x2BB5B–0x2BB5E, nach allen Banden <c>inc byte [0x17C]</c>
    /// Datei 0x2BB80), bei Trikot, Fernsehen und Eis die Bandenzahl des Angebots. Bandenflächen mit gleicher Nummer (und gleichem
    /// Partner, Betrag, Restlaufzeit) bilden einen Vertrag; Bandenverträge stehen in der Folge ihrer Nummern.
    /// </summary>
    internal void ApplySponsoring(OriginalSaveGame save, int m)
    {
        var sponsoring = _game.Finance(_game.Managers[m]).Sponsoring;
        var block = save.Block("C15B");
        var contracts = block.AsSpan(0x6E * m, 0x6E);
        sponsoring.WritableContracts.Clear();
        // Bandenflächen desselben Vertrags: Schlüssel aus dem Rohbetrag (Drittel-DM), nicht aus dem gerundeten Monatsbetrag –
        // 1.000.001 / 3 · 3 = 999.999 fand den Schlüssel nicht (KeyNotFoundException).
        var boards = new Dictionary<(int Number, int Sponsor, int Amount, int Months), List<int>>();
        var keys = new List<(int Number, int Sponsor, int Amount, int Months)>(); // Schlüssel je Vertrag in sponsoring.Contracts
        foreach (var area in Enumerable.Range(0, 11).OrderBy(a => a < Sponsoring.BoardCount ? block[0x6E * m + 10 * a + 4] : 0x100).ThenBy(a => a))
        {
            var c = contracts.Slice(10 * area, 10);
            var amount = BinaryPrimitives.ReadInt32LittleEndian(c);
            if (amount == 0)
                continue;
            var key = (area < Sponsoring.BoardCount ? c[4] : -1, (int)c[7], amount, (int)c[5]);
            if (area < Sponsoring.BoardCount)
            {
                if (!boards.TryGetValue(key, out var list))
                    boards[key] = list = [];
                list.Add(area);
                if (list.Count > 1)
                    continue;
            }
            keys.Add(key);
            sponsoring.WritableContracts.Add(new SponsorContract
            {
                Kind = OriginalImport.AreaKind(area),
                Sponsor = c[7],
                Boards = [],
                MonthlyAmountThirds = amount,
                MonthsLeft = c[5],
                OptionMonths = c[6] & 0x7F, Cancellable = (c[6] & 0x80) != 0,
                SignedRating = c[8],
            });
        }
        // Bandenverträge: Felder je Partner nachtragen (Boards ist init-only, daher neu anlegen).
        for (var i = 0; i < sponsoring.Contracts.Count; i++)
        {
            var contract = sponsoring.Contracts[i];
            if (contract.Kind != AdSlotKind.Bande)
                continue;
            var areas = boards[keys[i]];
            sponsoring.WritableContracts[i] = new SponsorContract
            {
                Kind = contract.Kind, Sponsor = contract.Sponsor, Boards = areas.ToArray(), MonthlyAmountThirds = contract.MonthlyAmountThirds,
                MonthsLeft = contract.MonthsLeft, OptionMonths = contract.OptionMonths, SignedRating = contract.SignedRating,
                Cancellable = contract.Cancellable,
            };
        }

        var offers = save.Block("C313").AsSpan(0x1F4 * m, 0x1F4);
        sponsoring.Offers.Clear();
        for (var k = 0; k < 5; k++)
        {
            var kind = OriginalImport.OfferKind(k);
            var byPartner = new Dictionary<int, SponsorOffer>();
            for (var p = 0; p < Sponsoring.OfferSlots; p++)
            {
                var o = offers.Slice(0x64 * k + 10 * p, 10);
                var amount = BinaryPrimitives.ReadInt32LittleEndian(o);
                // [ORIGINAL] Betrag 0 = kein Angebot, auch wenn +4…+8 gesetzt sind (0x3FB47 schreibt sie bei Bewertung 0,
                // Löschen Datei 0x3FDB5 leert nur +0…+3; Werbebildschirm Datei 0x2B96A–0x2B972 prüft nur den Betrag). Diese Bytes
                // und die Plätze hinter der Partnerliste bleiben als Rest (ManagerResidue.cs).
                if (amount != 0 && p < Sponsor.For(kind).Count)
                    byPartner[p] = new SponsorOffer(kind, p, o[5], o[4], 0, o[6], o[8]) { MonthlyAmountThirds = amount };
                else
                    sponsoring.SetOfferResidue(k, p, o);
            }
            sponsoring.Offers[kind] = byPartner;
        }
    }

    /// <summary>Finanztag ohne eigenen Abschluss auf den gesicherten Tag <paramref name="day"/> stellen, nie zurück.</summary>
    internal void KeepSavedFinanceDay(int day) => FinanceDay = Math.Max(FinanceDay, day);

    /// <summary>Darlehen zwischen Managern aus dem Nachspielen verwerfen; <see cref="ApplyLoans"/> trägt die des Stands ein.</summary>
    internal void ClearManagerLoans() => ManagerLoans.Clear();

    /// <summary>[ORIGINAL] Talentsuche: Restzähler 965B+0xEC (0 = keine Suche).</summary>
    internal void ApplyTalentSearch(Manager manager, ReadOnlySpan<byte> record)
    {
        var ticks = record[0xEC];
        _game.Finance(manager).TalentSearch = ticks == 0 ? null : new TalentSearch { TicksLeft = ticks };
    }

    /// <summary>[ORIGINAL] DGROUP 0xA8A0: Monat des letzten Tageslaufs (Feld in FinanceMonthly.cs, Regel in GameState.MatchDayFields.cs).</summary>
    internal void ApplyDayRunMonth(OriginalSaveGame save) => _game.DayRunMonth = save.Block("A8A0")[0];

    /// <summary>Konto, Eintritt, Stadion, Bankdarlehen, Liga-Stufe, Werbebewertung, Talentpreis, Zinsdrittel, Jugend (Feldkarte
    /// „Manager, ManagerFinance“, „Stadion …“).</summary>
    internal void ApplyManager(OriginalSaveGame save, int m, ReadOnlySpan<byte> record, int[] clubOf)
    {
        var manager = _game.Managers[m];
        manager.SetMoneyThirds(BinaryPrimitives.ReadInt32LittleEndian(record[0x18F..])); // Drittel-DM wie im Original
        var finance = _game.Finance(manager);
        finance.LastIncomeThirds = BinaryPrimitives.ReadInt32LittleEndian(record[0x197..]); // FinanceMonthly.cs
        _game.Cups.KeepDebCupReached(m, record[0xE6]); // CupsDeb.cs
        _game.Seasons.KeepSeasonEndFlags(m, record[0xF3]); // GameState.SeasonEnd.cs
        finance.CostLeague = (League)Math.Clamp((int)record[0xEB], 0, 2);
        var stadium = finance.Stadium;
        stadium.TicketPrice = record[0xE4];
        const int s = 0x116; // Stadion: Stufe/Ziel je Bereich, Wochen, Plätze
        for (var i = 0; i < Stadium.FeatureCount; i++)
            stadium.SetLevel((StadiumFeature)i, record[s + 2 * i]);
        stadium.Seats = BinaryPrimitives.ReadInt16LittleEndian(record[0x133..]); // Stadion +0x1D
        stadium.SeatsTarget = BinaryPrimitives.ReadInt16LittleEndian(record[0x135..]); // +0x1F
        stadium.Standing = BinaryPrimitives.ReadInt16LittleEndian(record[0x137..]); // +0x21
        stadium.StandingTarget = BinaryPrimitives.ReadInt16LittleEndian(record[0x139..]); // +0x23
        // [ORIGINAL] Laufende Ausbauten: Ziel +0x117 + 2 · Bereich (FILE43: Sitzkomfort 0 → 1, FILE44A: Gastronomie 2 → 3),
        // Restwochen +0x128 + Projekt 0–10 (FILE43: 8, FILE44A: 1); Projekt im Bau, wenn das Ziel ≠ 0 ist (Datei 0x3DF1F–0x3DF81).
        for (var p = 0; p < Stadium.ProjectCount; p++)
            stadium.ImportConstruction(p, p < Stadium.FeatureCount ? record[0x117 + 2 * p] : 0, record[0x128 + p]);
        // Bank und Managerdarlehen: ApplyLoans.
        finance.SponsorRating = BinaryPrimitives.ReadInt16LittleEndian(record[0x173..]);
        // [ORIGINAL] Zuschauerstatistik (Fortschreibung Datei 0x54664–0x54760, Felder als DGROUP bei Manager 0): Heimspiele
        // 0x9748 (+0xED), Kurve 0x9759 + n (+0xFE, Zuschauer / 1000, 22 Plätze), Summe 0x97DE (+0x183), Rekord 0x97E2 (+0x187) mit
        // Gegner 0x976F (+0x114), Minuskulisse 0x97E6 (+0x18B) mit Gegner 0x9770 (+0x115); Gegner als Satzplatz (Regel 1), beim
        // Spielstart 0 (Satz 0, FILE01) und bleiben über den Saisonwechsel stehen (FILE46) – „noch keiner“ (−1) nur vor dem ersten
        // Heimspiel der ersten Saison.
        var homeGames = Math.Min((int)record[0xED], 22);
        var neverPlayedAtHome = homeGames == 0 && OriginalImport.Season(save) == GameState.FirstSeason;
        // [ORIGINAL] Hinter den Heimspielen der Saison stehen die Werte der Vorsaison (0x55A86 setzt nur den Zähler zurück; FILE46:
        // 0 Heimspiele, Verlauf 7, 6, 5, 7, …); übernommen bis zum letzten Wert ≠ 0.
        var curve = new List<int>();
        for (var i = 0; i < 22; i++)
            curve.Add(record[0xFE + i]);
        while (curve.Count > homeGames && curve[^1] == 0)
            curve.RemoveAt(curve.Count - 1);
        int recordOpponent = record[0x114], minimumOpponent = record[0x115];
        finance.HomeStatistics.Import(homeGames, curve,
            BinaryPrimitives.ReadInt32LittleEndian(record[0x183..]), BinaryPrimitives.ReadInt32LittleEndian(record[0x187..]),
            !neverPlayedAtHome && recordOpponent < clubOf.Length ? clubOf[recordOpponent] : -1,
            BinaryPrimitives.ReadInt32LittleEndian(record[0x18B..]),
            !neverPlayedAtHome && minimumOpponent < clubOf.Length ? clubOf[minimumOpponent] : -1);
        finance.TalentPrice = BinaryPrimitives.ReadInt32LittleEndian(save.Block("020D").AsSpan(4 * m)) / 3;
        finance.InterestAccrualThirds = BinaryPrimitives.ReadInt32LittleEndian(save.Block("02A0").AsSpan(4 * m)); // Drittel bleiben

        // Jugend DGROUP 0xA075 + 0x15 · m: Stärke +0..2, Platz +3..5 und Liga +6..8 (0-basiert), Förderung +9 (3 × Drittel-DM).
        var youth = save.Block("A075").AsSpan(0x15 * m, 0x15);
        foreach (var team in finance.Youth)
        {
            var k = (int)team.Kind;
            team.Strength = youth[k];
            team.Rank = youth[3 + k] + 1;
            team.League = youth[6 + k] + 1;
            team.Funding = BinaryPrimitives.ReadInt32LittleEndian(youth[(9 + 4 * k)..]) / 3;
        }
    }
}
