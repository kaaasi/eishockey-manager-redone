# Review PR #1179: Abschluss Runde 29 (Archiv, Kopf Runde 30)

Geprüft: Base `20c704a`, Head `5d04f36` (`git rev-parse HEAD` = Head, `git status --porcelain` leer). Nur Doku, Build und
`tools/pruefen.sh` entfallen (Auftrag). Prüfer: Claude Code, geplanter Lauf, ohne Mitarbeit am PR.

## 1. Merge-Empfehlung

**Ja** für `5d04f36`. Archiv, Kopf Runde 30 und Release stimmen mit PRs, Issues und Generatorlauf überein. Es bleiben zwei P3
(Issue-Verwaltung, fehlendes Sammel-Issue), keine Blocker.

## 2. Befunde

- **P3-1 – Sammel-Issue „0.9: Befunde aus der Nutzerprobe“ existiert nicht.** `docs/arbeitspakete.md` Z. 16 und
  `docs/archiv/runde-29.md` („Abschluss“) nennen es wie ein vorhandenes Issue. Beleg: `gh api -X GET search/issues -f
  q='repo:kaaasi/eishockey-manager-redone is:issue Nutzerprobe'` liefert nur #834–#841 (N18, geschlossen); das Label
  `nutzer-befund` existiert, `gh api 'repos/…/issues?labels=nutzer-befund&state=all' --jq length` = 0. Fix: Issue anlegen
  oder Wortlaut auf „wird angelegt“ ändern.
- **P3-2 – Als „behoben“ genannte Befunde sind noch offen.** Das Archiv („Alle Befunde … behoben“) nennt #1120, #1121, #1130,
  #1134, #1145, #1149, #1150, #1163, #1164. Alle neun stehen auf `open` (`gh api repos/…/issues/<nr> --jq .state`). Die Behebung
  selbst ist belegt, die Issues wurden nur nicht geschlossen: `0cbba82` (#1120, #1121, #1130), `01e05dc`/`8e10964` (#1134),
  `f02151f` (#1145), `8d2318c` (#1149, #1150, #1163, #1164), alle auf `main`. Folge: Issue-Liste zeigt Scheinrestarbeit für
  Runde 30. Fix: schließen (mit Verweis auf den Commit). #936 (Vormerkung Aufräumen) ist ebenfalls noch offen.
- **P3-3 – Stale Entwurf-Release.** `gh api repos/…/releases` zeigt zusätzlich `untagged-84ef2df…` (Draft, Name „0.9“, Ziel
  `e9b2dac`, Tag `v0.9-entwurf-5`). Verwechslungsgefahr mit dem veröffentlichten `v0.9`; löschen, wenn nicht mehr gebraucht
  (Releases lassen sich aus der Sitzung nicht ändern, nur über Workflow bzw. Nutzer).

## 3. Geprüft (zu den drei Schwerpunkten)

1. **Archiv `docs/archiv/runde-29.md`:** `diff` des Abschnitts „Aktuelle Runde“ (alt `20c704a:docs/arbeitspakete.md` Z. 11–172)
   gegen das Archiv: bis auf die angekündigte Überschrift identisch; „Zurückgestellt“ und „Vormerkungen“ stehen nur in
   `arbeitspakete.md` (wie im Archivkopf behauptet). Alle genannten PRs #1139–#1178 existieren und sind gemergt, Titel/Rollen
   passen (Pläne #1139/#1151, Reviews #1140 ja, #1152 nein, #1157, #1147, #1153 nein, #1159 nein, #1162 ja, #1167 ja, #1173 nein,
   #1174 ja, #1178 ja; Spuren #1141–#1143, #1158, #1165, #1166, #1168, #1177). Fixlauf-PRs #1154–#1156, #1160/#1161, #1175 sind
   Issues (geschlossen, `completed`), kein PR – der Text nennt sie als Befunde, passt. Folgebefunde #1144, #1146, #1154–#1156,
   #1160, #1161, #1175, #1127–#1129, #1135, #1136, #1100 geschlossen. **D = 3** stimmt: `restliste-v1-klassen.csv` Klasse D =
   A095, A625, A706; Generatorlauf `python3 -I tools/reverse-engineering/markerliste.py --repo .` (ohne `--write`, Exit 0) auf
   dem Head: V 0, D 3, E 282, K 200, X 0, unklassifiziert 0. A896/A912 stehen in der CSV als X (zu „nicht mehr nötig“).
   Stand der CSV (V 65, X 211) ist erwartungsgemäß älter als der Generatorlauf (A1050 → X, „Erwartet offen“, bestätigt).
2. **`docs/arbeitspakete.md`:** Kopf „Runde 30 – Planung offen“ vorhanden; Links auf `archiv/runde-29.md` und
   `analyse/abweichungen-v1-stand-r29.md` lösen auf, alle relativen Links beider Dateien existieren. Issues #1148, #1169,
   #1170, #1171, #1172 existieren (offen, Issues, keine PRs; Titel „Nach v1.0 …“ passen); #1176 offen (P3, „Erwartet offen“,
   bestätigt). README-Fahrplan und Checkliste Zeile 2 („Stand Runde 28; nach Runde 29 D = 3“, Nachtrag-Abschnitt existiert).
3. **Release 0.9:** `gh api …/releases/tags/v0.9`: `prerelease=true`, `draft=false`, Ziel `20c704a`; Tag `refs/tags/v0.9` zeigt
   auf `20c704a857fc…` (Commit-Objekt), Assets `EishockeyManager-0.9-win-x64.zip` und `…-linux-x64.tar.gz`, Text „Enthält keine
   Originaldateien“. Entspricht der PR-Beschreibung. Inhalt der Pakete nicht geöffnet.

**Nicht geprüft:** Inhalt der Release-Pakete, Richtigkeit der übernommenen Sachaussagen im Archiv gegenüber den Reviews
(nur Abgleich mit PR-/Issue-Daten), Build und Tests (Nur Doku). Keine `[APPROX]` berührt.
