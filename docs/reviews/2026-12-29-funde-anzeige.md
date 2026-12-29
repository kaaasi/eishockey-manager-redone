# Review: Spur `funde-anzeige` (PR #1515, Runde 35)

Erstreview, 29.12.2026, Claude Opus 5.6 (frische Sitzung ohne Anteil an der Umsetzung).
Base `ef494ec1f37ead7b38a662d21995b9368a766e36`, Head `fae846591521216dccd3b6a89bf3e893b4f71ea2` (`git rev-parse HEAD` gleich, Arbeitsbaum sauber).

## 1. Merge-Empfehlung

**Ja** für Head `fae846591521216dccd3b6a89bf3e893b4f71ea2`. ZS-01 bis ZS-03 sind behoben, die geprüften Fundstellen stimmen mit em.exe überein, alle drei
Läufe sind wie verlangt. Kein P0, P1 oder P2; sechs P3, davon einer nur Verdacht.

## 2. Befunde

Die Proben sind Tests in einer Kopie des Heads (`ScreenDriver`, Originaldaten).

### FA-01 (P3): Beide Maustasten im selben Bild verkaufen einen Spieler, obwohl der Rechtsklick nur Daten zeigen soll

[`TransferScreen.cs`, Zeile 193](https://github.com/kaaasi/eishockey-manager-redone/blob/fae846591521216dccd3b6a89bf3e893b4f71ea2/src/EishockeyManager.UI/Screens/Team/TransferScreen.cs#L193):
Nach einem erfolgreichen `ShowPlayerData` fehlt der Rücksprung, die Auswertung des Linksklicks läuft weiter. Weil der Verkauf keine Rückfrage mehr hat,
wirkt das sofort. Probe: `RightClick` und `LeftClick` zugleich auf (60 | 41) im eigenen Kader. Ergebnis: Kader 25 → 24, der Spieler steht auf der
Transferliste, das Datenfenster ist offen. In der Base verließ der Rechtsklick den Bildschirm vorher. Zurückholen geht mit einem Klick auf den Eintrag.
Vorschlag: nach dem Rechtsklick immer zurückkehren.

### FA-02 (P3): Spielvorbereitung: „nur Weltkugel“ mit Manager in Zeile 2 kann „Los jetzt!“ stumm sperren

[`SetupScreen.cs`, Zeile 243](https://github.com/kaaasi/eishockey-manager-redone/blob/fae846591521216dccd3b6a89bf3e893b4f71ea2/src/EishockeyManager.UI/Screens/SetupScreen.cs#L243)
und Zeile 328. Seit Zeilen leer bleiben dürfen, kann der einzige Manager in Zeile 2 stehen. Probe: Zeile 2 anlegen („Zweiter“), Modus „nur Weltkugel“, Klick
auf dessen Namen, Esc, Enter. Der Klick wirkt wie im Original auf Zeile 1, legt dort aber einen Manager ohne Namen und Kopf an, der nach Esc bleibt
(`/-1,Zweiter/4`). „Los jetzt!“ tut danach nichts und meldet nichts. Das Original überspringt Zeilen ohne Namen (Datei 0x296AA–0x296B1). Abhilfe für den
Spieler: Rechtsklick auf ein Kopffeld. Derselbe Rest startet im vollen Modus als „Manager 1“ mit; das Anlegen bei Esc ist älter als dieser PR.
Vorschlag: Zeile wieder leeren, wenn die Kopfwahl ohne Kopf endet.

### FA-03 (P3): Entfernter Datenträger des gezeigten Laufwerks: leere Liste ohne Meldung

[`SaveLoadScreen.cs`, Zeile 257](https://github.com/kaaasi/eishockey-manager-redone/blob/fae846591521216dccd3b6a89bf3e893b4f71ea2/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L257):
Die Zugriffsprüfung steht nur im Zweig für einen Laufwerkswechsel. Probe: Laufwerk „E:“ (Ersatzordner) öffnen, Ordner löschen, „E:“ noch einmal klicken.
Ergebnis: nur „.“ und „..“, keine Meldung; ebenso nach Klick auf „.“. Der Kommentar der Funktion verspricht für „keinen Datenträger“ eine Meldung.
Beim Wechsel von einem anderen Laufwerk kommt sie. Verloren geht nichts.

### FA-04 (P3): „LÖSCHEN“ meint eine andere Datei als „FILENAME“

[`SaveLoadScreen.cs`, Zeile 549](https://github.com/kaaasi/eishockey-manager-redone/blob/fae846591521216dccd3b6a89bf3e893b4f71ea2/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L549):
Das Feld zeigt jetzt die Endung, `AskDelete` beachtet sie nicht. Probe im Laden-Dialog mit `SPIEL.HOK` und `SPIEL.ems`: `SPIEL.HOK` anklicken, „LÖSCHEN“.
Ergebnis: Im Feld steht `SPIEL.HOK`, die Rückfrage gilt `SPIEL.EMS`, und „Mach schon!“ würde diese löschen. Mit `NUR.HOK` allein geschieht nichts, ohne
Hinweis. Die Rückfrage nennt den richtigen Namen, deshalb nur P3. Vorschlag: bei `.HOK` im Feld nicht das `.ems` anbieten.

### FA-05 (P3): Testlücken bei richtigem Verhalten

Diese Mutationen blieben im gefilterten Lauf grün (Filter in Teil 3):

| Mutation | Was fehlt |
|---|---|
| `Post`: Meldung am Saisonende auch bei vollem Nachrichtenspeicher | Fall „Speicher voll“ mit `showNow` |
| `NewsBar.Open` setzt nicht auf den ersten Satz | Blättern, schließen, wieder öffnen |
| `NewsBar.Closes` mit `<=` statt `<` | Klick auf y 201 |
| `ChangeDrive` ohne `_selected = -1` | Auswahl vor dem Laufwerkswechsel |
| `UpdateAmount` ohne Ausnahme für Vertragslose | leeres Gebot auf einen vertragslosen Spieler |
| `OpenPlayerData` ohne `SameClub = false` | Marktspieler, dessen Herkunft der eigene Verein ist |
| `WriteAtomic` löscht die Zwischendatei immer | nicht herstellbar (GUID im Namen), im PR genannt |

### FA-06 (P3, Verdacht): Unvollständiges Schreiben wird nicht erkannt

[`SaveFiles.cs`, Zeile 241](https://github.com/kaaasi/eishockey-manager-redone/blob/fae846591521216dccd3b6a89bf3e893b4f71ea2/src/EishockeyManager.UI/Screens/SaveLoad/SaveFiles.cs#L241):
Unter Wine 9.0 auf einem vollen Datenträger (64 KiB) endet „Sichern“ ohne Meldung, `D:\VOLL.ems` hat 65.536 statt 3.518.135 Byte. Wine meldet das
Teilschreiben als Erfolg. Echtes Windows sollte dort einen Fehler liefern; das ist hier nicht prüfbar. Unter Linux kommt die Meldung, die alte Datei bleibt.
Vorschlag: Länge der Zwischendatei vor dem Verschieben vergleichen oder den Fall in die Probe des Nutzers aufnehmen.

**Bestätigt offen, keine neuen Befunde:** echtes Windows nicht ausgeführt (Probe des Nutzers vor 0.91); Z-38, Z-54 und der Klick auf (0 | 0) aus Z-50 fehlen
bewusst, alle drei Stellen tragen `[ABWEICHUNG]`. Die Unterschiede (a) bis (h) und die Frage zum Kopf unter „Weltmeister – Wer weiß...“ stehen in der Übergabe.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh`, alle drei Läufe auf dem Head, SDK 10.0.402, Ergebnis „bestanden“; keine unzuverlässigen Tests gesehen. CI auf dem Head grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5938 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3642 | 0 | 1085 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3643 | 2295 | 0 |

**Gegenbeispiele:** ZS-01: `PROBE.ems.tmp` bleibt 5 Byte, `ziel.txt` 7 Byte, `LINK.ems` ist eine eigene Datei. ZS-02: Meldung, Ordner `x` entsteht nicht
neu. ZS-03: alle fünf Mutationen jetzt rot.

**Mutationen:** 80 Rückschaltungen, 72 rot, 8 grün: sieben in FA-05, eine gleichwertig („eine Saison“ gibt es nur mit der Bundesliga). 46 davon liefen vorab auf `b2c2eebb` (Teile 1 bis 4), die übrigen 34 auf dem Head, darunter fünf
Wiederholungen. `git range-diff` zeigt für diese Teile nur Anpassungen an #1513. Filter: die neuen und angepassten Testklassen, nicht die ganze Suite.

**Laden/Sichern unter Linux** (Rechte über `setfsuid`, Laufwerke als Ordner): fehlendes Laufwerk → Meldung, Verzeichnis bleibt. Rechte 000, 111, 333 → „Kein
Zugriff“; 444, 555 → Liste, Sichern meldet den Fehler, Datei unverändert. Voller Datenträger, neu und nach „Ja“: Meldung, alte Datei und fremde `.tmp`
unverändert, keine Zwischendatei. Abdruck des Spielzustands nach allen Laufwerkswechseln gleich.

**Laden/Sichern unter Wine 9.0** (Kern und Oberfläche des Heads, Windows-Laufzeit aus Release v0.9; Ersatz, kein Nachweis für echtes Windows): A:, B:, G: fehlen,
E: ohne Ziel → Meldung. C:, D:, F: wechseln und merken sich je Laufwerk das Verzeichnis. Schreibgeschützte und gesperrte Datei: Rückfrage, dann Meldung, Inhalt gleich.

**Transferliste:** Rechtsklick auf 5.120 Stellen (Raster 5 × 3): kein Kauf- oder Leihfenster, 3.148-mal Spielerdaten, 1.972-mal verlassen, Abdruck gleich.

**Saisonende über mehrere Wechsel:** je drei Wechsel mit 4, 2, 3 Managern und „nur Weltkugel“ (Startwerte 1, 2, 4, 3), kein Hänger. Alle 7 Meldungen wurden gezeigt,
keine stand im Posteingang; bei „nur Weltkugel“ kam kein Fenster.

**em.exe, am Disassembly gelesen:** Leiste 0x4B7F6–0x4B9A5, Kennzeichen 0x45270–0x45291, Tagesgegner 0x44F0E–0x44FB7, Symbol 0x450A7–0x450ED, Titelfenster
0x4C994–0x4CBBF, Rangliste 0x26ADA–0x26BFB, WM 0x30E8E–0x3100D und 0x2FA4A–0x2FACC, Laufwerke 0x5E70C–0x5E817, Transferliste 0x46A97–0x46E0B, Verhandlung
0x4A636–0x4A770, Aufstellung 0x40951, Spielvorbereitung 0x289A3–0x28A1E, 0x2924E–0x2927B, 0x293EC–0x29455, 0x2969B–0x297C7. Keine Abweichung zum PR gefunden.
`finanzen_betrag.py` ausgeführt: Der alte Betrag wirkt nicht mehr; der Klick auf die fünfte Aktie endet im Original mit einer Division durch 0.

**Bildvergleich** (`tools/pixelvergleich.py`, Base gegen Head): `pixel_laden` 1055 → 337, `pixel_sichern` 1055 → 430; alle übrigen Bilder von `pixel-file85` und
`pixel-a706-saisonende` unverändert. Von Auge: Titelfenster gegen `folge23_02259` und `folge13_01556`, Kauffenster gegen `file40_08` (es fehlt nur die bekannte
Herkunftszeile), leerer Haken gegen `dosbox/nur-weltkugel/03`.

**Nummernliste im PR:** vollständig gegen `docs/arbeitspakete.md`, Teile 1 bis 7. **Angepasste ältere Tests (R15-E2):** durch die genannten Fundstellen begründet, keine
Prüfung ersatzlos abgeschwächt; der Text aus `TransferTests` wird jetzt in `TransferListKlicksTests` geprüft. Kern ohne neues Zustandsfeld.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** echtes Windows verhält sich bei Laufwerken ohne Datenträger wie Wine.
