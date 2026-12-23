# Nachprüfung PR #1406 – `saisonschleife` nach Rebase auf #1404 (mit Fixlauf zu SSL-01 und SSL-02)

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 23.12.2026. Nachprüfung von
[`2026-12-23-saisonschleife.md`](2026-12-23-saisonschleife.md), nur das Delta.

- Base `a05df2bdb75258e24e3ac3af469204a0a77af406`, Head `84cbec539d8a0d84564289ca64f170ecbc9b00c2` (= Head des PR und der Übergabe von
  05:17 UTC; Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Vorheriger geprüfter Head `896bfcf0bef752a135c4208708620dd41a28e83e`, dessen Base `2d0183a31c78a9ba600869d3752823e0418b009a`.
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `9e2df6d`). Mutationen und Proben nur in getrennten Arbeitskopien.
- Der Fixlauf enthält den Rebase schon. Deshalb sind außer dem Rebase auch SSL-01 und SSL-02 geprüft.

## 1. Merge-Empfehlung

**Ja** für Head `84cbec5`. SSL-01 (P1) ist behoben: Eine eigene Nachbildung von 0x5ACA0 über die Bytes von em.exe stimmt bei zehn Saisonwechseln
mit einem, drei und vier Managern in Zugfolge und allen 199 Plätzen überein. SSL-02 ist durch einen Test gesichert. Die Konfliktauflösung
erhält das Verhalten beider Spuren. Kein Befund gegen das Delta; ein vorbestehender Fehler im Modus „nur Weltkugel“ steht in Teil 2.

## 2. Befunde

**Gegen das Delta: keine.**

### Vorbestehend, nicht durch diesen PR (eigenes Issue, Vorschlag P2): Saisonwechsel im Modus „nur Weltkugel“

`main` hat beide Abweichungen ebenso. Der PR verbessert den Schritt TAG06 → TAG07 von 878 auf 773 Felder.

1. **Die Umverteilung 0x07C7E läuft im Original auch in diesem Modus.**
   [`GameState.Integration.cs:179–182`](https://github.com/kaaasi/eishockey-manager-redone/blob/84cbec539d8a0d84564289ca64f170ecbc9b00c2/src/EishockeyManager.Core/GameState.Integration.cs#L179-L182)
   sperrt sie mit `if (!WorldOnly)` und nennt das `[ORIGINAL]` (auf `main` in `Transfer.cs`). Der Mitschnitt
   `file80-weltkugel/mitschnitt/tag07` widerspricht: Nach der DEB-Pokal-Auslosung folgen 398 Züge an 0x054F2 (Wanderung der Poolwerte) und 78 an
   0x07DFE (innerhalb von 0x07C7E). Folge im Remake: Die Grundwerte der Poolspieler wandern in diesem Modus am Saisonwechsel nicht.
2. **Neue Namen vom Vereinssatz des Managers.** In TAG07 heißt Satz 11 (Managerverein) „DEUTSCHLAND“ (Datei 0x1B40). 0x5AA34 sucht den Kader
   über den Namen des Satzes, das Original zieht dort also Namen aus dem Kader Deutschlands (Zug Nr 11762: Satz 11, Platz 0 → „H. DE RAAF“ an
   Pool 5). Das Remake nimmt den Kader des Vereins (EV LANDSHUT) und verwirft den Namen.

Beleg: `verlauf-tag` ab TAG06, rand-Züge ohne den eigenen Strom „Computerkader“ gegen `zuege-original.tsv.gz` (8.284 Züge):

| Stand | gleich bis Zug | Felder gegen TAG07 |
|---|---:|---:|
| `main` `a05df2b` | 1.357 | 878 |
| Head | 1.492 | 773 |
| Head, Probe mit Kader Deutschlands (Punkt 2) | 7.593, alle 727 Züge von 0x5ACA0 gleich, Poolnamen gleich | 378 |
| Head, Probe mit Punkt 1 und 2 | 8.122 | 186 |

### Befunde des Erstreviews, erneut ausgeführt

- **SSL-01 behoben.** Nachbildung: Zustand unmittelbar vor `RenameFreeSlots` aus dem Head, dann 0x5ACA0 mit Art 0 und Art 1 über `emu16.py` mit
  echtem Generator (0x0C037, 0x024DF). Nur Laden der Datenbank (0x5AC03) und Zeiger auf den Datenbankspieler (0x5AA34) sind Attrappen.
  Verglichen sind rand danach sowie Name, Besitzer, Vereinssatz, +0x13 und +0x19 aller Plätze:

  | Manager / Saat | Züge Art 0 + Art 1 (Wechsel 1; 2) | rand danach, Original = Head | abweichende Plätze |
  |---|---|---|---:|
  | 1 / 1 | 64 + 689; 71 + 576 | `0x1EE7382C`; `0x6DB6FDBF` | 0; 0 |
  | 3 / 1 | 60 + 412; 73 + 481 | `0x0BC1472C`; `0x5B2BB36A` | 0; 0 |
  | 3 / 2 | 64 + 420; 66 + 477 | `0xCD1A2C85`; `0x3274F396` | 0; 0 |
  | 4 / 1 | 65 + 337; 66 + 337 | `0xDBED357B`; `0x4AF89FFC` | 0; 0 |
  | 4 / 2 | 80 + 336; 60 + 422 | `0x0DC55CFB`; `0xFC6DE350` | 0; 0 |

  Platz 179 war in allen zehn Fällen frei und trägt danach einen Satz der Bundesliga oder 2. Liga.
- **SSL-02 behoben.** Ohne die Sortierung nach `PoolIndexOf` ist genau `ReturnFromLoanAndMarket_SameRole_InPoolOrder` rot.
- **#1379:** siehe Tabelle „Verlauf“ in Teil 3.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh --schnell`** (Head `84cbec5`, SDK 10.0.402, Ergebnis: bestanden); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5177 | 0 | 0 |

**1. Konfliktauflösung.** `git range-diff 2d0183a..896bfcf a05df2b..84cbec5`: In `src/` weichen nur `Transfer.Pool.cs` (Regeln aus #1404 lagen in dem
Code, den die Spur nach `Transfer.PoolNames.cs` verschiebt) und `SaveGame.cs` ab. Die Regeln aus #1404 stehen am neuen Ort. `GameState.Integration.cs`
hatte keinen Konflikt; #1404 ändert die Datei nicht. Rückmutationen, je zwölf Testklassen des Core-Projekts (154 Tests, ohne Mutation grün):

| Mutation | rot |
|---|---|
| Art 1 wieder bis `LeagueLast` (SSL-01) | 11: neuer Test 6 von 6, dazu die drei Klassen aus Punkt 3 |
| #1404: ohne `RenewForeigners` / nur für Plätze ab 179 | 5 / 5, u. a. `WmPoolfelderTests` |
| #1404: `Caps` in `WithName` / in `Exchange` | je 1: `WmPoolfelderTests.Saisonwechsel_LaenderspieleBleibenAmPlatz_WieTag07` |
| `Transfer.Pool.cs`: zweite Poolschleife nur für Manager 0 | 1: `VerlaufFile84ZuegeTests` |
| `Transfer.Pool.cs`: Listenwechsel immer wie im Original | 5, u. a. `MarketPoolTests.ChangeList_ManagedPoolClub…` |
| `Integration.cs`: neue Namen erst nach der Sommerpause | 5, u. a. `VerlaufFile84ZuegeTests` |
| `Integration.cs`: Umverteilung entfällt / vor den Wettbewerben | 11 / 10 |
| `SaveGame.cs`: Schema 75 | 1: `SchemaFingerprint_MatchesSchemaVersion` |

Damit ist auch die Lücke aus der Nachprüfung #1404 (P3-2, `Caps` in `Rename`) durch einen Test gedeckt.

**2. Schema und Rundreise.** Schema 76, Fingerabdruck angepasst. Eigene Probe mit Originaldatenbank, zwei und vier Manager, vier Wechsel: am
Saisonende und nach dem Wechsel gespeichert und geladen. Der Stand ist jedes Mal bytegleich mit sich und mit dem Lauf ohne Laden.

**3. Abdrücke und Saaten (PR-Gruppe E), Stichprobe.** Die Angaben des PR treffen zu:

| Probe | Ergebnis |
|---|---|
| neue Testdateien gegen `main` | rot: `RngTwinProbeTests`, `GameModeTests`, `JugendTeamsTests`, `SlotPoolValues…` (passiv); grün: `BoerseStartTests`, `TagesabschlussStadionTests` |
| Head ohne Platz 179 | rot: `RngTwinProbeTests`, `SpielberechnungAnschlussTests` (je 2, Originaldatenbank), `SlotPoolValues…` (1); grün: `GameModeTests`, `JugendTeamsTests`, `BoerseStartTests`, `TagesabschlussStadionTests` |
| alte Saaten am Head | rot aus dem genannten Grund: Stadion „nur 3 Schäden“, Börse „nur 17 von 48“, `SlotPoolValues…` Vorbedingung; auch `WorldCupLoop_StepC…` rot (Ursache nicht einzeln geprüft) |
| Börse, Saaten 1–84 | 201 von 336 gewachsen, je Zwölfergruppe 36, 35, 28, 17, 29, 31, 25: Streuung, kein Fehler verdeckt |
| `WorldCupLoop_StepC…`, Mutation „Verträge aller Manager in (c)“ | rot (Sperre 48 statt 50): Der Vergleich vor der ersten Poolschleife prüft die Regel noch. 0x274EB löscht die Bits (`and [+9], 0x3F`) |

**4. Verlauf** (`verlauf-tag`, `hok export`, `hok diff`; Uhr 08:00:10, srand + 2 s, jeder Tag einzeln), abweichende Felder am Head:

| Schritte | Felder |
|---|---|
| FILE52 Tag 1–8 | je 0 |
| FILE84 Tag 1–6 | 212, 30, 23, 1, 1, 1 (`main`: Tag 1 961); rand nach Tag 1 `0x239DD0BD` |
| FILE84 Tag 1–6, `EM_VERLAUF_MEISTERREST=1` | 62, 29, 0, 0, 0, 0; rand nach Tag 1 `0x0311BF45`, alle 15.838 rand-Züge gleich |
| TAG00 → 01 → 02 → 03 → 04 (dazu → 05 → 06) | je 1 |
| TAG07 → „auto“ → AUTO08 | 1 |
| TAG07 → 08 → 09 → 10 (`EM_VERLAUF_OHNE_AUTO=1`) | je 1 |

Das eine Feld im Modus „nur Weltkugel“ ist immer das Konto von Satz 5 (1.500.000 Drittel-DM, kein Etat beim Laden, Nutzer 22.12.2026).

**Erwartet offen, bestätigt** (62 Felder an FILE84 Tag 1): #1407 nur noch Satz 58, Teamwerte `5C 5A 58 56` → `54 5D 5B 5B`; #1408–#1411.

**Akzeptierte `[APPROX]`:** im Delta keine neuen. **Annahmen:** Die Nachbildung bekommt Namen und Ausländer-Byte aus dem Datenbankleser des Remakes.
**Nicht geprüft** (außerhalb des Deltas): Bilder, Läufe ohne Originaldaten (CI), die UI-Tests der Gruppe E einzeln gegen `main`.
