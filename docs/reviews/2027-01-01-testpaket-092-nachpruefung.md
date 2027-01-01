# Nachprüfung Spur `testpaket-092` (#1620)

Agent **Claude Code (Modell laut Auftrag Claude Opus 5.6)** · 01.01.2027 · frische Sitzung ohne Implementierungskontext

Nachprüfung von [`2027-01-01-testpaket-092.md`](2027-01-01-testpaket-092.md) · bisher geprüfter Head `7b9917aca1d7414de459d91dd1bfbb85c13a37a2` ·
neuer Head `fe2fa6ac3a94fccc86f50facbefd0c066bb5d9cd` · Base `ef039fc576e8749844d975800a7cbd6a0f0cf155` · Umfang: Delta, T092-1, T092-2, F3 bis F7 (#1588)

`git range-diff`: Die drei geprüften Commits sind unverändert, neu sind `a3161d6e` (F3 bis F7) und `fe2fa6ac` (T092-1, T092-2).

## 1. Merge-Empfehlung

**Ja für diesen Head.** T092-1, T092-2 und F3 bis F7 sind behoben, F1 und F2 bleiben behoben. Keine Probe führte in einen Absturz oder Hänger,
kein vollständiger Ordner wurde abgewiesen. Neu sind zwei P3, beide ohne Wirkung im heutigen Spiel.

## 2. Befunde

**Auftrag**

- **T092-1 behoben.** Das Gegenbeispiel (`kb\231` genullt) ergibt jetzt die Meldung mit `kb\231.vga`, als Startargument und als gemerkter Ordner.
- **T092-2 behoben.** `TryLocate` prüft ohne weitere Angabe. Ohne diese Vorgabe werden 7 Tests rot.
- **F3 behoben.** `.HOK` ohne erste oder zweite Kennung, mit falscher Länge und mit gescheitertem Import: Meldungen ohne „?“. Alle Aufrufer, die den Text
  einer Ausnahme zeichnen, gehen durch `GameText.Simplify` (Codesuche `\.Message` in Core, Session, UI und Desktop).
- **F4, F5 behoben.** Siehe Abgleich in Teil 3. Die Datei liegt im Paket aus `release.yml`.
- **F6 behoben.** Gelesen: `BringToFront` sucht nur Fenster des Dialogthreads, nimmt über `GetLastActivePopup` auch die Rückfrage und tut ohne offene
  Wahl nichts. Die Wirkung belegt die Windows-Probe „Auftrag NUC 12“ am PR (gleicher Head), nicht diese Sitzung.
- **F7 behoben.** Ordner ohne `em.exe` als Startargument: „Es fehlt eine Originaldatei: em.exe.“

**Neue Befunde**

- **P3 · T092-3 · Ausnahmeliste nennt für „%“ einen falschen Grund; das Zeichen bliebe unsichtbar.** `OriginalschriftZeichenTests` nimmt
  `FinanceModule.RequestLoan` mit „Wortlaut des Originals mit „%““ aus. Das Original schreibt an dieser Stelle `#`, das in der Schrift mini als
  Prozentzeichen erscheint; „%“ hat in allen drei Schriften ein leeres Bild. Die Frage erschiene als „Geld verleihen (2.5 ) ?“. Heute sieht das
  niemand: `RequestLoan` ist für den Netzwerkmodus gedacht und wird nur von Tests gerufen. Vorschlag: `#` schreiben, Ausnahme streichen.
  [FinanceInbox.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/fe2fa6ac3a94fccc86f50facbefd0c066bb5d9cd/src/EishockeyManager.Core/Finanzen/FinanceInbox.cs#L215),
  [OriginalschriftZeichenTests.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/fe2fa6ac3a94fccc86f50facbefd0c066bb5d9cd/tests/EishockeyManager.UI.Tests/OriginalschriftZeichenTests.cs#L41)

  ```text
  $ strings -a gamedata/em.exe | grep '2\.5'
   leihen (2.5#).
   verleihen (2.5#).
  $ grep -rn 'RequestLoan(' src        # nur die Definition, kein Aufruf
  Probe über Assets: Zeichen mit CanEncode, deren Bild kein Pixel hat
  Mini: %     Flow: # % & @ ^ _ `     Bold: %
  ```

- **P3 · T092-4 · Zwei Stellen des Fixlaufs bemerkt kein Test.** Je Rückmutation bleiben alle 95 betroffenen Tests grün:
  - `GameText.Simplify` im Umbruch der Startmeldung entfernt
    ([GameFolderNotice.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/fe2fa6ac3a94fccc86f50facbefd0c066bb5d9cd/src/EishockeyManager.UI/Screens/GameFolderNotice.cs#L218)).
    Vorschlag: `Wrap` mit „ “ – … prüfen.
  - `raisePicker: FolderPicker.BringToFront` in
    [DesktopGame.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/fe2fa6ac3a94fccc86f50facbefd0c066bb5d9cd/src/EishockeyManager.Desktop/DesktopGame.cs#L213)
    entfernt; F6 wäre dann zurück. Auf diesem Head belegt die Windows-Probe die Übergabe.

**Hinweise ohne Befund**

- Der Zeichentest kennt als leeres Bild nur „%“. Der Schrift Flow fehlen auch `` # & @ ^ _ ` ``. Mit strengerer Liste meldet der Test 26 Textstellen; die
  gezeichneten davon, die ich verfolgt habe (Finanzen, Tabelle, Saisonende), benutzen mini, wo diese Zeichen ein Bild haben.
- `INSTALLATION.txt` nennt unter „Wo liegt was?“ den Ordner `Bestenliste` (neben `Spielstaende`) nicht. Falsch ist dadurch kein Satz.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh --schnell` auf sauberem Checkout des Heads, SDK 10.0.402: Ergebnis „bestanden“. CI auf dem Head grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6926 | 0 | 0 |

**Echtes Programm** (Linux, Xvfb, Release, je Start 7 s, eigener Einstellungsordner). Kein Start endete vorzeitig:

| Ordner | Argument | gemerkt |
|---|---|---|
| vollständig; alles in Großschreibung; ohne `tore` | Titelbild | Titelbild |
| `kb` leer (F1); `em.exe` 30 000 Byte (F2); ohne `em.exe` (F7) | Meldung | Meldung |
| `kb\231` genullt (T092-1); `kb\233` genullt | Meldung | Meldung |
| DOS-ZIP frisch entpackt | Titelbild | – |

Dazu: `kb` leer über `EM_GAMEDATA` und Start ganz ohne Ordner ergeben die Meldung.

**Kein Weg in die Absturzschleife:** 163 geprüfte Dateien je achtmal verfälscht (genullt, 0xFF, zweimal Zufall, zweite Hälfte oder ein Viertel genullt,
zweimal acht Byte geändert), zusammen 1304 Fälle. 1077 wies die Prüfung ab. Die 227 angenommenen Stände liefen ohne Ausnahme und ohne Hänger durch
Titelbild, alle Bilder, Klänge, fünf Eisflächen und Torszenen; bei Musik und Klängen zusätzlich rund 18 s Ton, bei `em.exe`, `kb\21` und
`kb\23` ein neues Spiel mit einem Spieltag.

**Ohne `tore`:** je vier Spieltage in allen drei Live-Darstellungen gespielt, kein Absturz, keine Torszene; mit `tore` erscheinen sie.

**`INSTALLATION.txt` gegen den Code**

| Aussage | Beleg |
|---|---|
| Meldungstitel, Knopf, Enter, Ziehen auf das Fenster | `GameFolderNotice`, `DesktopGame` (`FileDrop`) |
| Schreibweise egal, `TORE` verzichtbar, Mängel genannt | Proben oben; die Meldung nennt drei Namen und die Zahl der weiteren |
| merkt den Ordner erst, wenn er vollständig ist; Datei löschen lässt wieder fragen | `UpdateNotice`, `GameFolderSearch` |
| `gamedata`, Startargument, `EM_GAMEDATA` vor dem gemerkten Ordner | `GameFolderSearch.Candidates`, `TryLocate` |
| F8, F11, F12, Strg+Enter, Esc | `DesktopGame`, `BugReportWindow` |
| Ablage von Ständen, `AUTOSAVE.ems`, Einstellungen, Spielordner, Berichten | `SaveContext`, `GameSettings`, `BugReportControl.ForDesktop` |
| Originaldateien nur gelesen | alle Schreibzugriffe in `src` durchgesehen: keiner zielt von sich aus auf den Spielordner |
| nichts wird verschickt | keine Netzzugriffe in `src` außerhalb der Werkzeuge (Codesuche) |
| liegt im Paket, `gamedata` nicht | `release.yml`-Lauf 53191790695 auf diesem Head grün, Prüfschritt `test -s` bestanden |

Das Paket selbst konnte ich nicht herunterladen (Speicherort gesperrt). `dotnet publish` beider Projekte in einen Ordner legt hier dieselbe Datei ab.

**Rückmutationen** (Filter Spielordner, Installationstext, Originalschrift, GameText, GoalSceneRink; 95 Tests, unverändert alle grün):

| Rückmutation | rot |
|---|---:|
| Karten ohne Kacheln geprüft / Figuren nicht gezählt / falsche Datei beschuldigt (T092-1) | 4 / 3 / 2 |
| `TryLocate` ohne Vorgabeprüfung (T092-2) | 7 |
| Laden-Dialog ohne `Simplify` / dazu alte Meldungen (F3) | 1 / 3 |
| fest gezeichneter Text mit „–“ / halbe Ersatzpaare ungeschützt (F3) | 1 / 1 |
| Datei nicht ins Paket / falscher Ordner / F8 fehlt (F4) | 1 / 1 / 1 |
| Hinweis wieder „README“ (F5) | 7 |
| Klick und Enter holen die Wahl nicht / nur Enter (F6) | 1 / 1 |
| Startmeldung ohne `Simplify` / `DesktopGame` ohne `raisePicker` (T092-4) | 0 / 0 |

**Geänderte Tests:** `SpielordnerTests` schaltet die Prüfung für leere Probeordner ausdrücklich ab; das ist für die Suchreihenfolge richtig. Der PR
enthält keine Originaldaten.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Verhalten unter Windows nur aus „Auftrag NUC 12“; Umlaute im Windows-Editor ungeprüft.
