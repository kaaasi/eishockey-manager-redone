# Nachprüfung PR #1568 – Plan Runde 36

Base `33304764e5d0d47831f14f82fa5e862c462f114d` · Head `ee5978f13d59c6a5fc28ed246520d8f65dab8379` · Delta `510c1a27..ee5978f1` (nur
`docs/arbeitspakete.md`) · Erstreview: `2026-12-31-plan-runde-36.md` (PR #1569) · reiner Doku-PR, Build und Tests entfallen ·
Reviewer: Claude Code (Sonnet 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **nein**

P1-1, P2-1 bis P2-3 und beide P3 sind behoben. Die Abnahme von `zweige-liste` und `zweige-1` bis `-3` ist innerhalb der Dateigrenzen erfüllbar.
Offen ist nur ein Rest aus P2-4: Die neue Pflegeregel nennt `verlauf-saison`, deren Dateigrenzen die Pflege verbieten. Ein Satz im Plan behebt das.

## 2. Befunde

| Befund | Stand |
|---|---|
| P1-1 `fehlt` aus `zweige-2`/`-3` | **behoben:** `zweige-liste` lässt `pruefen` die `-36-*`-Berichte lesen und wird vorher gemergt |
| P2-1 `zuordnen` ändert alle Zeilen | **behoben:** nur Handspalten der genannten Zeilen; davor nur TSV sammeln |
| P2-2 `Highscore.cs` | **behoben** |
| P2-3 `NationalLineupScreen.cs`, `TeamUi.cs` | **behoben** |
| P2-4 niemand zieht `fehlt` nach | **teilweise:** Regel steht, siehe unten |
| P3-1 „eigene Zeilen“ | **behoben** (Teil in `zweige-liste` ausgelagert) |
| P3-2 `OriginalExport.Squads.cs` | **behoben** (+0x32 und A1134 getrennt) |

Erwartet offen, bestätigt: `funde-<bereich>` werden erst nach den `zweige`-Spuren geschnitten.

### P2-4 (Rest) – `verlauf-saison` darf die Zweigliste nicht ändern

[Zeilen 79–80](https://github.com/kaaasi/eishockey-manager-redone/blob/ee5978f13d59c6a5fc28ed246520d8f65dab8379/docs/arbeitspakete.md#L79-L80) verlangen: auch `verlauf-saison` ordnet einen umgesetzten oder entschiedenen Zweig `fehlt` „im selben PR mit
`zweige.py zuordnen` neu zu und trägt das Ergebnis im Bericht ein“. Die **Dateien** der Spur `verlauf-saison` nennen nur Kern,
`src/EishockeyManager.Tools/**`, Tests und `docs/analyse/dosbox-verlauf.md`, weder `zweigabdeckung.csv` noch einen Zweigbericht (`AGENTS.md` 2.5).
- *Beleg:* `sed -n '/Spur `verlauf-saison`/,/Status/p' docs/arbeitspakete.md | grep -c zweigabdeckung` → 0.
- *Vorschlag:* dort ergänzen: `docs/analyse/zweigabdeckung.csv` und `zweigabdeckung*.md` nur für die neu zugeordneten Zweige.
  Dieselbe Erlaubnis in die Regel schreiben, dann gilt sie auch für `aufstellung-reste`/`regel-reste`, falls ein Teil dort einen Zweig `fehlt` trifft.

### P3-3 – `zweige-liste`: Abnahmesumme ohne „ohne Wirkung“

[Zeile 140](https://github.com/kaaasi/eishockey-manager-redone/blob/ee5978f13d59c6a5fc28ed246520d8f65dab8379/docs/arbeitspakete.md#L140): „Soll = umgesetzt + bewusst anders + fehlt“. `zweige.py` kennt vier Klassen (`CLASSES`); stellt sich ein Zweig `fehlt` als
`ohne Wirkung` heraus, geht die Summe nicht auf. Vorschlag: vierten Summanden ergänzen.

## 3. Ausgeführte Prüfungen

| Prüfung | Ergebnis |
|---|---|
| `git diff --stat 510c1a27..ee5978f1`; Head des PR | nur `docs/arbeitspakete.md`; Head stimmt |
| `zweige.py <em.exe> pruefen` (Head, Originaldaten) | 103 Fehler, alle „Datei enthält Name nicht“ (Spalte `stelle` zugeordneter Zeilen), in den Grenzen von `zweige-liste` behebbar |
| `liste --write` in Kopie, dann CSV gezählt | 5.935 Zeilen, 2.557 offen, 121 `fehlt` |
| Simulation `zweige-2`: geplante Werkzeugänderung in Kopie, 0x2A21B = `fehlt` nur in dieser Zeile, Adresse in `zweigabdeckung-36-2.md` | 1 Zeile geändert, 0 Meldungen zur eigenen Zeile |

Die Simulation bildet `zuordnen`/`pruefen` mit einem Wegwerfskript nach; das Werkzeug selbst entsteht erst in `zweige-liste`. Die 103 Stellen wurden nicht
einzeln neu zugeordnet (Annahme: Nachfolger im Code vorhanden oder Klasse `fehlt` mit Bericht möglich). Build, `tools/pruefen.sh`: entfallen. Keine `[APPROX]`.
