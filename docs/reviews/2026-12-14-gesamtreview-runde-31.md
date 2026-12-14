# Gesamtreview Runde 31 · 14.12.2026

Unabhängiges Review von ChatGPT. Base `1bf7987268752abe962430e81b80490094cf0be4` · Head `305ee1d18528315789424a686f5e7551dc1e67e5` (`main`, vor dem Prüflauf sauber).
Umfang nach R31-D5 = B: Original-Zufall, HOK-Import/Export, Drittel-DM. Referenzdaten aus `e80181dfc57cdcdf745bc091e764a99845fc0319`.

## 1. Merge-Empfehlung

**Nein für diesen Head.** Der übliche HOK-Ladedialog verfehlt die beschlossene Startuhr und initialisiert damit beide Originalströme anders. Beim Saisonwechsel werden zudem die Pokalpaarungen vor der Sommerpause aus dem gemeinsamen Strom gezogen. Beides verändert den weiteren Verlauf. Die gezielten HOK-Feld- und Finanzproben ergaben keinen zusätzlichen Freigabeblocker.

## 2. Befunde

- **P2-1 · HOK-Ladedialog verwendet die Systemlaufzeit (R31-D2 = A).** `ScreenHost.Seed` ist im Desktop-Standardfall leer. Der Dialog übergibt dann `Environment.TickCount` an `OriginalImport.TryImport`. Der Kern interpretiert diese Zahl seit #1266 als Borland-`time(0)`. Schon vor den in #1290 offenen Menü-Zügen starten also beide Ströme aus anderen Zuständen. [SaveLoadScreen.cs:472](https://github.com/kaaasi/eishockey-manager-redone/blob/305ee1d18528315789424a686f5e7551dc1e67e5/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L472)
  **Beleg:** `FILE05.HOK` im normalen Laden-Dialog mit `Host.Seed = null` laden. `Environment.TickCount` und `OriginalClock.Now()` unmittelbar vor und nach Enter abfragen. Für jede Saat in beiden Intervallen einen neuen `OriginalRandom` erzeugen, dann `StartProgram(saat)` und `Capture()` mit `Host.Game.OriginalRandom.Capture()` vergleichen. Probe über `ScreenDriver.Type("FILE05")` und `Press(Key.Enter)`: ein Treffer für TickCount, null für die DOS-Uhr.
- **P2-2 · Gemeinsamer rand-Strom lost Pokalpaarungen zu früh aus.** Der Kern nimmt beim Saisonwechsel `StartCompetitionSeasons` vor `RunSummerBreak`. Das Original beendet die Sommerpause, dann folgen die Paarungen und anschließend die Bestenliste mit Werbung. Die Sommerpause verbraucht selbst rand-Züge. Die Abweichung betrifft damit auch die bereits feststehenden Paarungen bei „Kein Gedanke“ und ist unabhängig vom bekannten Zeitpunkt des Live-Aufdeckens. [SeasonFlow.cs:587](https://github.com/kaaasi/eishockey-manager-redone/blob/305ee1d18528315789424a686f5e7551dc1e67e5/src/EishockeyManager.Core/SeasonFlow.cs#L587) · [GameState.Integration.cs:168](https://github.com/kaaasi/eishockey-manager-redone/blob/305ee1d18528315789424a686f5e7551dc1e67e5/src/EishockeyManager.Core/GameState.Integration.cs#L168)
  **Beleg Original:** In einer Kopie von `tools/reverse-engineering/abweichungen/f08_sommerpause.py` `stop_at` auf `{0x56669}` setzen, `c.trace_calls = True` ergänzen und mit `PYTHONPATH=tools/reverse-engineering/abweichungen python3 <kopie> gamedata/em.exe` ausführen. Die protokollierte em.exe-Ausführung ergibt diese Reihenfolge. Tagesabschluss der Sommerpause (0x56512), Europapokal (0x565FF), DEB-Pokal (0x56609), Bestenliste (0x56647).
  **Beleg Remake:** `ScreenDriver.Create(daten, seed: 1993)`, `StartNewGame(clubIndex: 4)`, bis `SeasonOver` vorrücken. Mit `Draws.Record()` bis zur Frage der ersten DEB-Pokal-Runde der neuen Saison weitergehen. Im Protokoll steht der erste DEB-Platzwurf `rand(0,31)` an Index 49. Die erste Serie von elf Baufirmen-Würfen `rand(0,10)` folgt erst an Index 309615 (jeweils ab null). Die Bestenliste enthält beim Erreichen der Frage bereits einen Eintrag.
- **Testlücke (P3) · Prüfung der Startuhr am UI-Einstieg.** Der HOK-Zugriffstest erzeugt den Sollzustand mit `d.Host.Seed!.Value`. `OriginalStartpfadTests` prüfen die Umrechnung im Kern. Beide liefen grün. Die Probe im ersten Befund zeigt die bestehende Lücke beim ungesetzten Seed. [HokImportAccessTests.cs:85](https://github.com/kaaasi/eishockey-manager-redone/blob/305ee1d18528315789424a686f5e7551dc1e67e5/tests/EishockeyManager.UI.Tests/HokImportAccessTests.cs#L85)

## 3. Ausgeführte Prüfungen

**Prüflauf auf `305ee1d1`, SDK 10.0.402.** Der erste Aufruf `tools/pruefen.sh --schnell` blockierte im Restore mit NU1900 (NuGet-Auditdienst unerreichbar). Wiederholung mit vorhandenem Paketcache per `NuGetAudit=false tools/pruefen.sh --schnell`. Build mit Warnungen als Fehler und Kommentarprüfung erfolgreich.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4535 | 0 | 0 |

**Gegenbeispiele.** `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build --filter 'FullyQualifiedName~A706_SeasonEnd|FullyQualifiedName~GruppenToreMarkeTests|FullyQualifiedName~MarktGebotMeldungTests|FullyQualifiedName~OriginalExportRoundTripTests|FullyQualifiedName~OriginalZufallTests|FullyQualifiedName~OriginalStartpfadTests|FullyQualifiedName~BestenlisteSaisonwechselTests|FullyQualifiedName~HokDiffTests'` → 136/136.

- **#1240:** `A706_SeasonEnd_MoneyMatchesOriginal` und Zinsprobe grün. Spielstand A706 ergibt 2.236.439 Drittel = 745.479 DM. Das Originalbild `pixel_saisonende_ereignisse_spieler1.png` zeigt 745.479 DM, 30. April 1994, EV Landshut.
- **#1268:** Torgrenzen 29/30/31/59/61 und 31:0 in der Gruppentabelle grün. em.exe-Fragment 0x30906–0x3091B mit vorbereiteten Torbytes ausgeführt → 29:30 wird 29:0, 31:61 wird 1:1, 255:0 wird 15:0. Aufrufer für Begegnungen, Tagesform und Aufstiegsrunde geprüft.
- **#1261:** `MarktGebotMeldungTests` 7/7. Gebot legt die Meldung beim Verkäufer an, Annahme, Ablehnung und Verfall entfernen sie. em.exe-Fragment 0x073AB–0x073C5 ausgeführt. Die vom Meldungsaufruf zurückgegebene Nummer 0x37 landet in Pool +0x1E.
- **#1279:** `OriginalExportRoundTripTests` 65/65 einschließlich `AllowedRules_EachCoversADifference` (37 Regeln), Teil-DM bei Gehalt/Prämie und beider Mehrsaison-Fälle. Teil 3 bleibt erwartungsgemäß offen. Der Original-Feldvergleich nimmt FILE22/FILE44/FILE84A aus.

**Original-Zufall und Oberfläche**

- `python3 tools/reverse-engineering/zufall/zufall.py gamedata/em.exe pruefen --anzahl 5` → 701 Vergleiche, 0 Abweichungen. Der Lauf mit Standardumfang (`pruefen`) ergab 23.974 Vergleiche und 0 Abweichungen.
- Direkter C#-Vergleich mit em.exe im selben Interpreter: `time(0)`, Aufwärmen, Mischung und Sitzungskennung an drei Uhrzeiten (13.10.1993 08:00:10, 03.04.1994 02:30:15 und 14.12.2026 11:00:00). Die Handbuchfrage liegt vor dem zweiten `srand`. Der zweite Saatvorgang überschreibt den ersten rand-Zustand, lrandom ist bis dahin unverändert. Danach pro Uhrzeit je 1.000 wechselnd begrenzte `random`- und `lrandom`-Züge, je 1.000 Werte gleich. Feste Saat im HOK-Kernimport mit und ohne Ladeeigenheit durch `OriginalStartpfadTests` erneut geprüft.
- Schema 70 in Writer/Reader verifiziert. Über vier Saisonwechsel EMS vor/nach Laden bytegleich, `CaptureRng()` für beide Originalströme und Computerkader gleich. Je Kontrollpunkt zusätzlich 20 Folgezüge je Originalstrom aus beiden Abbildern verglichen.
- AGENTS.md §4 / R31-E1 = D: Bei der Frage zur Live-Auslosung zieht „Aber klar“ per Kernereignis. Bloßes Öffnen und „Kein Gedanke“ bleiben ohne Ziehung. `LiveClock.ForGame` verwendet lrandom für Zwinkern in einer live angezeigten Minute. Bestehende UI-Proben zu Frage, Bestenliste und HOK-Zugang 13/13 grün. `BestenlisteSaisonwechselTests` 3/3, je Manager am Zug Einträge für alle Manager. Originalschleife 0x56647 vor 0x56650 im Interpreter bestätigt.

**HOK (#1255/#1275) und Drittel-DM (#1267)**

- `emtool hok import --seed 27724` → `hok export` → `hok diff <original> <export>` an FILE05, FILE41, FILE43A. Rohdiff mit erwarteten Restfeldern: 138/201/198 Felder (182/369/366 Bytes), Exit 1. Zweite Rundreise des FILE41-Exports ohne Feldabweichung (Exit 0). Gedeutete Felder A88D, A8A0, CAE3, 038B, 022C und 965B+0xF0 bei allen drei Ständen bytegleich. Dazu 4/1/3 leere Markt-Plätze jeweils über die ganzen 0x34 Bytes bytegleich.
- Fundstellen stichprobenhaft gegen em.exe abgeglichen: 0x54FBF (Managerwert), 0x348E2 (Pokalrunde) und 0x30EC8 (WM-Feld). em.exe 0x4263C–0x426B6 mit synthetischem Markt-Satz ausgeführt: Freigabe auf Platz 8 bzw. 10 verschiebt die Kopien und setzt am letzten Platz nur +0x0F auf null. Im Remake liegen diese Bytes getrennt in `_marketResidue`. Die normale Marktlogik verwendet weiter Spieler und Angebote.
- Geldpfade: `Book(amount)` skaliert auf Drittel, `BookThirds` addiert denselben Rohbetrag zum Konto und Finanzbuch. Buchungsprobe mit +1 Drittel, +4 DM und −2 Dritteln ergibt nach EMS-Laden jeweils +11 Drittel auf Konto und im Finanzbuch. Monatsabschluss, Tageszins, Lohn und Werbung in Dritteln geprüft. Restliche direkte Kontobewegungen sind insbesondere Bank-/Aktien-Umbuchung, Kontogrenze und Oberliga-Reset. em.exe 0x3EE52 teilt die Summe einmal (Interpreterprobe ±9.310 / 31 → ±300), Eintrittsfragment 0x3F7DE–0x3F827 bucht 17 × 13 DM auf 4 Drittel und ergibt 667 Drittel. 0xBAC8 formatiert den DM-Wert.
- Vier Saisonwechsel, Verein 4, Saat 7, je eine passive und eine aktive Probe mit Bankeinlage und Aktienkauf/-verkauf. Konten am Ende der Spielzeit in Dritteln passiv −2.132.950 / −18.071.908 / 1.200.000 / 1.200.000, aktiv −2.210.902 / −18.290.841 / 1.200.000 / 1.200.000 (jeweils mit Oberliga-Reset). 137 bzw. 113 Schritte mit Drittel-Rest. An jedem 37. Schritt und an den Saisonübergängen EMS-Rundreise auf Bytegleichheit geprüft.

**Erwartet offen, bestätigt:** #1290–#1294 (Verlaufsvergleich, Runde 32 mit P2 nach R31-E3 = B), #1279 (37 Regeln und Teil 3), #1296, #1187, #1221, #1272 P3-3 (Strafminuten-Spanne) und #1288 offen.
**Bekannte `[APPROX]`, bestätigt:** t₃ = t₂, Bestenliste beim Öffnen mit eigener Quelle (A061, R31-E1 = D), eigene Computerkader-Ströme und Zeitpunkt des Live-Aufdeckens bei bejahter Frage. Die Trennung des Manager-Zinsanteils betrifft die Anzeige im Finanzbuch.
**Prüfgrenzen:** DOSBox-Verlaufsvergleich über mehrere Originaltage, vollständige Fundstellen-/Pixelinventur und Windows-Dialogprobe blieben außerhalb dieser Stichprobe.
