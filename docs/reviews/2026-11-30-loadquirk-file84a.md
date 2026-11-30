# Review LoadQuirk FILE84A (PR #1107)

**Prüfer:** Claude Sonnet 5.5 (frische Sitzung, geplanter Lauf, keine Mitarbeit am PR) · **Base:** `df0a38f` · **Head:** `917a729`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer). **Art:** nur Teständerung (`LoadQuirkTests.cs`, +3/−1), daher
`tools/pruefen.sh --schnell`. Originaldaten aus dem Referenz-Repo geladen (`fetch-reference.sh original`, 987 Dateien).

## 1. Merge-Empfehlung

**Ja** für Head `917a729`. Kein P0–P2. Die Erwartung `FILE22, FILE44, FILE84A` ist belegt: FILE84A ist am Markierungstag
gesichert, weil es ein Patch von FILE44 ist, der Zähler und Tagesindex nicht berührt. `OriginalImport.SavedOnMarkerDay` ist
nicht fehlerhaft.

## 2. Befunde

**Besonders prüfen – Ist FILE84A wirklich am Markierungstag gesichert? Ja.**
- `cmp -l FILE44.HOK FILE84A.HOK`: 96 Bytes unterscheiden sich (gleiche Länge 47949). Keines liegt im Tageszähler DGROUP 0x3B7
  (Datei 0x8EE7–0x8EEA) oder im Tagesindex 0xA969 (Datei 0xBA0E–0xBA0F); die Rohbytes dort sind in FILE44 und FILE84A gleich.
  Die Abweichungen liegen in Kopf (0xB4, 0xE4, 0xE9B), Konto/Kader/Tausch-Bereich (0x1016–0x198C), Tabellen 0x50BE–0x69C0 und den
  beiden Prüfsummen (0x8F09, 0xBB4C).
- `emtool hok dump`: beide Stände „14.04.1994, Saisonzähler 0“, Platzlisten Liga 0/1/2 identisch, beide Prüfsummen gültig.
- Die Herkunft deckt sich mit `docs/vorlagen/dosbox-aufnahme.md` Sitzung 5 Schritt 1 (Z. 253 ff.): `hok patch FILE44.HOK FILE84A.HOK
  --manager 0 konto=-1000000 tausch=2:3 startliga=1`.
- Gegenprobe, dass die Erkennung nicht überall anschlägt: FILE84 und FILE84B (spätere Stände, Zähler/Index verschieden) werden
  **nicht** als Markierungstag erkannt; FILE47 hat Versatz 0 (Zusatzzeile des Tests).

**Gegenbeispiel #1105 erneut ausgeführt** (`EM_REQUIRE_GAMEDATA=1`):
- Base-Test an Head-Code: `dotnet test tests/EishockeyManager.Core.Tests --filter "FullyQualifiedName~LoadQuirkTests"` →
  `Failed OnlyMarkerDaySaves_GetTheOffset`, `Expected: ["FILE22.HOK", "FILE44.HOK"]`, `Actual: ["FILE22.HOK", "FILE44.HOK", "FILE84A.HOK"]`
  (LoadQuirkTests.cs:29), 5 von 6 grün.
- Head: `LoadQuirkTests` 6/6 grün.

**P3-1 – Kommentar bleibt halb alt** ([LoadQuirkTests.cs Z. 21](https://github.com/kaaasi/eishockey-manager-redone/blob/917a729/tests/EishockeyManager.Core.Tests/LoadQuirkTests.cs#L21)).
Satz 1 sagt „Nur FILE22 und FILE44 … sind im Menü des Markierungstags gesichert“, der neue Satz nimmt FILE84A dazu. Ebenso
`SavedOnMarkerDay` in `OriginalImport.cs` („FILE22/FILE44“). Rein sprachlich, ohne Wirkung. Beleg: Lesen der beiden Stellen.

**P3-2 – Feste Liste bricht bei jedem weiteren Patch-Abkömmling von FILE44 erneut.** Der Test vergleicht gegen eine Namensliste;
ein neuer gepatchter Stand (z. B. aus einer späteren Aufnahme-Sitzung) färbt ihn wieder rot, bis jemand ihn einträgt. Das ist
bewusste Strenge (jede Einordnung ist belegt) und für diesen PR kein Mangel; nur Hinweis. Kein Beleg nötig, daher P3 „Verdacht“.

Keine Gegenprobe per Mutation: es ändert sich nur eine Erwartungsliste, die Base-Seite oben ist die rote Probe.

## 3. Ausgeführte Prüfungen

- `dotnet build EishockeyManager.slnx -warnaserror` → 0 Fehler.
- `tools/pruefen.sh --schnell` auf Head `917a729`, SDK 10.0.402:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4111 | 0 | 0 |

Lauf ohne Originaldaten übernimmt die CI (Teständerung mit `[GameDataFact]`, kein synthetischer Teil betroffen); nicht selbst
ausgeführt. Keine neuen `[APPROX]`; die Änderung trägt `[ORIGINAL]` über den bestehenden Test. Annahme: Referenz-PR #44
stimmt mit dem Stand im geladenen Referenz-Repo überein (Dateien dort geladen, SHA-256 nicht gegen README verglichen).
