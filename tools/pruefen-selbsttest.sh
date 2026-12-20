#!/usr/bin/env bash
# Selbsttest für tools/pruefen.sh mit einem dotnet-Testdouble (kein SDK nötig).
# Der Pflichtlauf ohne Daten darf nur dann als „scheitert wie gewollt“ gelten, wenn ALLE Testprojekte Ergebnisse
# liefern und jeder Fehlschlag die fehlenden Originaldaten meldet (Reviews 2026-10-28: PROZ-02).
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
TMP="$(mktemp -d)"; mkdir -p "$TMP/bin"
PROJEKTE=$(ls "$ROOT"/tests/*/*.csproj | wc -l)
fehler=0
# Python wie in tools/pruefen.sh: python3, sonst der Windows-Starter py -3.
if python3 -c "" > /dev/null 2>&1; then PY=(python3); elif py -3 -c "" > /dev/null 2>&1; then PY=(py -3); else
  echo "Python 3 fehlt (python3 oder py -3)."; exit 1
fi

cat > "$TMP/bin/dotnet.py" <<'DOUBLE'
import os, pathlib, sys
args = sys.argv[1:]
if args[0] in ("build", "--version"):
    print("double"); sys.exit(0)
if args[0] == "test" and os.getenv("DOUBLE_ARGS"):
    with open(os.environ["DOUBLE_ARGS"], "a") as f: f.write(" ".join(args) + "\n")
n = int(os.environ["DOUBLE_PROJEKTE"]); mode = os.environ["DOUBLE_MODUS"]
def block(outcome, failed, passed, skipped, total, i):
    # Ergebnisblock des Konsolenloggers (verbosity=normal), je Testprojekt. Ohne englische Oberfläche übersetzt wie unter
    # einem deutschen Windows: so merkt der Selbsttest, wenn tools/pruefen.sh die Sprache nicht festlegt.
    if os.getenv("DOTNET_CLI_UI_LANGUAGE") != "en":
        print(f"Der Testlauf war {'erfolgreich' if outcome == 'Successful' else 'nicht erfolgreich'}.")
        print(f"Gesamtzahl Tests: {total}\n     Bestanden: {passed}")
        if failed: print(f"     Fehler: {failed}")
        if skipped: print(f"     Übersprungen: {skipped}")
        print(" Gesamtzeit: 1 Sekunden"); return
    print(f"Test Run {outcome}.\nTotal tests: {total}\n     Passed: {passed}")
    if failed: print(f"     Failed: {failed}")
    if skipped: print(f"    Skipped: {skipped}")
    print(" Total time: 1 Seconds")
pflicht = os.getenv("EM_REQUIRE_GAMEDATA") == "1" and os.getenv("EM_SKIP_GAMEDATA") == "1"
if not pflicht:
    # Zahlen je Lauf verschieden, damit der Selbsttest die Summen der Tabelle prüft: mit Daten 7/0/0, ohne Daten 5/0/2 je Projekt.
    skip = os.getenv("EM_SKIP_GAMEDATA") == "1"
    for i in range(n):
        if mode == "haenger" and i == n - 1:
            print("Test Run Aborted."); continue   # letztes Projekt ohne Ergebnisblock (Hänger)
        block("Successful", 0, 5 if skip else 7, 2 if skip else 0, 7, i)
    sys.exit(1 if mode == "haenger" else 0)
ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"
def trx(path, outcome, msg):
    path.write_text(f'<TestRun xmlns="{ns}"><Results><UnitTestResult outcome="Failed"><Output><ErrorInfo>'
                    f'<Message>{msg}</Message></ErrorInfo></Output></UnitTestResult></Results>'
                    f'<ResultSummary outcome="{outcome}"/></TestRun>', encoding="utf-8")  # wie vstest; unter Windows sonst cp1252
out = pathlib.Path(args[args.index("--results-directory") + 1]) if "--results-directory" in args else None
if mode == "gruen":
    for i in range(n): block("Successful", 0, 7, 0, 7, i)
    sys.exit(0)
if mode == "absturz":
    print("Testhost crashed"); sys.exit(1)
out.mkdir(parents=True, exist_ok=True)
for i in range(n):
    if mode == "teilabsturz-konsole" and i == n - 1:
        print("Testhost crashed"); continue
    aborted = mode == "teilabsturz-trx" and i == n - 1
    trx(out / f"p{i}.trx", "Aborted" if aborted else "Failed",
        "Testhost crashed" if aborted else "Originaldaten fehlen (Ordner gamedata), aber EM_REQUIRE_GAMEDATA=1 …")
    if mode == "anderer-fehler" and i == 0:
        trx(out / f"p{i}.trx", "Failed", "Assert.Equal() Failure")
    block("Failed", 1, 6, 0, 7, i)
sys.exit(1)
DOUBLE
# Startskript statt Shebang, damit das Double auch dort läuft, wo python3 nur ein Platzhalter ist (Windows).
printf '#!/usr/bin/env bash\nexec %s "$(dirname "$0")/dotnet.py" "$@"\n' "${PY[*]}" > "$TMP/bin/dotnet"
chmod +x "$TMP/bin/dotnet"

lauf() {  # $1 = Modus, $2 = erwartet (bestanden|abgelehnt)
  if DOUBLE_MODUS="$1" DOUBLE_PROJEKTE="$PROJEKTE" PATH="$TMP/bin:$PATH" "$ROOT/tools/pruefen.sh" > "$TMP/$1.txt" 2>&1
  then ist=bestanden; else ist=abgelehnt; fi
  if [ "$ist" = "$2" ]; then echo "ok: Pflichtlauf '$1' → $ist"
  else echo "FEHLER: Pflichtlauf '$1' → $ist, erwartet $2"; tail -5 "$TMP/$1.txt"; fehler=1; fi
}

# Tabellenzeile des Modus $1 muss das Muster $3 (feste Zeichenkette, grep -F) enthalten; $2 = Beschreibung.
zeile() {
  if grep -qF -e "$3" "$TMP/$1.txt"; then echo "ok: Tabelle '$1': $2"
  else echo "FEHLER: Tabelle '$1': $2 – erwartet: $3"; grep '^| ' "$TMP/$1.txt"; fehler=1; fi
}

lauf korrekt bestanden               # alle Projekte scheitern nur wegen fehlender Originaldaten
lauf gruen abgelehnt                 # Pflichtlauf ohne Daten grün
lauf absturz abgelehnt               # gar keine Ergebnisse
lauf teilabsturz-konsole abgelehnt   # ein Projekt ohne Ergebniszeile
lauf haenger abgelehnt               # ein Projekt ohne Ergebnisblock in den normalen Läufen
lauf teilabsturz-trx abgelehnt       # ein Projekt mit ResultSummary „Aborted“
lauf anderer-fehler abgelehnt        # ein Fehlschlag mit anderem Grund
# Deutsche Oberfläche der aufrufenden Umgebung (Windows de-DE): pruefen.sh legt Englisch fest, die Tabelle bleibt gefüllt.
DOTNET_CLI_UI_LANGUAGE=de VSLANG=1031 lauf korrekt bestanden
zeile korrekt "deutsche Umgebung: Ergebnisse gelesen" "(scheitert wie gewollt) | $((6*PROJEKTE)) | $PROJEKTE | 0 |"
# Summen der Tabelle (Review #950 P3-1): bestanden/fehlgeschlagen/übersprungen je Lauf = Summe der Blöcke aller Projekte.
N=$PROJEKTE
[ -d "$ROOT/gamedata/kb" ] && zeile korrekt "Lauf mit Daten" "(\`EM_REQUIRE_GAMEDATA=1\`) | $((7*N)) | 0 | 0 |"
zeile korrekt "Lauf ohne Daten mit Übersprungenen" "(\`EM_SKIP_GAMEDATA=1\`) | $((5*N)) | 0 | $((2*N)) |"
zeile korrekt "Pflichtlauf" "(scheitert wie gewollt) | $((6*N)) | $N | 0 |"
zeile gruen "Pflichtlauf grün: Summen und Fehlervermerk" "| $((7*N)) | 0 | 0 – **FEHLER"
# Tabellenzeile bei Hänger (Review #950 P3-2): unvollständiger Lauf trägt den Vermerk und nur die Summe der fertigen Projekte.
# Das Muster trägt die Zeilenkennung, damit der Vermerk der richtigen Zeile geprüft wird (Review #967 P3-1, #969).
[ -d "$ROOT/gamedata/kb" ] && zeile haenger "Hänger gekennzeichnet (Lauf mit Daten)" "(\`EM_REQUIRE_GAMEDATA=1\`) | $((7*(N-1))) | 0 | 0 – **FEHLER: unvollständig**"
zeile haenger "Hänger gekennzeichnet (Lauf ohne Daten)" "(\`EM_SKIP_GAMEDATA=1\`) | $((5*(N-1))) | 0 | $((2*(N-1))) – **FEHLER: unvollständig**"
# Hängeschutz (#935): jeder dotnet-test-Aufruf trägt Zeitlimit, kein Dump und Fortschrittslogger; EM_HANG_TIMEOUT überschreibt.
for lim in "" 30s; do
  rm -f "$TMP/args.txt"
  # env -u: ohne Vorgabe darf auch eine Variable der aufrufenden Umgebung nicht durchschlagen (Review #950 P3-3)
  env -u EM_HANG_TIMEOUT ${lim:+EM_HANG_TIMEOUT=$lim} DOUBLE_ARGS="$TMP/args.txt" DOUBLE_MODUS=korrekt DOUBLE_PROJEKTE="$PROJEKTE" \
    PATH="$TMP/bin:$PATH" "$ROOT/tools/pruefen.sh" > /dev/null 2>&1
  erwartet="${lim:-20m}"
  aufrufe=$(grep -c . "$TMP/args.txt")
  gut=$(grep -c -e "--blame-hang-timeout $erwartet --blame-hang-dump-type none --logger console;verbosity=normal" "$TMP/args.txt")
  if [ "$aufrufe" -ge 2 ] && [ "$aufrufe" -eq "$gut" ]; then echo "ok: Hängeschutz ($erwartet) in $aufrufe von $aufrufe Testaufrufen"
  else echo "FEHLER: Hängeschutz ($erwartet): $gut von $aufrufe Testaufrufen"; cat "$TMP/args.txt"; fehler=1; fi
done
# Kommentarprüfung: sauberer Baum besteht, eingefügter Verweis schlägt an, Spielrunde und Adresse bleiben erlaubt.
mkdir -p "$TMP/k/src" "$TMP/k/tests"
printf '// Pokal: Runde 1 und Runde 0x5CF3 (A667), Runde 3 wie Runde 1 (Viertelfinale), Runde 0: Plätze 0, 2\nvar s = "Spur x // #1234 kader-rest Teil 4";\n' > "$TMP/k/src/a.cs"
if "${PY[@]}" -I "$ROOT/tools/kommentarpruefung.py" "$TMP/k" > /dev/null; then echo "ok: Kommentarprüfung: Spielrunde, Adresse, Zeichenkette erlaubt"
else echo "FEHLER: Kommentarprüfung meldet erlaubte Kommentare"; fehler=1; fi
for verweis in "// Spur kader-rest Teil 2" "/// seit Runde 27 entfallen" "// Review #1182 P3-6" "// siehe #1234" \
  "// Teil 4 (U8): x" "// (ui-rest) y" "// R14NT4-01 z" "// Entscheidung Leitstelle L1" "// (unabhängige Nachprüfung)" \
  "// Runde 27 (aufraeumen-migration): q" "/// Rebase auf main 9d9ae39" "// Nutzer 24.11.2026, B11 = A" "// kader-start: Faktor" "// aus dem Review"; do
  printf '%s\n' "$verweis" > "$TMP/k/tests/b.cs"
  if "${PY[@]}" -I "$ROOT/tools/kommentarpruefung.py" "$TMP/k" > /dev/null; then echo "FEHLER: Kommentarprüfung übersieht '$verweis'"; fehler=1
  else echo "ok: Kommentarprüfung erkennt '$verweis'"; fi
done
# Marken (AGENTS.md 2.7): vier bekannte bestehen, jede andere Marke schlägt an.
printf '// [ORIGINAL] a\n// [APPROX] b\n// [REMAKE] c\n/// [ABWEICHUNG] d\nvar x = a[LANG];\n' > "$TMP/k/tests/b.cs"
if "${PY[@]}" -I "$ROOT/tools/kommentarpruefung.py" "$TMP/k" > /dev/null; then echo "ok: Kommentarprüfung: vier Marken erlaubt"
else echo "FEHLER: Kommentarprüfung meldet bekannte Marken"; fehler=1; fi
for marke in "// [REMAKE2] x" "// [Remake] x" "// [ABWEICHUNGEN] x" "/// [TODO] x" "// [APPROX2] x" "// [REMAKE ] x" "// [ Remake ] x" "// [ REMAKE] x"; do
  printf '%s\n' "$marke" > "$TMP/k/tests/b.cs"
  if "${PY[@]}" -I "$ROOT/tools/kommentarpruefung.py" "$TMP/k" > /dev/null; then echo "FEHLER: Kommentarprüfung übersieht Marke '$marke'"; fehler=1
  else echo "ok: Kommentarprüfung erkennt Marke '$marke'"; fi
done
"${PY[@]}" -I "$ROOT/tools/kommentarpruefung.py" "$ROOT" > /dev/null && echo "ok: Kommentarprüfung: Repo sauber" || { echo "FEHLER: Kommentarprüfung am Repo"; fehler=1; }
rm -rf "$TMP"
exit $fehler
