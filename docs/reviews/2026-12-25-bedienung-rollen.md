# Erstreview PR #1466 – Spur `bedienung-rollen`

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 25./26.12.2026.

- Base `691aee6ff92fa2b96d70c8475ffe8e1c36f37b42` (= `main`), Head `15f5511fcfc29c384ea92381dea1a74e5b298cd5` (= Head des PR und der Übergabe;
  Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `4ffe890`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Ja** für Head `15f5511`. Die Lesart der Option „Scrolling“ stimmt mit den Originalbytes überein. Endstände sind mit und ohne Rollen gleich, der
Verlauf ist unverändert, und beide Ursachen von #1464 sind belegt und behoben. Kein P0, P1 oder P2; drei P3.

## 2. Befunde

### BR-01 (P3) – Bandenwerbung: Klick während der Bewegung wirkt anders als im Original, der Kommentar sagt `[ORIGINAL]`

[`ValueRoll`](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/src/EishockeyManager.UI/ValueRoll.cs#L14-L15) beschreibt für alle Aufrufer: Ein Klick während der Bewegung „wirkt danach an der
Stelle, an der die Maus dann steht“. Für die Pfeile der Bandenwerbung stimmt das nicht.

- **Beleg Original** (Nachbildung von 0x4BA58 über die Bytes von em.exe mit Unicorn; Merker 0x5350 = 1 nach „ab“): Bei Ereignis 1 (neuer Klick) mit
  der Maus auf dem anderen Pfeil (142 | 186) oder auf „Annehmen“ (270 | 190) liefert die Funktion +1, die alte Richtung. Erst das folgende
  Ereignis 2 löscht den Merker. 0x0FECF meldet das Drücken vor dem Loslassen, die alte Richtung gilt also noch einmal.
- **Beleg Remake** (Probe mit `ScreenDriver`): Stelle 3, Klick auf „ab“, drei Bilder später Klick auf „auf“ → Stelle 3. Nach dem Original wäre es 5.
- **Einordnung:** Das Remake verhält sich verständlicher, und `ArrowPair` trägt für die Neuauswertung schon ein `[APPROX]`. Durch die Bewegung (26 Bilder)
  ist der Fall jetzt aber leicht zu treffen.
- **Vorschlag:** Den Satz in `ValueRoll` für die Pfeilpaare einschränken und auf das `[APPROX]` verweisen. Verhalten lassen.

### BR-02 (P3) – Drei neue Verhalten ohne Test

Diese Mutationen bleiben in den zugehörigen Testklassen grün. Der Code selbst ist an allen drei Stellen richtig:

| Mutation | Tests |
|---|---|
| [`OptionActions.ToggleScrolling`](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/src/EishockeyManager.Core/Ablauf/OptionActions.cs#L43-L44) schaltet immer Manager 0 statt des Managers am Zug | UI 231, Core 16 grün |
| [`RollingScreen`](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/src/EishockeyManager.UI/ValueRoll.cs#L109-L110): Rechtsklick verfällt, wenn der gemerkte Linksklick keine neue Bewegung startet | UI 231 grün |
| [`TacticsScreen`](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/src/EishockeyManager.UI/Screens/Team/TacticsScreen.cs#L270): Schrift des Torwartfelds im Spiel nicht weiß (0x47F5E–0x47F6A) | UI 231 grün |

- **Einordnung:** Die erste Lücke betrifft die Kernanforderung „je Manager“: Die Tests schalten über Oberfläche und Katalog nur mit einem Manager.
- **Vorschlag:** Ein Test mit zwei Managern über den Optionsbildschirm, einer für Links- und Rechtsklick ohne neue Bewegung (etwa auf einen Blockreiter)
  und einer für die Schriftfarbe im Spiel.

### BR-03 (P3) – `abweichungen-v1.md` widerspricht sich bei A274 und A438

[S11](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/docs/analyse/abweichungen-v1.md?plain=1#L217) sagt jetzt, Aufdecken und Zwinkern ziehen aus dem gemeinsamen Zufall. Die Einzelzeilen
[A438](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/docs/analyse/abweichungen-v1.md?plain=1#L878) („eigener Zufallszustand“) und [A274](https://github.com/kaaasi/eishockey-manager-redone/blob/15f5511fcfc29c384ea92381dea1a74e5b298cd5/docs/analyse/abweichungen-v1.md?plain=1#L975)
(„greift nicht in den Pokal-Zufall ein“) sagen weiter das Gegenteil. Nur A271 wurde nachgezogen.

- **Beleg:** `grep -n "| A274 |\|| A438 |\|^| S11" docs/analyse/abweichungen-v1.md` am Head; `CompetitionModule.OnDebCupDrawLive` und `LiveClock`
  ziehen aus dem gemeinsamen Strom.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe) am Head, Rückgabe „bestanden“, SDK 10.0.402:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5523 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3401 | 0 | 990 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3402 | 2121 | 0 |

**Option im Original (Punkt 1).** `disasm.py --xref` und eine eigene Bytesuche nach `20 01` finden dieselben Zugriffe: Anzeige 0x2D014/0x2D42C, `xor 1`
0x2D3D0, Bandenwerbung 0x2AA0F/0x2AE6F, Taktik 0x48C30, Sichern 0x5BC80 und Laden 0x5C664 (je 4 Bytes). Anfangswert ab 0x16EF0: `01 01 01 01 01 45`.

| Nachbildung über die Bytes | Ergebnis |
|---|---|
| Bandenwerbung 0x2AA03, Taktik 0x48C28, Manager 0–3, Nachbar mit Gegenwert | an: alter Streifen, Richtung ±1; aus: neuer Streifen, Richtung 0 |
| Manager 5 (Nationalteam) | liest 0x125 = 0x45, rollt immer |
| Pause 0x2AE55–0x2AE86 | aus: 0x130EE(1) und 0x130EE(10); an: nur 0x130EE(1) |
| 0x0AF8D, Höhe 25 | 26 Kopien, 26 Strahlrückläufe, je Kopie eine Zeile |

Die Spielvorbereitung (0x2894A–0x28987) liest die Option nicht und übergibt die Richtung immer.

**Manager und Spielstand (Punkt 2).** Vier Manager schalten über den Optionsbildschirm abwechselnd aus: Jeder sieht zuerst „an“, nur die eigene Taktik
ändert sich, die Werte überstehen Tageswechsel, Speichern und Laden. Sechs mit der Base geschriebene Stände (Schema 76; 1, 2 und 4 Manager, neu und
nach drei Spieltagen) laden mit „an“ und sind danach bis auf Schemanummer und neues Feld gleich. HOK: Mutationen in Import und Export rot.

**Pfeile (Punkt 3).** Klickfläche und Ablauf nach 0x287EA–0x2890A gelesen. 32 Proben (vier Regler, beide Pfeile, vier Stellen zum Loslassen): 100 Bilder
gehalten samt Rechtsklick, ESC und Enter ohne Wirkung, danach genau ein Schritt, am Anschlag und bei gesperrter Start-Liga keiner.

**Endwerte und F12 (Punkt 4).** Gleiche Klickfolgen mit und ohne Option ergeben denselben Spielstand samt Zufall: Taktik 25 Folgen zu 120 Klicks,
Bandenwerbung 30 Folgen mit zusammen 216 Verträgen. Fünf Klicks auf „Annehmen“ während der Bewegung buchen höchstens einmal. Zufällige Bedienung mit
Halten, Rechtsklick und ESC (48 Folgen zu 600 Bildern) ergibt mit und ohne 2400-mal F12, auch mitten in Bewegung und Pause, denselben Stand und dasselbe Bild.
F12 in jedem Bild eines Reglerschritts (Halten, Loslassen, Rollen, Stand) ergibt genau einen Schritt, bei gehaltenem Werbepfeil keinen weiteren.

**Umbau-Nachweis (Punkt 5)**, selbst ausgeführt (`nachweis.py <base> <head> --schemaunabhaengig`): Verlauf 28 von 28 gleich; alle 29 `tag.ems` bis
auf `schema` und `Scrolling` gleich (eigener Vergleich). Bilder: 449 von 465 gleich, 4 neu, 16 geändert, alle wie im PR erklärt:

- 10 Taktikbilder: nur die Modusfelder. Gegen `pixel_taktik` sind die vier Felder am Head punktgleich (Base: 344, 678, 360 und 360 Punkte daneben).
- 5 Werbungsbilder: je 23 Punkte, losgelassener Pfeil. `setup/05_setup_vereinswahl`: 296 Punkte, Rand vom Porträt zum Wappen.

**Sperre (Punkt 6).** `SperreTests` unverändert und grün; Setter `private`, Schreibmethoden `internal`, die Oberfläche schreibt nur über
`OptionActions`. Die drei höheren Obergrenzen in `ModulzugriffeTests` decken eine Katalogaktion, Import, Export und Laden des Felds, sonst nichts.

**#1464 (Punkt 7).**

| Prüfung | Base | Head |
|---|---|---|
| `DisplayName~einstellungen\|FullyQualifiedName~FehlerberichtTests` | 6 von 6 rot (`Bericht_InhaltUndSpielstandBytegleich`) | – |
| dieselbe Gruppe samt `AbsturzberichtTests` | – | 20 von 20 grün (je 101 Tests) |
| Filter der Leitstelle (`Setup`, `DebCup`, `bericht`) | 5 von 5 grün, Ausfall hier nicht nachgestellt | 5 von 5 grün |

Der seltene Ausfall von `AllesHaengt…` ist über die Uhr des neuen Tests belegt: ohne `expired` rot. Keine Wartezeit, keine Wiederholung. Der Ablauf
`einstellungen` läuft weiter, nur in der Gruppe ohne Parallelität; ein zurückgeholter Ablauf fällt durch `AssertDefaults` auf.

**Mutationen:** 18, davon 15 rot (Zeitrest, Ablauf parallel, Rand, Wert beim Drücken, Zeile 86, Option ignoriert in Taktik und Werbung, Import, Export,
Schema 76, Rechtsklick, Pausenlänge, gedrückter Pfeil, Klick beim Loslassen, Schalter fest an); drei grün, siehe BR-02.

**Akzeptierte `[APPROX]`:** erster Schritt der Bandenwerbung vom Vertrag aus rollt aus schwarzer Fläche; Nationalteam-Taktik folgt der Option des Managers
am Zug. Beide sind im Code begründet.

**Erwartet offen, bestätigt:** Frage 1 (Nationalteam rollt im Original immer) durch die Nachbildung. Frage 2 (0x2B92E–0x2B995 sucht das letzte vorhandene
Angebot) und Frage 3 (Schleife ab Feld 1, 0x486F1) nur gelesen; beides bestand schon vor diesem PR und gehört in eigene Issues.

**Annahmen:** 60 Bilder/s und Umrechnung der BIOS-Takte (`ShortMessage.FramesFor`) wie bisher, nicht neu geprüft. Kein Lauf in DOSBox.
