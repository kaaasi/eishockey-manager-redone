# Review PR #1243 – Plan Nachtrag 6, Spur `pixel-darstellung`
Base `1cc59b3` · Head `958fe13991672b92aa0061b87bb47afb0d32e140` · Reviewer: Claude Sonnet 5.5 (frische Sitzung) · nur Codelesen/Doku, kein Build. 
## 1. Merge-Empfehlung
**Ja**, mit zwei kleinen Nachbesserungen vor dem Spurstart (P2-1, P2-2; kein Blocker für den Plan-PR). Nur Doku (`docs/arbeitspakete.md`, +19 Zeilen);
Head-Diff geprüft (`git diff 1cc59b3 958fe13`). Erwartet offen bestätigt: #1235–#1240 sind alle `open`, der Plan fasst sie nicht an (E4 = B).

## 2. Befunde
- **P2-1 Dateigrenzen unvollständig.** „Dateien“ nennt `Widgets.cs` als einzige gemeinsame Datei „nur für #1231/#1233“. Die Infoleiste (#1231)
  steht aber in `src/EishockeyManager.UI/Screens/MainMenuScreen.cs:328` (`DrawInfoBar`) – nach `AGENTS.md` §2 Nr. 5 ebenfalls gemeinsame Datei
  (minimal, Begründung im PR). #1232 vermutet die Ursache in `Surface.TextRight`/`TextCentered` (`src/EishockeyManager.UI/Surface.cs:91,94`);
  `Surface.cs` fehlt in den Dateigrenzen. Folge: Spur müsste entweder gegen die Grenzen verstoßen oder anhalten. Vorschlag: `MainMenuScreen.cs` (nur #1231)
  und `Surface.cs` (nur #1232, Wirkung auf alle Bildschirme) ergänzen; `Widgets.cs` nur für #1233.
- **P2-2 Breite Wirkung gemeinsamer Bausteine nicht benannt.** `Widgets.Button` (Zeile 70) wird von rund 20 Bildschirmen genutzt (u. a. Finanzen,
  Werbung, Laden/Sichern, Verträge, Transfer); `TextRight`/`TextCentered` von fast allen. Die Abnahme „keine neue Abweichung in bisher gleichen Bildern“
  fängt das nur für die 8 pixelgleichen Bilder; für Bilder mit Restabweichung (z. B. `pixel_finanzen`, `pixel_transfer`) fehlt die Vorgabe, dass sich die
  Pixelzahl nicht erhöht. Vorschlag: „Pixelzahl keines Bildes steigt gegenüber `docs/analyse/dosbox-pixel.md`, Tabelle vollständig vorher/nachher“.
- **P3-1 Verhaltensänderungen in #1241.** „und tschüß“ (Kachelreihe bleibt stehen, Remake wählt Kachel 7) und Laden/Sichern („.“/„..“ fehlen) sind Verhalten,
  nicht Darstellung; `zusammenarbeit.md` §5 verlangt dafür Vorlage an den Nutzer. Plan sagt dazu nichts. Vorschlag: im Plan als „vorlegen, nicht still umsetzen“ vermerken.
- **P3-2 Zusätze zur Übernahmefähigkeit (`zusammenarbeit.md` §2).** Nicht genannt: Zugriff auf das Referenz-Repo/Spielstände für den Lauf (Bilder `pixel_*.png`,
  Referenz-PR #53; `add_repo` fehlt in geplanten Läufen meist, `CLAUDE.md`), Base-SHA (entsteht erst beim Spurstart, ok), Aussage zur Mehrsaisonprobe (hier
  „entfällt“ – eine Zeile genügt). `tools/pixelvergleich.py` und `PixelAbgleich.cs` sind als Grundlage genannt, aber nicht in den Dateigrenzen (wohl nur lesen/erweitern?).

## 3. Geprüft
Übernahmefähig nach `zusammenarbeit.md` §2 – Ziel/Befundnummern ✔ (#1231–#1234, #1241), Abnahme mit rotem Test zuerst ✔, Branch `paket/pixel-darstellung` ✔,
Abhängigkeit `dosbox-pixel` ✔ (#1230 gemergt), Modell Opus 5.5/Erstreview Sonnet 5.5 ✔ (Tabellenzeile = Abschnitt), Läufe/Teile (≤ 3) ✔, Status „Go Nutzer“ ✔.
Zuordnung zum Bericht stimmt: #1231 ↔ Hauptmenü/Kacheln/Saisonende-Infoleiste, #1232 ↔ Aufstellung/Verträge/Transfer/Paarungen/Spieltag 1–3, #1233 ↔
Tabellen/Stärken/Spieler/Taktik, #1234 ↔ Tabellen 1./2./Oberliga und Spieltag 4–6 (`docs/analyse/dosbox-pixel.md` Zeilen 40–76). Die Korrektur der Zählung
(Bericht Zeile 83 „8 Bilder“ → „5 plus 1 Bild mit 1 Pixel“, Review #1242) ist in „Dateien“ vorgesehen. Dateiverweise existieren (`Widgets.cs`,
`PixelAbgleich.cs`, `tools/pixelvergleich.py`). Teil 1 „Bausteine zuerst“ ist sinnvoll, Teil 3 ist ein Sammelposten und bleibt klein.
Nicht ausgeführt: Build, `tools/pruefen.sh` (entfallen). Annahmen: Aussagen zu Überschneidungen mit #1237/#1235 nur aus Issue-Texten gelesen; keine `[APPROX]` berührt.
