# Vorlage: Start einer Spur

**Kurzaufruf** (das ist alles, was der Nutzer in den neuen Chat schreibt):

> Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `<name>`. Agent: `<Claude Code | ChatGPT | …>`.
> Besonderheiten: `<nur falls nötig, sonst weglassen>`

**Geplanter Lauf mit Teilen** (Startaufruf der Leitstelle; die Fortsetzung hängt `Fortsetzung <n> von 3, Übergabe in PR #<nr>.` an):

> Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `<name>`. Agent: Claude Code.
> Unbeaufsichtigt, keine Rückfragen. Teile und Fortsetzung nach Abschnitt „Teile und Fortsetzung“ (höchstens 3 je Spur);
> keine geplanten Aufgaben anlegen. Modell der Spur: `<modell>`.
> Zugriff zuerst prüfen: `git ls-remote https://github.com/kaaasi/eishockey-manager-referenz HEAD`. Scheitert das,
> `add_repo` (ggf. erst per `ToolSearch` mit `select:mcp__claude-code-remote__add_repo` laden; meist nicht vorhanden) für
> `kaaasi/eishockey-manager-referenz` (access read) und erneut prüfen; bleibt es unerreichbar, sofort blockiert melden (genaue
> Fehlermeldungen von `ls-remote` und `ToolSearch`), keine Code-Arbeit. Meldung: Benachrichtigung an den Nutzer; gibt es einen
> PR der Spur, dort Kommentar und Label `spur-wartet`; sonst keinen PR anlegen.

Der Zugriffsabsatz steht in **jedem** Startaufruf eines geplanten Spurlaufs (Spur, Fortsetzung) wörtlich und unverändert; Reviews nach
`review-anfrage.md` nur, wenn Daten nötig sind („keine Code-Arbeit“ heißt dort „kein Review“). Voraussetzung der Leitstelle:
`docs/prozess/anhang.md` F. Geplante Läufe erben Schreibrecht auf das Referenz-Repo, Spuren und Reviews schreiben dort trotzdem
nie; fehlen Daten oder Bilder, im PR melden – ablegen nur Leitstelle, Nutzer oder lokale Sessions (siehe unten).

**Lokale Session auf dem Rechner des Nutzers** (JK-OPTIPLEX, Windows; z. B. DOSBox-Spuren; Nutzer 08.–10.12.2026):

> EM R<runde> <Name> – Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `<name>`.
> Agent: Claude Code (lokal, JK-OPTIPLEX). Zuerst in beiden Klonen unter `C:\Github-Repos\` (`eishockey-manager-redone`,
> `eishockey-manager-referenz`) `git fetch origin` und `main` auf `origin/main` bringen (nur ohne lokale Änderungen, sonst
> Rückfrage). Originaldaten aus dem Referenz-Klon; Software nur nach Rückfrage installieren; Rückfragen an den Nutzer erlaubt.
> Bilder und Spielstände legst du selbst im Referenz-Repo ab und mergst sie selbst (Branch `daten/<name>`, PR und Merge per
> `gh api`); Link im Code-PR; nichts davon ins Code-Repo (Regel 2.1). Besonderheiten: `<nur falls nötig>`

Lokale Sessions sind die Ausnahme zu „Spuren schreiben nie ins Referenz-Repo“: sie legen Daten selbst ab und mergen sie (Nutzer
08.12.2026). DOSBox-Verläufe: alle Tage mitschneiden, nicht nur die gefragten (Nutzer 22.12.2026). Name jeder
Session, jedes Laufs und jeder Spur: `EM R<runde> <Name>` (Nutzer 10.12.2026).

**Einzelner Folgeteil ohne Fortsetzung:** wie „Geplanter Lauf mit Teilen“, aber statt „Teile und Fortsetzung … (höchstens 3 je
Spur);“ der Satz „Teile nach Abschnitt ‚Teile und Fortsetzung‘; nur Teil <n>, keine Fortsetzung;“ – es gilt „Teile und
Fortsetzung“ ohne Schritt 5 (R9F-02).

**Keine geplanten Aufgaben aus Läufen (R15-E4, Nutzer 10.11.2026):** Das Anlegen aus einem Lauf heraus verlangt eine Bestätigung
des Nutzers im Chat des Laufs. Läufe rufen deshalb nie `create_trigger` auf; Fortsetzung und Nachprüfung stehen als fertiger
Startaufruf (Name, Prompt, Soll-Modell) im Übergabekommentar, dazu Label `spur-wartet`. Die Leitstelle legt sie an
(`docs/prozess/anhang.md` F).

**Fixlauf** (geplanter Lauf, Nutzer 10.11.2026): Startaufruf wie „Geplanter Lauf mit Teilen“ mit Auftrag „Befunde `<IDs>` aus `<review-datei>` zu PR
#`<nr>` beheben, Head vorher `<sha>`“ – ohne Befund (nur Rebase/Planpflicht): „PR #`<nr>` auf `main` rebasen, `<Anpassung laut
Plan>`, Head vorher `<sha>`“ (#712/N3). Am Ende (`zusammenarbeit.md` §5 Punkt 8): bei behobenem P0/P1 Label `spur-wartet` und im
Übergabekommentar der fertige Startaufruf der Nachprüfung (Kurzaufruf aus `review-anfrage.md`, Delta alter..neuer Head, nur diese
Befunde, Soll-Modell nach „Modellwahl“) – ebenso, wenn der Lauf eine neue Regel umsetzt (`zusammenarbeit.md` §5 Punkt 3) –,
sonst – nur P2/P3 oder ohne Befund – Label `leitstelle-delta`. Mit dem Push des neuen
Heads `review-nein` entfernen. Widerspricht der Lauf einem Befund mit eigenem Beleg: `beleg-strittig`, beide Belege in der
Übergabe, für diesen Punkt keine Nachprüfung.
**Vorab angelegt** (`docs/prozess/anhang.md` F): Auftrag „alle Befunde aus `docs/reviews/<datum>-<spur>.md` (Branch `review/<spur>` oder
`main`) zum PR von Branch `paket/<spur>`; geprüfter Head aus der Review-Datei“. Vorbedingung: Der PR ist offen und trägt `review-ja` oder
`review-nein`, sonst alle 10 Minuten erneut prüfen, höchstens `<6–8>` Stunden, danach ohne Änderung enden; ist er gemergt oder nennt das
Review keine Befunde, sofort enden.
Base-Wechsel nur per Rebase und `git push --force-with-lease`, kein Merge-Commit; ist Force-Push gesperrt, Label `spur-wartet`
mit genauer Fehlermeldung (wie „Teile und Fortsetzung“ Schritt 4). Ist `main` seit dem Review neu: rebasen und die Schemanummer
der eigenen Migration auf die nächste freie Nummer setzen.

## Ablauf für den Agenten

1. Lies `AGENTS.md`, `docs/prozess/zusammenarbeit.md` §2–4 und in `docs/arbeitspakete.md` **nur** die aktuelle Runde und deine
   Spur. Archiv, alte Reviews und `docs/prozess/anhang.md` nur bei konkretem Bedarf.
2. Einrichten nach `AGENTS.md` §3 (Claude Code: zusätzlich `CLAUDE.md`), Originaldaten nach `gamedata/`.
3. Offener PR der Spur mit Bearbeiter? Nur nach Übergabekommentar weiterarbeiten (Übernahme: `zusammenarbeit.md` §2), sonst den
   Nutzer fragen (geplante Läufe: „Teile und Fortsetzung“ Schritt 1). Neu: Branch `paket/<spur>` von aktuellem `main`, sofort
   Draft-PR mit `Bearbeiter: <Agent>` und Base-SHA.
4. Harte Regeln: reproduzieren → roter Regressionstest → Fix; Dateigrenzen; `[APPROX]`/`[ORIGINAL]`; Mehrsaisonprobe, wenn Kader,
   Geld oder Saisonwechsel berührt sind. **Fremde Tests (R15-E2 = C):** bricht die eigene Verhaltensänderung einen fremden Test,
   darf die Spur ihn anpassen – je Test Begründung (Fundstelle) und Rückschaltprobe im PR (alter Code + neuer Test → rot).
5. Vor jedem Push: `git fetch origin && git rebase origin/main`, `tools/pruefen.sh --schnell` (`AGENTS.md` §5).
   Zählbare Abnahmen („jede Aktion …“) mit Test oder Skript belegen, Soll- und Ist-Zahl in den PR; jede Abweichung im Ergebnis ist
   erklärt oder ein Issue. Fehler des Originals: `AGENTS.md` 2.9.
   **Weitere Unterschiede zum Original** außerhalb des Auftrags nur in der Übergabe melden, nicht beheben. **Unzuverlässige Tests**
   (fallen aus, laufen beim Wiederholen durch) mit Test, Meldung und Häufigkeit in die Übergabe.
   **Vergleichsspur** (Plan: „Bereich ganz prüfen“): den ganzen Bereich mit em.exe vergleichen, Liste der Unterschiede mit Fundstelle als
   Doku in den PR, kein Code; Ende wie eine fertige Spur (Übergabe „fertig“, `spur-wartet`). Umgesetzt wird erst in einer eigenen Spur
   nach der Entscheidung des Nutzers.
6. Fertig: Beschreibung nach `.github/pull_request_template.md`, Draft aufheben, Status im eigenen Abschnitt von
   `docs/arbeitspakete.md`. Mehrere kleine PRs sind besser als ein großer.
7. **Immer zum Schluss** (fertig wie unterbrochen): Übergabekommentar nach `docs/handoffs/VORLAGE.md` (`Bearbeiter: frei`).
8. Antwort an den Nutzer **knapp** (`AGENTS.md` §7): PR-Links, Ergebnis in einem Satz je PR, offene Fragen.

## Teile und Fortsetzung (geplante Läufe)

Gilt, wenn die Spur in `docs/arbeitspakete.md` eine geordnete Liste von Teilen hat und der Startaufruf die Fortsetzung erlaubt
oder einen einzelnen Folgeteil nennt (dann ohne Schritt 5).

1. **Stand ermitteln:** offenen PR (`paket/<spur>`) und letzten Übergabekommentar lesen; dort steht „Fortsetzungen verbraucht:
   n von 3“ (nennt der Startaufruf einen anderen Zähler, gilt der höhere). Bearbeiter ≠ `frei` ohne Übergabekommentar **nach**
   dessen letztem Bearbeiter- oder Übernahme-Eintrag (abgebrochener oder laufender Lauf): nichts am Branch ändern, nur Label
   `spur-wartet` und Hinweiskommentar – **ohne** Übergabe und **ohne** `Bearbeiter: frei` –, keine Fortsetzung, Lauf beenden; der
   Hinweis ersetzt Ablauf Schritt 7. Ausnahme „Vorab angelegt“ im Startaufruf: dann ohne Label und Kommentar beenden
   (`docs/prozess/anhang.md` F).
2. **Ein Branch, ein PR (ab Runde 15):** Teil 1 legt `paket/<spur>` von aktuellem `main` an und öffnet den Draft-PR (Base `main`)
   mit der Teilliste als Aufgabenliste. Jeder Teil sind Commits auf diesem Branch; eine Fortsetzung übernimmt ihn nach der
   Übergabe (Übernahmekommentar, `zusammenarbeit.md` §3) – nacheinander, nie gleichzeitig. Vor dem Push auf `origin/main`
   rebasen. Base-Wechsel nur per Rebase und `git push --force-with-lease`, kein Merge-Commit;
   ist Force-Push gesperrt, Label `spur-wartet` mit genauer Fehlermeldung (Teil blockiert, Schritt 4).
3. **Teil abschließen:** grünes `--schnell`, gepusht, Teil im PR abgehakt, Übergabe mit „Fortsetzungen verbraucht: n von 3“.
   Der PR bleibt Draft, bis alle Teile fertig sind; dann den nächsten Teil im selben Lauf beginnen, solange Zeit bleibt.
4. **Teil blockiert** (kein grünes `--schnell`, Beleg fehlt, Referenz-Repo unerreichbar, fremde Datei nötig, Force-Push gesperrt): Draft mit
   Übergabe, Label `spur-wartet`, in der Übergabe „blockiert – Entscheidung Nutzer“ und Grund. **Keine Fortsetzung**, den Teil
   nicht erneut versuchen.
5. **Fortsetzung anfordern** (nur wenn Teile offen sind, nichts blockiert und n < 3; R15-E4): `spur-wartet`, in der Übergabe
   „Fortsetzung anlegen – Leitstelle“ mit fertigem Prompt – Name `EM R<runde> Spur <name> – Fortsetzung <n+1>` (`docs/prozess/anhang.md` F), Startaufruf „Geplanter Lauf
   mit Teilen“ mit `Fortsetzung <n+1> von 3, Übergabe in PR #<nr>.`, Soll-Modell. Die Leitstelle legt an und setzt das Modell
   (`docs/prozess/anhang.md` F).
6. **Kettenende:** Alle Teile fertig → Beschreibung vervollständigen, „Ready for review“
   (`gh api -X POST repos/kaaasi/eishockey-manager-redone/pulls/<nr>/ccr/ready_for_review`, Antwort `{"draft":false}`; scheitert es,
   Fehlermeldung in der Übergabe, die Leitstelle setzt es), `spur-wartet`, Übergabe „Spur fertig – Review“. n = 3 und Teile offen:
   Draft lassen, `spur-wartet`, „Fortsetzungen erschöpft – Entscheidung Nutzer“. Keine Fortsetzung. Erstreview und Merge in der
   Integrationsfolge legt die Leitstelle an; einen eigenen Integrations-PR je Spur gibt es nicht.
7. Nie eine fremde Spur fortsetzen oder starten.
