# Review PR #1401 – `nachweis-umbau` (Runde 34: Werkzeug „Verhalten unverändert“)

Erstreview, Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 22.12.2026.
Base `f1ab25adcaaaee5a457e6f0716d273f8dae90f8f`, Head `81dff41e48812c569679aa4d90e96dcd0c7eb1fb`
(Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer). Referenz-Repo erreichbar (`git ls-remote … HEAD` =
`67f1802`). Mutationen und Proben nur in getrennten Kopien.

## 1. Merge-Empfehlung

**Nein** für genau diesen Head, wegen dreier P2, die je ein falsches Grün (Rückgabe 0) liefern. Alle drei sind klein zu beheben.
Der Kern des Werkzeugs trägt: Der Strukturvergleich hat keine der eigenen Codeänderungen verschluckt, die in den verglichenen
Assemblies vorkommen können (§3), und die Gegenproben der Spur sind bestätigt. Die Lücken liegen am Rand: Vollständigkeit der
Originaldaten, Bindung der Begründungen, Bildausnahme.

Zu den vier Prüffragen:
1. **Strukturvergleich:** hält. Zwei Metadaten-Arten fehlen (P3-1), beide kommen in den verglichenen Assemblies heute nicht vor.
2. **Fehler bei fehlenden Daten:** hält für Verlaufsstände und abgebrochene Abläufe, **nicht** für fehlende Grafikdateien (P2-1).
3. **Bildausnahme:** Die Ausnahme `TEMP_INFO` ist **zu weit** (P2-3).
4. **`--begruendet`:** lässt nur reine Reihenfolgen durch, aber **jede** Reihenfolge des Konstruktors, auch eine spätere mit anderer
   Wirkung (P2-2).

## 2. Befunde

**P2-1 – Fehlt eine Originaldatei, für die das Spiel einen Ersatz hat, endet der Nachweis mit „kein Unterschied“.**
[`nachweis.py:73`](https://github.com/kaaasi/eishockey-manager-redone/blob/81dff41e48812c569679aa4d90e96dcd0c7eb1fb/tools/umbau-nachweis/nachweis.py#L73) (`Daten`)
prüft bei den Originaldaten nur, ob der Ordner `kb` da ist. Ohne `kb/21.vga` zeichnet `GameData.LoadDefaultPalette` in Graustufen
weiter, auf beiden Seiten gleich.
Beleg: Kopie von `gamedata` ohne `kb/21.vga`, dann
`nachweis.py f1ab25a 81dff41 --gamedata <kopie> --spielstaende <original>` → „Bilder 417/417, gleich 417 … Ergebnis: kein Unterschied“,
**Rückgabe 0**. 374 der 417 Bilder weichen dabei vom Lauf mit vollständigen Daten ab.
Vorschlag: `gamedata/` und die benutzten Spielstände gegen `original/SHA256SUMS` des Referenz-Repos prüfen, sonst Rückgabe 2. Dazu
eine Gegenprobe „Datei fehlt“.

**P2-2 – Eine Begründung gilt für den Konstruktor, nicht für die begründete Reihenfolge.**
[`Comparison.cs:94`](https://github.com/kaaasi/eishockey-manager-redone/blob/81dff41e48812c569679aa4d90e96dcd0c7eb1fb/tools/umbau-nachweis/struktur/Comparison.cs#L94):
Schlüssel ist nur `Methode …::.cctor()`. Wird nach dem Begründen weiter verschoben (Teil 2 und 3 von `p5-schnitt`, Fixlauf, Rebase),
deckt der alte Text die neue Folge mit ab, auch eine abhängige.
Beleg (synthetische Assembly, `umbau-struktur vergleich`), Base `S0 = 1; S1 = S0 + 1; S2 = …`:

| Head | Ausgabe | Rückgabe | `S1` zur Laufzeit |
|---|---|---:|---:|
| `S2, S0, S1` mit Begründung „S2 ist unabhängig“ | keine gemeinsamen statischen Felder | 0 | 2 (wie Base) |
| `S2, S1, S0` mit **derselben** Datei | `VERBUNDEN: S1 benutzt S0` | **0** | **1** |

Die Zeile `VERBUNDEN` steht in der Ausgabe, ändert die Rückgabe aber nicht; die Liste „3 Felder umgestellt“ ist in beiden Fällen gleich.
Vorschlag: Schlüssel um einen Abdruck der Feldfolge von Base und Head ergänzen (das Werkzeug gibt ihn aus), sodass eine geänderte Folge
wieder rot ist. Dazu eine Gegenprobe.

**P2-3 – Die Ausnahme `TEMP_INFO` nimmt die ganze Zeile „SPIELSTAND:…“ aus, nicht nur den zufälligen Namen.**
[`nachweis.py:36`](https://github.com/kaaasi/eishockey-manager-redone/blob/81dff41e48812c569679aa4d90e96dcd0c7eb1fb/tools/umbau-nachweis/nachweis.py#L36).
Ausgenommen sind auch fester Text, Dateiname, Farbe und das Vorhandensein der Zeile. Mutationen in `SaveLoadScreen.DrawInfo`,
Ablauf `speichern-original`, Vergleich mit `bild_vergleichen` und der Ausnahmeliste:

| Mutation der Zeile | `03_infofeld.png` |
|---|---|
| Farbe `Colors.White` → 1 | kein Unterschied |
| Text „SPIELSTNAD:“ | kein Unterschied |
| 1 Pixel nach rechts; 1 Pixel nach unten | kein Unterschied |
| Zeile gar nicht gezeichnet | kein Unterschied |

Ganzer Lauf mit der letzten Mutation: `nachweis.py <head> <mutation> --schemaunabhaengig` → „kein Unterschied“, **Rückgabe 0**. Mit
`--struktur` würde sie auffallen; `p5-module` läuft aber schemaunabhängig, und dort schließen sich beide Schalter aus. Der Text der Zeile
ist durch `SaveLoadDialogOriginalTests` gesichert, das Zeichnen nicht.
Vorschlag: die Zeile zerlegen (fester Anfang und Dateiname relativ zur gemessenen Breite vergleichen) oder im ausgenommenen Platz
mindestens dieselbe Farbmenge und Text auf beiden Seiten verlangen; der feste Anfang lässt sich so auch gegen Verschieben prüfen.

**P3-1 – Zwei Metadaten-Arten vergleicht `AssemblyImage.cs` nicht:** Inhalt eingebetteter Ressourcen (nur Name und Attribute) und
`MarshalAs`. Beleg: synthetische Assembly mit Ressource `R` = „a“ gegen „b“ → Rückgabe 0; `UnmanagedType.LPWStr` → `LPStr` → Rückgabe 0.
Heute ohne Wirkung: `src/` hat keine `EmbeddedResource`, P/Invoke steht nur in Desktop (Suche nach `EmbeddedResource`, `DllImport`,
`LibraryImport`, `MarshalAs`). Zwei Zeilen Code oder ein Satz unter „Grenzen“.

**P3-2 – Audio, Desktop und Viewer werden nicht verglichen, das Ergebnis sagt es nicht.** Beleg: `AudioMixer.MaxVolume` 10 → 11 und
`DesktopGame.DefaultScale` 3 → 4 in einem Commit, `nachweis.py <head> <mutation> --struktur` → „kein Unterschied“, Rückgabe 0. Die README
nennt die vier verglichenen Assemblies, aber nicht diese Lücke unter „Grenzen“. `EishockeyManager.Audio.dll` liegt schon im
Bau-Ordner und passt ohne Mehraufwand in `ASSEMBLIES`; für Desktop und Viewer genügt ein Hinweis, wenn sich dort Dateien ändern.

**P3-3 – „keine gemeinsamen statischen Felder gefunden“ übersieht Abhängigkeiten über den statischen Konstruktor eines anderen Typs.**
Beleg: `X1 { V = X2.W; Z = 5; }`, `X2 { W = X1.Z; }`; `V` und `Z` vertauscht → Meldung „keine gemeinsamen statischen Felder“, zur Laufzeit
`V` 0 → 5. Rot bleibt es bis zur Begründung; der Hinweistext nennt aber nur virtuelle Aufrufe und Wirkungen außerhalb der Assembly.
Den Fall im Text ergänzen oder in `Reachable` den `.cctor` des Typs jedes gelesenen Feldes mitverfolgen.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`, alle drei Läufe** auf dem Head (SDK 10.0.402, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5082 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3157 | 0 | 892 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3158 | 1924 | 0 |

**Genannte Gegenbeispiele:**
- `nachweis.py f1ab25a… 81dff41… --struktur`: kein Unterschied, Rückgabe 0 (28 von 28 Läufen, 86/86 Abläufe, 417/417 Bilder, davon 13 bis
  auf den Temp-Pfad).
- `gegenproben.py`: 10 von 10 wie erwartet, Rückgabe 0 (1145 s, teils neben anderen Läufen).

**Eigene Mutationen, Strukturvergleich:**
- Echter Kern, je einzeln gebaut, 6 von 6 rot: vertauschte Argumente (`MatchStatistics.CreditSkaters`), Standardwert
  (`RollSquadValues`, `managed`), vertauschte Lambdas (`Club.SortedPlayers`), vertauschte `switch`-Zweige (`FinishSeason`),
  Ausnahmefilter (`SaveGame.Load`), zusätzliches Attribut (`DayEvents`).
- Synthetische Assembly, 81 Fälle: 80 wie erwartet, einziger Fehlschlag `MarshalAs` (P3-1). Darunter vertauschte Lambdas gleicher Signatur
  (lokal, in Listen, in statischen und Instanzfeldern, zwischen Methoden, in generischen Typen), eingefangene Variablen,
  Methodengruppen, lokale Funktionen, `switch` (Folge, Werte, Text, `when`), `catch`-Typ, -Folge und -Filter, `finally`, Umfang des
  `try`, `throw;` gegen `throw e;`, Attribute an allen Zielen, Iteratoren, `async`, Konstanten, Feldfolge von Strukturen, Argument des
  Basiskonstruktors, Anfangswert in den Rumpf verschoben. Reines Umstellen von Mitgliedern blieb grün.

**Eigene Proben, fehlende Daten:**

| Fall | Ergebnis |
|---|---|
| Verlaufsstand fehlt oder ist verändert, Tag nicht gelistet | `Abbruch` in `Daten` |
| `verlauf.txt` fehlt | `FileNotFoundError` in `Daten`; `main` fängt jede Ausnahme und gibt 2 zurück (gelesen) |
| Ordner `tore` fehlt | `emtool screens` stürzt ab, also `Abbruch` (Absturz ausgeführt, Rückgabe gelesen) |
| `kb/21.vga` fehlt | **Rückgabe 0** (P2-1) |

**Erwartet offen, bestätigt:** Die Folge von Feld-Anfangswerten braucht bei `p5-schnitt` Einzelbegründungen (Gegenprobe `umzug`: 12
Einträge); `--schemaunabhaengig` wertet `tag.ems` nicht und findet verlorene Remake-eigene Felder deshalb nicht (Code, README „Grenzen“).

**`[APPROX]`:** keine neuen. **CI** auf dem Head: `build` erfolgreich. **Dateigrenzen:** eingehalten.
**Nicht geprüft:** die im PR genannten 40 Läufe zur Breite des Temp-Namens (die eigenen Läufe zeigten dort keine Abweichung).
