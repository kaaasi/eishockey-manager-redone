# Review PR #1206 – Spur `dosbox-belege` (Belege #1194/#1195)

Base `4442179`, Head [`955bf76`](https://github.com/kaaasi/eishockey-manager-redone/pull/1206/commits/955bf76154d5ef43683d2982bd5c2a3ab8a22ce8).
Prüfer: Claude (Sonnet 5.5), geplanter Lauf, frische Sitzung ohne Mitarbeit am PR. Checkout geprüft: `git rev-parse HEAD` = Head-SHA,
`git status --porcelain` leer.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein C#-Code im Diff; Bericht und Bildstichprobe stützen die Aussagen, Regel 2.1 eingehalten, das
Skript führt keine Eingaben aus Ablaufdateien aus. Offen bleibt nur das Erwartete (siehe 3). Einschränkung: Das Skript selbst
(DOSBox, SendInput) ist auf Linux nicht ausführbar – „nur Codelesen“ plus Bildstichprobe, die Abnahme ist der Laufbeleg des Nutzers.

## 2. Befunde

| Nr | Stufe | Befund | Beleg |
|---|---|---|---|
| 1 | P3 | `docs/reverse-engineering.md` Z. 418–419 und 438–440 nennen 0x2E356 „Totale“, 0x2C1EE „Früher“, 0x2D5AE „Verein“. Der Bericht belegt die Reihenfolge Index 0–2 → 0x2D5AE (Totale), 0x2E356 (Früher), 0x2C1EE (Verein). Die Doku widerspricht jetzt dem Bericht. | `grep -n "0x2D5AE\|0x2E356\|0x2C1EE" docs/reverse-engineering.md`; Bilder `kachel1…3` |
| 2 | P3 | Bericht „Ausgangsstand“: Liga-Index „Liga 0 (Bundesliga)/1 (2. Liga)“ ist nur mit dem Dump belegt, den ich nicht ausführen kann (kein `emtool` mit Originaldaten). | nicht geprüft |
| 3 | P3 | `EmDosBox.psm1`, `Start-EmGame` setzt `$State.Proc` erst nach `Start-Process`; schlägt davor etwas fehl, gibt es nichts zu beenden (kein Leck, nur Hinweis). | Codelesen |

Kein P0–P2. Keine Befunde zu Skriptsicherheit (Details unten).

### Zu den Prüfpunkten

1. **Abnahme / Bilder** (Referenz-Repo `main`, Sparse-Checkout `original/spielstaende`, Zugriff per `git ls-remote` ok;
   `file85_skript_*` vorhanden, 17 Dateien). Stichprobe gesichtet, 8 Bilder:
   - `statistiken`: kleine Kacheln Totale, Früher, Verein, Spieler, Fairplay, WM – wie im Bericht.
   - `kachel1` (Totale): Serien G/H/A, Überzahl/Unterzahl, Einnahmen/Ausgaben je Monat, Zuschauer, Finanzen – passt.
   - `kachel2` (Früher): „Ewige Tabelle“ mit Block „ES WEIßWASSER (2.)“ – passt.
   - `kachel3` (Verein): Verlauf Europacup/DEB-Pokal/Liga, Zeile „1993 1. Platz der Zweite Liga“ – passt.
   - `et_1`: „Bundesliga 1.Spieltag 60.MINUTE“, sechs Paarungen, ES WEIßWASSER gelb – passt.
   - `et_4`: „TABELLE Gesamt 1.Spieltag“, zwölf Vereine, Knöpfe Heim/Gesamt/Auswärts, Manager gelb – passt.
   - `et_6`: Oberliga-Tabelle ohne gelben Verein – stützt „Schalter je Liga, unabhängig vom Manager“.
   Eindeutige Zuordnung der drei Kacheln und Seitenfolge (alle Ergebnisse, dann alle Tabellen, Ligafolge 1.–2.–Oberliga) ist
   im Bericht klar, Restlücken und `[APPROX]` ausgewiesen. Ausgangsstand (FILE85 unverändert, Referenz-Commit `94afaa57`)
   dokumentiert. `docs/arbeitspakete.md`: nur die Statuszeile der Spur geändert, eigener Abschnitt.
2. **Regel 2.1:** `git diff --name-only 4442179 955bf76` → 10 Dateien, nur `.md`, `.ps1`, `.psm1`, `.txt`. Keine Bilder, Spielstände,
   Binärdateien; Treffer auf `.png`/`.HOK` sind nur Dateinamen im Text. Ablaufdateien enthalten nur Schritte (Klicks, Fotos).
3. **Skriptsicherheit (Codelesen `ablauf.ps1`, `EmDosBox.psm1`, `pflichtprobe.ps1`):**
   - Ablaufdatei wird zeilenweise gegen die feste Liste `$known` geprüft, unbekannte Schritte werfen vorab; Argumente gehen nur an
     `Invoke-EmClick`, `Wait-EmScreen`, `Send-EmKey` (`taste`: `ToUInt16(…,16)`), `Start-Sleep`; kein `Invoke-Expression`, kein
     `& $arg`, keine Skriptblöcke aus Dateien.
   - `Start-EmGame` verlangt für den Spielstand `^[A-Za-z0-9_~-]{1,8}\.HOK$`; die erzeugte `em.conf` enthält nur feste Zeilen und
     Pfade aus `-OutDir`/`-GameData` (Befehle `mount`, `c:`, `em.exe`, `exit`). Argumentstring von `Start-Process` quotet den Pfad.
   - Schreiben nur unter `$OutDir` (`lauf<n>\C|D|bilder`, Protokoll, Bilder), Standard `%LOCALAPPDATA%\em-dosbox\<Zeit>`; `GameData`
     und `SaveGame` werden nur gelesen/kopiert.
   - DOSBox-Prozess wird im `finally` je Versuch beendet (auch bei `continue` und Fehler); bei verlorenem Fokus bricht der Lauf ab.

## 3. Ausgeführte Prüfungen und Erwartet-offen

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten | – | – | – (keine Daten, Gegenprobe auf Linux; Diff ohne C#) |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2956 | 0 | 720 |

Befehl: `source ~/claude-tools/env.sh && tools/pruefen.sh --schnell` (SDK 10.0.402, Build, Kommentarprüfung, Tests grün). Nur
`--schnell`: Diff enthält weder `tools/pruefen.sh` noch Testinfrastruktur. Originaldaten nicht geprüft.

Erwartet offen, **nur bestätigt, nicht geprüft:** Skript lief nur auf dem Windows-Rechner des Nutzers (Laufbeleg im PR/Bericht);
12 Testfehler unter Windows de-DE (9 aus #1191, 3 Spielordner-Tests mit Groß-/Kleinschreibung) liegen nicht im Diff; Punkte aus #1198.

**Akzeptierte `[APPROX]`:** Schluss „Managerliga spielt keine Rolle“ aus der Oberliga-Seite ohne Manager (Bericht, Restlücken) –
als Annahme gekennzeichnet, durch Bild `et_6` gestützt. Nicht geprüft (Annahmen): DOSBox-Laufverhalten, SHA-256-Angaben im
Referenz-README, Adresszuordnung em.exe.
