# Review PR #1330 – dosbox-verlauf Teil 3 (Runde 32)

Reviewer: Claude Sonnet 5.5, frische Sitzung (geplanter Lauf, unbeaufsichtigt), 17.12.2026. Geprüft: Base `ce7beede`, Head
`6ae721b15eaade962964ac0063b06cdf1d352895` (`git rev-parse HEAD` gleich, `git status --porcelain` leer). Kein Anteil an der
Implementierung.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein P0–P2. Die Abnahme R32-D4 = A ist in der Cloud nachgestellt: Remake-Seite 8 Tage in beiden
Modi 0 Felder, Zugfolge gleich den Mitschnitten. Das Original selbst (DOSBox) ist nicht neu gemessen, nur die abgelegten Daten
sind geprüft (Annahme unten). Nur P3.

## 2. Befunde

| ID | Stufe | Befund | Beleg |
|---|---|---|---|
| R-01 | P3 | Bericht Teil 3 „in `einzeln/` dazu `abgleich.md`“: die Dateien liegen je Tag in `einzeln/tagNN/abgleich.md`, `einzeln/` enthält nur `vergleich.txt` und die Tagesordner. | `find remake-ce7beede -name 'abgleich*'` (Referenz-Repo, Stand `19ad6a85`) |
| R-02 | P3 | Kopfzeile von `vergleich.txt` nennt „Remake 757acead“ (Stand der Arbeitskopie), der Bericht „main `ce7beede` (Skripte vom PR-Head)“. Beide Stände unterscheiden sich im Code nur in der Vorgabeuhr von `Verlauf.cs` (hier immer per `EM_VERLAUF_UHR` gesetzt) – ohne Einfluss, aber nicht aus der Ablage allein ablesbar. Kein Handlungsbedarf, nur beim Lesen beachten. | `git diff ce7beede..757acea --stat -- src` |
| R-03 | P3 (Verdacht) | V-02 „widerlegt“ beruht auf einer PowerShell-5.1-Probe, die nicht in der Ablage liegt (nur im Berichtstext). Der Code passt dazu (`tage-sichern.ps1` Z. 71–75 ruft ein Kindskript per `-File`; `Assert-EmStartValues` lässt leere Werte zu, Z. 434/438). In der Cloud nicht nachprüfbar (kein Windows). | siehe 3 (Annahmen) |

Keine Abweichung zwischen Bericht und Daten gefunden; keine Originaldaten im Code-Repo (Diff enthält nur Dateinamen als Text,
`gamedata/` ist ignoriert, `git ls-files` ohne `.hok`/`.vga`).

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh --schnell`** (Head, Originaldaten aus Referenz-Repo `19ad6a85`):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4895 | 0 | 0 |

Build (Warnungen = Fehler) und Kommentarprüfung grün; SDK 10.0.402. Die drei Läufe eines Erstreviews sind nicht nötig: der PR
ändert nur `tools/dosbox/**`, ein Szenario (eine Konstante) und Doku, keine Test-Infrastruktur.

**Gegenbeispiele (Cloud, Linux, `emtool` aus dem Head, Skript-Nachbau in Bash der Schleife von `verlauf-remake.ps1`; PowerShell
nicht vorhanden):** je Tag `verlauf-tag` mit `EM_VERLAUF_UHR=1993-09-10T08:00:10`, `EM_VERLAUF_SRAND=2`, Rundreise ohne Tag,
`emtool hok export`, `emtool hok diff` gegen `TAGkk.HOK` der Ablage.

| Prüfung | Ergebnis |
|---|---|
| Modus `einzeln`, Tag 1–8 (Ausgang FILE52, TAG01–TAG07) | je Tag `hok diff` rc 0, 0 Felder, Rundreise 0 |
| Modus `kette` (Ausgang = eigener Export des Vortags) | je Tag 0 Felder, Rundreise 0 |
| Rundreise TAG08 (ohne Tag) | „Keine Abweichung“, rc 0 |
| Zustände rand/lrandom nach Laden und nach Tag | alle 8 Tage gleich `original-zustand/zustand.txt` (z. B. Tag 8 `0xD6E88D67`, 1.539.095; Laden `0xB7F391E9`, 3.204.375) |
| `zuege-abgleich.py` frisches `zuege.txt` gegen `mitschnitt/tagNN/zuege-original.tsv.gz` | Tag 1–8: Gesamtfolge rand und lrandom gleich, „erste Abweichung: keine; Ergebnisse alle gleich“ |
| frisches `zuege.txt` gegen die Ablage `remake-ce7beede/einzeln/tagNN/zuege.txt.gz` | Inhalt gleich (nur BOM/Zeilenende der Datei verschieden) |
| Vorgabeuhr V-03: Szenario ohne `EM_VERLAUF_UHR` | Kopfzeile „Startuhr 1993-09-10T08:00:10 … Saat 747662412“, gleich dem Lauf mit gesetzter Uhr |

**Zahlen Teil 3 gegen Ablage (#60):** `vergleich.txt` (einzeln und kette) und Tabelle im Bericht stimmen in allen 8 Zeilen überein
(Datum, Zustände, 0/0/0). rand-Züge unabhängig aus den Zuständen über den Borland-LCG (`x·0x015A4E35+1`) nachgezählt:
1706, 2571, 1951, 1588, 1303, 1922, 1868, 1458 = Tabelle. lrandom-Zahlen und Summen je Bereich (z. B. Tag 1: 42+0+1213+175+274+1+1 = 1706
Remake; Original 42+49+1164+175+274+1+1) stimmen mit `abgleich.md`. „Modus einzeln und kette 0 Felder“ ist damit belegt (Ablage und
Nachstellen). Die Beschriftungsabweichung („ohne Bereich“ im Original, unter „Spieltag“ im Remake, Summe gleich) ist im
Bericht richtig als reine Protokollzuordnung dargestellt (49 + 1164 = 1213).

**#1296 V-01/V-03/V-02:**
- V-01 behoben: `Get-Key` (Stelle + Remake-Wert) in `verlauf-remake.ps1`. Gegenprobe in Python (Schlüssel alt/neu) an der Ablage
  von Teil 2 (`remake-f09a6b1b`): alt 271, 856, 286, 793, 454, 468, 324, 179; neu 271, 861, 289, 797, 457, 474, 327, 183;
  Unterschied 0, 5, 3, 4, 3, 6, 3, 4 – gleich dem Bericht. Rundreisezeilen je Tag 17, 129, 137, 144, 145, 132, 149, 152 wie Teil 2.
  Tonfall in Kommentar/Docs („mit demselben Remake-Wert“) passt zur Änderung.
- V-03 behoben: siehe Tabelle oben.
- V-02 widerlegt: Beleg schlüssig, Codepfad passend (R-03); die PS-5.1-Probe selbst nicht wiederholbar.

**Dateigrenzen (Spur `dosbox-verlauf`):** geändert `tools/dosbox/{README.md,verlauf-remake.ps1}`, `docs/analyse/dosbox-verlauf.md`,
`src/EishockeyManager.Tools/Scenarios/Verlauf.cs` (nur Vorgabeuhr = erlaubt „Szenario `verlauf-tag`, nur #1296 V-03“),
`docs/arbeitspakete.md` nur im eigenen Spurabschnitt. Keine gemeinsamen Dateien, keine Prozesshistorie in `src/**`.

**Akzeptierte `[APPROX]`:** keine neuen im PR. Vorhandenes `[APPROX]` in Teil 1 (Zeitunabhängigkeit der Werte) unverändert.

**Annahmen (nicht selbst geprüft):** (a) die Originalseite (Mitschnitte, Zustände, TAG01–08) ist wie abgelegt gemessen – nur
Konsistenz der Daten und SHA-Spalte in `verlauf.txt` gelesen, DOSBox läuft in der Cloud nicht; (b) PowerShell-5.1-Probe zu V-02;
(c) Laufzeit- und Skriptangaben der Windows-Sitzung.

**Erwartet offen (bestätigt):** DOSBox-Start aus einer Claude-Sitzung scheitert an der Windows-Vordergrundsperre („Fokus verloren“,
`Assert-EmFocus`; im Bericht dokumentiert, Hinweis für die Übergabe); R32-D4 Variante D (zweiter Verlauf mit Saisonwechsel)
folgt in Runde 33 – der Bericht nennt die Grenze (nur FILE52, Sept./Okt. 1993) selbst.
