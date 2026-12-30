# Regeln für alle Agenten

Gilt für **jeden** Agenten (Claude Code, ChatGPT, andere) und für Menschen; setzt keinen Chatverlauf und kein Werkzeug voraus.
Werkzeugspezifisches steht getrennt (Claude Code: [CLAUDE.md](CLAUDE.md)) und darf nicht widersprechen. Zusammenarbeit, Rollen,
Übergabe, Merge-Prüfung: [docs/prozess/zusammenarbeit.md](docs/prozess/zusammenarbeit.md); Sonderfälle:
[docs/prozess/anhang.md](docs/prozess/anhang.md). Aktuelle Pakete: [docs/arbeitspakete.md](docs/arbeitspakete.md) („Aktuelle Runde“).

## 1. Projekt

Portierung des **Eishockey Managers** (Software 2000, DOS 1993) nach C#/.NET 10: zuerst originalgetreu (Pixel, Regeln, Abläufe),
danach Erweiterungen. **Sprache:** Deutsch in Doku, Kommentaren und Commit-Nachrichten; Code-Bezeichner englisch; Ausnahme: Testklassen und
-dateien dürfen deutsche Fachnamen tragen (Aufräumkonzept A3 = B, Nutzer 24.11.2026).

## 2. Harte Regeln

1. **Originaldateien, Videos und Ausschnitte daraus niemals committen** – auch nicht in Tests, Doku oder PR-Texten als Bild.
   `.gitignore` schützt `gamedata/`, `*.vga` usw.; Referenzbilder liegen nur im privaten Repo `kaaasi/eishockey-manager-referenz`
   und werden nie in dieses Repo kopiert.
2. **Nie direkt auf `main` schreiben.** Jede Änderung über Branch und Pull Request.
3. **Ein Branch – ein Agent.** Wer an einem Branch arbeitet, öffnet sofort einen Draft-PR und trägt sich als Bearbeiter ein.
   Fremde Branches nur nach dokumentierter Übergabe weiterführen.
4. **Keine Freigabe der eigenen Arbeit;** dafür gibt es ein unabhängiges Review (anderer Agent oder frische Sitzung ohne
   Implementierungskontext).
5. **Nur die eigenen Dateien ändern** (Dateigrenzen der Spur in `docs/arbeitspakete.md`). Gemeinsame Dateien (`GameState.cs`,
   `GameState.Integration.cs`, `MainMenuScreen.cs`, `Widgets.cs`, `MenuTiles.cs`, `EishockeyManager.slnx`, `README.md`) höchstens
   minimal und mit Begründung im PR. Im Kern folgen die Dateigrenzen den Modulordnern (§4). Neue Bausteine für alle → eigene Datei in `src/EishockeyManager.UI/`, im PR erwähnen.
6. **Erst reproduzieren, dann reparieren:** Befund nachstellen → roter Regressionstest → beheben.
7. **Marken im Code** (genau diese vier; `tools/kommentarpruefung.py` weist jede andere Marke ab): Belegtes `[ORIGINAL]` mit
   Fundstelle; nicht aus dem Original Belegtes `[APPROX]` mit kurzer Begründung (offene Originaltreue); Stellen **ohne Gegenstück im
   Original** (Plattform, Erweiterung) `[REMAKE]`; **bewusst anders als das Original** `[ABWEICHUNG]` mit Begründung, ohne
   Entscheidungs-ID (Nr. 8). Keine ungeprüfte Originaltreue behaupten.
8. **Keine Prozesshistorie in Kommentaren** (`src/**`, `tests/**`): keine Spur-, PR-, Review- oder Issue-Nummern, keine Entscheidungs-IDs,
   keine Projektrunden („seit Runde 27“). Kommentare sagen, was das Original tut und warum der Code es so macht (Fundstelle em.exe);
   die Geschichte steht in Git und PR. Bleiben dürfen die Marken aus Nr. 7, IDs der Markerliste (z. B. A667), Spielrunden eines
   Wettbewerbs und Adressen („Runde 0x5CF3“). `tools/pruefen.sh` prüft das mit `tools/kommentarpruefung.py`.
9. **Fehler des Originals (Nutzer 22.12.2026):** Eindeutige Fehler werden behoben, nicht nachgebaut – Geld oder Werte aus dem Nichts
   (z. B. Etat bei jedem Laden), Datenverlust, Absturz oder Hänger. Voraussetzung ist der Beleg am Original; im Code
   `[ABWEICHUNG]`, im PR unter „Fehler des Originals behoben“. **Zweifelsfälle** (Eigenheit oder Fehler?) entscheidet der Nutzer: bis
   dahin wie im Original, Frage in die Übergabe. „Wie im Original“ in einem Plan hebt diese Regel nicht auf; frühere Entscheidungen
   des Nutzers bleiben.

## 3. Einrichtung

| Was | Woher |
|---|---|
| .NET-SDK | Version aus `global.json` (10.0.402, `latestPatch`), jede Quelle; ohne Microsoft-Server: Release `claude-werkzeuge` (`tools/claude/setup-workspace.sh`, braucht `gh`). |
| NuGet-Pakete | `dotnet restore EishockeyManager.slnx` über nuget.org; ohne Zugang Offline-Spiegel im selben Release (`nuget-packages.tar.gz`). Versionen fest (`.github/scripts/versionen_pruefen.py`). |
| Originaldateien | Privates Repo [`kaaasi/eishockey-manager-referenz`](https://github.com/kaaasi/eishockey-manager-referenz): DOS-ZIP `original/Eishockey-Manager_DOS_DE.zip`, entpackt `original/gamedata/`; Verknüpfung nach `gamedata/`: [docs/originaldateien.md](docs/originaldateien.md). Ohne Leserechte eigene Kopie der DOS-Version (sonst beim Nutzer anfragen). |
| Referenzbilder | Referenz-Repo (Spuren und Reviews nur lesen; ablegen Leitstelle und Nutzer per PR, lokale Sessions auf dem Rechner des Nutzers legen selbst ab und mergen, `docs/vorlagen/spur-start.md`), `tools/claude/fetch-reference.sh`, Index `docs/referenz-videos.md`. |

Prüfen: `tools/pruefen.sh --schnell` (Build + Tests). Scheitern Build, Tests, Fetch oder GitHub-Schreibaktionen an der Umgebung
(kein `dotnet`, kein Netz, VSTest-Socket gesperrt, Freigabe abgelehnt): [docs/prozess/umgebung.md](docs/prozess/umgebung.md).
Blockierte Läufe sind keine Testergebnisse und werden als blockiert dokumentiert; Proxy, Sandbox und Freigaben nicht umgehen.

## 4. Aufbau

`Desktop (MonoGame) → UI (Bildschirme, 320×240-Palettenpuffer) → Session (Speichern, Aktionen) → Core (Spielzustand, Regeln)
→ Basics (Zufall, Datentypen) → Formats (Originaldateien)`

- `src/EishockeyManager.Formats` – Dateiformate (Bilder, Paletten, Datenbank, Fonts, Halle, Figuren); `docs/formate/dateiformate.md`.
- `src/EishockeyManager.Core` – Spielzustand und Regeln. `GameState`, `Club`, `Manager`, `Player` sind `partial`: **neue Daten eines
  Pakets in eine eigene Datei** im Ordner ihres Moduls (`Finanzen/FinanceModule.Kredit.cs` o. ä.).
  Neue Daten eines herausgelösten Moduls gehören in dessen Modulklasse (`Ablauf/GameModule.cs`), nicht in `GameState`: im Beispiel
  `partial class FinanceModule` in `Finanzen/FinanceModule.Kredit.cs`. Feldnamen müssen über Rahmen und Module eindeutig sein.
  Wer ein Zustandsfeld oder eine gespeicherte Aufzählung ändert, legt Stufe und Umstellungsschritt an, damit alte Spielstände laden
  (`docs/formate/spielstand.md`, „Format ändern“).
  Jede Datei des Spielkerns (Projekte Core, Basics und Session) liegt in genau einem Modulordner (`ModulordnerTests`): `Ablauf` (Rahmen,
  Tageslauf), `Saison`, `Spiel`, `Kader`, `Transfer`, `Finanzen`, `Wettbewerbe`, `Nationalmannschaft`, `Statistik`, `Originalstand`
  (Import, Export, Restfelder), `Spielstand` (Speichern, Session), `Zufall`. Eine Datei enthält nur Teile ihres Moduls; die Dateigrenzen
  einer Spur nennen Modulordner.
  In `Originalstand` stehen Import, Export und Restfelder in der Klasse des Moduls, dessen Zustand sie schreiben, je Datei ein Modul oder
  der Rahmen; dieser (`OriginalImport.cs`, `OriginalExport.cs`) hält die Reihenfolge der Schritte und seine eigenen Felder.
- `src/EishockeyManager.Session` – über Core: Speichern und Laden, `GameSession` und die Aktionen der Oberfläche (`…Actions`,
  `TransferReferences`). Core kennt dieses Projekt nicht: Eine Spielregel kann nicht speichern, laden oder eine Aktion rufen.
- `src/EishockeyManager.Basics` – unter Core: Zufall, Aufzählungen und kleine Datentypen. Ein neuer Typ, der keinen Typ aus Core braucht
  (Aufzählung, Ergebnis, Datensatz), kommt hierher in den Ordner seines Moduls, sonst nach Core.
  Beide Projekte haben die Modulordner und den Namensraum `EishockeyManager.Core`. Architekturtests über den Kern nehmen die Projekte aus
  `CoreAssemblies` (Tests), nie `typeof(GameState).Assembly` allein.
- `src/EishockeyManager.UI` – ein `Screen` je Bildschirm, zeichnet in `Surface` (320 × 240 Byte + Palette); Bausteine des Originals
  in `Widgets.cs` (Rahmen aus kb\2, Knöpfe, Lampen, Smileys …).
- `src/EishockeyManager.Audio`, `src/EishockeyManager.Tools` (`emtool`: Export, Datenbank, Bildschirmfotos), `src/EishockeyManager.Viewer`;
  `tests/` – xUnit, je Schicht ein Projekt.

**Verbindliche Architekturregeln:**

- **Zeit vergeht nur über `GameState.Continue()`.** Was je Tag, Woche oder Saison passiert, wird in
  `src/EishockeyManager.Core/Ablauf/GameState.Integration.cs` angeschlossen – keine eigenen Nachhol-Zähler.
- **Echte Einnahmen und Ausgaben nur über `GameState.Book(manager, kategorie, betrag)`.** Neutrale Umbuchungen (Bank, Sparbuch,
  Aktien zum Kurswert, Kredite zwischen Managern) sind kein Aufwand und bleiben getrennt.
- **Bildschirme verändern keinen Spielzustand durch bloßes Öffnen** (keine Zeit, kein Training, kein Markt, kein Zufall). Was das
  Original beim Aufbau des Hauptmenüs ändert (Kennzeichen „neue Nachricht“, Neuaufstellung mit „automatisch aufstellen“,
  Gehaltsfaktor je Managerzug; em.exe Datei 0x44E22), ist ein Ereignis im Spielkern: `GameState.OnMainMenu(manager, isReturn)` bzw.
  der Zuganfang in `GameState.HotSeat.cs`. Das Hauptmenü ruft es genau einmal je Aufbau auf und zeichnet nur (Nutzer E4 = B,
  03.11.2026). Ebenso Ereignisse im Spielkern sind die Züge einer Benutzerwahl, die das Original aus dem gemeinsamen Zufall zieht:
  Aufdecken der DEB-Pokal-Auslosung nach „Aber klar“ (`CompetitionModule.OnDebCupDrawLive`) und Zwinkern je live gezeigter Minute
  (`LiveClock.ForGame`); Öffnen allein zieht nicht (Nutzer 13.12.2026). Keine weiteren Ausnahmen.
- Neue Bildschirme für eine Menükachel ohne fremde Dateien anmelden (Name exakt wie in `Screens/MenuTiles.cs`):

  ```csharp
  internal static class FinanzenMenuEntries
  {
      [MenuEntry("Finanzen")]
      private static Screen Open(ScreenHost host, Screen back) => new FinanzenScreen(host, back);
  }
  ```

- Bildschirmfoto-Abläufe: eigene Datei in `src/EishockeyManager.Tools/Scenarios/`, Methode mit `[Scenario("name")]` und
  `ScreenDriver` (`StartNewGame()`, `PlayMatchDay()`, `OpenTile(…)`, `Click`, `Type`, `Press`, `Save`); ausführen:
  `dotnet run --project src/EishockeyManager.Tools -- screens gamedata <ziel> <ablauf>`.

**Originaltreue:** (1) **Vorlage:** Referenzbilder (1 Bild/s, auf 320 × 240 zugeschnitten: 720p 960 × 720 ab x = 320, 360p
480 × 360 ab x = 0), Originalgrafiken (`emtool export`), Disassembly von `em.exe` (`ndisasm`, `docs/reverse-engineering.md`),
`docs/anforderungen/bildschirme.md`. (2) **Vermessen:** Template-Matching (z. B. Python mit numpy/scipy/PIL); Videobilder sind um
ca. (−0,25 | +0,5) Pixel verschoben und leicht unscharf (`docs/portierung.md`). (3) **Farben:** Paletten auf 6 Bit maskieren
(`Palette.DacToRgb`), häufige Indizes in `Colors` (`Assets.cs`). (4) **Markieren** nach Regel 2.7. (5) **Prüfen:** Bildschirmfoto
rendern, mit dem Videobild vergleichen, Test schreiben.

## 5. Tests

- **Einheitliche Prüfung `tools/pruefen.sh`** (Warnungen als Fehler, gibt die Tabelle für den PR aus):
  - **Normaler PR:** `--schnell` – ein Lauf mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`, enthält alle synthetischen Tests); den Lauf
    ohne Daten übernimmt die CI. Ohne Originaldaten läuft `--schnell` wie die CI → im PR „Originaldaten nicht geprüft“.
  - **Alle drei Läufe** (ohne Option: mit Daten, ohne Daten `EM_SKIP_GAMEDATA=1`, Pflichtlauf ohne Daten, der scheitern **muss**) nur
    bei Integrations-PRs, Erstreviews und Änderungen an der Test-Infrastruktur (`tests/**/Support/`, Testprojekte,
    `tools/pruefen.sh`, `.github/`). Fixläufe und Nachprüfungen: `--schnell` (`zusammenarbeit.md` §5).
  - Wer `tools/pruefen.sh` ändert, führt zusätzlich `tools/pruefen-selbsttest.sh` aus (Testdouble, kein SDK nötig).
  - Während der Arbeit nur betroffene Tests (`dotnet test <projekt> --filter …`), die volle Prüfung erst vor dem Push.
- Tests mit Originaldaten **nur** mit `[GameDataFact]`/`[GameDataTheory]` und `TestGameData.Load()`
  (`tests/EishockeyManager.UI.Tests/Support/GameDataFact.cs`). Nie „ohne Daten einfach `return`“.
- **Hängeschutz:** `tools/pruefen.sh` und die CI brechen einen Testlauf ohne Fortschritt nach 20 Minuten ab und nennen die
  hängenden Tests (`--blame-hang-timeout`; Kurzlimit für Proben: `EM_HANG_TIMEOUT=30s`). Ein Hänger ist ein Fehler im Test, kein
  Grund, das Limit zu erhöhen.
- **„Original zieht endlos“:** Vermerkt ein Befund, dass das Original endlos zieht oder nur unter einer Bedingung endet, braucht der
  Test eine Machbarkeitsprüfung im Aufbau (Bedingung vorab herstellbar?) oder einen Abbruchzähler. Das Erstreview prüft das mit
  (`zusammenarbeit.md` §5). Empfehlung für Testaufbauten: eigener Zufallsstartwert je Testfall statt einer fortlaufenden Folge.
- Zeit in Tests nur über die Zeitleiste: `TestSeason.PlayMatchDay(game)` / `PlayRegularSeason(game)`.
- **Mehrsaisonprobe:** Wer Saisonwechsel, Kader oder Geld berührt, liefert einen Test über mindestens 4 Saisonwechsel (passiver und
  aktiver Manager).
- Die CI hat **keine** Originaldaten: grün belegt nur den synthetischen Teil; den Lauf mit Originaldaten lokal ausführen und im PR
  mit Zahlen nachweisen. Testanzahl ist keine Abnahme.

## 6. Git und Pull Requests

- **Branches:** `paket/<spur>`, `fix/<thema>`, `prozess/<thema>`, `integration/<runde>`, `review/<pr>` (nur die Review-Datei). Vor
  jedem Push `git fetch origin && git rebase origin/main` und `tools/pruefen.sh` grün.
- **Commits** auf Deutsch, aussagekräftig, mit Agenten-Trailer (z. B. `Co-Authored-By: ChatGPT <noreply@openai.com>`) – alle
  Agenten schreiben über dasselbe GitHub-Konto.
- **Kleine PRs gegen `main`**, Beschreibung nach `.github/pull_request_template.md` (Base-/Head-SHA, Fehler vorher, Regressionstest
  rot→grün, Testtabelle, Restlücken, `[APPROX]`); per Weboberfläche oder REST (`POST /repos/kaaasi/eishockey-manager-redone/pulls`),
  GraphQL ist nicht überall erreichbar.
- **Status** einer Spur nur im eigenen Abschnitt von `docs/arbeitspakete.md`.
- **Übergabe immer:** Jede Sitzung endet – fertig wie bei Abbruch – mit einem Übergabekommentar im PR (`docs/handoffs/VORLAGE.md`,
  `zusammenarbeit.md` §3).
- **Gemergt wird nur von Leitstelle oder Nutzer** nach der Merge-Prüfung (`zusammenarbeit.md` §6).

## 7. Sparsam arbeiten

Jede Nachricht und jede gelesene Datei kostet Tokens – bei allen Agenten:

- **Antworten an den Nutzer knapp:** Ergebnis, Entscheidungsbedarf, nächster Schritt, mit Links. Keine Zusammenfassung des
  Arbeitswegs, keine Wiederholung dessen, was in PR, Review oder Repo steht, keine Tabelle, wo ein Satz reicht; ausführlich nur auf
  Wunsch.
- **Vorlagen nicht ausschreiben:** Spurstart, Review-Anfrage und Leitstelle laufen über die **Kurzaufrufe** in `docs/vorlagen/`; die
  Leitstelle gibt dem Nutzer nur den ausgefüllten Kurzaufruf.
- **Gezielt lesen:** in `docs/arbeitspakete.md` nur die aktuelle Runde und die eigene Spur; `docs/archiv/`, ältere Reviews und
  `docs/prozess/anhang.md` nur bei Bedarf. Diffs zuerst mit `--stat`, Logs gefiltert (`tail`, `grep`).
- **Lange Inhalte ins Repo** (Bericht, Plan, Review), im Chat nur der Verweis.
- **Tests nach Bedarf** (§5).

## 8. Wo was steht

| Thema | Datei |
|---|---|
| Zusammenarbeit, Rollen, Übergabe, Review, Merge-Prüfung | `docs/prozess/zusammenarbeit.md` |
| Sonderfälle: Vertretung, GitHub Free, Gesamtreview, Codex, geplante Läufe der Leitstelle | `docs/prozess/anhang.md` |
| Eingeschränkte Arbeitsumgebungen (SDK, Netz, VSTest, Freigaben) | `docs/prozess/umgebung.md` |
| Arbeitspakete, Dateigrenzen, Abnahme, Status | `docs/arbeitspakete.md` |
| Kurzaufrufe: Spurstart, Review-Anfrage, Leitstelle, DOSBox-Aufnahme | `docs/vorlagen/` |
| Unabhängige Reviews / abgeschlossene Runden | `docs/reviews/` / `docs/archiv/` |
| Dateiformate, Reverse Engineering, Portierung | `docs/formate/`, `docs/reverse-engineering.md`, `docs/portierung.md` |
| Saisonablauf, Tagesablauf | `docs/saison.md`, `docs/tagesablauf.md` |
