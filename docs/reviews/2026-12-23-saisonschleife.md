# Review PR #1406 – `saisonschleife` (Saisonende je Manager wie 0x26F20, #1379)

Erstreview, Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 23.12.2026.
Base `2d0183a31c78a9ba600869d3752823e0418b009a`, Head `896bfcf0bef752a135c4208708620dd41a28e83e` (Checkout: `git rev-parse HEAD` = Head,
`git status --porcelain` leer; Referenz-Repo erreichbar).

## 1. Merge-Empfehlung

**Nein** für Head `896bfcf`. Die Managerschleife 0x26F20 ist richtig: Eine eigene Nachbildung über die Bytes stimmt auch mit drei und vier
Managern Zug für Zug. Bei den neuen Namen (0x5ACA0) fällt aber Poolplatz 179 aus der zweiten Runde heraus. `main` rechnet ihn richtig, das
Original auch. Dadurch verschiebt sich die gemeinsame Zugfolge ab dem Ende des Umbenennens bei jedem Saisonwechsel, an dem Platz 179 frei ist (Regelfall). FILE84 Tag 1
zeigt das nicht, weil Platz 179 dort einem Managerverein gehört. Der Fix ist eine Zahl; einige Abdrücke müssen danach neu bestimmt werden.

## 2. Befunde

### SSL-01 (P1) – Neue Namen: Platz 179 fehlt in Art 1, Rückschritt gegenüber `main`

[`Transfer.PoolNames.cs:41`](https://github.com/kaaasi/eishockey-manager-redone/blob/896bfcf0bef752a135c4208708620dd41a28e83e/src/EishockeyManager.Core/Transfer.PoolNames.cs#L41)
ruft `DrawNames(1, layout.LeagueLast, …)` mit ausschließendem Ende, also Plätze 1–178. Der Kopfkommentar (Zeile 6) nennt „1 … 178“ als
`[ORIGINAL]`. `main` hatte `layout.LeagueLast + 1` (Plätze 1–179), `docs/transfer.md:198` sagt weiter „1–179“.

- **Bytes:** Tabelle DGROUP 0x55F4 (Datei 0x1C3C4) = `179, 200, 184, 191, –, –, 1, 180, 21, 97, 0, 23`. Das Ende von Art 1 ist 180, die Schleife läuft
  mit `cmp al,[bp-1]` / `jna` (Datei 0x5AF25–0x5AF2C) bis 179. Dieselbe Grenze gilt für den Namensvergleich (0x5AEC2–0x5AEC9). Kein anderer Schreiber von
  0x55F5 (`disasm.py --xref 0x55F4 0x55FF`).
- **Nachbildung** (0x5ACA0 über `emu16.py`, echte Poolsätze, Vereinssätze und Datenbank aus `OriginalExport`, echter Generator, Art 0 dann Art 1):

  | Probe | Züge Original | rand Original | rand Head | rand Head mit `LeagueLast + 1` |
  |---|---:|---|---|---|
  | 3 Manager, Saat 1 | 550 | 713309832 | 1920527238 | 713309832 |
  | 4 Manager, Saat 1 | 494 | 1710068526 | 2110761659 | 1710068526 |
  | 4 Manager, Saat 2 | 471 | 3322741603 | 170597437 | 3322741603 |

  Mit der Korrektur sind alle Züge, Namen und Vereine der 199 Plätze gleich (übrig nur Pool +0x13, #1390). Ohne sie weicht bei Saat 1 genau Platz 179 ab.
- **Roter Test** (Originaldatenbank, ein Manager Verein 5, Saaten 1–6, `StartNextSeason`): Der freie Platz 179 darf danach nicht auf
  einem Länderverein 52–63 stehen. `main`: grün (6 von 6 mit Ligaverein). Head: rot (6 von 6 mit Länderverein, z. B. Saat 1 STANKIEWICZ,
  Verein 59). Head mit `LeagueLast + 1`: grün.
- **Warum unbemerkt:** In FILE84 gehört Platz 179 (VALLIERE) zum Managerverein 3 und wird übersprungen; er heißt in TAG01 noch so. Der Mitschnitt
  belegt das Ende 178 also nicht. Die Spielstände FILE16A → FILE17 zeigen den Platz mit Liganamen: DALPIAZ (Verein 52) → STORZ (Verein 2).
- **Fix:** `layout.LeagueLast + 1`, Kommentar „1 … 179“, Regressionstest für Platz 179, danach Abdrücke neu. Im Core-Projekt werden
  mit der Korrektur 5 von 3.707 Tests rot: `RngTwinProbeTests` und `SpielberechnungAnschlussTests` mit Originaldatenbank (je 2) und
  `SlotPoolValuesMultiSeasonTests` (Saat). `VerlaufFile84ZuegeTests` bleibt grün. UI-Projekt damit nicht gelaufen.

### SSL-02 (P3) – Rückkehr „in Poolfolge“ ohne Test

[`Player.Contract.cs:272`](https://github.com/kaaasi/eishockey-manager-redone/blob/896bfcf0bef752a135c4208708620dd41a28e83e/src/EishockeyManager.Core/Player.Contract.cs#L272):
Die Sortierung nach `PoolIndexOf` stimmt mit em.exe überein (Teil 3). Ohne sie bleiben aber alle 3.707 Tests des Core-Projekts grün
(`EM_REQUIRE_GAMEDATA=1`). In der Nachbildung ändert die Mutation den Kader von Manager 0: Platz 9–11 statt Pool 22, 23, 24 dann 24, 22, 23. Vorschlag: ein Test
mit einer Leihe und zwei Spielern vom Markt gleicher Art, die zum selben Manager zurückkehren.

### Hinweis zu #1390 (kein Befund)

0x5ACA0 kopiert 0x14 Byte des Datenbanksatzes (Datei 0x5AED6–0x5AEFC). Nach der Nachbildung kommt Pool +0x13 = 1 aus Byte 19 dieses Satzes.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`** (alle drei Läufe, SDK 10.0.402, Commit `896bfcf`, Ergebnis: bestanden), CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5137 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3192 | 0 | 906 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3193 | 1944 | 0 |

**Gegenbeispiele** (Szenario `verlauf-tag`, `hok export`, `hok diff`, Uhr 1993-09-10T08:00:10, srand + 2 s; Felder je Tag):

| Lauf | FILE84 Tag 1 (rand danach) | Tag 2–6 | FILE52 Tag 1–8 |
|---|---|---|---|
| `main` `2d0183a` | 1015 (`0xC3C97C56`) | 30, 23, 1, 1, 1 | je 0 |
| Head | 286 (`0x239DD0BD`) | 30, 23, 1, 1, 1 | je 0 |
| Head, `EM_VERLAUF_MEISTERREST=1` | 136 (`0x0311BF45`) | 29, 0, 0, 0, 0 | – |
| Head, `EM_VERLAUF_LISTENWECHSEL_SPIEL=1` | 286 (`0x239DD0BD`) | 30, 23, 1, 1, 1 | – |

`r34_saisonschleife.py`: 346 Züge, 0 verschieden. `VerlaufFile84ZuegeTests` (alle Züge Tag 1) und `ChangeList_WieEmExe` mit Schalter: grün.

**Besonders prüfen:**
1. **Reihenfolge 0x26F20:** eigene Nachbildung der Bytes 0x2742E–0x279FA mit echtem Generator statt Mitschnitt. Ausgang ist der Export unmittelbar vor
   der ersten Poolschleife: drei und vier Manager, je Leihen zwischen Managern, eigene Spieler auf dem Markt, Sportinvalide, Ruhestand, alte Poolspieler. Mit O1
   im Emulator korrigiert sind 598, 644 und 674 Züge gleich, dazu Besitzer, Alter, Grundwerte und Kaderfolge. Ohne die Korrektur weicht der Lauf
   mit vier Managern ab, wie nach O1 = A erwartet. Entlassung hat kein Gegenstück im Original: Der Kader geht wie auf `main` an die Computervereine
   (`AgePool`, unverändert), kein Absturz, Zug beim nächsten aktiven Manager. Diese Fälle sind nur im Remake geprüft (Punkt 2).
2. **Alterung, Laufzeit, Rückkehr, Geld:** eigene Probe über fünf Wechsel mit Originaldatenbank (3 und 4 Manager, aktiv und passiv, zwei Läufe mit Entlassung).
   Je Wechsel 174–199 Spieler: Alter genau + 1, Laufzeit genau − 1, ausgenommen die Jugend späterer Manager (0x2728C nach der Schleife von Manager 0). Keine Leihe zwischen
   Managern offen, kein Spieler doppelt, `ValidatePlayerIdentity` leer. Buchungen: vorhandene Mehrsaisontests grün; Konten der Probe ohne Sprünge, nicht einzeln nachgerechnet.
3. **`SeasonPhase.Renewals`:** Speichern und Laden am Bildschirm „Saisonende“, zu Beginn und mitten in den Verhandlungen, je fünf Wechsel: Der
   weitergespielte Stand ist bytegleich mit dem Lauf ohne Laden. `ReturnToFirstActiveManager` zweimal ändert nichts; `Continue` direkt aus der Phase
   ergibt denselben Stand. Schema 75, Fingerabdruck angepasst; Kollision mit #1404 bekannt.
4. **O2:** Im Spiel bleibt der Zähler erhalten (10 Durchgänge). Beide Schalter sind `AsyncLocal`, kein Feld im Spielstand und keine Einstellung;
   Aufrufer in `src/` nur `Verlauf.cs`.
5. **Tests der Gruppen C und D, verengte Prüfungen:** Aufbau vor statt nach der Poolschleife, Regeln unverändert. Mutationen (rot = Test greift):

   | Mutation | Ergebnis |
   |---|---|
   | erste Poolschleife erst im letzten Managerzug | rot: `SeasonEndManagerLoopTests`, `VerlaufFile84ZuegeTests`, `A1050KaderlaufTests` |
   | keine Züge für den Rückkehrplatz (Markt / Leihe) | rot: 3 Tests / nur `AbgleichDosbox22cTests.N1_…` |
   | Vermerk am Marktrückkehrer bleibt (O1) | rot: `ReturnToSecondManager…(loan: False)` |
   | Rückkehr nicht in Poolfolge | **grün** (SSL-02) |
   | Zähler des Listenwechsels immer wie im Original (O2) | rot: `ChangeList_ManagedPoolClub…` (Runden 5, 9) |
   | Namen freier späterer Plätze sperren | rot: `VerlaufFile84ZuegeTests` |
   | Namensträger im Kader nicht umbenennen | rot: `MarketPoolTests.OriginalDatabase…` |
   | Werbebewertung für den Manager am Zug | rot: `VerlaufFile84ZuegeTests` |
   | Verhandlungen erst nach Namen und Sommerpause | rot: 13 Tests, u. a. `RngTwinProbeTests` |
   | WM-Belastung am Spielende nicht begrenzen | rot: `AufstellungS07NationalTests` (150 erwartet, 400) |
   | Käuferstärke mit falscher Spielerstärke | rot: `ComputerClubTransferEffectsTests` (2) |

   `SquadLifecycleTests`: Kadergrößen gleich, Verlust nur bei neu gezogenem Namen – prüft die Regel noch (gelesen, nicht mutiert).
6. **Dateigrenzen und #1403:** Änderungen außerhalb der Spur sind im PR begründet; `GameState.Integration.cs` minimal. `InsertListing` ist zeilengleich mit
   `main`, `StandInLeague` und `StandIn` rechnen weiter über den heutigen Vereinssatz (nur Kommentar geändert).

**Erwartet offen, bestätigt:** #1407–#1411 und #1390 (13 Felder +0x13) in den 136 Feldern; Werbebewertung R33-E4 = B (286 statt 136 ohne Schalter);
O1 = A; O2 = A. Der Doku-Konflikt in `dosbox-verlauf.md` mit `main` ist gemeldet.

**Akzeptierte `[APPROX]`:** keine Poolschleifen, wenn das Spiel mit der Saison endet; Namen beim Spielstart nach Index ohne Sonderregel 0x6AC;
Managerspieler ohne Poolplatz behalten den Namen. `[ABWEICHUNG]` Abbruch nach 100.000 Versuchen: Schutz gegen endloses Ziehen, in Ordnung.

**Annahmen:** Textausgaben, Fenster und Meldungssätze waren in der Nachbildung Attrappen (der Datumswurf 0x4B33E zog mit); die Jugend selbst lief nur mit
ihren zwei Zügen, weil 1994 niemand kommt. Kein Pixelvergleich: Der PR ändert keine Darstellung.
