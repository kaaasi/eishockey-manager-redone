# Review PR #1514 – Spur `funde-vertrag` (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung) · Base `f46e2ed3f8ae78e7279c4552ddabd32c6bfa4a71` · Head `a436f05e06a36d72a8922250354362e275fd1d8c` · Checkout nachgewiesen (`git rev-parse HEAD`, `git status --porcelain` leer).

## 1. Merge-Empfehlung: **ja**

Alle Gegenbeispiele zu Z-44, Z-45, Z-46, Z-48 und zur Eingabe „0“ verhalten sich am Head wie im Original. Das Verhandlungsfenster stimmt in 4.000 eigenen Zufallsfällen ohne Unterschied mit em.exe überein.
Ich habe weder einen dauerhaft gesperrten Spieler noch Geld aus dem Nichts gefunden. Alle drei Läufe von `tools/pruefen.sh` bestehen, die CI auf dem Head ist grün. Offen sind drei P3.

**Vor dem Merge nötig:** Während des Reviews wurde `funde-spiel` (#1512) gemergt. #1514 hat seitdem einen Konflikt in `tests/EishockeyManager.Core.Tests/GameModeTests.cs` (Abdruck `Mode4Reference`, `git merge-tree`
gegen `018b0da5`). Rebase, Abdrücke auf dem neuen Stand neu bestimmen und mit Originaldaten prüfen. Dieses „ja“ gilt für den genannten Head auf der genannten Base.

### Gegenbeispiele

Wegwerftests am Head; „Original“ nach den Tabellen in `2026-12-28-zweigabdeckung-2.md`.

| Fall | Ergebnis am Head | wie Original |
|---|---|---|
| Z-44: 20 Spieler, Angebot über 2 Jahre | 4 Jahre: 20-mal „nicht verhandlungsbereit“; „Mach' ich!“ ohne Eingabe: 20-mal 2 Jahre, 9.001 Drittel | ja |
| Z-45: Gehalt leer (9.000 und 9.001 Drittel), 3.000 DM getippt (9.000) | je 500 von 500 angenommen, 0 Züge, Vertrag unverändert | ja |
| Z-45: 3.000 DM getippt bei 9.001 Dritteln | 500 von 500 abgelehnt, je ein Zug (Sperre) | ja |
| P3-1: Gehalt „0“ | 0x49A3B entscheidet über das bisherige Gehalt (je 3 Züge); hier 0 von 500 angenommen, Vertrag unverändert | ja |
| P3-1: Laufzeit „0“ | 500 von 500 angenommen, 2 Jahre zur Forderung, 0 Züge | ja |
| P3-1: Laufzeit „0“, dann Gehalt „0“ | 500 von 500 angenommen, unverändert, 0 Züge | ja |
| Z-46: Kauf dreimal, je „Abbruch“ | erst angenommen (`RejectedBy` = 0x81), dann zweimal „bereits abgelehnt“; Konto unverändert | ja |
| Z-48: 29 Mann, Gebot 10 % (Kauf, Leihe) | abgelehnt, ein Zug, Sperre 0x81 | ja |
| Z-48: 29 Mann, gutes Gebot | „Schon 29 Mann“, zwei Annahmewürfe, keine Sperre | ja, siehe unten |
| Z-48: dasselbe ohne Geld (Kauf, Leihe) | „nicht genug Geld“, keine Sperre | ja |
| Z-48: Verkäufer ist ein Manager | erst die Frage, dann „Schon 29 Mann“ (`FullSquad_SellerIsAskedFirst`) | ja |

Die Tabelle des Originals nennt bei gutem Gebot drei Würfe. Mein Gebot lag beim Doppelten des Preises, dort endet die Annahme früher. Die Annahme selbst (`TransferRules.Accepts`) ändert der PR nicht.
Z-47 gehört zu `funde-spiel` und ist hier nicht berührt.

## 2. Befunde

P0, P1, P2: keine.

**P3-1 – Abgebrochener Kauf von einem Manager legt dessen Gebote bis zur nächsten Antwort still (nur mehrere Manager).**
[Transfer.Purchase.cs, Zeile 73](https://github.com/kaaasi/eishockey-manager-redone/blob/a436f05e06a36d72a8922250354362e275fd1d8c/src/EishockeyManager.Core/Transfer/Transfer.Purchase.cs#L73) mit
[Transfer.cs, Zeile 357](https://github.com/kaaasi/eishockey-manager-redone/blob/a436f05e06a36d72a8922250354362e275fd1d8c/src/EishockeyManager.Core/Transfer/Transfer.cs#L357).
Ablauf: Manager A bietet einen Spieler an, ein Computerverein hat darauf geboten (Meldung offen). Manager B einigt sich mit A und bricht die Vertragsverhandlung ab. `CancelPurchase` löscht dann die Meldung, das Gebot
bleibt. Ohne Meldung verfällt es nicht mehr (0x07242), und `HasOpenNotice` verhindert wegen des offenen Gebots jedes neue.

| Probe: 2.000 Läufe `DailyRunMarket` nach dem Abbruch, Saat 3 | altes Gebot | neue Gebote | Meldung |
|---|---|---:|---|
| Head | bleibt stehen | **0** | keine |
| Base (dort ändert der Abbruch nichts) | weg nach Lauf 2 | 344 | ja |

Das Löschen der Meldung ist richtig (0x47A51 → 0x42617). Das Original prüft vor einem neuen Gebot aber nur die Meldung (0x0734E), nicht das Gebotsbit, und überschreibt das alte (0x07355–0x073C2).
Vorschlag: `HasOpenNotice` nur auf die Meldung stützen und ein altes Gebot durch das neue ersetzen; damit entfällt auch das `[APPROX]` dort. P3, weil es nur im Spiel mit mehreren Managern
vorkommt, kein Geld betrifft und A das Gebot weiter anklicken und beantworten kann.

**P3-2 – Acht neue Zeilen ohne Test.** Alle acht zugleich zurückgeschaltet: Core-Tests 4.032 von 4.032 und UI-Tests 1.491 von 1.491 grün (mit Originaldaten). Das Verhalten am Head halte ich nach dem Code für richtig.
- `CancelPurchase`: offene Meldung fällt weg.
- `Move`: offene Meldung fällt weg.
- `AcceptUnsolicitedOffer`: Käufer im Poolsatz (Teil von Z-16).
- `OpenUnsolicitedOffer`: offene Meldung fällt weg.
- `LeaveSquadForPool`: Verletzung wird gelöscht.
- Import: `FromMarket` aus Pool +0x1A.
- Export: Besitzer 4 bei einer Leihe vom Markt.
- Anzeige „0 Jahr“ im Verhandlungsfenster.

**P3-3 – Zählung im PR stimmt nicht mit der Tabelle überein.** „Soll 12 = 11 umgesetzt + 1 bewusst anders“, die Tabelle hat 13 Zeilen: zehn Z-Nummern, Eingabe „0“ und zwei Punkte des Beifangs, also 12 + 1.
Vollständig ist die Liste: Jede Nummer des Plans kommt vor. Nur die Beschreibung berichtigen.

**Erwartet offen, bestätigt:** Z-24 bleibt mit zwei Marken `[ABWEICHUNG]`; die Grenze von 29 hielt in allen Dauerläufen. Z-50 und Z-51 sind nicht angefasst (`funde-anzeige`).
Die Frage der Übergabe zum zweiten Teil von Z-24 (Verfall ohne Meldung, 0x07654) ist berechtigt: R35-E3 nennt nur die Grenze von 29. Sie hält den Merge nicht auf.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe), Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5764 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3520 | 0 | 1046 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3521 | 2243 | 0 |

- **Fenster gegen em.exe:** 4.000 Zufallsfälle (Saat 1514; bis zu drei Eingaben, Level 1, 3, 5, Tage 100, 232, 233, Laufzeit 0–4, Sperre, Angebot, „Abbruch“) mit den Bytes von 0x4A1DB (`vertragsfenster.py`,
  eigene Eingaben) und mit `ContractFields`. Verglichen: Abweisungen, Argumente von 0x49A3B, Meldung, Laufzeit, Gehalt, +0x18, offene Meldung. **0 Unterschiede.**
- **Fundstellen selbst gelesen:** 0x4A395–0x4A3D3, 0x4AB66–0x4ADA5, 0x474E2–0x47B19, 0x42F90–0x42FC4, 0x27443–0x27674, 0x07227–0x073C6. Zusätzlich geprüft: Nach einem gescheiterten Kauf stellt das
  Original den alten Verein im Poolsatz wieder her (0x47A6C); im Remake wird er bis zum Abschluss nicht geändert, das Ergebnis ist gleich. Die „Leihe eigener Verein“ ist belegt: 0x4710E–0x47B19 liest +0x1D nur zum Merken.
- **Dauerlauf:** drei Saaten, je vier Manager und fünf Saisons, zufällige Käufe, Leihen, Verkäufe, Abbrüche, Verhandlungen und Versicherungen. Alle 15 Schritte und an jedem Saisonwechsel gesichert und geladen
  (erneut gesichert bytegleich). Identitätsprüfung ohne Befund, keine Leihe über das Saisonende hinaus.
  - *Sperren:* Nach „Abbruch“ eines Angebots war jeder Spieler sofort frei verhandelbar. Verhandlungssperren liefen aus, auch über den Saisonwechsel.
  - *Geld:* Abbruch und gescheiterte Verhandlung ließen alle Konten unverändert, Geschäfte zwischen Managern die Summe, ein Kauf kostete genau das Gebot.
  - *Leihe vom Markt:* endet frei im Pool, Alter + 1. Wenige Poolplätze trugen danach schon einen Neuzugang der Jugend oder ein Laufbahnende.
- **Versicherung:** Die Sperre fällt mit dem Tagesabschluss des Monatsletzten, dort wird auch die Prämie gebucht. Abschluss und Kündigung ohne eine Prämie sind nicht möglich. Ein Abschluss im Menü des Monatsletzten
  bleibt bis zum nächsten Monatsende gesperrt, weil der Tagesabschluss vor dem Menü läuft.
- **Rückschaltproben:** 29 Regeln, 21 rot, 8 grün (P3-2). Rot sind Z-06, Z-07 (Angebot, Meldung), Z-08, Z-16 (Kauf, Rückkehr), Z-44, Z-45, Z-46 (Computermarkt, Manager), Z-48, Z-49, Eingabe „0“, Besitzer und Alter
  bei Leihe vom Markt, Meldung am Saisonende, die drei Regeln zur offenen Meldung und beide „Abbruch“-Wege der Oberfläche.
- **Abdrücke:** Im Diff geändert sind nur Fälle mit aktivem Manager (`RngTwinProbeTests` 3, `SpielberechnungAnschlussTests` 1, `GameModeTests` 1) sowie Schemanummer und Schemaabdruck; alle passiven Werte sind gleich.
  Die Begründung je Datei steht im PR und passt: Der aktive Testmanager verlängert jetzt zum bisherigen Gehalt. Die Aussage zu `LiveSessionUmbauTests` (alter Wert mit Schema 78) habe ich nicht nachgestellt.
- **Fremde Tests:** Jede Anpassung ist im PR begründet und folgt aus der jeweiligen Regel; keine Prüfung ist ersatzlos entfallen.
- **Importierte Stände:** VALLIERE (FILE41 bis FILE44, FILE84) wird als Leihe vom Markt erkannt, LOTH (FILE76, FILE77) als Leihe zwischen Managern; nach Export und erneutem Import unverändert (FILE44, FILE77).

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Im Fenstervergleich sind Spielerwert, Zugfaktor und Saisonrest fest vorgegeben; 0x49A3B antwortet dort nach Vorgabe. Kein Bildvergleich für „0 Jahr“ (kein Original-Bild).

Wegwerftests und Skripte lagen in eigenen Arbeitsbäumen und sind nicht eingecheckt.
