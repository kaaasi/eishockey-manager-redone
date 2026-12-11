# Drittel-DM – Rechenstellen und Anzeige (Spur `drittel-dm`, Teil 1)

Runde 31, R31-D3 = A: intern Drittel-DM wie im Original, Anzeige wie im Original. Teil 1 belegt die Rechenstellen und stellt
#1240 nach. Base `main` `e248829`.

## Anzeige

- Ausgabefunktion 0x99F:0x02D8 teilt den Betrag mit der C-Laufzeit 0x0:0x047C (vorzeichenbehaftete Langwort-Division,
  abgeschnitten gegen null) durch DGROUP 0x79D = 3 und hängt „ DM“ an (`docs/reverse-engineering.md` zu DGROUP 0x79D;
  `Core/Squad.Training.cs`, `UI/Screens/Team/PlayerDataWindow.cs` 0x041AC). Für Teil 2 folgt daraus: Anzeige = `thirds / 3` in C#
  (`long`-Division schneidet ebenfalls gegen null ab), −2 Drittel zeigen „0 DM“.
- Das Remake rechnet heute in ganzen DM (N1 = B, Runde 20); Drittel stehen nur in Zwischenwerten (`FinanceRules.ToMarks`,
  `*Thirds`-Methoden), die beim Buchen abgeschnitten werden.

## Rechenstellen

Alle Beträge liegen im Original als 32-Bit-Drittel-DM vor. Die Spalte „Remake“ nennt die Stelle, an der heute auf DM gerundet
wird (= Verlust bis knapp 1 DM je Vorgang).

| Größe | Original (Drittel-DM) | Remake heute | Verlust je Vorgang |
|---|---|---|---|
| Konto | 965B+0x18F, Monatsabschluss 0x3F02C, Begrenzung 0x3F10E (±500.000.000) | `Manager.Money` DM, Import `/ 3` (`OriginalImport.cs` `ApplyManager`) | Import ≤ 2 Drittel |
| Gehalt | Kaderplatz +0x28, Monatsabschluss 0x3F02C Σ je Spieler | `Player.MonthlySalary` DM (`Player.Contract.cs` `SalaryThirds / 3`, `Transfer.SeasonEnd.cs` `RenewalSalaryThirds / 3`) | je Spieler ≤ 2 Drittel |
| Versicherung | Kaderplatz +0x30 | `Player.InsurancePremium` DM (`InsuranceOffer` `/ 2 / 3`) | je Spieler |
| Werbung | C15B+0x6E·m, +0 Betrag je Fläche, 0x3FB47/0x3FD52 | `SponsorContract.MonthlyAmount` DM (`FinanceSponsors.cs` `ToMarks(amount)`) | je Vertrag |
| Grundeinnahmen | 0x3E657: 5 · Spieler · Σ Teamwerte | `MonthlyBaseIncome` `ToMarks` | je Monat |
| Grundausgaben, Stadionunterhalt | 0x3E811, 0x3EA0B (Tabelle DGROUP 0x94/0xB8) | `MonthlyBaseExpenses` und `Stadium.MonthlyUpkeep` je für sich `ToMarks` | je Monat, zweimal |
| Training | 8,5 · Kosten je Tag (0x3E811) | `MonthlyTrainingExpenseThirds` → `ToMarks` (nur Anzeige) | – |
| Zinskonto | DGROUP 0x2A0 je Manager, täglich 0x3ED4F–0x3EE6B, gebucht 0x3F02C | `InterestAccrualThirds` (Drittel), gebucht `ToMarks` getrennt nach Zinsen/Manager-Kredite | je Monat, zweimal |
| Bank, Manager-Kredite | 965B+0x19B + 4·i | `Bank.Savings/Credit`, `ManagerLoan.Amount` DM | Import |
| Börse | Kurse, Bestand +Einstand, Gebühr | `Stock.Price`, `Holding.PurchaseCost`, `StockFee` DM (A501) | je Kauf/Verkauf |
| Transfer | Kaderplatz +0x2C Preis, Gebote (`BidAmountThirds`), Leihgebühr Preis / 3 | `Player.PurchasePrice`, `Bid.Amount`, `TransferRules.Price` DM | je Vorgang |
| Saisonende | Abfindung Wert / 2 (0x27DE3–0x27E1C), Prämien | `RenewalCompensation` `/ 2 / 3`, `FinancePremiums.cs` DM | je Vorgang |
| Jugend, Talentsuche | A075+9+4·k, 020D | `YouthTeam.Funding`, `TalentPrice` DM | Import |
| Nationalteam | Satz 5 +0x18F (DGROUP 0xA055) | `NationalAccount` DM | Import |
| Freundschaftsspiele | DGROUP 0x26C (`CupsNational.cs` `FriendlyCostThirds / 3`) | DM | je Spiel |

## #1240 nachgestellt

Ausgangsstand `A706.HOK` (Referenz-Repo), Spieler1 = EV LANDSHUT, „Tag weiter“ bis zum Saisonwechsel (30. April 1994,
Monatsabschluss). Original im Fenster „Ereignisse“: **745.479 DM**, Remake vorher **745.474 DM**, nach Teil 1 **745.480 DM**.

Buchungen des Monatsabschlusses, Rohwerte aus A706 (Drittel-DM):

| Posten | Drittel-DM | Remake (DM) |
|---|---|---|
| Konto A706 | 2.849.568 | 949.856 |
| Gehälter (21 Spieler) | −470.700 | −156.900 |
| Grundausgaben + Unterhalt | −(145.250 + 128.100) | −91.116 |
| Grundeinnahmen | +27.195 | +9.065 |
| Werbung | +94.726 | +31.575 |
| Zinskonto (HOK 4.200) + 16 Tage (15.–30. April) | +4.200 + 16 · **300** = 9.000 | vorher (4.200 + 16 · **299**) / 3 = 2.994, jetzt 3.000 |
| **Ergebnis** | **2.236.439 → 745.479 DM** | vorher **745.474 DM**, jetzt **745.480 DM** |

**Ursache 1 (5 DM, behoben in Teil 1):** Der Tageszins des Originals sammelt Forderungen (2 % je Manager, 1 % Bank),
Kreditzinsen (0x57768) und 10 % eines negativen Kontos in **einer** Summe (`[bp-4]`, Datei 0x3ED8C–0x3EE37) und teilt sie
**einmal** durch Monatslänge + 1 (Datei 0x3EE52, Aufruf 0x0:0x047C), Ergebnis nach DGROUP 0x2A0. Das Remake teilte Manager- und
Bankanteil getrennt ((2.100 · 3) / 31 = 203, (1.000 · 3) / 31 = 96; zusammen 9.300 / 31 = 300) und verlor je Tag ein Drittel –
16 Tage = 5⅓ DM. Fix in `Core/FinanceMonthly.cs` `AccrueDailyInterest`: eine Summe, einmal geteilt. Den Anteil
„Manager-Kredite“ im Finanzbuch trennt das Remake weiter mit eigener Teilung ab (`[APPROX]`, das Original führt nur ein
Zinskonto).

**Ursache 2 (1 DM, Teil 2):** In ganzen DM rundet das Remake Grundausgaben + Unterhalt (273.350 / 3 = 91.116⅔ → 91.116) und
Werbung (94.726 / 3 = 31.575⅓ → 31.575) je für sich ab: +⅔ − ⅓ = +⅓ DM gegenüber dem Original, Konto 2.236.440 statt
2.236.439 Drittel → Anzeige 745.480 statt 745.479. Das verschwindet erst mit Beträgen in Drittel-DM.

**Tests** (`tests/EishockeyManager.Core.Tests/Finance/InterestAccrualSingleDivisionTests.cs`): synthetisch 300 statt 299 Drittel
je Tag und A706 → 3.000 DM Zinsen (beide vorher rot: 299 bzw. 2.994, Rückschaltprobe mit dem alten `FinanceMonthly.cs`);
`A706_SeasonEnd_MoneyMatchesOriginal` (745.479 DM) ist rot (745.480) und bis Teil 2 mit Begründung übersprungen.
`HokRundreiseMarkierungstagTests.Import_MarkerDayLoad_RunsExactlyOneDayClose` rechnet noch getrennt geteilt, bleibt aber grün
(FILE84/EXPORT84 ergeben mit beiden Formeln denselben Tageszins); Teil 2 stellt ihn auf die eine Summe um.

## Umbau (Teil 2)

- **Grundsatz:** alle Geldfelder in Core als `long` Drittel-DM (Namen mit `Thirds` oder ein Werttyp `Money` – Entscheidung im
  Teil 2 nach Umfang; `Manager.Money` hat 61 Leser in `src/`, Gehalt/Preis/Prämie/Werbebetrag stehen in 27 Dateien).
  `GameState.Book` bucht Drittel, `FinanceBook` führt Drittel.
- **Anzeige:** eine Stelle `GameState.FormatMoney` mit `/ 3` (gegen null abgeschnitten); Eingaben in DM (Bank, Gebot, Eintritt)
  werden mit 3 multipliziert; die Fundstellen der Eingaben belegt Teil 2 je Dialog.
- **Import/Export:** Rohwerte ohne `/ 3` bzw. `* 3` übernehmen; Rundungsregeln der Rundreise (`OriginalExportRoundTripTests.Allowed`,
  `HokCompareClasses`) in Teil 3 entfernen.
- **Spielstand:** neue Schemanummer (nach 66 bzw. nächste freie beim Merge, `prozess/anhang.md` F); alte Stände werden nicht
  migriert (R30-D1 = C).
- **Keine Zugstellen:** Zufallszüge bleiben unverändert; wo ein Zug einen DM-Betrag erhält (`BidAmountThirds`, Werbeangebot),
  bleibt der Zug, nur die Umrechnung entfällt.

### Stand Teil 2, Schritt 1 (Fortsetzung 1)

- **Entscheidung Form:** Speicherfeld `…Thirds` (Drittel-DM, wird gesichert) und daneben eine DM-Sicht ohne eigenes Feld
  (`get` = Drittel / 3 gegen null abgeschnitten, `set` = DM · 3). So bleiben Anzeige, Eingaben und die über 500 Testleser von
  `Manager.Money` unverändert; Rechnungen im Spielkern ändern das Drittel-Feld. Lesen-ändern-schreiben über die DM-Sicht
  (`Money += x`) würde den Drittel-Rest verwerfen und ist im Spielkern nicht mehr vorhanden.
- **In Drittel-DM umgestellt:** Konto (`Manager.MoneyThirds`), Finanzbuch (`FinanceBook` führt Drittel, `Current` zeigt DM,
  `CurrentThirds` roh), Buchen (`GameState.BookThirds`; `Book` nimmt DM), Monatsabschluss (Gehälter, Versicherung,
  Grundausgaben + Unterhalt, Grundeinnahmen, Werbung, Zinskonto, Begrenzung ±500.000.000 Drittel), Gehalt und
  Versicherungsprämie (`Player.MonthlySalaryThirds`, `InsurancePremiumThirds`; Vertragsverlängerung am Saisonende speichert
  `RenewalSalaryThirds` ungeteilt), Werbeverträge und -angebote (`MonthlyAmountThirds`), Versicherungsleistung,
  Überziehungsanteil des Tageszinses. Import und Export übernehmen diese Rohwerte ohne `/ 3` bzw. `* 3`. Schema 67.
- **Ergebnis:** A706 → **745.479 DM** (2.236.439 Drittel) wie das Original; EXPORT84/FILE84 Saisonende **−1.554.918 DM** wie
  `export84_2` (vorher −1.554.917); FILE92→93 bucht Unterhalt, Gehälter und Grundeinnahmen in Drittel genau.
- **Offen für Schritt 2:** Bank, Sparbuch, Manager-Kredite und deren Zinsanteile; Börse (Kurse, Einstand, Gebühr A501);
  Transfer (Preis, Gebote, Ablöse, Leihgebühr, Abfindung); Gehaltsforderung der Verhandlung (`ComputedDemand`); Prämien,
  Freundschaftsspiele, Jugend, Talentsuche, Nationalkonto, Eintritt; Anzeige „Einnahmen/Ausgaben“ als Summe in Drittel
  (`MonthlyIncome`, `MonthlyExpenses`, `StatisticsClub`); Eingaben in DM je Dialog belegen. Danach Teil 3.

### Stand Teil 2, Schritt 2 (Fortsetzung 2)

- **In Drittel-DM umgestellt:** Bank (`BankAccount.CreditThirds`/`SavingsThirds`, Saldo `BalanceThirds`; Ein- und Auszahlung
  rechnen Eingabe · 3, Höchstbetrag 6.000.000 Drittel), Manager-Kredite (`ManagerLoan.AmountThirds`, `ShiftLoan` in Drittel),
  Tageszins ganz in Drittel (Prozente je Darlehenseintrag und auf Sparbuch/Kredit in Drittel, abgeschnitten, Datei
  0x3ED8C–0x3EE37; das `[APPROX]` „Forderungen in DM“ entfällt), Börse (`StockHolding.PurchaseCostThirds`, Gebühr
  `StockFeeThirds` = Drittel-Umsatz · 15 / 1000, Verkauf bucht Gewinn/Verlust in Drittel), Ablöse beim Annehmen eines Gebots
  (`TransferFeeThirds`, Datei 0x49332–0x49371), Abfindung am Saisonende (Wert / 2 in Drittel, 0x27DE3), Trainingskosten je
  Trainingstag (Feld 0x97EE roh). Anzeigen als Drittelsumme mit einmal `/ 3`: „Einnahmen“/„Ausgaben“ (`MonthlyIncome`,
  `MonthlyExpenses`), Zinszeilen (`MonthlyReceivableInterest`, `MonthlyDebtInterest`), Finanzübersicht Zeilen 3/4/6/7,
  „SCHULDEN GESAMT“, Kontoleiste der Transferliste (Forderungen), Lampen „Konto im Minus“ und „Aktien unter Kaufpreis“
  (Vergleich in Drittel). Import/Export roh.
- **In DM exakt (keine Umstellung nötig):** alle Beträge sind Vielfache von 3 Drittel, ganze DM verlieren nichts –
  Gebote und unaufgeforderte Angebote (`… / 30000 · 300`), Sponsorzuschuss (`· 300 / 3`), Kaufpreis-Eingaben, Talentsuche
  (60.000 + 10.000 · k DM), Freundschaftsspiele (DGROUP 0x26C, alle durch 3 teilbar), Etat und Konto des Nationalteams,
  Jugendförderung (Schritte zu 500 DM), Stadionbau (Vielfache von 10.000 DM), Strafen, Kurse (`(ushort)(v · 3) / 3`).
- **Offen (Fortsetzung 3):** Gehaltsforderung der Verhandlung (`ComputedDemand` `/ 3`, `NegotiateTerms` und
  `TransferPurchase.Salary` in DM; die gefüllte Forderung ist kein Vielfaches von 3), Leihgebühr und Leihgehalt prüfen, Eintritt
  (Kartenpreis-Einheit belegen), Prämien (Beträge belegen); danach Teil 3.

### Stand Teil 2, Schritt 3 (Fortsetzung 3)

- **Gehaltsforderung der Verhandlung in Drittel-DM:** `ComputedDemandThirds` liefert die Forderung ungeteilt
  (0x4A81B–0x4A9A1); `NegotiateTerms` führt das Gehaltsfeld des Dialogs in Drittel – Eingabe = DM · 3, gefüllte Forderung
  ungeteilt (0x4A9DB) – und vergleicht bzw. übernimmt in Drittel (0x4AB66–0x4AD7A, `Player.MonthlySalaryThirds`); Verlängerung
  und Kauf gleich. Als gefüllt gilt das Feld nur, wenn das übergebene Gehalt der angezeigten Forderung (Drittel / 3) gleicht; ein anderes Gehalt steht als DM · 3 im Feld. Folge: nach dem Saisonende ist die selbst eingetippte, angezeigte Forderung (DM · 3) kleiner als die
  Forderung in +0x28, wenn diese kein Vielfaches von 3 ist; dann entscheidet 0x49A3B (Zufall) statt „gleich oder besser“.
  Tests `DrittelVerhandlungTests` (vorher rot: 64.626 statt 64.627 Drittel bzw. kein Zug).
- **Exakt in DM (keine Umstellung):** Start-, Pool-, Kauf- und Talentgehalt (Wert(Gehalt) ist ein Vielfaches von 300 Drittel,
  80 % und 60 % davon ebenso), Leihgehalt (300·k · random(90, 115) / 100 = 3·k·r), Versicherungsprämie (Wert / 2), Leihgebühr
  (Anzeige Preis / 3 / 3 = Drittel / 9 wie das Original; gebucht wird das Gebot), Eintritt (Datei 0x3F7DE–0x3F824:
  Zuschauer · Preis · [0x79D] / [0x7A1] = 3 · z · p Drittel), Prämien (Konstanten in Drittel, z. B. 1.500.000 bei 0x55CD3).

## Rundreise (Teil 3)

- Regel `C313 +0–3` „Werbeangebote: Rundung Drittel-DM“ entfernt. Übrig blieben 30 Treffer in FILE09, FILE29–FILE31: Beträge
  der Art Fernsehen in den Plätzen 5–9 hinter den fünf Sendern, die der Import nicht übernimmt (kein Rundungsfall); dafür eine
  enge Regel mit Bedingung „Platz ≥ Länge der Partnerliste“ (Deutung in `hok-felder`).
- Regel `5DC3 +0x28–0x2F` von „alle Sätze außer Markt“ auf Nationalkader (Satz 5) und ungenutzte Plätze verengt, „Rundung
  Drittel-DM“ aus der Begründung entfernt: Gehalt und Preis der Managerkader stimmen an allen Ständen.
- Die Bankregel `965B +0x19B` hatte schon nach Schritt 2 keine Treffer mehr (nicht in der Liste).
