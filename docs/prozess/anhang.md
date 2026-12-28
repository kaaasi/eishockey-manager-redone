# Anhang zur Prozessdoku – Sonderfälle

Nur bei Bedarf lesen. Ergänzt [zusammenarbeit.md](zusammenarbeit.md) und die Vorlagen in `docs/vorlagen/`; bei Widerspruch gilt
`AGENTS.md`. Die Leitstelle liest den Anhang vollständig.

## A. Vertretung der Leitstelle

Ist die Leitstelle nicht verfügbar (z. B. Kontingent erschöpft):

1. Der Nutzer ernennt ausdrücklich einen anderen Agenten (Nachricht an den Agenten; Eintrag in `zusammenarbeit.md` §1 per PR,
   sobald möglich).
2. Die neue Leitstelle liest `AGENTS.md`, `zusammenarbeit.md`, diesen Anhang, `docs/arbeitspakete.md` (aktuelle Runde), die
   offenen PRs mit Übergabekommentaren und die letzten Reviews – mehr ist nicht nötig.
3. Gleiche Regeln: Merge-Prüfung (`zusammenarbeit.md` §6), Review durch eine andere Sitzung oder einen anderen Agenten. **Hat sie
   selbst umgesetzt, gibt sie nicht selbst frei.** Steht kein zweiter Agent bereit, entscheidet der Nutzer anhand des
   dokumentierten Review- und Teststands.
4. Kann der Agent nicht mergen (fehlende Rechte), bereitet er die Merge-Prüfung als PR-Kommentar vor; der Nutzer merged in der
   Weboberfläche (§6 Nr. 7 beachten).
5. Kehrt die alte Leitstelle zurück, übernimmt sie per Übergabekommentar bzw. Eintrag in §1.

Es gibt **keine automatische Integration**, nur weil ein Kontingent erschöpft ist.

## B. GitHub Free: was gilt, was nicht (geprüft 27.10.2026)

| Funktion | Lage im privaten Repo | Folge |
|---|---|---|
| Branch-Schutz, Rulesets, Pflicht-Checks, Pflicht-Reviews | nicht verfügbar (HTTP 403 „Upgrade to GitHub Pro“) | Prozessregeln (§6), keine technische Sperre |
| Merge per REST mit `sha` | verfügbar | einzige serverseitige Bindung an den geprüften Head |
| Draft-PRs | verfügbar | Sperre für Branches und Zwischenstände |
| Issues, Labels, Milestones | verfügbar | Befunde als Issues (§5) |
| GitHub Actions | 2.000 Minuten/Monat, 500 MB Artefakte (stündlich gemessen) | Verbrauch beobachten, Artefakte sparsam |
| CODEOWNERS | ohne Branch-Schutz wirkungslos | nicht eingesetzt |

## C. Gesamtreview am Rundenende (risikoorientiert, Nutzer 10.11.2026)

Ziel: Entspricht das Remake dem Original hinreichend, und enthalten die Änderungen der Runde konkrete Fehler? Nachgeprüft wird nur
das Delta von Fixes aus dem Gesamtreview (nur bei P0/P1, sonst Delta-Prüfung der Leitstelle, `zusammenarbeit.md` §5 Punkt 4).
Prüflauf: `tools/pruefen.sh --schnell` auf dem Head (`AGENTS.md` §5); ohne Originaldaten läuft er wie die CI, dann im Bericht
„Originaldaten nicht geprüft“ (#712/P3-3). Die Leitstelle setzt im Kurzaufruf hinter „Besonders prüfen:“ diesen Absatz ein und
ergänzt die riskantesten Änderungen der Runde:

> Risikoorientiert, keine Vollinventur: Prüfe bevorzugt riskante Änderungen und Übergänge – Laden und Speichern, Tages- und
> Saisonwechsel, Finanzen, Wettbewerbe, Kader, Bedienung – und die Entscheidungen der Runde. Nutze Originalstände, Bildschirmfotos und
> `em.exe` gezielt dort, wo sie eine relevante Frage klären. Führe die genannten Gegenbeispiele erneut aus. Tests und Mutationen dienen
> der Untersuchung konkreter Risiken oder vermuteter Fehler; keine Mutation jedes Tests und keine Einzelrückführung jedes Sollwerts,
> Fingerabdrucks oder jeder Saat. Melde Testlücken als solche (Kennzeichen „Testlücke“), getrennt von nachgewiesenen Produktfehlern.
> Bekannte `[APPROX]`-Punkte und die erwartet offenen Issues nur bestätigen, nicht als neue Befunde melden. Die Merge-Empfehlung
> richtet sich nach den konkreten Befunden, ihrer Auswirkung und den verbleibenden relevanten Unsicherheiten; nicht Geprüftes nennst
> du kurz, es bedeutet nicht von selbst „Nein“. Höchstens 120 Zeilen; reicht eine Sitzung nicht, Bericht mit Stand ablegen, Fortsetzung
> als neue Datei `<datei>-teil<n>.md` auf neuem Branch (siehe `docs/prozess/anhang.md` D).

Die umfassende Prüfung aller Tests, Sollwerte, Originalfundstellen, Bildschirmzustände und Entscheidungen erfolgt einmal als
gesonderte **Abschlussprüfung**, wenn alles umgesetzt ist (vor v1.0), nicht in den Runden.

## D. Aufrufe für ChatGPT/Codex (Erfahrung Leitstelle Runde 13, 05.11.2026)

Codex klont das Repo beim Start mit dem dort gewählten Branch und legt den PR selbst an. **Netz (#712/N-02):** Reviews durch
ChatGPT laufen in Codex **mit Netzzugang** (Vorgabe); nur dann setzt Codex Labels. Hat die Umgebung nach dem Klonen kein Netz
(beobachtet Runde 13: `git fetch`/`clone` scheitern mit „Failed to connect to proxy port 8080“), setzt Codex kein Label – die
Leitstelle wartet auf den Review-PR `review/*` und setzt das Label beim Auswerten. Für jeden Kurzaufruf an ChatGPT gilt in beiden Fällen:

1. **Head nur auf dem gewählten Branch:** Der Head-SHA ist der Stand des Branches, den der Nutzer in Codex wählt (meist `main`);
   liegt er auf einem anderen Branch (z. B. Fix-PR), nennt die Leitstelle diesen Branch. Base und ältere Stände liegen in dessen Historie.
2. **Ablage immer neu:** neuer Branch `review/<thema>`, neue Datei, neuer PR; nie einen bestehenden Branch fortschreiben, auch
   nicht bei einer Fortsetzung (dann `…-teil<n>.md`).
3. **Keine Netzbefehle im Aufruf:** keine Vorprüfung mit `git fetch`, `git ls-remote` oder `add_repo`, weil nach dem Klonen nicht
   sicher Netz besteht (#724/N5). Originaldaten und Spielstände
   kommen über den GitHub-Connector oder das Setup der Codex-Umgebung; fehlen sie, gehört das als offener Prüfbereich in den Bericht.
4. Der Zugriffsabsatz aus `spur-start.md` gilt nur für Claude-Läufe.

## E. Review ohne vollständigen Klon (zu `review-anfrage.md` Schritt 2)

Fehlen Commit oder Bericht im Checkout und scheitert der Fetch, einen verfügbaren GitHub-Connector nutzen (Compare, Dateien mit
festem Head-Ref, früherer Bericht, PR-Kommentare) und den Checkout für Build und Tests darüber rekonstruieren, soweit möglich. Den
vollständigen Git-Tree einschließlich Dateimodi und gelöschter Pfade gegen den Zielcommit verifizieren: Tree-SHA des Checkouts
(z. B. `git add -A && git write-tree`) gleich Tree-SHA des Zielcommits; Blob-Hashes einzelner Dateien genügen nicht
(`umgebung.md`). Ist das nicht erbracht (nicht möglich, unterlassen, abweichend, nur teilweise), Grenze und blockierte Prüfungen
dokumentieren; Läufe daran sind höchstens Diagnose, im Bericht „unverifizierter Stand“, kein Test des exakten Heads.
Dokumentieren, ob nur Codelesen oder auch Ausführung am nachgewiesenen Checkout erfolgte.

## F. Geplante Läufe – Leitstelle

- **Zugriff vor dem ersten `create_trigger` der Sitzung:** Läufe erhalten nur die Repos, die die **anlegende Sitzung** eingebunden
  hat (beobachtet 01.11.2026: zwei Spurläufe ohne Referenz-Repo blockiert, #291, #295); `add_repo` steht im Lauf nicht verlässlich
  bereit. Deshalb vorher `leitstelle-start.md` Schritt 0 erledigt (beide Repos `push`, belegt durch das `add_repo`-Ergebnis) und
  `git ls-remote https://github.com/kaaasi/eishockey-manager-referenz HEAD` erfolgreich – sonst keinen Lauf anlegen und dem Nutzer
  melden (Fehlermeldung von `add_repo` bzw. `ls-remote`). Jeder Startaufruf enthält den Zugriffsabsatz aus `spur-start.md`.
- **Name (Nutzer 11.11.2026):** jeder geplante Lauf heißt `EM R<runde> <Name>`, z. B. `EM R16 Spur pool – Fortsetzung 1`,
  `EM R16 Erstreview #765 pool` – auch Reviews, Fixläufe und Nachprüfungen; ebenso Spuren und lokale Sessions auf dem Rechner des
  Nutzers (Nutzer 10.12.2026).
- **Modell:** nach dem Anlegen mit `update_trigger` setzen, wenn es von Opus abweicht – nur auf ausdrücklichen Wunsch des Nutzers
  (z. B. bestätigter Plan bzw. Go mit Modell) oder für Mechanisches nach `zusammenarbeit.md` §5 „Modellwahl“ (Nutzer 09.11.2026).
- **`spur-wartet` durchsehen:** Läufe legen keine Aufgaben an (R15-E4). „Fortsetzung anlegen – Leitstelle“ heißt, die Aufgabe mit
  dem Prompt aus der Übergabe anlegen – vorher gegen den Kurzaufruf „Geplanter Lauf mit Teilen“ prüfen; abweichen dürfen nur
  Spur, Modell, Zähler und PR-Nummer (R9F-03). Ebenso die Nachprüfung nach einem Fixlauf mit P0/P1 (Kurzaufruf aus
  `review-anfrage.md`, Delta und Befunde aus der Übergabe).
  Draft-Status, den ein Lauf nicht aufheben konnte, hebt die Leitstelle selbst auf (`…/pulls/<nr>/ccr/ready_for_review`), nicht der
  Nutzer. Wartet ein Punkt auf den Nutzer, entfernt sie `spur-wartet`, sobald sie ihn vorgelegt und das im PR vermerkt hat (#712/N-01).
- **Warten über Labels** (`zusammenarbeit.md` §5 Punkt 8) gilt für die **Sitzung der Leitstelle**, wenn sie kurz auf etwas wartet (für
  Vorbedingungen in Läufen: „Abwesenheit vorbereiten“): eine Warteschleife fragt **je Label eine Abfrage**
  (`gh api …/issues?labels=<label>&state=open`; mehrere Labels in einer Abfrage sind UND-verknüpft), bei Reviews durch ChatGPT/Codex
  zusätzlich offene PRs mit Head `review/*`; Intervall 60 s. Claude: Schleife im Hintergrund (`run_in_background`), Obergrenze
  rund zwei Stunden (z. B. `for i in $(seq 1 115)`), danach abbrechen und den Lauf prüfen; für längeres Warten `send_later`
  (in Runde 34 verlässlich); nach einem Neustart der Arbeitsumgebung Schleifen neu anlegen.
- **Integration (Erfahrung Runde 22):**
  - Spuren mit Migration nacheinander mergen; den Rebase-Fixlauf der nächsten erst nach dem vorherigen Merge anlegen (sonst
    doppelte Schemanummer).
  - Nach jedem Merge die übrigen offenen PRs auf Konflikte prüfen; ohne Konflikt gilt `leitstelle-start.md` Schritt 2 (#922 wurde
    nach #923 rot). Für fertige oder im Review stehende PRs zusätzlich das Merge-Ergebnis lokal **bauen** (`dotnet build
    EishockeyManager.slnx -warnaserror`): Textlich konfliktfrei heißt nicht baubar (Runde 34: #1451 nach #1452). Schlägt es fehl,
    Kommentar im PR und Rebase im nächsten Fixlauf.
  - Hat ein Lauf nur einen Teil der Tests nachgeprüft (kein voller `--schnell` auf dem Head), vor dem Merge selbst einen vollen
    `--schnell`-Lauf.
  - Braucht eine Originalregel einen Aufruf beim Klicken oder Verlassen eines Bildschirms außerhalb der Dateigrenzen, entscheidet
    die Leitstelle: minimaler Aufruf eines Kern-Ereignisses im Bildschirm (Muster A858/A553/A808); der Lauf blockiert dafür nicht.
  - (Runde 23) Die Leitstelle darf in der Reihenfolge der Fertigstellung statt in der Planfolge integrieren; Grund im
    Merge-Kommentar.
  - (Runde 23) Setzt ein Fixlauf neben Befunden eine neue Regel um (z. B. nach einer Nutzerentscheidung), braucht er immer eine
    Nachprüfung, auch wenn die Befunde nur P2/P3 sind (`zusammenarbeit.md` §5 Punkt 3).
  - (Runde 23) Eigene Rückmeldungen per `send_later` nur so viele wie nötig anlegen; abschalten lassen sie sich nicht (scheitert an
    der automatischen Freigabe).
- **Nachträge gehören in den Auftrag (Nutzer 28.12.2026):** Ein Zusatz zu einem angelegten Lauf kommt mit `update_trigger` in den Prompt
  des Laufs, solange er nicht gestartet ist; ein PR- oder Issue-Kommentar allein genügt nicht (Runde 34: Zusatz im PR-Kommentar nicht
  umgesetzt). Ist der Lauf gestartet, bekommt der nächste Lauf den Zusatz im Prompt. Der Prompt darf auf einen Kommentar der Leitstelle
  verweisen, muss ihn dann aber ausdrücklich nennen.
- **Abwesenheit vorbereiten (Nutzer 22.12.2026, neu gefasst 28.12.2026):** `create_trigger` kann stundenlang auf eine Freigabe warten;
  bei Abwesenheit des Nutzers legt die Leitstelle deshalb nichts Neues an, sondern **vorher die ganze Kette**: Spur, Erstreview,
  Fixlauf, Nachprüfung und einen Reservelauf. `send_later` und `update_trigger` funktionieren auch ohne den Nutzer.
  - **Aufrufe:** Kurzaufruf „Vorab angelegt“ aus `spur-start.md` (Fixlauf) bzw. `review-anfrage.md` (Erstreview, Nachprüfung). PR über den
    Branch `paket/<spur>`; die Review-Datei mit festem Namen steht in allen Prompts gleich.
  - **Vorbedingung im Prompt jedes Folgelaufs:** woran er erkennt, dass er dran ist (Label, Übergabe „fertig“ mit Base- und Head-SHA; den
    Head nimmt das Review aus der Übergabe, der Fixlauf aus der Review-Datei), Abfrage alle 10 Minuten, Höchstdauer 6 bis 8 Stunden, danach ohne
    Änderung enden. Fällt die Aufgabe weg (PR gemergt, keine Befunde, nur `leitstelle-delta`), sofort enden.
  - **Fixlauf** wartet auf `review-ja` oder `review-nein` und behebt auch P3 eines „Ja“ (`zusammenarbeit.md` §5
    Punkt 5). **Nachprüfung** nur nach P0/P1 oder neuer Regel; vorab angelegt ersetzt sie die sonst nach dem Fixlauf angelegte.
  - **Reservelauf** für Unvorhergesehenes (Fortsetzung, zweiter Fixlauf, Rebase): arbeitet nur, wenn im PR ein Kommentar der Leitstelle
    „Auftrag Reservelauf“ mit Umfang und Head steht.
  - **Vorab angelegte Fortsetzungen** tragen den Zusatz: „Vorab angelegt: Fehlt die Übergabe des vorherigen Teils, ist etwas blockiert
    oder die Spur fertig, sofort beenden, nichts ändern, kein Label, kein Kommentar.“ Sie zählen nur, wenn sie übernehmen.
  - Nach dem Anlegen mit `list_triggers` prüfen, ob alle Läufe da sind. Die Leitstelle sieht per `send_later` nach, merged Geprüftes und
    sammelt Fragen bis zur Rückkehr. Uhrzeiten nennt sie in der Ortszeit des Nutzers; `run_once_at` immer mit Zeitzone schreiben.
- **Fortsetzung 2 ist der Prüfpunkt (Nutzer 22.12.2026):** Ist die Spur nach der zweiten Fortsetzung nicht fertig, entscheidet die
  Leitstelle vor der dritten: Rest als eigene Spur oder Issue herauslösen oder begründet weiterführen (Kommentar im PR).
- **CI hängt (Erfahrung Runde 16):** Stehen `pull_request`-Läufe ohne Job auf `queued` (z. B. Actions-Budget), lassen sie sich
  weder abbrechen noch neu starten; Ersatz ist ein Lauf per `workflow_dispatch` auf dem Branch (`gh workflow run build.yml --ref
  <branch>`), der denselben Head baut und für §6 Nr. 3 zählt. Seit R16-E3 (12.11.2026) ist das Code-Repo öffentlich.
- **Ende eines Laufs (Nutzer 22.11.2026):** Läufe melden ihr Ende selbst – die Leitstelle legt jeden Lauf mit
  Push-Benachrichtigung an (`create_trigger` mit `notifications: {push: true}`). Solange Läufe offen sind, plant die Leitstelle
  zusätzlich eigene Rückmeldungen in ihre Sitzung (`send_later`, etwa 60–90 Minuten) und arbeitet dann Fertiges ab (Erfahrung
  Runde 22: Läufe warteten sonst tagelang). Vor jeder Statusauskunft `list_triggers` (`last_run.status`/`finished_at`) prüfen,
  nicht nur den PR; ein Draft-PR heißt nicht „läuft noch“. Bei ChatGPT/Codex-Reviews Titel und Head-SHA der Review-Datei vor der
  Auswertung prüfen.

## G. Claude Code: Git im flachen Klon (Erfahrung Runde 11)

- Fetch-Regeln für einzelne Branches (`remote.origin.fetch`) brechen `git fetch` ab, sobald der Branch auf GitHub gelöscht ist
  („couldn't find remote ref“) – dann `git config --unset-all remote.origin.fetch 'refs/heads/<b>:'` (zweites Argument ist ein
  regulärer Ausdruck, ohne führendes `+`; Treffer vorher mit `git config --get-all remote.origin.fetch` prüfen).
- Meldet der Stop-Hinweis „unpushed commits / no remote branch“, obwohl gepusht ist, fehlt nur das Tracking:
  `git config branch.<b>.remote origin`, `branch.<b>.merge refs/heads/<b>` und Fetch-Regel
  `+refs/heads/<b>:refs/remotes/origin/<b>` eintragen, dann `git fetch`.
