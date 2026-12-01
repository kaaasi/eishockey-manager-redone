# Abschlussprüfung vor v1.0 · Teil 3 von 7 · Finanzen

## 1. Merge-Empfehlung

**Ja für den Finanzteil von `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`** (Base `b2705c5`, Stand von `main`). Der Oberliga-Tausch setzt das Konto am richtigen Übergang. Trainingsabzug, vier Monatsgehälter und der Kontoverlauf über vier Saisonwechsel sind nachvollzogen. Beim Aktienverkauf besteht ein P3-Verstoß gegen die Buchungsregel. Konto, Anschaffungskosten und realisierter Verlust stimmen in der Gegenprobe.

## 2. Befunde

**FIN-01 · P3 · Der realisierte Aktiengewinn oder -verlust umgeht `GameState.Book`.** Der Verkauf schreibt den Nettoerlös direkt aufs Konto und das Ergebnis separat mit `Finance(manager).Book.Add` ins Buch. Der zurückgeführte Buchwert ist eine neutrale Umbuchung. Die realisierte Differenz unterliegt AGENTS.md §4. Änderungen am zentralen Buchungspfad würden sie übergehen. Der Pfad bestand schon am Base. [FinanceStocks.cs, Z. 229–233](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/FinanceStocks.cs#L229-L233)

Die folgenden Befehle im Repo-Stamm zeigen den Buchungsweg und prüfen den Teilverkauf.

```sh
rg -n '\.Book\.Add\(' src/EishockeyManager.Core
dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build --filter 'FullyQualifiedName~Stocks_SellWithFeeAndWholePercentRemainder'
```

Die Suche trifft nur `GameState.Manager.cs:76` (zentraler Pfad) und `FinanceStocks.cs:233`. Der Test verkauft eines von drei Stücken zu 300 DM. Bei 4 DM Gebühr fließen 296 DM aufs Konto. Der Buchwert sinkt von 1.000 auf 660 DM, das Buch weist −44 DM aus. Eine Umstellung kann die 340 DM Buchwert neutral zurückführen und −44 DM über `Book` erfassen. Der Test sichert die Beträge.

## 3. Ausgeführte Prüfungen und akzeptierte Abweichungen

`git rev-parse HEAD` ergab den oben genannten Head, `git status --porcelain` war vor der Prüfung leer. SDK 10.0.402. Originales `em.exe`, Spieldaten und HOK-Dateien lagen vor. `EM_SAVEGAMES` bezeichnet unten den Ordner `original/spielstaende` des Referenz-Repos (Stand `7a9dfd37`). Release-Build mit Warnungen als Fehler. NuGet Audit war für den lokalen Build deaktiviert.

| Lauf mit `tools/pruefen.sh --schnell` | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |

**A671 · Oberliga-Tausch und Sommerpause.** Im Original steht der Verein von Satz 0 in FILE92 auf Platz 12, sein Konto bei 500.000 DM. Am 29. April wird es auf 400.000 DM gesetzt. Von Mai bis August fallen monatlich 59.400 Drittel-DM Gehalt für 20 Spieler, 90.200 Grundausgaben und 69.600 Stadionunterhalt an. Nach Abzug von 8.600 Drittel-DM Grundeinnahmen bleiben 210.600 Drittel-DM Kosten pro Monat. Damit stehen in FILE93 genau **119.200 DM**. Ohne Setzen ergeben sich **219.200 DM**.

```sh
python3 tools/reverse-engineering/abgleich/a671_konto.py "$EM_SAVEGAMES/FILE92.HOK" "$EM_SAVEGAMES/FILE93.HOK" gamedata/em.exe
```

Im Remake prüft `File92To93_WorldOnly_AccountLikeOriginal` das Setzen ohne Finanzbucheintrag, den Verbleib in der Oberliga und exakt −79.200 DM Gehalt im neuen Buch. Die Teamwerte wandern zufällig und bestimmen die Grundeinnahmen. Der erneute Abgleich ergab für die Saaten 1, 2, 3 und 77 jeweils **121.600, 119.736, 124.000 und 119.600 DM**. Reproduzierbar mit folgendem Aufruf (hier Saat 1).

```sh
dotnet run --project src/EishockeyManager.Tools -c Release --no-build -- abgleich "$EM_SAVEGAMES/FILE92.HOK" "$EM_SAVEGAMES/FILE93.HOK" --gamedata gamedata --seed 1 --alle | rg '^Managers\[0\]\.Money\s|ABWEICHUNG|^Zeilen '
```

Die Kontodifferenz blieb jeweils innerhalb der Testgrenze von 5.616 DM. Der Gesamtvergleich meldete je fünf weitere Differenzen bei Teamtechnik, Poolbelastung und Aufstellungsautomatik. Diese Felder liegen außerhalb des Finanzteils. [Saisonabschluss](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/SeasonFlow.cs#L461-L467)

**A408 · Trainingskosten von Satz 0.** `python3 tools/reverse-engineering/abgleich/a408_tageslauf_modus1.py "$EM_SAVEGAMES/FILE19.HOK" gamedata/em.exe` ergab für Modus 1 und erzwungenen Modus 0 dieselben 683 Aufrufe, davon 25 je für Training und Heilung. Beim Nachspielen FILE18 → FILE48 bleibt das Konto im kostenfreien Plan gleich. Für dieselbe Strecke habe ich vor `HokCompare.PlayTo` bei Satz 0 genau `Training[0,0] = TrainingKind.Special` gesetzt. Konto und Kategorie Training sanken jeweils einmal um 11.000 DM. Die Gegenprobe im Emulator auf FILE18 mit 33.000 Drittel-DM in 0x97EE vor Aufruf 0x07169 ergab −33.000 Drittel-DM, mit 0 ergab sie 0. Der positive Betrag ist eine kontrollierte Variante des Spielstands. [WM-Tageslauf](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/CupsNational.WorldCupLoop.cs#L239-L250) · [Trainingsbuchung](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/GameState.DailyRun.cs#L137-L143) · [Monatsgehälter](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/GameState.Manager.cs#L244-L261)

**Vier Saisonwechsel.** Die Probe mit Originaldaten prüft Konto und Buch nach jedem Weiterschalten für Bundesliga und Oberliga, jeweils aktiv und passiv, Saaten 3, 17 und 41. Beispiel ESV Kaufbeuren, Saat 3, in DM. Die vier Saisonendwerte liegen jeweils vor der Sommerpause. Der aktive Manager nimmt Werbung an, verhandelt Verträge und kann bauen. Auch beim passiven Manager hält die Probe den Kader spielfähig.

| Manager | Start | Ende 1 | Ende 2 | Ende 3 | Ende 4 | nach 4. Wechsel |
|---|---:|---:|---:|---:|---:|---:|
| Aktiv | 500.000 | 1.526.976 | 3.574.163 | 7.786.229 | 11.309.781 | 11.668.665 |
| Passiv | 500.000 | −246.711 | −3.838.343 | −11.333.652 | −33.070.322 | −52.740.260 |

Das negative Konto zieht Überziehungszinsen nach sich. In der gesonderten Modus-1-Probe mit Oberliga-Schlussplatz stand das Konto vor jeder der vier Sommerpausen bei **400.000 DM**, sowohl passiv als auch mit Länderfreundschaftsspielen.

```sh
EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build \
  --filter 'FullyQualifiedName~FourSeasonChanges_AccountAndLedgerStayWithinOriginalEnvelope|FullyQualifiedName~WeltkugelSatz0KontoTests|FullyQualifiedName~WeltkugelSatz0TageslaufTests|FullyQualifiedName~WorldCupLoopAllModesTests' \
  --logger 'console;verbosity=detailed'
```

**Buchungswege.** Schreibstellen von `Money` und `Book.Add` in Core und UI geprüft. Bank, Sparbuch und Managerdarlehen verschieben Kapital. Startwert, Import, Oberliga-Setzung und Kontobegrenzung setzen den Kontostand. Die Kaufgebühr wird im Anschaffungswert der Aktien geführt. Die Nationalmannschaft hat ein eigenes Konto mit eigenem Buchungsprotokoll. Beim geprüften Vereinsgeld bleibt FIN-01 als Ausnahme.

**Akzeptierte Abweichungen und offene Punkte.** N1 = B gilt für ganze DM, darunter Werbeeinnahmen A040, Versicherungsprämie A122, Gehaltsforderung A124 und Börsengebühr A501. A1037 betrifft die abgeleitete Platzliste. Bei FILE92 lösen sowohl Platz 11 als auch Platz 12 die Setzung aus. Weitere bekannte Finanz-`[APPROX]` gemäß [Stand R28](../analyse/abweichungen-v1-stand-r28.md). Die acht D-Punkte bleiben nach R28-D3 = B „offen nach v1.0“. GitHub führte [#1100](https://github.com/kaaasi/eishockey-manager-redone/issues/1100), [#1120](https://github.com/kaaasi/eishockey-manager-redone/issues/1120) und [#1121](https://github.com/kaaasi/eishockey-manager-redone/issues/1121) bei der Prüfung als offen. Grundlage für die bereits geprüften festen Kriterien ist die [Abschluss-Checkliste](../analyse/abschluss-checkliste.md).

**Reichweite.** Für die vier Saisonwechsel liegt ein Remake-Verlauf mit Originaldaten vor. Ein gleich gesteuerter vierjähriger DOS-Verlauf war kein Bestandteil der Probe.
