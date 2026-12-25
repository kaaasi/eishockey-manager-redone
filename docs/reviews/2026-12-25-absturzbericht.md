# Erstreview PR #1452 – Spur `absturzbericht`: Bericht nach einem Absturz

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 25.12.2026.

- Base `7b71043208b31b3e867baa77f1dfe3493ede6a6c` (= `main`), Head `7e29a9a6e0eb45d08100f90bcfbbd97cf92a7fce` (= Head des PR und der
  Übergabe; Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `9e2df6d`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Nein** für Head `7e29a9a`, wegen eines P2: Stürzt das Spiel in einer Aktion der Session ab, nennt der Bericht den gesicherten Stand
„mitten im Tageswechsel“, obwohl die Aktion zurückgenommen ist. Das ist die Lage, für die der andere Text gedacht ist, und führt beim
Nachstellen in die Irre. Der Rest hält: genau ein Bericht je Absturz, Rückgabe 134, kein Hänger, ursprüngliche Ausnahme immer auf der
Konsole. Kein P0/P1; nach dem Fixlauf genügt die Delta-Prüfung der Leitstelle.

## 2. Befunde

### AB-01 (P2) – Absturz in einer Aktion: Bericht behauptet einen Stand mitten im Tageswechsel

[`CrashReport.cs`, Zeile 128](https://github.com/kaaasi/eishockey-manager-redone/blob/7e29a9a6e0eb45d08100f90bcfbbd97cf92a7fce/src/EishockeyManager.UI/BugReport/CrashReport.cs#L128)
und [`BugReportCapture.cs`, Zeile 145](https://github.com/kaaasi/eishockey-manager-redone/blob/7e29a9a6e0eb45d08100f90bcfbbd97cf92a7fce/src/EishockeyManager.UI/BugReport/BugReportCapture.cs#L145)
lesen `Session.InTransaction`. `AppDomain.UnhandledException` läuft aber, bevor die Laufzeit die `finally`-Blöcke ausführt. In
`GameSession.Do` hat der `catch` den Rückfallpunkt dann schon geladen, das `finally` mit `Interlocked.Decrement(ref _depth)` steht noch aus.

Desktop-Programm unter Xvfb, `host.Actions.Do(… throw …)` in `Update`, Hauptmenü, kein Tageswechsel:

```text
- Tageswechsel läuft: ja (ja: Live-Spiel)
- `spielstand.ems`: Stand beim Absturz, mitten im Tageswechsel
```

Beleg, rot am Head (Test im Projekt `EishockeyManager.UI.Tests`; der Ausnahmefilter läuft wie das Ereignis vor den `finally`-Blöcken):

```csharp
var d = FlowTests.CreateDriver(); d.StartNewGame(); var host = d.Host;
var control = new BugReportControl(new BugReportWriter(root)) { Scene = () => (new InputState(), host, "") };
var crash = new CrashReport(control, _ => { });
var before = SaveGame.Save(host.View.Game);
try { host.Actions.Do(g => { g.ActiveManager.Money += 5; throw new InvalidOperationException(); }); }
catch (Exception e) when (Handled(e)) { }                    // bool Handled(Exception e) { crash.Handle(e); return true; }
Assert.Equal(before, spielstand);                            // grün: Aktion ist zurückgenommen
Assert.DoesNotContain("mitten im Tageswechsel", bericht);    // rot
```

`ImSpiel_AlleTeile` übersieht das, weil der Test die Ausnahme erst fängt (`Record.Exception`) und `Handle` danach aufruft. Die Spielstände
selbst sind richtig. Lösung offen, z. B. über `Session.LastRollbackCause`: Gehört sie zur abgestürzten Ausnahme, ist die Aktion
zurückgenommen. Der Spielkern muss dafür nicht geändert werden.

### P3

- **AB-02 – Fast voller Datenträger.** Desktop-Programm, `Fehlerberichte/` als tmpfs fester Größe:
  - 16 KB bis 3 MB: Beide `.ems` fehlen, der Bericht rät trotzdem „Stattdessen `tagesanfang.ems` verwenden“
    ([Zeile 131–132](https://github.com/kaaasi/eishockey-manager-redone/blob/7e29a9a6e0eb45d08100f90bcfbbd97cf92a7fce/src/EishockeyManager.UI/BugReport/CrashReport.cs#L131-L132)).
    Im freien Ausweichordner hätten sie Platz; F12 weicht in dieser Lage ganz aus.
  - 4 KB: `eingaben.txt` bleibt mit 0 Byte liegen, entgegen dem Kommentar „bei einem Fehler bleibt kein Rest“. In
    [`WriteNew`](https://github.com/kaaasi/eishockey-manager-redone/blob/7e29a9a6e0eb45d08100f90bcfbbd97cf92a7fce/src/EishockeyManager.UI/BugReport/BugReportWriter.cs#L46-L60)
    folgt `File.Delete` erst nach `stream.Dispose()`; Dispose wirft vermutlich beim erneuten Leeren des Puffers (Ursache nur gelesen).
  - 4 bis 12 KB: Der vorläufige `bericht.md` bleibt stehen und nennt keinen Grund für die fehlenden Teile.
- **AB-03 – Meldung mit Aufrufliste.** Ist kein Ort beschreibbar, zeigt das Meldungsfenster die ganze Ausnahme samt innerer Ausnahme und
  Aufrufliste (11 Zeilen) statt der Ursache. `BugReportText.WriteProblem` von F12 liefert sie kurz („Datenträger voll“, „kein Schreibrecht“).
- **AB-04 – Zwei Pfadformen bleiben stehen** (Regel von F12, gilt jetzt auch für jede Ausnahme): `AnonymizeHere` lässt
  `file:///data/spiele/max/em.exe` und `'/Max Muster/a.b'` (Leerzeichen im ersten Ordner) unverändert. Programmordner, Benutzerprofil und
  der angemeldete Name werden vorher ersetzt; betroffen sind nur andere Ordner.
- **AB-05 (Testlücken) – 7 von 14 eigenen Mutationen bleiben grün** (`AbsturzberichtTests` 28/28), der Code selbst ist an diesen Stellen
  richtig:

  | Mutation | Datei |
  |---|---|
  | Palette des letzten Bilds nicht übernommen | `BugReportControl.cs` |
  | Bildschleife wird angehalten, aber nicht abgewartet | `BugReportControl.cs` |
  | `recorder.DropOtherGame` entfällt (Tagesanfang eines alten Spiels, vgl. FB-02 in #1442) | `CrashReport.cs` |
  | vorläufiger Bericht ohne Ausnahme | `CrashReport.cs` |
  | ein nicht lesbarer Umstand verwirft alle Umstände | `CrashReport.cs` |
  | Hinweis auf fehlende Eingaben seit dem Tagesanfang entfällt | `CrashReport.cs` |
  | Rest einer gescheiterten Datei wird nicht gelöscht | `BugReportWriter.cs` |

**Erwartet offen, bestätigt:** Meldung unter Windows auch hier nicht ausprobiert; Stapelüberlauf und `FailFast` nicht abfangbar (nur gelesen).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Commit `7e29a9a6e0eb45d08100f90bcfbbd97cf92a7fce`): **bestanden**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5398 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3355 | 0 | 949 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3356 | 2042 | 0 |

Desktop-Programm unter Xvfb als eigener Benutzer ohne Verwaltungsrechte, Ausnahmen nur in der Arbeitskopie eingebaut:

| Schwerpunkt | Eigene Prüfung und Ergebnis |
|---|---|
| (1) Auslöser | Start, Konstruktor, Laden, `Update`, `Draw`, anderer Thread, Threadpool, fünf Threads zugleich, Aktion, 6000 Aufrufe tief, dreimal im Live-Spiel: je ein Bericht, Rückgabe 134, 0,2–4,2 s. Steht die Bildschleife fest: 4,3 s |
| (1) Ablage | Programmordner schreibgeschützt oder tmpfs ganz voll: vollständiger Bericht im Ausweichordner; kein Ort beschreibbar: Meldung, 134; tmpfs mit elf Größen: AB-02 |
| (1) Meldung | Platzhalter für `zenity`, der nie endet: Programm endet nach 62 s; ohne `zenity` kommt der Text bei einem Platzhalter für `kdialog` an |
| (2) Ursprüngliche Ausnahme | in allen 14 Läufen und bei gescheiterter Ablage „Unhandled exception … BOOM …“ mit inneren Ausnahmen auf der Konsole; 30 × 12 gleichzeitige `Handle`-Aufrufe: je ein Bericht, eine Meldung |
| (3) Teile einzeln | vorhandene Tests je Teil (Ausnahme, Zeit, Schreiben) grün; volle Platte: AB-02 |
| (3) Transaktion | Absturz eines anderen Threads zu 40 Zeitpunkten, während `Session.Continue` läuft: `spielstand.ems` lädt 39-mal, fehlt einmal mit Hinweis; Text nach einer Aktion: AB-01 |
| (4) Personenbezug | Ausnahme mit inneren Ausnahmen, Benutzer, Rechner, Windows-, Netz- und Unix-Pfaden: Benutzer- und Rechnername, Profil und Quellpfade fehlen in den geprüften Berichten; zwölf Pfadformen: AB-04 |
| (5) Kein Bericht | normales Beenden und gefangene Ausnahme in einer Aktion: Rückgabe 0, kein Ordner. Zwei vorhandene `.ems` im Ordner der Spielstände nach Abstürzen gleich (`md5sum`) |
| (6) F12 | Base gegen Head in sieben Lagen (ohne Spielordner, Titelbild, Auslosung, Hauptmenü, Folgetag, Live-Spiel, nach gefangener Ausnahme): 30 Dateien, einziger Unterschied ist die Zeile „Commit“ |
| (7) Grenzen | `git diff 7b71043 7e29a9a -- src/EishockeyManager.Core` leer; CI auf dem Head grün |

**Mutationen, rot (7):** bekannte Ausnahme doppelt genannt, Ende nicht gemeldet, Gesamtzeit, Grund und frühere Ausnahme nicht anonymisiert,
Kennzeichen der Transaktion, Startmeldung. Die neun Mutationen des PR wurden nicht wiederholt.

**Dauer:** Anonymisieren einer Aufrufliste mit 100 000 Zeilen 85 ms, keine Falle in der Zeitgrenze.

**Akzeptiert:** keine neuen `[APPROX]`, alles `[REMAKE]`. Zweifelsfall der Übergabe (Stand mitten im Live-Spiel): Er lädt und ist
gekennzeichnet, das entspricht dem Auftrag und F12.
