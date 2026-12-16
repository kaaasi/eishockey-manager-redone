# Review PR #1320 – Plan Runde 32, Nachtrag Welle 3

Prüfer: Claude (Sonnet 5.5, unabhängige Sitzung, ohne Mitarbeit am PR). Base `f2e517cd5d249311dd96a86025a36d88f156bf78`, Head
`7b8ef293ded340c75b73a85a5910d00471f413f0`. `git rev-parse HEAD` = Head-SHA, `git status --porcelain` leer. Geprüft durch Codelesen
und Zählproben; kein Build, kein `tools/pruefen.sh` (reiner Doku-PR, kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4).
`git diff --stat f2e517c 7b8ef29`: genau eine Datei, `docs/arbeitspakete.md` (+31/−4) → CI entfällt zu Recht.

## 1. Merge-Empfehlung

**Nein für genau diesen Head – nach kleiner Nachbesserung ja.** Die Entscheidungen R32-E2 = B und R32-E3 = B samt P3-2 sind
inhaltlich richtig in `marken-remake` und `hok-tore` übernommen (Zahlen 132 + 17 = 149, Teile 1–3, Dateien). Drei Planfehler (P2)
würden beim Spurstart tragen: `p3-reste` ist im Spurabschnitt veraltet, die Abnahme D4 = A ist mit `#1318` als P3 nicht erreichbar,
die Abnahme von `marken-remake` ist schon am Base-Stand nicht erfüllbar. Alles lässt sich mit wenigen Zeilen in
`docs/arbeitspakete.md` klären. Das Label `review-nein` ist gesetzt.

## 2. Befunde

**P2-1 – `p3-reste`: Spurabschnitt widerspricht Tabelle und Folge.**
[`docs/arbeitspakete.md` Zeile 130](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/docs/arbeitspakete.md#L130) (Tabelle) nennt
#1187, #1189, #1221, #1272 P3-3, #1288, **#1305, #1308, #1315, #1318**. Der Abschnitt
[Zeilen 239–244](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/docs/arbeitspakete.md#L239) (vom PR
unverändert) nennt nur „#1187, #1221, #1272 P3-3 und die P3 der Runde; #1189 und #1288 nur mit Windows-Probe“, „Dateien: je Issue“ und
„Status: offen (Go 14.12.2026, Start nach Merge des Plans)“. Die Folge (Zeile 115–118) startet Welle 3 aber „nach Merge von
`hok-felder-3`“. Ein Lauf nach `spur-start.md` liest den Abschnitt und verpasst #1305, #1308, #1315, #1318 – darunter #1315 und
#1318, die der Nachtrag ausdrücklich dorthin legt (Kommentar #1314 „Hinweis R32-E3“; #1318 „für `p3-reste`“).
Beleg: `grep -n "1305\|1308\|1315\|1318" docs/arbeitspakete.md` am Head trifft in Welle 3 nur Zeile 130 (Tabelle; Zeilen 180/221
gehören zu anderen Spuren); im Abschnitt Zeilen 239–244 steht keine der vier Nummern. Vorschlag: Abschnitt auf die Tabelle bringen, Status auf „nach Merge von
`hok-felder-3`“, Dateien je Issue nennen (siehe P3-1).

**P2-2 – Abnahme D4 = A ist mit #1318 als P3 nicht erreichbar; Zuständigkeit passt nicht.**
D4 = A verlangt „rand und lrandom gleich, **0 neue Felder im Diff**, Reste nach Ausschöpfen der Fortsetzungen als Vorlage an den
Nutzer“ ([Z. 95–97](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/docs/arbeitspakete.md#L95)). Nach `docs/reviews/2026-12-16-spiel-zuege.md`
(Abschnitt „Erwartet offen“) stehen im FILE52-Diff Tag 1–8 noch Vereinsfelder 0x32/0x33 Tag 5 (`04 09` ↔ `05 00`) und die
WM-Torhüterminuten (`MatchEngine.National.cs:234`). `hok-tore` nimmt beide nicht (nur Satz 4, Tore ohne Poolsatz, +0x1C–0x1E); #1318
legt sie in `p3-reste` mit Abnahme „je Punkt Test oder Begründung“ ([Z. 243](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/docs/arbeitspakete.md#L243))
und Sonnet 5.5 („Einzelpunkte, mechanisch“). Die Stelle der Strafbank-Leerung hat `spiel-zuege` in zwei Fortsetzungen trotz
Disassembly (0x84D7, 0x32AA3, 0x380D0) nicht gefunden – das ist keine mechanische Arbeit. Folge: `dosbox-verlauf` Teil 3 zeigt
nach Welle 3 weiter einen Diff, die Abnahme D4 = A wäre formal verfehlt, ohne dass der Plan das als gewollten Rest (Vorlage an den
Nutzer) benennt. Vorschlag: #1318 in `hok-tore` (Opus) als Teil 4 oder im Plan ausdrücklich als „Rest für die Vorlage an den
Nutzer nach D4 = A“ führen; in `dosbox-verlauf` die erwarteten Diffs nennen.

**P2-3 – `marken-remake`: Abnahme „[APPROX]-Zahl am Head = Inventur minus umgestellte“ ist nicht erfüllbar.**
[Z. 266–267](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/docs/arbeitspakete.md#L266). Die Inventur zählt 484 am Stand
`1b268ed`; seitdem ist `spiel-zuege` gemergt (neue `[APPROX]` laut PR #1314). Beleg am Head (Code identisch mit `main` `f2e517c`):

```bash
python3 - <<'PY'
import re,pathlib
print(sum(len(re.findall(r"\[APPROX\]",p.read_text(encoding="utf-8"))) for p in pathlib.Path("src").rglob("*.cs")))
PY
# 487   (CSV: 484 Zeilen; 487 − 149 = 338 ≠ 484 − 149 = 335)
```

Teil 2 sagt selbst „Stand am Head neu zählen“ – das widerspricht der Abnahme. Mit `hok-tore` und `p3-reste` davor ändert sich die
Zahl weiter. Vorschlag: Abnahme als Differenz formulieren: `[APPROX]`(Base des PR) − `[APPROX]`(Head) = Zahl der umgestellten
Stellen (`[REMAKE]` + `[ABWEICHUNG]` im Head), Skript im PR, plus „Summe der drei Marken am Head = `[APPROX]` am Base“.

**P3-1 – Dateigrenzen der parallelen Spuren: Überschneidungen nicht benannt, `ClubRecordOrder` fehlt.**
(a) `hok-tore` ∩ `p3-reste`: `OriginalImport*`/`OriginalExport*` (hok-tore Teil 1–2; #1315 `OriginalImport.Messages.cs`,
`OriginalExportRoundTripTests`; #1305 `OriginalImport.cs`/`GameState.LoadQuirk.cs`), `MatchEngine*` (hok-tore Zählstellen; #1318
`MatchEngine.National.cs`, Pokalblock), `docs/analyse/spiel-zuege.md` (beide „nachführen“). Die Folge löst die Reihenfolge
(`hok-tore` zuerst), der Plan sagt aber „parallel“ und „Dateien: je Issue“ ohne die Überschneidung zu nennen. (b) `hok-tore` Teil 3:
Die Dateiliste nennt `MatchEngine.TeamValues.cs` für `ClubRecordOrder`; die Methode steht in
[`GameState.AddManager.cs:44`](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/src/EishockeyManager.Core/GameState.AddManager.cs#L44),
`TeamValues.cs:180` ruft sie nur auf (`grep -rn ClubRecordOrder src` → Aufrufer außerdem `SeasonFlow.LeagueSlots.cs:129`,
`StatisticsHistory.cs:99`, `SetupScreen.cs:99`). Die Folge ist zugleich die Vereinsauswahl im Spiel (Datei 0x28030); eine
Umordnung der Plätze ohne Liga dort ändert auch Anzeige und Statistik, nicht nur die Wanderung (`DriftOrder`). `GameState.AddManager.cs`
hat zudem `hok-felder-3` (#1313) angefasst. Vorschlag: `GameState.AddManager.cs` (und nur falls nötig die drei Aufrufer) in die
Dateien von `hok-tore` aufnehmen, Teil 3 als „Folge der Wanderung getrennt von der Auswahlfolge, falls das Original sie trennt“ fassen.

**P3-2 – `marken-remake` berührt 86 Dateien in `src/**`, Rebase gegen Welle 3 kein „ohne Konflikt“.**
Beleg: `python3` über `approx-inventur.csv` (Art „Remake-eigen“/„Bewusst“) → 86 verschiedene Dateien, darunter
`OriginalExport.League.cs`, `MatchEngine.GoalScene/Injuries/Live/TeamValues.cs`, `GameState.AddManager*.cs`, `SeasonFlow*.cs` –
dieselben Bereiche wie `hok-tore`/`p3-reste`. Mergt die Spur zuletzt, rebaset sie mit Konflikten auf Kommentarzeilen und muss neu
zählen; das ist keine Delta-Prüfung nach `zusammenarbeit.md` §5 Nr. 4 („Rebase ohne Konflikt“). Der Plan sollte sagen: Rebase mit
Konflikt → Zahlenprobe (P2-3) und `git diff`-Skript „nur Kommentarzeilen“ neu laufen lassen, Delta-Nachprüfung wie Fixlauf mit Nachprüfung.
Abnahme „`kommentarpruefung` grün“ prüft die neuen Marken nicht: `grep -c APPROX tools/kommentarpruefung.py` = 0, das Skript kennt nur
Prozesshistorie. Soll Teil 1 „kennen die Marken“ etwas bewirken, braucht die Abnahme eine Probe (z. B. unbekannte Marke
`[REMAKE2]` bleibt unbeanstandet bzw. Pflichtmarke fehlt → rot); sonst Teil 1 streichen.

**P3-3 – Redaktion der Folge.**
[Z. 115–118](../../blob/7b8ef293ded340c75b73a85a5910d00471f413f0/docs/arbeitspakete.md#L115): der eingefügte Satz steht mitten in einer
Zeile (238 Zeichen), davor/danach zwei „Merge-Folge“-Angaben; „danach `dosbox-verlauf` Teil 3 als Nachmessung“ (Folge: nach
Welle 3) steht gegen „nach Merge von `hok-tore`“ im Status von `dosbox-verlauf` (Z. 237). Das ist für Teil 3 gleichwertig, solange
`marken-remake` nur Kommentare ändert – aber eine Aussage wählen. R32-E2/E3 kommen im Plan nur als Verweis vor (`grep -n "R32-E"`
→ Z. 116, 131, 132, 246, 256, 258, 268; nur Verweise), eine Entscheidungsbeschreibung wie bei D1–D5 steht nur in #1311/#1317; Nutzer E4 = A
(`#1313`) fehlt ebenfalls und gehört in die Abnahme von `hok-tore` („alle Originalstände“ ohne `EXPORT*.HOK`).

## 3. Prüfung der Fragen aus der Anfrage

1. **E2 = B / E3 = B / P3-2:** `marken-remake` entspricht #1311 und dem Kommentar in #1310 (Marken, 149 = 132 + 17, P3-1–P3-5 der
   Inventur samt Nummern in #1311; „Begründung ohne Entscheidungs-ID“ stimmt mit AGENTS.md 2.8). `hok-tore` entspricht #1317
   (Satz 4, Tore ohne Poolsatz) und dem Nachtrag P3-2 (+0x1C–0x1E, `ClubRecordOrder`, Nachführen von `spiel-zuege.md`); #1318
   (Vereinsfelder 0x32/0x33, WM-Torhüterminuten) liegt wie beschlossen bei `p3-reste` – nur dort mit Mängeln (P2-1, P2-2).
2. **Dateigrenzen/Merge-Folge:** `hok-tore` → `p3-reste` → `marken-remake` schlüssig als Reihenfolge; Überschneidungen und Rebase-Folgen
   fehlen im Plan (P3-1, P3-2). `hok-felder-3` (#1313) ist offen, Start von Welle 3 hängt daran – richtig vermerkt, nur `p3-reste`
   widerspricht (P2-1).
3. **Abnahmen:** `hok-tore` messbar (Verlauf gegen TAG01–08, Rundreise, Mehrsaisonprobe, alle drei Läufe) und mit D4 = A vereinbar,
   soweit seine Felder reichen; D4 = A insgesamt nicht (P2-2). `dosbox-verlauf` Teil 3 nach `hok-tore` richtig (braucht dessen Felder);
   `tools/dosbox/**` bleibt disjunkt. `marken-remake`: P2-3.

## 4. Ausgeführte Prüfungen und Annahmen

- `git fetch`, `git checkout 7b8ef29`, `git diff --stat f2e517c 7b8ef29` (eine Datei), `git diff` gelesen.
- Zählprobe `[APPROX]` in `src/**`: 487 (196 Dateien); `approx-inventur.csv`: 484 Zeilen, Arten Speicherfeld 146, Remake-eigen 132,
  Bildschirm 98, Zugfolge 32, Ablauf 29, Formel/Wert 21, Bewusst 17, Zeit/Takt 9.
- `grep -rn ClubRecordOrder src`; Issues #1310, #1311, #1313, #1314, #1317, #1318, #1187–#1308 gelesen.
- Kein Build, kein `tools/pruefen.sh`: Testtabelle entfällt (Doku). Keine `[APPROX]` im PR; keine akzeptierten Marken.
- Annahme (nicht geprüft): Inhalt der neuen `[APPROX]` aus `spiel-zuege` laut PR-Text; Mitschnitte im Referenz-Repo nicht gelesen.
