# Zufall des Originals – Zugkarte (Runde 31, Spur `re-zufall`)

Grundlage für P1 (Original-Zufall ersetzt `GameRandom`, R30-D2 = A; Startzustand R31-D2 = A). Alle Adressen sind Dateioffsets in
`em.exe` (DGROUP = Datei 0x16DD0, Segment 0x14FD), Werte in DGROUP als „DGROUP 0x…“. Nachbildung und Belege:
[tools/reverse-engineering/zufall/](../../tools/reverse-engineering/zufall/README.md). Stand: Teile 1, 4 und 5 fertig; Teil 2 für
„Spielstand geladen“ fertig, für „Spielstart“ Reihenfolge fertig, Zugzahlen ab der Spielvorbereitung bis auf den Listenwechsel
0x494EF im Interpreter belegt (Schritte 6, 8, 9, 11); Teil 3 fertig (Aufrufstellen mit Grenzen und Bedingung, Tagesreihenfolge
statisch gelesen; offen siehe dort).

## Teil 1 – Generatoren

Alle drei Generatoren laufen in `zufall.py pruefen` aus den Bytes von `em.exe` im 8086-Interpreter (`cpu.py`) und werden mit der
Python-Nachbildung verglichen: 3.791 Vergleiche, 0 Abweichungen (Lauf 11.12.2026, `--anzahl 100`; rand/random mit 100 Startwerten,
lrandom mit 1.000 Aufrufen inkl. Bereichen > 536 mit 32-Bit-Überlauf, time(0) an 113 Tagen 1980–2029 inkl. Sommerzeitgrenzen).

| Generator | Adresse | Zustand | Rechnung | Beleg |
|---|---|---|---|---|
| `srand(s)` | Datei 0x24CE | DGROUP 0x5984 (Langwort) | Zustand = `s` (16 Bit, oberes Wort 0) | Interpreter |
| `rand()` | Datei 0x24DF | DGROUP 0x5984 | Zustand = Zustand · 0x015A4E35 + 1 (mod 2³²); Ergebnis (Zustand >> 16) & 0x7FFF | Interpreter |
| `random(lo, hi)` | Datei 0xC037 | – (ruft `rand()`) | vertauscht bei `hi < lo` (vorzeichenbehaftet), dann `rand() % (hi − lo + 1) + lo` (`idiv`, 16 Bit) | Interpreter |
| `lrandom(lo, hi)` | Datei 0xBFD5 | DGROUP 0xE017 (Langwort, eigener Strom) | Zustand = (Zustand · 16 + 0xA7) mod 4.000.000; Ergebnis (Zustand · (hi − lo + 1)) / 4.000.000 + lo, Produkt 32 Bit vorzeichenbehaftet (LXMUL 0x21CA, LDIV 0x227C, LMOD 0x228B) | Interpreter |
| `time(0)` | Datei 0x2658 | – | getdate 0x221A, gettime 0x222D, dostounix 0x39BC; ohne `TZ` setzt tzset 0x3CEA `timezone` = 18.000 s (EST) und `daylight` = 1, Sommerzeit nach __isDST 0x3ED8 (US-Regel der Bibliothek: erster Sonntag im April ab 1987, letzter Sonntag im Oktober). Hundertstel zählen nicht. | Interpreter |

- **Anfangswerte im Programmbild:** rand-Zustand 1 (DGROUP 0x5984), lrandom-Zustand 0 (DGROUP 0xE017). Nur `lrandom` selbst
  schreibt DGROUP 0xE017 (Querverweise 0xBFE0–0xC020); kein `srand` setzt ihn zurück.
- **Aufwärmen 0x25AF9:** `random(100, 300)` Aufrufe von `lrandom(0, 1)`, Ergebnisse verworfen (im Interpreter aus den
  Overlay-Bytes belegt, `pruefen`). Damit hängt der lrandom-Strom am
  rand-Strom (einzige Kopplung). Aufrufer: Startfunktion 0x437D5 (nach dem zweiten `srand`), 0x37A62.
- **`srand(time(0))` 0x25B31** ist die einzige Aufrufstelle von `srand`. Sie nimmt die unteren 16 Bit von `time(0)`: der rand-Strom
  hat nach jedem `srand` nur 65.536 mögliche Anfangszustände.
- **`random(n)` von Borland** (Makro) kommt im Spielcode nicht vor: `rand()` hat genau einen Aufrufer (0xC037).

## Teil 2 – Startpfad

Startfunktion 0x437D5 (Overlay 0x110, Einsprung 0x7F). Die Startfunktion ruft `srand(time(0))` **dreimal**:

| Nr | Stelle | Danach | Bedeutung |
|---|---|---|---|
| 1 | 0x43858 | `random(0, 2)` 0x43864; bei 0 Handbuchfrage 0x4CD46 (höchstens zwei Versuche); Titel 0x2EF1B | Programmstart |
| 2 | 0x439F5 | siehe „Bis zur Spielvorbereitung“ | nach Titelbild und Vorspann; Uhrzeit hängt an der Dauer bis dorthin |
| 3 | 0x43A79 | nur wenn 0x28165 0 liefert (neues Spiel), siehe „Spielstart“ | Ende der Spielvorbereitung |

Züge zwischen `srand` Nr. 1 und Nr. 2 (Handbuchfrage, 0x2EF1B) wirken nicht weiter: beide Generatoren werden danach neu
bestimmt (rand durch `srand`, lrandom zieht vor Nr. 2 nicht).

**Bis zur Spielvorbereitung** (Aufrufe der Startfunktion in Reihenfolge, Datei 0x439F5–0x43A61; `zugkarte.py --pfad 0x437D5`):

| Stelle | Aufruf | rand | lrandom | Beleg |
|---|---|---|---|---|
| 0x439F5 | `srand(time(0))` Nr. 2 | Zustand = time(0) & 0xFFFF | – | Teil 1 |
| 0x439FA | Aufwärmen 0x25AF9 | 1 (`random(100, 300)` = k) | k | Interpreter (Overlay 0xC0) |
| 0x43A05, 0x43A1C, 0x43A21 | 0x43714, 0x346D5, 0x34F7D | – | – | erreichen keinen Generator |
| 0x43A17 | Länder- und Ligamischung 0x35EDD | – | **370**: 20 × 2 Länder (`lrandom([0x6AD], [0x6AD] + 11)`), 3 Gruppen × 55 × 2 (`lrandom([0x7C0+g], [0x7C0+g] + [0x7B1+g] − 1)`), feste Zahl | Interpreter (Overlay 0xF0, Tauschhilfe 0x36169 übersprungen: zieht nicht) |
| 0x43A2D, 0x43A42 | `random(0, 0x8FFF)` zweimal → **Sitzungskennung DGROUP 0x2C4** | 2 | – | Interpreter (Datei 0x43A26–0x43A5E) |
| 0x43A61 | Spielvorbereitung 0x28165 | siehe unten | – | – |

**Sitzungskennung DGROUP 0x2C4** (Herkunft von A353/A870): Der Code meint `(random(0, 0x8FFF) << 16) + random(0, 0x8FFF) + 1`,
verschiebt aber das 16-Bit-Ergebnis mit `shl ax, cl` um cl = 16 – übrig bleibt 0, der erste Zug geht verloren. 0x8FFF ist als
`int` negativ (−28.673), `random` vertauscht die Grenzen und zieht aus −28.673 … 0; `cwd` erweitert mit Vorzeichen. Die Kennung
ist damit −28.672 … 1 (Langwort), `zufall.py` `session_id`.

**Spielvorbereitung 0x28165:** Sie liefert 1 nach erfolgreichem Laden (Datei 0x28F51), sonst 0 (Datei 0x2A0BB). Nur zwei ihrer
Aufrufe erreichen einen Generator, beide im Zweig „neues Spiel“ bzw. „Manager hinzufügen“ (siehe „Spielstart“). Der Lader
0x5C3E3 erreicht keinen Generator; die Fenster der Spielvorbereitung ziehen nicht (Fenster 0xB155, Teil 3).

### Spielstand geladen

Nach dem Laden folgen in der Startfunktion nur 0x57480 (zieht nicht) und die Hauptschleife 0x54C9F (Datei 0x43B00/0x43B09).
Beim Eintritt in die Hauptschleife gilt damit, abhängig nur von der Uhrzeit t₂ von `srand` Nr. 2:

- **rand:** `srand(t₂ & 0xFFFF)`, dann genau **3 Züge** (Aufwärmzahl, zwei Züge der Sitzungskennung).
- **lrandom:** Startwert 0, dann **k + 370 Züge** (k = Aufwärmzahl). Der Zustand hängt nicht von den Grenzen ab.
- Ausgabe: `zufall.py <em.exe> laden --seed <t₂ & 0xFFFF>` (Zustände, Kennung, die nächsten rand-Werte).

Der Spielstand speichert keinen Zufallszustand (Abschnitt „Zufallszustand“ ergänzt `zufall-kern`). Offen ist nur t₂ relativ zum
Programmstart (lokale Session `dosbox-verlauf`, PR #1256).

### Spielstart (neues Spiel)

Reihenfolge der Aufrufe, die einen Generator erreichen (Datei; Aufrufbaum `zugkarte.py --pfad`):

| Schritt | Stelle | Funktion | Strom | Zugzahl |
|---|---|---|---|---|
| 1 | 0x29896 | Startkader und Pool 0x5AF50 (Ligen, Namen, Werte) | rand | datenabhängig (Wiederholungen bis gültig), offen |
| 2 | 0x298A3 | Wettbewerbe 0x30E7B(0) | – | 0: mit Argument 0 nur 0x30427(0) (Datei 0x30ED1), das 0x341AB nur mit Argument 2 ruft (Datei 0x30458) |
| 2a | 0x298B1 | Europapokal 0x3139F(0) → 0x30427(2) → 0x341AB(1, 0) (`NewGame.Create`, `DrawStartEuropeanCup`) | rand | datenabhängig (Wiederholungen bei Doppelten, `random(0, 3)` je Verein mit Wert < 70 über 0x4D316), unbelegt |
| 3 | 0x2993A–0x29A5E | nur „Manager hinzufügen“: Kaderplätze aus dem Pool | rand | datenabhängig (höchstens 1000 Versuche je Platz) |
| 4 | 0x29B57–0x2A0A3 | Managerschleife: Platzwahl 0x29C91, Startwerte 0x29D3B–0x29E18, Spielerwert 0x49D36 (zieht nur bei +0x09 Bit 7), Werbebewertung 0x3F833, Angebote 0x3FB47 | rand | datenabhängig; Reihenfolge wie `NewGame.Create` (Review Runde 21) |
| 5 | 0x2A0B5 | 0x5ACA0, nur bei `[bp−0x64]` = 0 (Datei 0x2A0AC) | rand | offen |
| 6 | 0x43A73 | Wanderung 0x9D1B(10) | lrandom | **608** fest (unten) |
| 7 | 0x43A79 | `srand(time(0))` Nr. 3 | rand neu | – |
| 8 | 0x43A83 | Poolverteilung 0x057E3 | rand | 2 · 199 + 1 + Rückholung, datenabhängig (unten) |
| 9 | 0x43A8C | DEB-Pokal-Auslosung 0x341AB(0, 0) | rand | Wiederholungen bei belegtem Platz bzw. Doppelten, mit „live“ zusätzlich die Aufdeckreihenfolge (unten) |
| 10 | 0x43A9F | Listenwechsel 0x494EF | rand | datenabhängig; Aufbau statisch gelesen (unten), im Interpreter unbelegt |
| 11 | 0x43AD7 | Börsentag 0x5784A × 90 | rand | je Tag datenabhängig; Reihenfolge = `FinanceStocks.Advance` (Interpreter, unten) |
| 12 | 0x43B00 | 0x57480 | – | 0 |
| 13 | 0x43B09 | Hauptschleife 0x54C9F | beide | Teil 3 |

Folgerungen: Schritte 1–5 bestimmen den Spielstand (Kader, Pool, Werte) aus dem rand-Zustand „t₂ + 3 Züge“; ihre Züge wirken
nach `srand` Nr. 3 nicht weiter. Schritt 6 verschiebt nur lrandom. Ab Schritt 7 hängt rand an der Uhrzeit t₃ (Ende der
Spielvorbereitung, Benutzereingabe) – sie ist von t₂ unabhängig.

**Funktionen ab der Spielvorbereitung im Interpreter** (`ablauf.py`, Teil von `zufall.py pruefen`): Die Funktion läuft aus den
Bytes von em.exe auf zufälligen synthetischen Tabellen (Vereine, Pool, Manager); verglichen werden Zugzahl, Zustand des
Generators und alle geschriebenen Felder mit einer wörtlichen Übertragung der Remake-Stelle. Bildschirm- und Eingabeaufrufe,
die nicht ziehen (Pfad aus `zugkarte.py --pfad`), sind durch Platzhalter ersetzt.

| Funktion | Remake-Stelle | Zugzahl (Strom) | Ergebnis |
|---|---|---|---|
| Wanderung 0x9D1B(Modus) | `MatchEngine.DriftTeamValues` | lrandom; Modus ≠ 1 (Spielstart, Saisonwechsel: 10): je Verein i < [0x6AD] = 52 genau 8 (r, Schritt, 2 × Kondition, 2 × (Wurf + Technik)), je Platz i < [0x6AD] + 12 drei Formzüge → **8 · 52 + 3 · 64 = 608**; Modus 1 (Tageslauf): je Verein 6 + Anzahl der Würfe = 0, dazu 192 | 0 Abweichungen; Grenzen 0x34FD5(i) / 2 (Plätze < [0x7C1] Bundesliga, < [0x7C2] 2. Liga, sonst 15 … 43) und Begrenzung 0x4BD35 aus Overlay 232/288 mitgeführt |
| Poolverteilung 0x057E3 | `TransferMarket.DistributePoolAtStart` mit `PoolQuotas`, `NextPoolClub`, `PoolBidder` | rand; Drift 2 · 199 (`random(1, 7)` je +0x15/+0x16), `random(5, 15)` Durchgänge, je Versuch `random(1, 179)` und je Bieter 0x059B8 Paare `random(0, 42)`/`random(2, 10 · t)`; 0x07EF1 zieht hier nie (Liga ≤ 2) | 0 Abweichungen (auch Pool, Zielvereine, Zähler DGROUP 0x48FB); 0x07F6B und Kaderzählung 0x4BE17 ziehen nicht (Platzhalter) |
| DEB-Pokal-Auslosung 0x341AB(0, 0) | `DebCup.DrawFirstRound` | rand; je Manager `random(0, 31)` bis freier Platz, je übrigem Platz `random(0, [0x7CB] = 35)` bis kein Doppelter; mit „live“ (DGROUP 0xE068, Frage in 0x33B83) je Platz `random(0, 31)` bis ein noch nicht gezeigter (A271/A274) | 0 Abweichungen in Zugzahl, Zustand und Plätzen DGROUP 0x5CFB; das Remake zieht den Verein als `Next(36)` über die Ligavereine (ein Zug wie das Original) |

**Listenwechsel 0x494EF – statisch gelesen, unbelegt** (Ablauf wie `TransferMarket.ChangeList`): n = 10 − Managerplätze der
Liste (Satz 4, DGROUP 0x7632 + 0x34 · k, frei nach 0x425B6); n-mal `random(0, 9)` für den Listenplatz – gehört er einem Manager,
nur dieser Zug. Sonst je Versuch `random(1, 179)`, `random(0, 5)` und bei 0 `random(180, 199)`, bis Besitzer +0x1A = 6; nach 1.500
Versuchen endet die Funktion sofort (Datei 0x4962A, DGROUP 0xA70E bleibt dann 4). Danach Form `random(45, 55)`; bei einem
Managerverein Ersatzverein `random([0x7C6 + 2g], [0x7C7 + 2g])` bis kein Managerverein; Grundstärken 0x4981E (bis zu 4 Züge),
Kaderplatz 0x42CB1 (0x42E54, 0x4907A mit 4 Zügen, 0x42F34; Bedingungen offen), Preis und Gehalt 0x49D36 (Zug nur bei +0x09
Bit 7), +0x19 = `random(3, 12)` · 16 | `random(3, 12)`. Für die Prüfung im Interpreter fehlen die Aufrufe über fünf Overlays
(0x108, 0x118, 0x120, 0x128, 0xE8, 0xF8) und eine Übertragung von `ChangeList` samt `DrawIndex`, `StandIn`,
`RollMarketStrengths`, `RollSlotFields` und 0x49D36.

Die Prüfung erkennt Verfälschungen: vertauschte Bedingung beim Technikwurf (0x9D1B), `≤` statt `<` im Bieter, Auslandsgrenze 3
statt 4, Grenze 299 statt 300 (0x057E3), Vereinsbereich 0 … 34 oder fehlende Aufdeckreihenfolge (0x341AB) liefern Abweichungen.
Nicht unterscheidbar sind Änderungen ohne Wirkung auf die Daten (zweite Prüfung auf Managervereine in 0x341AB: die Vereine
stehen dann schon auf ihren Plätzen).

**Börsentag 0x5784A im Interpreter:** `pruefen` führt die Overlay-Bytes (Overlay 0x138) mit den Startkursen der Startfunktion
(Datei 0x43AA4: Basiswert / 50) 400 Tage lang aus und vergleicht je Tag Kurswort, Basiswert, Restdauer, Tendenz, Zugzahl und
rand-Zustand mit einer wörtlichen Übertragung von `FinanceStocks.Advance` (`zufall.py` `stock_day`): 0 Abweichungen. Die
Reihenfolge der Börsenzüge im Remake ist damit belegt.

## Teil 3 – Zugkarte

**Fenster 0xB155 zieht nie.** Mit den Stilbits 0x02 (Kachelhintergrund) und 0x08 zöge das Fenster je innerer Kachel eines
Kachelrasters (Breite w, Höhe h in Kacheln) einen verworfenen `random(0, 2)` (Datei 0xB38B–0xB39E, (w − 2) · h Züge). Alle 65
direkten Aufrufe übergeben aber einen festen Stil 0 … 3 (Bit 0x08 nie gesetzt), und es gibt keinen Fernzeiger auf das Fenster
(`zugkarte.py` `SILENT`). Der Zug in 0xB398 ist toter Code; `--pfad` blendet das Fenster aus.

**Indirekte Aufrufe:** Zeigeraufrufe gibt es nur in der Bibliothek (Grafik, Overlay-Verwaltung, Datei 0x1E00–0x15EC0); der
Treffer 0x425AE liegt in einer Sprungtabelle (Daten). Die direkten Aufrufbäume sind damit vollständig.

### Aufrufstellen (CSV)

[zufall-zugkarte.csv](zufall-zugkarte.csv) listet jede direkte Aufrufstelle eines Generators (327: `random` 249, `lrandom` 72,
`rand` 1, Aufwärmen 2, `srand(time(0))` 3), erzeugt mit `tools/reverse-engineering/zufall/zugkarte.py <em.exe> --csv …`.
Spalten:

| Spalte | Inhalt |
|---|---|
| `adresse`, `funktion`, `bereich`, `status` | Aufrufstelle, umgebende Funktion (Funktionskarte), Basis-Segment oder Overlay, Abdeckungsstatus der Funktion |
| `generator` | `random`, `lrandom`, `rand`, `lrandom-aufwaermen`, `srand-time` |
| `lo`, `hi` | konstante Grenzen; `?` = zur Laufzeit berechnet |
| `ausdruck` | nur bei `?`: Herkunft der Grenzen als `lo; hi` aus dem geradlinigen Code vor dem Aufruf, z. B. `0; b[0x386]+2` (`b[…]` = Byte, `[…]` = Wort, `[bp−…]` = lokale Variable, `[bp+…]` = Argument; bei `lrandom` das untere Wort, wenn das obere 0 oder dessen Vorzeichen ist). 54 von 98 berechneten Grenzpaaren sind so aufgelöst; `?` bleibt, wo der Wert über einen Sprung, einen Aufruf oder eine nicht verfolgte Rechnung (Division, Maske) kommt. |
| `bedingung` | Struktur in der umgebenden Funktion: `immer` = jeder Weg vom Eintritt bis zum Rücksprung oder zum ersten Rückwärtssprung führt über die Stelle (Zug bei jedem Aufruf bzw. jedem Durchlauf), sonst `bedingt`; `, Schleife` = Stelle liegt auf einem Zyklus. Verteilung: `immer` 30, `immer, Schleife` 6, `bedingt` 77, `bedingt, Schleife` 214. Schleifen mit fester Anzahl zählen als `bedingt` (der Test am Schleifenende wird nicht ausgewertet). |
| `remake` | Remake-Dateien, deren Kommentare die Funktion nennen |
| `dosbox_tag1_8` | Züge an der Stelle im DOSBox-Mitschnitt von FILE52, Tag 1 bis 8 (Modus einzeln, Hauptmenü → Hauptmenü), je Tag durch `/` getrennt; leer = an diesen Tagen kein Zug ([dosbox-debug.md](dosbox-debug.md)). Nachgetragen mit `tools/dosbox/zugkarte-spalte.py <mitschnitt-ordner>` (nach jedem Lauf von `zugkarte.py`, das die Spalte nicht erzeugt; `--pruefen` meldet eine veraltete Spalte). |

Die inhaltliche Bedingung (welcher Wert, welche Spielsituation) steht für die Tagesfunktion unten, für den Startpfad in Teil 2 und
für die N6-Stellen in Teil 4; für die übrigen Stellen ist sie in den Fachdokumenten (`spielberechnung.md`, `transfer.md`,
`finanzen-rekonstruktion.md`, `wettbewerbe.md`) beschrieben und hier nicht wiederholt. `--pfad 0x437D5` zeigt den Aufrufbaum
unter einer Funktion bis zu den Generatoren (nur direkte Aufrufe; der Fehlerabbruch 0x25B4A ist abgeschnitten), `--stufen
0x54C9F` die direkten Aufrufe einer Funktion in Adressfolge mit Bedingung und Zahl der Zugstellen darunter.

### Reihenfolge der Züge eines Tages (Tagesfunktion 0x54C9F)

0x54C9F (Ov 0x130, gerufen von der Startfunktion 0x437D5) kehrt nie zurück: jeder Durchlauf ab Datei 0x54CEE ist ein Tag T
(DGROUP 0xA969), der Sprung 0x56672 beginnt den nächsten. e = Ereignisbyte DGROUP 0x828 + T (9 zählt wie 0), M = Zahl der
Manager (DGROUP 0x386), Manager 5 = Bundestrainer (nur bei DGROUP 0x9EDA < 0x3F). Statisch gelesen mit `zugkarte.py --stufen
0x54C9F` und dem Disassembly; Zugzahlen der Unterfunktionen sind datenabhängig und – außer den unten genannten – im
Interpreter **unbelegt**. Ein Zug kommt aus dem rand-Strom, wenn nicht `lrandom` dasteht.

| # | Stelle (Datei) | Bedingung | Aufruf | Zugstellen darunter | Remake (`tagesablauf.md`) |
|---|---|---|---|---|---|
| 0 | 0x54CD3 | einmal, nur Spielstart (Argument 0, nicht nach dem Laden; 0x54CC2) | Werbebewertung 0x3F833 für DGROUP 0xA70E | random 6 | `NewGame`/`GameState.AddManager` |
| 1 | 0x54CEE–0x54D38 | Modus 1 (DGROUP 0xD0B9 = 1): Sprung bis e = 0x10, weiter bei 0x553FF | 0x3CA06(5) nur im Durchlauf ohne Halt (DGROUP 0x1DB ≠ 0) | random 7 | `CupsNational.WorldCupLoop.cs` |
| 2 | 0x54D68–0x54DBA | e ∉ {0, 0xFF}: je Manager (und Manager 5) | Neuaufstellung 0x426BC, Teamwerte 0x952C(m, 0) | – (ziehen nicht) | `MainPathEventDayLineups` |
| 3 | 0x54E71 | e ∉ {0, 0xFF}: je Manager vor seinem Menü | `random(0, M + 2)`; = 0 → Listenwechsel 0x494EF | random 1 + 19 | `MainPathListChanges`, `PassTurn` |
| 4 | 0x54EB2 | e ∉ {0, 0xFF} und (e & 7 ≠ 0 oder Kennung `[bp−0x1A]`): Hauptmenü 0x44E22(T) je Manager | beim Aufbau immer `random(85, 115)` (0x44E3F, DGROUP 0xE1A4); jeder 10. Aufbau mit Manager 0 sichert (0x44E55 → 0x5B9DD: `random(0, 0x8FFF)` × 2, `random(0, 255)` × 2); alle übrigen Züge nur durch Kacheln und Eingaben | random 1 (+ 4) + Benutzer | `GameState.OnMainMenu`, `AutoSave` |
| 5 | 0x54FBF | e ∉ {0, 0xFF}: je Manager (und Manager 5) | 0x952C(m, 1) | – | `OnDayManager` |
| 6 | 0x5501C | e & 7 ≠ 0: je Manager | Jugend 0x39DEC | random 10 | `SeasonFlow.YouthAfterMenus.cs` |
| 7 | 0x55039 / 0x5504D / 0x5505D / 0x5506D | e & 7 ≠ 0 / e = 0x08 / e = 0x20 / e = 0x40 | Spieltag 0x35EA4(e & 7) bzw. 0x35E4C(1), Europapokal 0x3139F(1), Play-offs 0x31934(1); 0x35EA4 ruft immer den Spieltag 0x36B5D | je Aufruf dieselben Zugstellen: random 59, lrandom 61, Aufwärmen 0x37A92 | `SeasonFlow.ProcessDay` |
| 8 | 0x550A0–0x55202 | alle Tage | 0x35540 je Manager, 0x4BE17 | – | – |
| 9 | 0x55204 | alle Tage (Schritte 2–7 nur bei e ∉ {0, 0xFF}) | Tageszähler DGROUP 0x3B7 + 1 | – | `DayCounter` |
| 10 | 0x5522B, 0x55230 | je Manager | Tagesabschluss 0x3ED01 (`random(0, 10)` 0x3ED20, Börsentag 0x5784A, Angebote 0x3FB47 …), Werbebewertung 0x3F833 | random 31 + 6 | `OnDayOpen` (Finanzen) |
| 11 | 0x5528A, 0x55292 | Zähler ≡ 0 oder 4 (mod 7) | Talentsuche 0x06FA5, Wanderung 0x9D1B(1) | random 18; lrandom 6 | `MainPathDailyRun` |
| 12 | 0x552A6, 0x552C3 | wie 11, je Manager; 0x3D316 nur bei Zähler ≡ 0 (mod 7) | Tagesablauf 0x07169 (Markt, Verträge, Training …), Stadion 0x3D316 | random 32; random 9 | `MainPathDailyRun` |
| 13 | 0x552E3–0x553A0 | e = 0xFF (Saisonende-Tag): je Manager | 0x426BC, 0x952C(m, 0), Hauptmenü 0x44E22(0xFF) wie Schritt 4 | wie 4 | `SeasonFlow` |
| 14 | 0x553FF–0x55740 | Modus 1, WM-Tage (e = 0x10) und nach Schritt 13 | WM-Schleife: Länderwerte Deutschlands bei DGROUP 0x9EDA = 0xFD je Teil `random(84, 94)`, `random(79, 89)`, `random(45, 55)` (0x554FD–0x55557, 2 Teile); Hauptmenü für Manager 5 (0x555A3, DGROUP 0x9EDA ≠ 0xFD und e ≠ 0; zieht am Funktionsanfang den Faktor `random(85, 115)`, 0x44E3F – Remake `PassNationalTurn`); Wettbewerbe 0x30E7B (e ≠ 0, nicht Modus 2); dann je Tag wie 10–12 (0x5565C, 0x5569A, 0x5569F, 0x556CD) | random 6 + wie 4, 7, 10–12 | `CupsNational.WorldCupLoop.cs` |
| 15 | 0x55752–0x56660 | Saisonwechsel | Ranglisten 0x25E30 je Manager, Oberliga-Zufallsverein `random(b[bp−3], b[bp−3] + 5)` (0x56275), 0x5667A, Highscore 0x5D90D, Wanderung 0x9D1B(10) (608 lrandom, Teil 2), Mischung 0x35EDD (lrandom 4), Saisonende 0x26F20, 0x5ACA0 × 2, Sommerpause je Tag 0x3D316/0x3ED01, Wettbewerbe 0x30E7B/0x3139F/0x341AB, Umverteilung 0x07C7E, 0x5D90D, Werbeangebote 0x3FB47 | siehe `--stufen` | `GameState.RunSummerBreak`, `SeasonFlow` |
| 16 | 0x56665–0x56672 | alle übrigen Tage | T + 1, 0x367B1(0), nächster Durchlauf | – | – |

Im Interpreter belegt (Teil 2): Wanderung 0x9D1B in beiden Modi (Modus 1 = Schritt 11), Börsentag 0x5784A (in Schritt 10),
DEB-Pokal-Auslosung 0x341AB (Schritt 15). **Im DOSBox-Mitschnitt belegt** (FILE52, Tag 1–8, [dosbox-debug.md](dosbox-debug.md)
Abschnitt 2), Züge samt Unteraufrufen je Tag:

| Funktion | Tag 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 0x36B5D Spieltag, rand | 1.164 | 1.812 | 1.396 | 1.358 | 881 | 1.426 | 1.046 | 906 |
| 0x36B5D Spieltag, lrandom | 25.260 | 25.606 | 25.666 | 25.301 | 22.069 | 23.100 | 24.973 | 25.447 |
| 0x3F833 Werbebewertung (Vielfache von 29) | 87 | 116 | 87 | 58 | 58 | 87 | 116 | 87 |
| 0x39DEC Jugend | 42 | 42 | 42 | 42 | – | – | 42 | 42 |
| 0x3ED01 Tagesabschluss (2 Aufrufe) | 88 | 262 | 98 | 65 | 72 | 94 | 278 | 93 |

Je Aufrufstelle: Spalte `dosbox_tag1_8` der CSV. **Unbelegt:** 0x06FA5, 0x07169, 0x3D316, 0x494EF außer an diesen Tagen, die
WM-Schleife und der Saisonwechsel außer 0x9D1B/0x341AB. Die Reihenfolge
der Schritte stimmt mit `tagesablauf.md` überein (Menüs vor den Spielen; Takt nach dem Tagesabschluss); ob das Remake innerhalb
der Schritte dieselbe Zugfolge hat, prüft `zufall-regeln` mit den Protokolltests.

Noch offen: inhaltliche Bedingung der Stellen außerhalb von Startpfad, Tagesfunktion und N6 (siehe Fachdokumente), 44
Grenzpaare ohne verfolgbare Herkunft (`ausdruck` mit `?`).

## Teil 4 – N6-Quellen

Frage (R30-D2 = A): zieht die Stelle im Original aus dem gemeinsamen Strom oder aus einer eigenen Quelle? Das Original hat nur
zwei Zustände (rand DGROUP 0x5984, lrandom DGROUP 0xE017), beide programmweit; jede Stelle unten zieht aus einem davon.

| Marker | Remake | Original | Bedingung im Original |
|---|---|---|---|
| A061 | Bestenliste: Spielerwerte und Bewertung mit festen Strömen | **gemeinsamer rand-Strom**: Kachel „Highscore“ 0x45773 → 0x5D90D → je Manager Eintrag 0x5D4C2 → Punkte 0x5D04F → Werbebewertung 0x3F833 (`random` 0x3F8F3, 0x3F909, 0x3F996, 0x3FA76, 0x3FAB9) und Spielerwert 0x49D36 (0x4A0F9, nur bei Kaderplatz +0x09 Bit 7) | DGROUP 0x256 ≠ 0 (Bestenliste aktiv, Datei 0x5D915); das bloße Öffnen verbraucht Züge |
| A271, A274 | DEB-Pokal-Auslosung live: Aufdeckreihenfolge aus eigener Quelle | **gemeinsamer rand-Strom**: 0x341AB, 32 Plätze, je Platz `random(0, 31)` bis ein freier Platz kommt (Datei 0x3452C–0x345A3); Endspiel 0x349E3 | DEB-Pokal (Argument 0) und DGROUP 0xE068 ≠ 0 (Antwort „live“, gesetzt 0x33E54); ohne „live“ kein Zug |
| A438, A452 | Zwinkern aus eigenem lrandom je Spielstand | **gemeinsamer lrandom-Strom** DGROUP 0xE017 (programmweit, nur 0xBFD5 schreibt ihn): `lrandom(0, 4)` je Minute (Datei 0x37C8C), dieselbe Folge wie die Spielrechnung 0x87F7, 0x9F5C, 0xA484, 0x35818 | Live-Anzeige (`[bp+0x10]` ≠ 0), DGROUP 0x1DB = 0, Geschwindigkeit DGROUP 0x262 < 70 (Datei 0x37C6B–0x37C7F) |

Alle fünf sind im Original also an eine Benutzerwahl gebunden (Bestenliste öffnen, Auslosung live ansehen, Spiel live ansehen)
und verschieben danach alle folgenden Züge. Originalgetreu heißt: der Zug fällt genau dann an, wenn der Bildschirm die Wahl
auslöst – das widerspricht der Bildschirmregel (AGENTS.md §4) und braucht eine Entscheidung des Nutzers (N6).

**Umsetzung (R31-E1 = D, Nutzer 13.12.2026):** A271/A274 wie im Original: „Aber klar“ löst `GameState.OnDebCupDrawLive` aus
(`DebCup.RevealOrder`, je Platz `random(0, n − 1)` bis ein verdeckter Platz kommt); das Endspiel (weniger als vier Plätze) deckt
ohne Frage auf, sobald es ausgelost ist (`CupDrawStep.Reveal`), ohne Anzeigeschalter DEB-Pokal oder im Modus „nur Weltkugel“
nicht (`GameState.DebCupDrawShown`). Zeitpunkt `[APPROX]`: im Original direkt hinter der Ziehung, im Remake mit der Antwort.
A438/A452 wie im Original: `LiveClock.ForGame` zieht Zwinkern je live gezeigter Minute und je Reporterzeile aus dem lrandom-Strom
von `GameState.OriginalRandom` (Reporterzeile `[APPROX]` nach statt in der Minutenrechnung). A061 bleibt beim Öffnen
(Kachel, auch Spielende 0x5642E) eigene Quelle (`[APPROX]`, bewusste Abweichung, `Highscore.Inputs`). Beim Saisonwechsel (Datei
0x56636–0x56661: je Manager am Zug 0x5D90D(1) für alle Manager, dann 0x3FB47(0)) ziehen die Einträge wie im Original aus dem
rand-Strom; die Bewertung ist die des Managers am Zug (0x3F833 ohne Argument, schreibt 0x97CE) und gilt für dessen Angebote
(`HighscoreRules.AddSeasonChangeEntries` in `GameState.StartSponsorSeason`; Ablage und Speichern in der Oberfläche ohne Zug). Protokolltest der Schritte 2–12 und des Saisonwechsels:
`ZugprotokollTests` (Bereiche `DrawScopes`; im Saisonwechsel am 29. April die Teilschritte Oberliga-Austausch 0x56275, Wanderung, Mischung in dieser Folge).

## Teil 5 – #1219 Pool-Kondition am Saisonwechsel

**Ergebnis: keine Fundstelle in em.exe, der Befund ist ein Messartefakt.**

- Ein Poolsatz (`far:8253`, 33 Byte) hat kein Energie-/Belastungsfeld; Belastung („Strain“) gibt es nur am Kaderplatz `+0x13`
  (`formate/spielstand-original.md`). In em.exe schreiben `+0x13` nur: Training 0x06B0F (Grenzen 50/150 über 0x4BD56),
  Marktverfall 0x071C8 (> 56 → −10), Spielrechnung 0x08C82 (+1), neuer Kaderplatz 0x42E5E (`random(80, 120)`) und die Grenzen
  nach dem Spiel 0x549AC/0x549BB (50/150). Keine dieser Stellen gehört zum Saisonwechsel der Poolspieler. Der Poolsatz-Offset +0x13 wird an 0x3C603 nur gelesen (`cmp byte [es:bx+0x13], 0` auf far:8253, Satzlänge 0x21); geschrieben wird er dort nicht.
- Der Import setzt `Strain` nur für Marktplätze aus dem Kaderplatz (`OriginalImport.Market.cs`, `ApplySlot`); freie
  Poolspieler behalten den Vorgabewert 150 (`Player.Strain = TrainingRules.DefaultStrain`). „Original 146,3“ ist damit im
  Wesentlichen dieser Vorgabewert, „Remake 85–87“ der Wert, den das Remake beim Durchlauf durch Computerkader setzt
  (`Transfer.Pool.cs`, 70 bzw. `random(80, 120)`).
- **Vorschlag:** `Invariante.PoolMittel.Strain` aus dem Abgleich nehmen oder nur über Marktplätze bilden (`HokCompare.cs`,
  Spur `hok-bytegleich`); #1219 ohne Codeänderung am Spiel schließen.

