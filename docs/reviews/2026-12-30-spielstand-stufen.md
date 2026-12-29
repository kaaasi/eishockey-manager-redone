# Review PR #1547 – spielstand-stufen (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `38c0501176d0cdcbb652209d4fc6173ea8e72da4` · Head
`06da57c8166f8f2c22d56571602eb2f8b54fe7ed` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
Referenz-Repo `91e9139d`.

## 1. Merge-Empfehlung: **nein**

Wegen zweier P2, beide klein zu beheben. Der Wächter bleibt bei zwei Arten von Formatänderung grün, obwohl alte Stände danach nicht mehr laden. Und eine
einzige falsche Zahl bei passender Prüfsumme führt beim Laden zu 2 GB Speicherbedarf oder zu einer Ausnahme statt zu einer Meldung.

Der Kern der Spur hält: Umstellen, Umzug von Objekten aus entfallenen Feldern, Prüfsumme und Liste der Aufzählungen waren in allen eigenen Proben richtig.
P2-1 sollte vor 0.91 behoben sein, weil dann die Feldliste der Stufe 81 endgültig eingefroren wird.

## 2. Befunde

**P2-1 – Der Wächter bemerkt zwei Arten von Formatänderung nicht: Pflichtverweis und Klasse ↔ Struktur.**
[`SchemaDescription`](https://github.com/kaaasi/eishockey-manager-redone/blob/06da57c8166f8f2c22d56571602eb2f8b54fe7ed/src/EishockeyManager.Core/Spielstand/SaveGame.cs#L436-L442)
nennt je Feld nur den Typnamen. Der Leser hängt aber auch davon ab, ob ein Verweis leer sein darf (`Player?` oder `Player`), und ob ein Typ Klasse
(`$id`, `$ref`) oder Struktur (ohne Nummer) ist. Beides steht nicht in der Feldliste. `spielstand.md` sagt dagegen: „Der Wächter meldet alle außer einer“ (Bedeutung).
- *Probe* (Kopie des Heads, je eine Änderung, dann `StufenTests` und `KuenstlicheStufenTests` ohne die vier Saisonwechsel, dazu ein mit dem
  unveränderten Head gesicherter Stand):

  | Änderung ohne Schritt | Tests der Spur | alter Stand |
  |---|---|---|
  | `Message.Player`: `Player?` → `Player` | alle grün | „Manager 1.FinanceData.Inbox.[0].Player: Player darf nicht leer sein.“ |
  | `InnerMove`: `record` → `readonly record struct` | alle grün | „spiel.History.[0].InnerMoves.[0]: Unbekanntes Feld $id in InnerMove.“ |

  Der erste Stand entsteht mit `Finances.Notify(manager, "Probe")`, also einer gewöhnlichen Nachricht ohne Spieler; der zweite hat einen Eintrag in `InnerMoves`.
- *Reichweite:* Die eingefrorenen Stände fangen das nur ab, wenn der Fall darin vorkommt. Neun Felder, die leer sein dürfen, sind dort nie leer
  (u. a. `Message.Player`, `GameState.NationalCoach`), acht Typen fehlen ganz.
- *Folge:* Eine spätere Version kann alte Stände unbemerkt unbrauchbar machen; genau das soll der Wächter verhindern (Abnahme „weicht das Format ohne passenden Schritt ab, ist der Test rot“).
- *Vorschlag:* Nullbarkeit (auch der Elemente) und Art des Typs in die Feldliste aufnehmen, z. B. `Message.Player: Player?` und je Struktur eine Zeile;
  Stufe 81 neu einfrieren. `SaveSchema.Arguments` und `SaveTree` müssen das `?` dann überlesen. Beide Änderungen als Gegenprobe in den Test.

**P2-2 – Falsche Feldgröße: 2 GB Speicher oder `OutOfMemoryException` statt Meldung.**
[`Reader.ReadValue`, `Kind.Array2`](https://github.com/kaaasi/eishockey-manager-redone/blob/06da57c8166f8f2c22d56571602eb2f8b54fe7ed/src/EishockeyManager.Core/Spielstand/SaveGame.Reader.cs#L272-L280)
legt das Feld nach `dims` an, bevor die Größe mit der Zahl der Einträge verglichen wird. `Load` fängt `OutOfMemoryException` nicht, `SaveLoadScreen.Load` auch nicht.
- *Probe:* im Stand `saisonmitte` `dims` von `_poolResidue` ersetzt, Prüfsumme mit `SaveGame.Seal` nachgerechnet:

  | `dims` | Ergebnis |
  |---|---|
  | `[2147483591,1]` | 2.057 MB belegt, dann „Feldgröße passt nicht“; mit 2 GB Heap-Grenze Ausnahme |
  | `[65536,65536]` | `OutOfMemoryException` verlässt `SaveGame.Load` |
  | `[100000000,1]` | 97 MB belegt, dann Meldung |

  Auch das Fuzzing eines älteren Standes fand den Fall (`dims[]` := 2147483647).
- *Einordnung:* Die Zeile gab es schon auf der Base. Ein zufälliger Dateifehler kommt wegen der Prüfsumme nicht mehr bis hierher, nur eine Datei mit
  passender Prüfsumme. Der Auftrag verlangt aber auch dafür eine saubere Meldung.
- *Vorschlag:* erst `dims` prüfen (genau zwei Werte, nicht negativ, Produkt als `long` gleich `items.GetArrayLength()`), dann anlegen. Test mit den drei Werten.

**P3-1 – Ein doppelter Manager lädt, lässt sich aber nicht mehr sichern.** Steht in `GameState.Managers` zweimal derselbe `$manager`
(Prüfsumme nachgerechnet), meldet `Load` Erfolg; `Save` wirft danach `ArgumentException` („An item with the same key has already been added“). Einziger Fall
dieser Art in 8.000 Strukturproben. Vorschlag: im Leser prüfen, dass `Clubs` und `Managers` jeden Eintrag genau einmal in Dateireihenfolge nennen.

**P3-2 – Anleitung: Umrechnen einer Liste mit Objekten.** Wer das Muster aus `KuenstlicheStufenTests.Umdrehen` (`DeepClone` der Einträge) auf eine Liste mit
Objekten anwendet, macht jeden alten Stand unladbar: `ConvertField` auf `Sponsoring.Contracts` ergibt „Objektnummer 3283 doppelt“, derselbe Schritt mit den
ursprünglichen Knoten lädt bytegleich. Die eingefrorenen Stände würden es melden; ein Satz in „Format ändern“ genügt.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` auf dem Head, SDK 10.0.402, „Ergebnis: bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6151 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3740 | 0 | 1142 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3741 | 2410 | 0 |

**(1) Fuzzing** mit eigenen Wegwerftests; „alt“ ist der Stand der beiden künstlichen Stufen:

| Art | Stand | Proben | abgelehnt | geladen | Ausnahmen | längste |
|---|---|---:|---:|---:|---:|---:|
| Bytes geändert, eingefügt, entfernt, abgeschnitten | aktuell, alt | 2.000 | 2.000 | 0 | 0 | 14 ms |
| dieselben mit nachgerechneter Prüfsumme | aktuell, alt | 1.000 | 837 | 163 | 0 | 330 ms |
| Werte und Teilbäume ersetzt, Prüfsumme nachgerechnet | `saisonmitte`, `weltkugel` | 8.000 | 5.622 | 2.378 | 0 | 301 ms |
| ebenso | alt | 2.500 | 1.764 | 736 | 0 | 3,1 s |

Die Zeiten entstanden unter Last. P2-2 fanden erst gezielte Proben auf `dims`, `$id`, `$ref`, `entries` und ähnliche Stellen (dieser Lauf endete am Zeitlimit und zählt
oben nicht mit). „Geladen“ heißt: Der ersetzte Wert ist für das Format zulässig; bei den 8.000 Proben wurde jeder solche Stand gesichert und erneut geladen (Ausnahme P3-1).
Verschachtelung 1.015 tief im alten Stand: Meldung, auch mit 1 MB Stapel. Der laufende Spielstand war nach 200 fehlerhaften Ladeversuchen bytegleich.

**(2) Wächter:** je eine Änderung am Code, je rot mit Nennung des Feldes: neues Feld, entfallenes Feld, umbenanntes Feld, anderer Typ; dazu die ersten beiden Werte aller
neun Aufzählungen aus `IndexedEnums` getauscht (alle neun genannt) und eine neue, nicht eingeordnete Aufzählung. Grün blieben nur die Fälle aus P2-1.
**Liste der Aufzählungen vollständig:** eigene Suche mit Roslyn nach allen Umwandlungen zwischen Aufzählung und Zahl in Core und Formats. Von den nicht in der
Feldliste stehenden werden sieben umgewandelt (`DayEvents`, `FontKind`, `GameMode`, `KeySource`, `SetupSlider`, `TeamValueDrift`, `VocBlockType`), keine davon landet im Spielstand.

**(3) Entfallenes Feld mit später gebrauchtem Objekt:** Für jede Zeile der Feldliste, zu der es in den Ständen ein nummeriertes Objekt gibt, dessen Inhalt in ein
erfundenes erstes Feld verlegt, dahinter ein zweites erfundenes Feld und die alte Stelle nur als Verweis; dann beide Felder in zwei Stufen entfernt.
324 von 324 Fällen (182 `saisonmitte`, 142 `weltkugel`) ergeben die Datei bytegleich. Ebenso, wenn das innere Objekt vor dem äußeren gebraucht wird. `SaveTree.Objects`
findet je Typ genauso viele Objekte wie der Abdruck aus dem Speicher.

**(4) Eingefrorene Stände:** alle Texte beider Stände ausgelesen. Namen sind nur erzeugte (`SPIELER 7`, `VEREIN 9`, `POOLSPIELER 97`, `M0`) und die Aktiennamen,
die schon in `FinanceStocks.cs` stehen. Keine Originaldaten.

**(5) HOK:** Der PR ändert in `src/**` nur `Spielstand/`; `Originalstand/**` ist unverändert. Die Import- und Exporttests mit Originaldaten sind im ersten Lauf enthalten und grün.

**Gegenproben zu den neuen Tests**, je rot: Prüfsumme nicht geprüft (2 Tests), doppelte Namen erlaubt (1), `KeepTypes` ohne Typangabe (2), kein Umzug (2),
`AddField` ohne Wirkung (2), `NullReferenceException` nicht gefangen (1), Eintrag aus `IndexedEnums` entfernt (2), Aufzählungswerte nicht ersetzt (2).

**Dauer** (Median aus 20, unter Last, gleicher Zustand): Laden Base 84,6 und 56,7 ms, Head 73,7 und 58,9 ms; Sichern Base 29,8 und 18,4 ms, Head 36,7 und
19,5 ms. Die Grenze von 25 % beim Laden ist eingehalten.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Windows nicht ausgeführt. Den Umbau-Nachweis habe ich nicht wiederholt; die Angaben dazu stammen aus dem PR.
