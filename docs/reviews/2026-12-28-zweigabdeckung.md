# Review PR #1496 – Zweigabdeckung von em.exe (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung) · Base `baf2dc4055206ba5a542ae54fc6bbbb14240157c` · Head `c41553465b398ecccabdc8054e0618a507d27f20` · Checkout nachgewiesen (`git rev-parse HEAD`, `git status --porcelain` leer).

## 1. Merge-Empfehlung: **ja**

Reine Analyse, kein `src/**`. Alle sieben vorrangigen Funde (Z-01 bis Z-05, Z-17, Z-18) sind **bestätigt**, jeder am Original nachgebildet; im Remake sind
sechs im Lauf gezeigt, Z-17 am Code und an den Werten der Bestenliste. Die Zahl der Zweige stimmt mit einem zweiten, unabhängigen Zähler überein, die blinde Stichprobe
fand keinen übersehenen Unterschied. Offen sind nur P3 am Bericht (unten); P3-1 und P3-2 sollten in die Vorlage an den Nutzer, bevor er über Z-05 entscheidet.

### Urteil je Fund (Grundlage für die Entscheidung des Nutzers)

„Nachbildung“ = die Bytes der genannten Funktion aus `em.exe` im Emulator (unicorn 16 Bit) ausgeführt, fremde Aufrufe ersetzt.

| Fund | Urteil | Original (Nachbildung) | Remake (eigener Wegwerftest mit Originaldaten) | Einstufung |
|---|---|---|---|---|
| Z-01 | **bestätigt** | 0x55053 ruft 0x3139F(1) bei Tagesereignis 0x20 in Modus 2 wie in Modus 4; die 12 Termine stehen fest in der Datei. `folge01_00000`/`_00526`: Weltkugel durchgestrichen; `folge04_01241`/`_01243`: gespielter Europacup | DEG, Hauptrunde: mit Weltkugel 36 Europapokalspiele und Sieger, ohne „nicht angemeldet“, anderer Zufallszustand | P1 richtig |
| Z-02 | **bestätigt** | 0x541D9(Verein, 1, 0) zählt Tor (+0x03/+0x22, Pool +0x1B) und Vorlage; Aufruf 0x0A9F1 genau ohne Anzeigereihe (`[bp−9]` = 0x1E) | 8 Spieltage: Modus 2 Tore 35, Vorlagen 35; Modus 1 und 0 je **0/0** bei 33 Ligatoren des Vereins | P1 richtig; die Tore gehen auch in den Spielerwert ein (`Player.Value.cs:Compute`), also in Preis und Gehalt |
| Z-03 | **bestätigt** | 0x38B8F mit Prämie 1000: Konto + 4000 und Meldung; Prämie 0: nichts | 4 Hauptrunden, alle versichert: im Spiel **10 Verletzungen, 0 bezahlt**; außerhalb 14, 14 bezahlt | P1 richtig |
| Z-04 | **bestätigt** | 0x08EF2 mit Reihe 4 auf dem Eis und leerer vierter Reihe endet auf Reihe 4 (Index) bzw. 254: liest hinter der Tabelle, kein Absturz | Über normale Spieltage, siehe unten: `IndexOutOfRangeException` in **6 von 6** Spielen | P1 richtig, **zuerst beheben**: häufiger als der Bericht vermuten lässt |
| Z-05 | **bestätigt** | 0x36169(2, 7, 0x80): Managerverein auf Platz 7, 0xD0E6 und Europapokalzeile bleiben 2, dort steht jetzt der Verdrängte. Mit Schalter 1 (Ligamischung) wandert 0xD0E6 mit | 20 Starts mit der DEG: 20-mal im Europapokal | **eher P2**: ein Verein von 36, nur die erste Saison, kein Fehlerbild |
| Z-17 | **bestätigt** | 0x30852 schreibt bei 0x30998 in 0x9742: Wettbewerb 2 → 2, Wettbewerb 3 → 4; Wettbewerb 0/1 → nichts | `Highscore.cs:Inputs` liefert 1 bzw. 2 (Starts 1 und 2: `1/2/0/0`, `3/1/0/0`) | P2 richtig |
| Z-18 | **bestätigt** | 0x34B76, Endspiel (Runde 5): Sieger 0x9741 = 6 (Schreiber 0x34D8D), Verlierer bleibt 5 | Start 72, DEG gewinnt den Pokal: Pokalstand **5** | P2 richtig, 150/20 = 7,5 Punkte |

**Z-17 und die Entscheidung A059/R21-E1:** Der Bericht hat recht, die Begründung „em.exe schreibt die Kennzahl nie“ ist falsch. Damals wurde nur nach der direkten
Adresse gesucht; 0x30991 rechnet die Adresse aus Managernummer · 0x1AF. Der Vorbehalt stand schon im Review vom 16.11.2026 (P3-3, „Schreiber über Fernzeiger nicht auszuschließen“).
Dass alle Originalstände 0x1E zeigen, widerspricht nicht: In keinem steht ein Managerverein auf dem Meisterplatz (0xD0E6), dem gesetzten deutschen Teilnehmer; auf eine Teilnahme deutet also nichts.
Folge für die neue Vorlage: Es gibt hier keinen Fehler des Originals. Saisonkennzahl und Titelbit 0x20 (0x55D31–0x55DBD) laufen dort normal, Werte 8 + 2 bzw. 8 + 4 statt 9 und 10.

## 2. Befunde

P0, P1, P2 am PR: keine.

**P3-1 – Falsch abgelegt: Ausschluss des Meisterplatzes gehört zu Z-05, nicht zum Beifang.**
[zweigabdeckung.md:100](https://github.com/kaaasi/eishockey-manager-redone/blob/c41553465b398ecccabdc8054e0618a507d27f20/docs/analyse/zweigabdeckung.md#L100) nennt es „nicht weiter geprüft“. Es stimmt und wirkt im Spiel (als Fund P2).
Beleg Original: 0x346D5, dann 0x3139F(0), dann 0x45CD0(r, 1) für r = 0–11 ausgeführt, Meisterplatz 4 → gesperrt sind **0 und 4** (Runde 0x5CF4 = 1). Die Auslosung läuft vor der Managerschleife 0x29B57.
Beleg Remake: 60 Starts mit Köln, Start-Liga Bundesliga: 7-mal auf dem Meisterplatz (im Original nie). Folgen:
- Der gewählte Verein kann die DEG verdrängen; die zusätzlichen Würfe des Originals fehlen, die Zufallsfolge verschiebt sich.
- „Eine Saison, ein Manager“ (0x29D28, gezogen **bis** der Filter trifft): Original Platz 0 oder Meisterplatz, Remake immer Platz 0 (40 von 40). Auf dem Meisterplatz erbt der Verein Titel
  und Europapokal, das ist die Umkehrung von Z-05. FILE29–31 (Platz 0, Meisterplatz 9) passen zu beiden Lesarten.
- Der Kommentar [NewGame.cs:271](https://github.com/kaaasi/eishockey-manager-redone/blob/c41553465b398ecccabdc8054e0618a507d27f20/src/EishockeyManager.Core/Saison/NewGame.cs#L271) („Tabelle noch leer“, `[ORIGINAL]`) ist damit falsch, ebenso U15-c und der Text in `GameState.AddManager.Swap.cs`.

Vorschlag: eigene Nummer in der P2-Tabelle, gemeinsam mit Z-05 umsetzen.

**P3-2 – Z-05: Dem Nutzer fehlt, dass das Remake beides schon unterschiedlich macht.**
Beim **Hinzufügen** eines Managers bleiben Pokale und Titel im Remake am Platz, wie im Original (`docs/reverse-engineering.md`, „Neuer Manager mitten in der Saison“; `GameState.AddManager.Swap.cs`,
Bemerkung „… Pokale und Titel bleiben am Platz“). Nur der **Spielstart** weicht ab. Außerdem trifft derselbe Tausch den Titel des DEB-Pokalsiegers: 0x387 startet mit 7 (EV Landshut) und bleibt bei Schalter 0x80
ebenso stehen; der Bericht nennt nur die DEG. Beides gehört in die Frage „Eigenheit oder Fehler“ (Zeilen 39 und 90).

**P3-3 – Z-04: Auslöser zu eng beschrieben.**
[zweigabdeckung.md:38](https://github.com/kaaasi/eishockey-manager-redone/blob/c41553465b398ecccabdc8054e0618a507d27f20/docs/analyse/zweigabdeckung.md#L38). Ablauf der Probe: neues Spiel mit Köln, Aufstellung von Hand, „Minuten-Vorgabe“ 5/5/5/5,
in Reihe 4 je ein Verteidiger und ein Stürmer, `TestSeason.PlayMatchDay` ohne weiteren Eingriff außer Nachbesetzen. Absturz an Spieltag 12, 2, 4, 3, 7, 15 (Startwerte 1–6), aus
`Tactics.MinuteQuota` ← `ChangeLines` ← `PlayMinute`. Wechselt man Reihe 4 vor jedem zweiten Spiel heraus, sind es 2 von 6. Eine einzelne Strafe oder Verletzung genügt, wenn die Reihe dünn besetzt ist.

**Erwartet offen, bestätigt:** 3.237 Zweige ohne Zuordnung (Werkzeug: 5935 − 2698); keine Umsetzung in dieser Spur; Z-25 (#1412), Z-27 (#1196), Z-34 (#1414), Z-35 (#1247) sind offene Issues.

## 3. Ausgeführte Prüfungen

**Blinde Stichprobe, 40 Zweige** (Python `random.Random(1496)`, 10 je Thema, ohne Schleifen; Klasse vor dem eigenen Urteil verdeckt; gezogen 33 „umgesetzt“, 6 „ohne Wirkung“, 1 „bewusst anders“):

| Thema | gleiche Klasse | nur Wahl der Klasse | übersehener Unterschied |
|---|---:|---:|---:|
| Spiel | 8 | 2 (0x04DCE, 0x39327) | 0 |
| Tagesablauf | 10 | 0 | 0 |
| Saisonwechsel | 9 | 1 (0x07FFE) | 0 |
| Wettbewerbe | 9 | 1 (0x3406A) | 0 |
| **Summe** | **36 (90 %)** | **4** | **0** |

Die vier Fälle schwanken nur zwischen „umgesetzt“ und „ohne Wirkung“. Ein Verdacht (0x3A9EA: Play-off-Seiten trotz stehendem Eisfeld) ist durch Nachbildung von 0x3A88A **widerlegt**:
0x3AA8B und 0x3AB00 brechen danach ab, die CSV stimmt. Grenze: Beide Seiten gelesen, nicht im Lauf verglichen; null Treffer bei 40 schließt einzelne Fehler unter den 2.249 „umgesetzten“ nicht aus.

**Werkzeug:** eigener Zähler mit anderem Decoder (capstone, Verfolgung ab Funktionsanfang, Tabellenlänge aus den Zielen statt aus der Grenzprüfung), drei Funktionen zusätzlich am Listing nachgezählt:

| Funktion | Bereich | Sprünge | Sprungtabelle | CSV |
|---|---|---:|---|---:|
| 0x3A88A | Overlay 0xF8 | 67 | 1 mit 12 Fällen | 68 |
| 0x08EF2 | Basis 0x62C | 21 | 1 mit 4 Fällen | 22 |
| 0x26F20 | Overlay 0xD0 | 82 | – | 82 |

- Über alle 320 Funktionen: eigener Zähler **5.935**, keine Abweichung je Funktion. Lineares Lesen zählt in 0x3A88A einen Sprung zu viel (Tabellenbytes), das Werkzeug richtig nicht.
- Unerreichter Code im Spielbereich: 14 Stellen, zusammen 69 Byte (tote Sprünge, Funktionsenden), kein bedingter Sprung darin.
- `zweige.py gamedata/em.exe pruefen` → Rückgabe 0, Tabelle wie im PR; `liste` ist bytegleich mit der eingecheckten CSV.
- Originalinhalte: CSV, Bericht, `themen.tsv` und Werkzeug enthalten nur Adressen, eigene Worte und einzelne Beschriftungen (wie sonst in `docs/`), kein Listing, keine Bytes. `lesen` schreibt nur auf den Bildschirm.
- Diff: sechs Dateien, nur `docs/**` und `tools/reverse-engineering/zweige/**`; `docs/arbeitspakete.md` nur eigener Status. CI auf dem Head grün.

**Tests am Head** (`tools/pruefen.sh --schnell`, laut Auftrag genügend, `src/**` unverändert):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5645 | 0 | 0 |

Alle Wegwerftests und Emulatorskripte lagen außerhalb des Repos bzw. in einem eigenen Arbeitsbaum und sind nicht eingecheckt.
**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** In den Nachbildungen sind Zufall, Anzeige und Speicherverwaltung ersetzt; geprüft ist die Entscheidung der jeweiligen Funktion, nicht ein ganzer Spieltag des Originals.
