# Review PR #1224 – Plan Runde 30, Nachtrag 5 `d-reste-umsetzung`

Base `fd98dcc` · Head `ae534b7f511128047e27b5c09f218cc3e7a0265a` · Reviewer: Claude Code (Sonnet 5.5), frische Sitzung · nur Codelesen, Diff nur `docs/arbeitspakete.md` (+19), Build und `pruefen.sh` entfallen.

## 1. Merge-Empfehlung

**Nein** für diesen Head (`review-nein`): zwei Lücken machen die Spur nach `zusammenarbeit.md` §2 nicht übernahmefähig (Dateigrenzen, Abnahme). Beide sind mit wenigen Zeilen behebbar; danach ja.

## 2. Befunde

- **P2 – Dateigrenzen widersprechen Teil 1.** Die Zeile „Dateien“ erlaubt `Core/OriginalImport.cs` „nur Marker A625“. Issue #1215 verlangt aber auch, den Import auf 30 Kaderplätze zu erweitern (heute geht der 30. Platz verloren; Platzgrenze 29 bei `OriginalImport.cs:498`). Das Paket dürfte nach AGENTS.md §2 Nr. 5 die Datei dafür nicht ändern. Beleg: Issue #1215 „Remake“/„Vorschlag“ vs. Plan Z. „Dateien“. Fix: Dateigrenze auf „Marker A625 und Kaderplätze 30“ erweitern; ggf. betroffene Export-/Test-Dateien (`OriginalExport.Squads.cs`) nennen.
- **P2 – Teil 2 ohne Doku-Datei.** Issue #1216 fordert, `docs/anforderungen/bildschirme.md:46` nachzuziehen; die Datei fehlt in „Dateien“. Fix: ergänzen.
- **P3 – Teil 5 „→ `[ORIGINAL]`“ für A1050 und A629 unklar.** Beide tragen im Code schon `[ORIGINAL]` (`Player.Contract.cs:140`, `:162`; Klasse X in `restliste-v1-klassen.csv:396,878`). Bericht #1213 nennt für sie keine Folge („–“). Nur A625 braucht wirklich eine Umstellung (`OriginalImport.cs:648` hat `[APPROX]` ohne ID). Fix: Teil 5 auf die tatsächlich offenen Stellen kürzen. Auch A706 (Marker `Transfer.Listed.cs:48`) wird durch Teil 1 gelöst – Marker mit umstellen sagen.
- **P3 – Teil 3 ohne Abgrenzung.** Grün für Guthaben ist laut #1217 nicht belegt; der Plan sagt nur „Schuld rot“. Ergänzen: Grün nicht umsetzen, Palettenindex Rot aus Bild/em.exe 0x5811F ff.
- **P3 – Ablauf fehlt.** Kein Branchname (`paket/d-reste-umsetzung`), kein Kurzaufruf wie bei den Nachbarspuren, keine Aufteilung der 5 Teile auf Läufe (`spur-start.md`: höchstens 3 Fortsetzungen). Fix: Teile 1+5 / 2 / 3+4 o. ä. festlegen.

## 3. Geprüft

- Spurtabelle (Z. 69) und Abschnitt (Z. 249ff.): Modell Opus 5.5 / Erstreview Sonnet 5.5, Abhängigkeit „nach `dosbox-d-reste`“ konsistent; #1219 korrekt auf Runde 31 geschoben.
- Teile 1–4 stimmen mit #1215–#1218 überein (Dateien, Zeilen, Klassen V/V/K/K, Beleg-Bilder Referenz-PR #52). Klassen im Bericht (Branch `paket/dosbox-d-reste`, Stand #1213): A625/A1050/A629 = X, A128/A131/A132/A630 = E, A095 = D – wie im Plan.
- Abnahme: roter Test zuerst, Mehrsaisonprobe für Teil 1, Erstreview mit drei Läufen – ausreichend.
- Erwartet offen bestätigt: `docs/analyse/dosbox-d-reste.md` liegt nicht auf `main`, nur im offenen #1213; Start erst nach dessen Merge ist im Plan vermerkt.
- Keine `[APPROX]` neu. Keine Befehle ausgeführt außer `git diff`, `grep`, `gh api` (Lesen).
