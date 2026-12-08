#!/usr/bin/env bash
# Einheitliche Prüfung vor jedem PR – für alle Agenten gleich (siehe AGENTS.md, Abschnitt „Tests“).
#
#   tools/pruefen.sh            Build + drei Testläufe (Integration, Test-Infrastruktur), Tabelle für den PR
#   tools/pruefen.sh --schnell  Build + ein Lauf: mit Originaldaten, falls vorhanden, sonst ohne (normaler PR)
#
# Läufe:
#   1. mit Originaldaten   EM_REQUIRE_GAMEDATA=1 – scheitert, wenn gamedata/ fehlt (nur wenn vorhanden)
#   2. ohne Originaldaten  EM_SKIP_GAMEDATA=1   – wie die CI: Originaldaten-Tests sichtbar übersprungen
#   3. Pflichtlauf ohne Daten (beide Variablen) – MUSS scheitern; sonst laufen Originaldaten-Tests still leer
# Hängeschutz (Issue #935): Jeder Testlauf bricht nach EM_HANG_TIMEOUT (Standard 20m) ohne Fortschritt eines Tests ab und nennt die
# hängenden Tests (--blame-hang-timeout, ohne Dump); Fortschritt je Test steht in der Logdatei des Laufs (console;verbosity=normal).
# Hinweis: vstest meldet mit --blame-hang-dump-type none trotzdem „Collecting hang dumps …“; es entsteht kein Dump (nur
# tests/*/TestResults/Sequence_*.xml, von .gitignore abgedeckt). Fehlt der Ergebnisblock eines Projekts, steht an der Tabellenzeile
# „FEHLER: unvollständig“.
# Vor den Tests prüft tools/kommentarpruefung.py, dass Kommentare keine Prozesshistorie enthalten.
# Exit-Code 0 nur, wenn Build ohne Warnungen, Kommentarprüfung, Lauf 1 (falls Daten da) und Lauf 2 grün sind und Lauf 3 scheitert.
set -uo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
SLN=EishockeyManager.slnx
QUICK=0; [ "${1:-}" = "--schnell" ] && QUICK=1
LOG="$(mktemp -d)"
STATUS=0
TESTOPT=(--blame-hang-timeout "${EM_HANG_TIMEOUT:-20m}" --blame-hang-dump-type none --logger "console;verbosity=normal")
# Ausgabe von dotnet und vstest immer englisch: die Auswertung liest die Ergebnisblöcke („Test Run Successful.“, „Passed:“);
# unter einem deutschen Windows wären sie übersetzt und die Tabelle bliebe leer.
export DOTNET_CLI_UI_LANGUAGE=en VSLANG=1033
# Python: python3, sonst der Windows-Starter py -3 (python3 ist dort oft nur ein Platzhalter, der nichts ausführt).
if python3 -c "" > /dev/null 2>&1; then PY=(python3); elif py -3 -c "" > /dev/null 2>&1; then PY=(py -3); else
  echo "Python 3 fehlt (python3 oder py -3)."; exit 1
fi

PROJEKTE=$(ls tests/*/*.csproj 2>/dev/null | wc -l)
# Jedes Testprojekt muss einen Ergebnisblock liefern („Test Run Successful./Failed.“ mit Total/Passed/Failed/Skipped, Format des
# Konsolenloggers mit verbosity=normal); fehlt einer („Test Run Aborted.“, Absturz, Hänger), ist ein Projekt nicht durchgelaufen.
ergebnisse_da() {
  local n; n=$(grep -cE "^Test Run (Successful|Failed)\." "$1")
  if [ "$n" -ne "$PROJEKTE" ]; then
    echo "FEHLER: $2 lieferte Ergebnisse für $n von $PROJEKTE Testprojekten (Absturz, Hänger oder Ladefehler) – Protokoll: $1"
    grep -E "Test Run Aborted|inactivity|running when the crash occurred" -A1 "$1" | head -12
    tail -15 "$1"; STATUS=1; return 1
  fi
}

# Summiert die Ergebnisblöcke aller Testprojekte (bestanden, fehlgeschlagen, übersprungen).
summe() {
  awk '/^Test Run (Successful|Failed)\./ {blk=1; next}
       blk && /^ +Passed: *[0-9]+ *$/  {p+=$2}
       blk && /^ +Failed: *[0-9]+ *$/  {f+=$2}
       blk && /^ +Skipped: *[0-9]+ *$/ {s+=$2}
       /^ Total time/ {blk=0}
       END {printf "%d %d %d", p, f, s}' "$1"
}

echo "== Build (Release, Warnungen = Fehler)"
if ! dotnet build "$SLN" -c Release -warnaserror -nologo -v q > "$LOG/build.txt" 2>&1; then
  tail -30 "$LOG/build.txt"; echo "Build fehlgeschlagen."; exit 1
fi

echo "== Kommentare ohne Prozesshistorie (AGENTS.md §2 Nr. 8)"
if ! "${PY[@]}" -I tools/kommentarpruefung.py; then
  echo "Kommentarprüfung fehlgeschlagen."; exit 1
fi

HAVE_DATA=0; [ -d gamedata/kb ] && HAVE_DATA=1
ROWS=()

if [ $HAVE_DATA = 1 ]; then
  echo "== Tests mit Originaldaten"
  EM_REQUIRE_GAMEDATA=1 dotnet test "$SLN" -c Release --no-build -nologo -v q "${TESTOPT[@]}" > "$LOG/mit.txt" 2>&1
  rc=$?; vermerk=""; ergebnisse_da "$LOG/mit.txt" "Lauf mit Originaldaten" || vermerk=" – **FEHLER: unvollständig**"
  read -r p f s <<< "$(summe "$LOG/mit.txt")"
  ROWS+=("| Mit Originaldaten (\`EM_REQUIRE_GAMEDATA=1\`) | $p | $f | $s$vermerk |")
  [ $rc -ne 0 ] && STATUS=1
  # Übersprungene Tests im Lauf mit Daten sind erklärungsbedürftig (bekannte offene Befunde).
  [ "$s" != "0" ] && echo "Hinweis: $s Tests trotz Originaldaten übersprungen – im PR begründen."
else
  echo "Keine Originaldaten (gamedata/kb fehlt) – Lauf mit Originaldaten entfällt. Im PR angeben!"
  ROWS+=("| Mit Originaldaten | – | – | – (keine Daten vorhanden) |")
fi

if [ $QUICK = 0 ] || [ $HAVE_DATA = 0 ]; then
  echo "== Tests ohne Originaldaten"
  EM_SKIP_GAMEDATA=1 dotnet test "$SLN" -c Release --no-build -nologo -v q "${TESTOPT[@]}" > "$LOG/ohne.txt" 2>&1
  rc=$?; vermerk=""; ergebnisse_da "$LOG/ohne.txt" "Lauf ohne Originaldaten" || vermerk=" – **FEHLER: unvollständig**"
  read -r p f s <<< "$(summe "$LOG/ohne.txt")"
  ROWS+=("| Ohne Originaldaten (\`EM_SKIP_GAMEDATA=1\`) | $p | $f | $s$vermerk |")
  [ $rc -ne 0 ] && STATUS=1
fi

if [ $QUICK = 0 ]; then
  echo "== Pflichtlauf ohne Daten (muss scheitern)"
  EM_SKIP_GAMEDATA=1 EM_REQUIRE_GAMEDATA=1 dotnet test "$SLN" -c Release --no-build -nologo -v q "${TESTOPT[@]}" \
    --logger "trx;LogFilePrefix=pflicht" --results-directory "$LOG/pflicht" > "$LOG/pflicht.txt" 2>&1
  rc=$?; read -r p f s <<< "$(summe "$LOG/pflicht.txt")"
  ergebnisse_da "$LOG/pflicht.txt" "Pflichtlauf ohne Daten"; vollstaendig=$?
  # Gewollt ist nur ein Scheitern WEGEN fehlender Originaldaten: Testergebnisse vorhanden, mindestens ein Fehlschlag,
  # und jeder Fehlschlag meldet die fehlenden Originaldaten. Absturz oder andere Fehler gelten als NICHT bestanden.
  grund=$("${PY[@]}" - "$LOG/pflicht" "$PROJEKTE" <<'PY'
import pathlib, sys, xml.etree.ElementTree as ET
ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
failed = other = 0
files = sorted(pathlib.Path(sys.argv[1]).glob("*.trx"))
if len(files) != int(sys.argv[2]):
    print(f"trx-dateien:{len(files)}-von-{sys.argv[2]}"); sys.exit()
for trx in files:
    root = ET.parse(trx).getroot()
    # Abgebrochener Lauf eines Projekts (Testhost-Absturz): ResultSummary „Aborted“/„Error“ oder eine RunInfo, die
    # einen Abbruch meldet. (RunInfo „Error“ allein ist normal: xUnit schreibt jede [FAIL]-Zeile dorthin.)
    summary = root.find(".//t:ResultSummary", ns)
    texts = " ".join((i.findtext("t:Text", default="", namespaces=ns) or "").lower() for i in root.iterfind(".//t:RunInfo", ns))
    if summary is not None and summary.get("outcome") in ("Aborted", "Error") \
            or "aborted" in texts or "crash" in texts:
        print(f"abgebrochen:{trx.name}"); sys.exit()
    for r in root.iterfind(".//t:UnitTestResult", ns):
        if r.get("outcome") == "Failed":
            failed += 1
            msg = " ".join(m.text or "" for m in r.iterfind("t:Output/t:ErrorInfo/t:Message", ns))
            if "Originaldaten fehlen" not in msg:
                other += 1
print("keine-ergebnisse" if failed == 0 else f"andere-fehler:{other}" if other else "ok")
PY
)
  if [ $rc -ne 0 ] && [ $vollstaendig -eq 0 ] && [ "$grund" = "ok" ]; then
    ROWS+=("| Pflichtlauf ohne Daten (scheitert wie gewollt) | $p | $f | $s |")
  else
    ROWS+=("| Pflichtlauf ohne Daten | $p | $f | $s – **FEHLER: kein Scheitern wegen fehlender Originaldaten ($grund, Exit $rc)** |"); STATUS=1
  fi
fi

echo
echo "| Lauf | bestanden | fehlgeschlagen | übersprungen |"
echo "|---|---:|---:|---:|"
printf '%s\n' "${ROWS[@]}"
echo
echo "Commit: $(git rev-parse HEAD)$(git diff --quiet && git diff --cached --quiet || echo ' (mit nicht eingecheckten Änderungen!)')"
echo "SDK: $(dotnet --version)"
[ $STATUS -ne 0 ] && echo "Ergebnis: NICHT bestanden (Protokolle in $LOG)" || echo "Ergebnis: bestanden"
exit $STATUS
