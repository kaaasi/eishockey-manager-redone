# Review: PR #1275 – Spur `hok-felder` (Erstreview)

Reviewer: Claude Code (Opus 5.5, geplanter Lauf, frische Sitzung ohne Implementierungskontext) · 13.12.2026
Base `ee9f657e39b4bf741bec4d8fdc82a600b8f57fd9` · Head `84e050e1b7ddbf6b80f8a53aad8498df5b107c75`
(Checkout nachgewiesen: `git rev-parse HEAD` = Head, `git status --porcelain` leer)

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle 27 abgebauten Regeln (64 → 37) sind an allen verglichenen Ständen byte-gleich, jede
abgeschaltete Nachbildung lässt die Rundreise abweichen, die Fundstellen in em.exe stimmen, Sichern/Laden der neuen Felder ist
verlustfrei, kein neuer Zufallszug, alle drei Läufe von `tools/pruefen.sh` grün, keine Konflikte mit #1274.

## 2. Befunde

Keine P0–P3.

Erwartet offen, bestätigt:
- 37 Restregeln in `OriginalExportRoundTripTests.Allowed` (gezählt: 37, Base 64) und Teil 3: `Skipped` = FILE22, FILE44,
  FILE84A unverändert – Nutzer R31-E2 = C, an Runde 32 mit P2 (#1279).
- `965B+0xF3` (Bit 0x01/0x02 ohne Schreiber): Regel bleibt in `Allowed`, Feldkarte `Manager.Dismissed` U.
- Neues `[APPROX]` in `Transfer.MarketResidue.cs` (`Withdraw` ohne `GameState` lässt Platz 10 leer): alle Aufrufer in `src/`
  übergeben den Spielzustand (`TransferScreen.cs` 185/353, `Transfer.Listed.cs` 63, `Transfer.SeasonEnd.cs` 145,
  `Transfer.Unsolicited.cs` 182); ohne Zustand rufen nur Tests (5 Stellen).

## 3. Ausgeführte Prüfungen

**Gegenprobe A – Regeln zurück** (temporäre Kopie): alle 27 entfernten Regeln mit ihren alten Bedingungen (Satz 5, ungenutzte
Plätze, „nur Weltkugel“) wieder in `Allowed`, `AllowedRules_EachCoversADifference` → **rot, 27 von 27 ohne Treffer**:
A88D, CAE3, 021D+0xF, A8A0, A70E, A70D, 07A9+4, 965B+0xF0, far:9657 +0x1E–0x25, 5DC3 +0x02/+0x22–0x27/+0x28–0x2F (Satz 5 bzw.
ungenutzt), +0x10–0x14, +0x0E, +0x19, +0x0B–0x0C/+0x01–0x08/+0x20 (WO, Satz 5), 5CF3, CFF8, 5C4B, D0DB, D0D3, D0CB, D0C3, 038B,
965B+0x177–0x182 (WO). Die Bereiche weichen an keinem Stand mehr ab.

**Gegenprobe B – Nachbildung abschalten** (16 Mutationen, je eigener Block): A88D-Reihe 0, 0x22C 0, 0x38B 0, CAE3 0,
965B+0xF0 0, Energie 0x1E–0x25 alt (50/90), A8A0 = Monat des Datums, A70E nur `_nationalTurn`, 5CF3[0..1] nicht gesetzt,
0x7AD immer 1, CFFB nicht gesetzt, K.-o.-Tore/Freundschaftsspiel in 5C4B nicht geschrieben, Reste der Freundschaftsspiele aus,
Satz 5 +0x177 nicht geschrieben, Satz 5 ohne `WriteSlot`/+0x0C, Markt-Reste aus →
`OriginalStand_ExportMatchesOriginal_ExceptAllowedFields` **52 rot, 3 grün** (übersprungene Stände). UNCOVERED in jedem
gestörten Block: 021D+0xF, 038B, 07A9+4, 5C4B+0x60–0x6F, 5CF3+0/+1, 5DC3 Satz 4 und Satz 5, 965B+0xF0 (Satz 0/1) und
Satz 5 +0x177–0x181, A70D, A70E, A88D, A8A0, CAE3, CFF8+3, D0C3/D0CB/D0D3/D0DB, far:9657 +0x1E–0x25 (52 Stände).

**`HokMarktresteTests` Rückschaltprobe:** `CopyMarketResidue` im Export abgeschaltet → **8 rot** (`Export_KeepsResidueBehindList`
FILE41/43/43A/44A/44B/46, `Removal_MovesResidueForward`, `Removal_OfFullMarket_LeavesImageOfLastSlot`).

**`NationalDayFormStrengthTests` (fremder Test angepasst):** `HandNationalPowerPlayToCoach` abgeschaltet →
`WorldOnly_MultiSeason…` 2 rot (Erwartet `[7, 1, 0, 11, 54, …]`, Ist 0). Originalbeleg per Probe auf die Rohstände: Satz 5
+0x177 FILE19 `1,0,0,1,3,5` → FILE20 `1,0,0,90,3,5` → FILE21 (Saison 1994) `1,0,0,90,3,5`; 5CAB FILE19 2:1, FILE20 5:3,
FILE21 0:0; 0x7AD FILE20 1 → FILE21 0. Die Anpassung folgt dem Original.

**Fundstellen em.exe** (`ndisasm -b16 -e <off> -o <off> gamedata/em.exe`):
- 0x425B6: Satz = `[0xA70E]`·0x618, Platz·0x34; memmove `0x5DF7+…` → `0x5DC3+…`, Länge (letzter − k)·0x34, `call 0x38:0x40`
  (0x4263C–0x42696); danach nur `mov byte [bx+0x5dd2],0` (= +0x0F des letzten Platzes, 0x426B2). Aufrufer 0x474A7, 0x4794A
  (`mov byte [0xa70e],4` direkt davor), 0x49516, 0x29B12: Argument letzter Platz `mov al,0xa`. Bestätigt.
- 0x54F9C: `[0xA70E]` = 0 …, Schleife bis `[0x386]` bzw. Satz 5, `push 1; push [0xa70e]; call 0x28:0x146c` (0x54FBF). Bestätigt.
- 0x3489D: `inc byte [bx+0x5cf3]; mov al,[0x5cf3]; mov [0x7ad],al` (0x348E2); weitere direkte Schreiber von `[0x7ad]` gibt es
  nicht (`ndisasm` über die ganze Datei, Muster `mov [0x7ad]`/`mov byte [0x7ad]`). Bestätigt.
- 0x30E7B: 0x30EBE `mov byte [0xd0c1],0`, 0x30EC8 `mov byte [0xcffb],0`; keine direkten Schreiber auf D0DB/D0D3/D0CB/D0C3.
  Bestätigt.
- 0x5588E–0x558B2: Schleife 6 Wörter `[bx-0x682e]` (= 0x965B+0x177) für Satz `[0xA70E]`. Bestätigt.

**Besonders geprüft:**
1. *Schema 69:* Probe (temporärer Test) an allen 55 Ständen der Rundreise: `Export(Import)` = `Export(Load(Save(Import)))`
   und nach je einem weiteren Spieltag (`TestSeason.PlayMatchDay`) beider Zustände wieder gleich → **55/55 grün**. Die Stände
   mit Markt-Resten (FILE41 ff.) belegen, dass `byte[,] _marketResidue` gesichert wird. `SaveGameTests` (Abdruck
   `7D65B1A03C8BDB9D`, Schema 68 abgelehnt) grün. Ohne Import: neue Felder speisen nur Export bzw. Taktikbildschirm;
   `StoredManagerValue` rechnet über `LiveSquad.Create`/`ManagedTeamValues` ohne Zufall; der dritte Formwurf
   (`MatchEngine.TeamValues.cs`) war schon gezogen und wird nur gespeichert – Zugfolge unverändert.
2. *Nachbildungen nur Rest-/Kopierbytes:* `ShiftMarketResidue` ändert nur `_marketResidue`; `MarketSlotImage` schreibt in ein
   neues Feld (kein Spielwert, kein Zufall), wird nur bei 11 Angeboten gebildet (`_listings.Count > LastMarketSlot`). Kauf holt
   das Bild vor `SquadSlotRules.Roll` – Zugfolge unverändert. Verschiebelogik gegen 0x425B6 nachgerechnet (voll: Platz 10 behält
   Bild mit +0x0F = 0; sonst rücken die Reste ab Listenende − 1 nach vorn, Platz 10 bleibt). `TransferScreen.cs`: nur
   `Withdraw(l, Game)` (2 Zeilen). `TacticsScreen.cs`: Öffnen liest, nur der Klick schreibt (Regel „Bildschirme verändern
   keinen Zustand durch Öffnen“ eingehalten).
3. *#1274 (`zufall-regeln`, Head `c518c368`):* Merge in Kopie ohne Konflikt (gemeinsame Dateien `CupsWorld.cs`,
   `GameState.DailyRun.cs`, `SeasonFlow.cs`, `Transfer*.cs`, `TransferScreen.cs`, `docs/arbeitspakete.md`), Release-Build mit
   Warnungen als Fehler grün, Filter `OriginalExportRoundTrip|Hok|NationalDayForm|SaveGameTests` mit Originaldaten **415/415**.
   `MatchEngine.TeamValues.cs` ändert #1274 nicht.
4. *Mehrsaisonprobe:* `MultiSeason_SecondRoundTrip_IsIdentical` (4 Saisonwechsel, passiv/aktiv, Abbruchzähler 2000) grün.
   *Regel 2.8:* `tools/kommentarpruefung.py` grün; Suche nach `#nnn`, `R31-`, Spur/Runde/Review in neuen Zeilen von
   `src/**`/`tests/**` ohne Treffer.

**`tools/pruefen.sh` (alle drei Läufe), Head 84e050e, SDK 10.0.402:**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4553 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3047 | 0 | 780 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3048 | 1505 | 0 |

Ergebnis: bestanden.

**Akzeptierte `[APPROX]`:** Managerwert aus den Ligapaarungen im Spielablauf (0x4F1D5) nicht nachgebildet
(`Manager.HokFields.cs`; an keinem Stand abweichend, Gegenprobe A); `Withdraw` ohne `GameState` (nur Tests).

**Annahmen (nicht geprüft):** Restlücken der PR-Beschreibung „Reset 0x36B5D nur an `PlayDate`/`PlayMatchDay`“ und „Beginn der
Play-offs leert 0x5CAB am Ende der Hauptrunde“ nur gelesen, an keinem Stand sichtbar; Abbildung `call 0x28:0x146c` → 0x952C aus
der PR übernommen.
