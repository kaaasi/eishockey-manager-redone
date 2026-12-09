# Offene D-Einträge und Handbuchpunkte im Original (Runde 30, Spur `dosbox-d-reste`)

Stand 08.12.2026. Lokale Claude-Code-Session (Opus 5.5) auf JK-NUC6CAY, Windows 11 Pro, DOSBox Staging 0.83.1, DOS-Uhr
09/10/1993 08:00:10.

- **Werkzeug:** [tools/dosbox/ablauf.ps1](../../tools/dosbox/README.md) mit den Abläufen unter `tools/dosbox/ablaeufe/`. Neu sind
  der Schritt `sichern`, der Schalter `-OhneLaden` und der Ablauf `saisonwechsel-sichern`.
- **Belege:** Bilder und erzeugte Stände liegen nur im Referenz-Repo, Abschnitt „Runde 30, Spur dosbox-d-reste“ in
  `original/spielstaende/README.md`, gemergt mit kaaasi/eishockey-manager-referenz#52. Im Code-Repo liegen keine (Regel 2.1).
- **Vergleich mit dem Remake:** `emtool abgleich <vorher> <nachher> --gamedata gamedata`, also Original-Folgestand gegen den
  Remake-Lauf aus demselben Ausgangsstand.

## Ergebnis

| ID | Ergebnis | Klasse (Vorschlag) | Folge |
|---|---|---|---|
| A625 | Das Original führt im HOK keine Spielsperre; das Bit, das der Import bisher als Sperre deutete, ist eine Laufzeitmarke und beim Sichern immer 0 | X | `[APPROX]` kann zu `[ORIGINAL]` werden |
| A706 | **Abweichung:** Im Original sortiert der Saisonwechsel einen gelisteten Rückkehrer in den vollen Kader ein; der letzte Platz rutscht auf Platz 30. Im Remake wird der Rückkehrer vertragslos | V | #1215 |
| A1050 | Kaderlauf am Saisonwechsel: alle 10.871 deterministischen Felder gleich, abgesehen vom A706-Fall | X | – |
| A629 | Rückkehr am Leihende wie im Remake (LOTH geht an den Verleiher zurück) | X | – |
| A128, A131, A132, A630 | Talente der Computervereine: Pool und Kader am Saisonwechsel gleich, im Rahmen der Zufallsprüfung; nicht im Einzelnen nachgewiesen | E | – |
| A095 | nicht herstellbar mit vertretbarem Aufwand (siehe unten) | D bleibt | – |
| H-A9 | **Abweichung:** Im Original entfernt ein Rechtsklick auf **Porträt oder Wappenfeld** den Manager, der Rechtsklick auf den Namen nicht. Im Remake ist es umgekehrt | V | #1216 |
| H-A15 | Handbuch ungenau: Den Europacup spielt im Ein-Jahr-Spiel der Verein auf Vereinsindex 2, nicht der Managerverein. Das Remake macht es wie das Original | – | – |
| H-B15/H-D18 | Remake gleich Original: gesperrte Kacheln zeigen den Sternenhimmel, leere Felder den Fisch | – | – |
| H-C1 | **Abweichung:** Im Original ist die Schuld (Bankkredit) rot, im Remake immer Farbe 212. Den Fall „Guthaben grün“ konnte ich nicht herstellen | K | #1217 |
| H-D17 | **Abweichung:** Im Original ist DEUTSCHLAND in „Stärken Länderteams“ gelb, wenn man Bundestrainer ist. Im Remake sind nur Managervereine gelb | K | #1218 |
| H-A4, H-A13, H-A18 | nicht bearbeitet (nur Grafik, nicht ohne Zusatzaufwand) | – | – |
| Nebenbefund | Das Mittel der Pool-„Kondition“ (`Invariante.PoolMittel.Strain`) liegt nach dem Saisonwechsel im Original bei 146, im Remake bei 85–87. Ebenso beim echten Paar FILE77 → FILE78 | P3 | #1219 |

## A625 – Sperre im HOK

- **Ausgangsstand:** `FILE85.HOK`, unverändert.
- **Ablauf:** `spieltag-sichern` (Hauptmenü, „Tag weiter“, Tagesablauf als Film, Seitenfolge, `sichern nach_spieltag`).
- **Befehl:** `ablauf.ps1 -Ablauf spieltag-sichern -SaveGame …\FILE85.HOK`. Erzeugt `F85TAG.HOK` im Referenz-Repo.
- **Ergebnis:** In `em.exe` wird Bit 0 von Kaderplatz +0x09 an genau einer Stelle gesetzt (Datei 0x35C03) und an vier Stellen
  gelöscht (0x35796, 0x55164, 0x551E1, 0x07C73).
  - Scan aller 97 Stände im Referenz-Repo: Bit 0 ist nie gesetzt.
  - Nach dem Skript-Spieltag ist Bit 0 bei allen 54 belegten Plätzen 0.
  - Das Bit ist damit keine Sperre, die im Spielstand liegt. Dass der Import 0 setzt, entspricht dem Original.
- **Klasse:** X. Das `[APPROX]` in `Core/OriginalImport.cs` kann `[ORIGINAL]` werden, mit den Fundstellen oben. Ein Code-Issue
  ist nicht nötig.

## A706 – voller Kader mit gelistetem Spieler über den Saisonwechsel

- **Ausgangsstände:** aus `FILE77.HOK` gepatcht, mit einem Scratch-Werkzeug auf Grundlage von `OriginalSavePatcher.Encode`;
  die Prüfsummen sind gültig. Im Referenz-Repo als erzeugt gekennzeichnet.
  - **`A706.HOK`:** AUGSBURGER EV (Satz 1). Laufzeit 1 → 2 auf allen Plätzen, damit der Wechsel keine Verhandlungen öffnet.
    Freier Poolspieler SOLBACH auf Kaderplatz 28, damit sind 29 Plätze belegt. BURKHARD bleibt auf der Transferliste.
  - **`A706B.HOK`:** zusätzlich LOTH ohne Leihe, damit es beim Wechsel keinen Abgang gibt.
- **Ablauf:** `saisonwechsel-sichern` (Saisonende, Pokalfrage „Kein Gedanke“, `sichern nach_wechsel`). Erzeugt
  `A706N.HOK` und `A706BN.HOK`.
- **Ergebnis im Original:**
  - **Variante A:** LOTH geht an den Verleiher zurück. BURKHARD steht auf Platz 14, 29 Spieler. Auf Index 29 bleibt ein
    Rest des verschobenen Platzes stehen (Poolindex 0, Werte von SOLBACH).
  - **Variante B:** BURKHARD steht auf Platz 14, alle folgenden rücken eine Stelle nach hinten. SOLBACH steht auf Index 29,
    also auf dem 30. Platz eines Satzes mit 30 Plätzen (0x618 / 0x34 = 30).
  - Die Aufstellung (Kachel „Mannschaft“ → „Aufst.“) zeigt 30 Zeilen. Das Original kennt damit kurzzeitig 30 Spieler.
  - Bild: `dreste_a706b_aufstellung30.png`.
- **Remake** (`emtool abgleich A706B A706BN`): BURKHARD fehlt im Kader (`Core/Transfer.Listed.cs`: voller Kader → vertragslos).
  Die Rückennummern 15–29 sind um eins verschoben, `Invariante.PoolSpieler` 148 gegenüber 149.
  - Variante A: 31 Abweichungen, alle im Kader von Augsburg.
  - Variante B: 48 Abweichungen, ebenfalls alle im Kader von Augsburg.
- **Hinweis:** Der Import (`OriginalImport`) liest nur 29 Plätze, deshalb meldet der Abgleich SOLBACH als „fehlt im Original“.
  Für eine Umsetzung muss auch der Import den 30. Platz lesen.
- **Klasse:** V (Regel). Issue.

## A1050 – Kaderlauf am Saisonwechsel

- **Ausgangsstand und Ablauf:** `A706.HOK` (Variante A), Ablauf `saisonwechsel-sichern`, Ergebnis `A706N.HOK`.
- **Ergebnis:** `emtool abgleich A706 A706N`:
  - 49.768 Zeilen, davon 10.871 deterministische Felder.
  - Abweichungen gibt es nur bei Augsburg (A706-Fall), bei `PoolSpieler` und beim Mittel der Kondition (Nebenbefund).
  - Vertragsablauf, Computerkader und Poolschleife stimmen sonst überein.
- **Klasse:** X.

## A629 – Leihende

- **Ausgangsstand:** `A706.HOK` (Variante A, LOTH ist verliehen), Ergebnis `A706N.HOK`; derselbe Lauf wie bei A1050.

LOTH (Leihe von Manager 0) geht in Variante A am Saisonwechsel an EV LANDSHUT zurück, wie im Remake. Klasse X. Der
Export-Teil war schon erledigt.

## A128, A131, A132, A630 – Talente der Computervereine

- **Ausgangsstand:** derselbe Lauf wie bei A1050 (`A706.HOK` → `A706N.HOK`, `emtool abgleich A706 A706N`); es gab keinen eigenen Lauf.
  Zahlen zu „im Rahmen der Zufallsprüfung“ liegen nicht vor; die Aussage stützt sich nur auf den Abgleich ohne
  deterministische Abweichung bei Pool und Computerkader.
- **Ergebnis:** Pool und Computerkader nach dem Saisonwechsel weichen im Abgleich nicht deterministisch ab. Die Talentwerte
  sind zufallsabhängig und liegen innerhalb der Toleranz.
- **Grenze:** Alter, Talent und Namensbildung einzelner neuer Talente lassen sich ohne den Original-Zufall (P1, Runde 31)
  nicht Wert für Wert vergleichen.
- **Klasse:** E (Ergebnis gleich, Weg nicht belegt). Die Einzelprüfung gehört zu P1.

## A095 – Reihenwechsel mit vierter Reihe, Modus 2/3

Nicht herstellbar mit vertretbarem Aufwand.

- **Ausgangsstand:** keiner. Es gab keinen Lauf, weder mit Spielstand noch mit `-OhneLaden`.

- **Was der Beleg bräuchte:** ein Managerspiel mit vier besetzten Reihen und Reihenmodus 2 oder 3 sowie die Reihenzahl je
  Spielminute.
- **Warum es nicht geht:** Der Live-Bildschirm zeigt den Zähler nicht. `ablauf.ps1` kann während des Spiels keinen Speicher
  lesen, und ein Spielstand lässt sich nur im Hauptmenü sichern.
- **Weg:** Belegbar ist das erst mit dem Harness aus P2 (Runde 32, differentielle Tests gegen `EM.EXE`). D bleibt bis dahin.

## H-A9 – Manager in der Spielvorbereitung entfernen

- **Ausgangsstand:** ohne Spielstand (`-OhneLaden`). Manager angelegt mit erstem Kopf und Name „aa“.
- **Ablauf:** zwei Probeläufe, die Ablaufdateien liegen nur im Scratch.
  - Lauf 1: Rechtsklick aufs Porträt (25,60).
  - Lauf 2: Rechtsklick auf den Namen (90,50), danach Manager neu anlegen und Rechtsklick aufs Wappenfeld (157,60).
- **Ergebnis:**
  - Porträt: Manager entfernt.
  - Wappenfeld: Manager entfernt (bytegleich mit dem Bild nach dem Porträt-Klick).
  - Name: Der Manager bleibt (bytegleich mit dem angelegten Zustand).
  - Das Handbuch S. 12 stimmt also.
  - Bilder: `dreste_ha9_*.png`.
- **Remake:** `SetupScreen.cs:150` entfernt nur per Rechtsklick auf `NameArea`.
- **Klasse:** V. Issue.

## H-A15 – Europacup im Ein-Jahr-Spiel

- **Ausgangsstand:** keiner (kein eigener Lauf). Geprüft wurden `em.exe` und die vorhandenen Stände im Referenz-Repo.
- **Beleg ohne eigenen Lauf:**
  - `em.exe` 0x29D28–0x29D7F tauscht den Managerverein auf Startplatz 0.
  - Der EC-Teilnehmer ist fest Vereinsindex 2 (0x346D5), nicht Startplatz 0.
  - In allen geprüften Ständen und auf der Saisonende-Seite (`dreste_a706_wechsel_2.png`) ist DÜSSELDORFER EG Meister und
    nimmt am Europapokal teil.
- **Ergebnis:** Der Managerverein nimmt nicht teil. Das Handbuch S. 13 ist ungenau.
- **Remake:** gleich (`Core/CupsEurope.cs:14`). Kein Issue.

## H-B15 / H-D18 – Kacheln im WM-Modus

- **Ausgangsstand:** `FILE80.HOK` (Bundestrainer DEUTSCHLAND).
- **Ablauf:** Probe „Kacheln“, große Kacheln 0–7 nacheinander.
- **Ergebnis:** Gesperrte Kacheln zeigen den Sternenhimmel kb\3 (157|203), unbelegte Felder den Fisch. Das Remake zeigt
  dasselbe (`MenuTiles.cs`, `NationalMenu.cs`).
- **Bilder:** `dreste_f80_kachel0…7.png`. Kein Issue.

## H-C1 – Farbe der Kreditkästen

- **Ausgangsstand:** `FILE08.HOK` (Bankkredit 701.000 DM).
- **Ergebnis:** Manager → Finanzen zeigt „−701.000 DM“ und „−28.040 DM/M.“ in Rot (`dreste_f08_finanzen.png`).
- **Remake:** zeichnet die Beschriftung immer in Farbe 212 (`FinanceScreen.cs:628-641`).
- **Nicht belegt:** Grün für ein Guthaben. Kein Stand hat ein Guthaben beim Kreditpartner, und ein Kredit an einen anderen
  Manager braucht zwei Manager plus Verhandlung.
- **Klasse:** K. Issue nur für Rot.

## H-D17 – Deutschland gelb in „Stärken“

- **Ausgangsstand:** `FILE80.HOK`.
- **Ergebnis:** In „Stärken“ → „Stärken Länderteams“ ist die Zeile „7. DEUTSCHLAND“ gelb (`dreste_f80_staerken_wm.png`).
- **Remake:** färbt nur Managervereine gelb (`StrengthScreen.cs:138`, `:152`).
- **Klasse:** K. Issue.

## Nebenbefund – Mittel der Kondition im Pool

- **Befund:** `Invariante.PoolMittel.Strain` liegt nach dem Saisonwechsel im Original bei 146,3, im Remake bei 85–87.
  Die Toleranz beträgt ±8.
- **Andere Stände:** Dieselbe Lücke zeigt das echte Paar FILE77 → FILE78 (Nutzeraufnahme), sie hängt also nicht an den
  gepatchten Ständen.
- **Vermutung:** Das Remake setzt die Kondition der Poolspieler am Wechsel anders zurück.
- **Einstufung:** P3. Issue.

## Werkzeug

- **Schritt `sichern NAME`:** Hauptmenü → „Laden/Sichern“ → Platz D → „Ach bitte!“. Danach wird die Datei aus dem
  DOSBox-Laufwerk nach `<OutDir>\NAME.HOK` kopiert.
- **Robustheit:** Nach Spielen und dem Tagesablauf geht der erste Klick oft verloren. Deshalb wiederholt der Schritt Kachel
  und Knopf bis zu fünfmal, bis der Dialog offen ist, und `film` eicht danach die Maus neu.
- **Schalter `-OhneLaden`:** startet bis zur Spielvorbereitung, ohne einen Stand zu laden (für die Spielvorbereitung).
- **Ablauf `saisonwechsel-sichern`:** setzt Laufzeiten ≥ 2 voraus, weil der Ablauf keine Verhandlungen bedient.
