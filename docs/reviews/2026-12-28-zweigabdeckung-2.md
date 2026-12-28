# Review PR #1502 – Zweigabdeckung, Bildschirme mit Regeln (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung) · Base `e9f00f57f3d1972dcb0aa69b940d60b465cbe014` · Head `360a3f522995ea34273c1bcc5b6136cf1c84af4b` · Checkout nachgewiesen (`git rev-parse HEAD`, `git status --porcelain` leer).

## 1. Merge-Empfehlung: **ja**

Reine Analyse, `src/**` unverändert. Z-44 bis Z-48 sind alle **bestätigt**, jeder am Original nachgebildet (auch Z-48) und im Remake mit eigenen Wegwerftests gezeigt.
Die 680 Zweige stimmen mit einem eigenen Zähler überein, die blinde Stichprobe fand keinen übersehenen Unterschied. Außerhalb der Stichprobe ist eine Begründung falsch (P3-1): Dahinter
steckt ein kleiner, bisher nicht gelisteter Unterschied im Verhandlungsfenster. Er sollte mit Z-45 umgesetzt werden, hält den Merge aber nicht auf.
Der rote Test gehört nicht zu diesem PR (Teil 3); laut Leitstelle wartet der Merge auf den Fixlauf zu #1493.

### Urteil je Fund

„Original“ = die Bytes der genannten Funktion im Emulator (`emu16.py`, eigene Aufbauten), Anzeige, Maus, Spielerwert und Zufall ersetzt. „Remake“ = Wegwerftests mit Originaldaten am Head.

| Fund | Urteil | Original (Nachbildung) | Remake | Einstufung |
|---|---|---|---|---|
| Z-44 | **bestätigt** | 0x4A1DB ganz, +0x18 = 102: Klick auf Laufzeit und Gehalt gibt an Tag 100 und 232 nur die Meldung, ab Tag 233 frei. „Mach' ich!“ nimmt 2 Jahre zum alten Gehalt an | 20 Spieler mit Angebot über 2 Jahre: 0 gesperrt, 20-mal 4 Jahre angenommen | P2 richtig |
| Z-45 | **bestätigt** | 2 Jahre, 9.000 Drittel; Gehaltsfeld leer, 3.000 DM oder 3.500 DM: angenommen, 0x49A3B nicht gefragt, kein Zufall. 9.001 Drittel und leeres Feld: angenommen | je 500 Verhandlungen: leer oder gleicher Betrag 500-mal gewürfelt, **424 abgelehnt und gesperrt**; mit Drittelrest **500 von 500** abgelehnt | P2 richtig, zuerst umsetzen |
| Z-46 | **bestätigt** | 0x4710E bis 0x47B19, Verhandlung scheitert: Marktplatz +0x1A = 0x81, neuer Kaderplatz wieder frei; beim Kauf von einem Manager bleibt +0x1A = 0 | dreimal nacheinander geboten und gescheitert: `RejectedBy` = 0, nie gesperrt | P2 richtig |
| Z-47 | **bestätigt** | 0x40D8D bis 0x40806, Kennwert 1: +0x0A = 0 → beide Tasten ohne Wirkung; +0x0A = 1 und ohne Reihe → beide Tasten stellen auf; Kennwert 0 (Gegenprobe): die linke Taste stellt auch +0x0A = 0 auf | nicht eingesetzter Stürmer, im Spiel links wie rechts: `Assigned`, danach eingesetzt (19 → 20) | P2 richtig |
| Z-48 | **bestätigt**, bisher nur gelesen | siehe unten | 29 Mann, Gebot 10 % (Kauf und Leihe): `SquadFull`, kein Wurf, keine Sperre; gutes Gebot ohne Geld: ebenfalls `SquadFull` | P2 richtig |

**Z-48 im Einzelnen** (0x4710E mit echtem 0x4991D und 0x42CB1, Kader 29, Preis 300.000 DM):

| Fall | Würfe | Meldung | Sperre |
|---|---|---|---|
| Gebot 30.000 DM (Kauf), 10.000 DM (Leihe) | random(75, 85) | „Ihr Angebot wurde abgelehnt.“ | ja (0x81) |
| Gebot 300.000 DM | (75, 85), (110, 130), (70, 120) | „Schon 29 Mann im Team.“ | nein |
| Gebot 300.000 DM, kein Geld | dieselben drei | „Sie haben nicht genug Geld !“ | nein |
| Verkäufer ist ein Manager, er sagt ja | keine | erst die Frage an ihn, dann „Schon 29 Mann im Team.“ | nein |
| Verkäufer ist ein Manager, er sagt nein | keine | „Ihr Angebot wurde abgelehnt.“ | ja (0x81) |

### Hinweise für die Umsetzung (Plan-Nachtrag #1503, `funde-vertrag` und `funde-spiel`)

- **Z-44 nur zusammen mit Z-07.** Das Öffnen löscht das Angebot (+0x18 = 0, auch nach „Abbruch“, nachgebildet). Die Sperre gilt also nur für dieses eine Öffnen; beim nächsten Mal ist frei
  verhandelbar. Z-44 allein würde den Spieler im Remake dauerhaft sperren. Der Plan führt beide im selben Teil.
- **Z-45:** „gleiches Gehalt“ heißt gleich in Dritteln. Wer bei 9.001 Dritteln die angezeigten 3.000 DM **eintippt**, bietet weniger und wird auch im Original abgelehnt (nachgebildet). Die Abnahme
  „500 Verhandlungen mit gleichem Gehalt, alle angenommen“ gilt daher für die leere Eingabe immer, für den getippten Betrag nur ohne Drittelrest.
- **Z-48:** Nach „Schon 29 Mann im Team.“ folgt kein „Der Transfer findet nicht statt.“ (0x47A42). Auch die Frage an den verkaufenden Manager kommt vor der Kaderprüfung.
- **Z-47:** Wer im Spiel vom Platz genommen wird, bleibt eingesetzt und lässt sich wieder aufstellen (0x4115F, nachgebildet). Nur Spieler ohne +0x0A sind ausgeschlossen.

## 2. Befunde

P0, P1, P2 am PR: keine.

**P3-1 – Verhandlung: Eingabe „0“ ist möglich, sechs Zweige sind falsch begründet, der Unterschied fehlt in der Liste.**
[zweigabdeckung.csv](https://github.com/kaaasi/eishockey-manager-redone/blob/360a3f522995ea34273c1bcc5b6136cf1c84af4b/docs/analyse/zweigabdeckung.csv), Zeilen 0x4AC00, 0x4AC08, 0x4AC10, 0x4AC18, 0x4AC45, 0x4AC5D: „ohne Wirkung“, weil
Laufzeit und Gehalt „nie 0“ seien. Das stimmt nicht: Die Zahleneingabe 0x0BAFB liefert für „0“ den Wert 0 mit nicht leerem Text (nachgebildet), und die leere Eingabe ist ein anderer Weg
(0x4A806, 0x4AA5A). Das Bild `file76_11` (A117) zeigt „0 DM“ im Feld. Bei „Mach' ich!“ ersetzt das Original die 0 durch den bisherigen Wert:

| Eingabe (Vertrag 2 Jahre, 9.000 Drittel) | Original (0x4A1DB nachgebildet) | Remake (Wegwerftest) |
|---|---|---|
| Gehalt „0“ | 0x49A3B entscheidet über 2 Jahre und **9.000** Drittel, eine Annahme lässt den Vertrag unverändert | Dialog gibt 1 DM weiter: 500 von 500 abgelehnt und gesperrt |
| Laufzeit „0“ | **angenommen**: 2 Jahre, Gehalt = Forderung (9.090 Drittel) | als 1 Jahr gewertet: „So dumm ist …“, 20 von 20 abgelehnt und gesperrt (auch bei 3 Jahren) |
| Laufzeit „0“, dann Gehalt „0“ | sofort angenommen, unverändert | nicht geprüft |

Damit ist auch der Kommentar in [ContractDialog.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/360a3f522995ea34273c1bcc5b6136cf1c84af4b/src/EishockeyManager.UI/Screens/Team/ContractDialog.cs) (`CommitEdit`: „Ergebnis gleich: … abgelehnt“) falsch: Mit dem bisherigen Gehalt
nimmt 0x49A3B manchmal an (im Remake bei gleichem Gehalt 76 von 500). Einstufung als Fund: P3, seltene Eingabe. Vorschlag: eigene Nummer oder Zusatz zu Z-49, Umsetzung mit Z-45
in `funde-vertrag` (dieselben Stellen `CommitEdit` und `Contracts.Decide`).

**Erwartet offen, bestätigt:** 2.557 Zweige der übrigen 165 Funktionen (5.935 − 3.378); der rote Test aus dem Auftrag (Teil 3).

## 3. Ausgeführte Prüfungen

**Blinde Stichprobe, 40 Zweige** (`random.Random(1502)`, je Funktion 6 „umgesetzt“ und 2 andere, ohne Schleifen; Klasse vor dem eigenen Urteil verdeckt. Die Fundliste des Berichts war mir bekannt,
die Treffer bei „fehlt“ sind deshalb nicht blind):

| Funktion | gleiche Klasse | nur Wahl der Klasse | übersehener Unterschied |
|---|---:|---:|---:|
| 0x4A1DB Vertragsverhandlung | 8 | 0 | 0 |
| 0x465F1 Transferliste | 8 | 0 | 0 |
| 0x40364 Aufstellung | 7 | 1 (0x40E0B) | 0 |
| 0x28165 Spielvorbereitung | 7 | 1 (0x29180) | 0 |
| 0x58A57 Finanzen | 7 | 1 (0x59154) | 0 |
| **Summe** | **37 (92,5 %)** | **3** | **0** |

Bei 0x40E0B und 0x59154 ist die CSV genauer als mein Urteil (dort „bewusst anders“ statt „umgesetzt“), 0x29180 ist nur Zeichnen. Alle 30 „umgesetzten“ Zweige sind auch nach meiner Lesart nicht „fehlt“.
Grenze: Beide Seiten gelesen, nicht im Lauf verglichen. P3-1 liegt außerhalb der Stichprobe und zeigt, dass einzelne Fehler bleiben.

**Werkzeug und Inhalt:**
- `zweige.py gamedata/em.exe pruefen` → Rückgabe 0, Tabelle wie im PR; `liste` bytegleich mit der eingecheckten CSV.
- Eigener Zähler (capstone, Verfolgung ab Funktionsanfang): 194, 153, 94, 72, 167 = **680**, je Funktion dieselben Adressen.
- Originalinhalte: CSV, Bericht und `themen.tsv` enthalten nur Adressen, eigene Worte und einzelne Beschriftungen, kein Listing und keine Bytes.
- Diff: fünf Dateien, nur `docs/**` und `tools/reverse-engineering/zweige/**`; `docs/arbeitspakete.md` nur eigener Status. P3-1 bis P3-3 aus #1498 sind eingearbeitet. CI auf dem Head grün.

**Tests am Head** (`tools/pruefen.sh --schnell`, laut Auftrag genügend):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5644 | **1** | 0 |

Rot ist nur `HokNachrichtenDatumTests.Export_WithoutImportedBlock_WritesSameRecords_AllOriginalSaves` (wie erwartet), betroffen sind `verlauf/file73` TAG09, 10, 11, 14 und 15: Dem exportierten Text der
Stadionmeldung fehlt das letzte Zeichen (109 statt 110). Gegenprobe mit denselben Binärdateien, nur die vier Tests der Klasse: Referenz-Stand `4ffe8909` **4 von 4 grün**, heutiger Stand `95ecd36` 3 von 4.
Der PR ändert kein `src/**` und verursacht ihn nicht.

Wegwerftests und Emulatorskripte lagen in einem eigenen Arbeitsbaum bzw. außerhalb des Repos und sind nicht eingecheckt.
**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Der Spielerwert ist in den Nachbildungen fest vorgegeben; geprüft ist die Entscheidung der jeweiligen Funktion, nicht ein ganzer Ablauf im Original.
