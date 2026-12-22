#!/usr/bin/env python3
"""Nachweis „Verhalten unverändert“: baut zwei Stände, lässt beide dasselbe tun und vergleicht jedes Ergebnis (README.md daneben).

Aufruf: tools/umbau-nachweis/nachweis.py <base> <head> [--struktur [--begruendet datei]] [--schemaunabhaengig]
                                         [--nur schema,struktur,verlauf,bilder] [--gamedata ordner] [--spielstaende ordner] [--ablage ordner]
Rückgabe: 0 kein Unterschied, 1 Unterschied, 2 Lauf gescheitert oder unvollständig, 3 kein Unterschied, aber nur Teile gelaufen (--nur).
"""
import argparse
import concurrent.futures
import hashlib
import os
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile
import time

HIER = pathlib.Path(__file__).resolve().parent
WURZEL = HIER.parent.parent
sys.path.insert(0, str(WURZEL / "tools"))
from pixelvergleich import read_png  # noqa: E402

TEILE = ("schema", "struktur", "verlauf", "bilder")
# Soll des Laufvergleichs: Ordner unter spielstaende/verlauf und Zahl der Tage.
VERLAEUFE = {"file52": 8, "file84": 6}
SRAND = "2"  # Sekunden von der DOS-Startuhr bis srand Nr. 2 (docs/analyse/dosbox-verlauf.md)
ASSEMBLIES = ("EishockeyManager.Formats", "EishockeyManager.Core", "EishockeyManager.UI", "emtool")
MIT_BEGRUENDUNG = "EishockeyManager.Core"

# Benannte Ausnahme: Die Dialoge „Laden/Speichern“ zeigen den Temp-Ordner des Ablaufs, dessen Name bei jedem Lauf neu gewürfelt wird.
# Ausgenommen ist nur der Platz des gewürfelten Textes (x0, y0, x1, y1 einschließlich), nur in diesen Bildern. „c“ und „f“ sind 4, die
# übrigen Hexziffern 5 Pixel breit; der Platz reicht deshalb bis zur größten möglichen Breite.
TEMP_ZEILE = (106, 188, 266, 193)  # „VERZEICHNIS: …“ ab x 35: 71–72 Pixel fester Anfang, 32 Hexziffern
TEMP_INFO = (77, 77, 257, 82)  # „SPIELSTAND:…/KOPIE30.HOK“ mittig in der Spielstand-Info (die ganze Zeile wandert mit der Breite)
AUSNAHMEN = {
    **{f"{n}.png": (TEMP_ZEILE,) for n in (
        "hok-import/01_laden_liste", "pixel-file85/pixel_laden", "pixel-file85/pixel_sichern",
        "speichern/01_sichern_leer", "speichern/02_name_getippt", "speichern/03_laden_liste", "speichern/04_gewaehlt",
        "speichern/05_meldung_neuere_version", "speichern/06_ueberschreiben_fragen", "speichern/07_laden_aus_spielvorbereitung",
        "speichern-original/01_seite1", "speichern-original/02_seite2")},
    "speichern-original/03_infofeld.png": (TEMP_ZEILE, TEMP_INFO),
}


class Abbruch(Exception):
    """Der Lauf ist gescheitert oder unvollständig: weder „gleich“ noch „verschieden“."""


def ausfuehren(befehl, cwd=None, env=None, erlaubt=(0,)):
    r = subprocess.run([str(b) for b in befehl], cwd=cwd, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
                       encoding="utf-8", errors="replace")
    if r.returncode not in erlaubt:
        raise Abbruch(f"Rückgabe {r.returncode}: {' '.join(str(b) for b in befehl)}\n" + "\n".join(r.stdout.splitlines()[-25:]))
    return r


def umgebung(**werte):
    """Umgebung ohne fremde EM_-Schalter, für beide Stände gleich."""
    env = {k: v for k, v in os.environ.items() if not k.startswith("EM_")}
    env.update(DOTNET_CLI_UI_LANGUAGE="en", DOTNET_NOLOGO="1", LC_ALL="C.UTF-8", TZ="UTC")
    env.update(werte)
    return env


class Daten:
    """Originaldaten und die Tage der Verläufe, gegen die Prüfsummen aus verlauf.txt geprüft."""

    def __init__(self, gamedata, spielstaende):
        self.gamedata = pathlib.Path(gamedata).resolve()
        self.spielstaende = pathlib.Path(spielstaende).resolve() if spielstaende else self.gamedata.parent / "spielstaende"
        if not (self.gamedata / "kb").is_dir():
            raise Abbruch(f"Originaldaten fehlen: {self.gamedata}")
        if not self.spielstaende.is_dir():
            raise Abbruch(f"Spielstände fehlen: {self.spielstaende}")
        self.tage = []  # (Name, Ausgangsstand, Startuhr)
        for verlauf, soll in VERLAEUFE.items():
            ordner = self.spielstaende / "verlauf" / verlauf
            quelle, gefunden = None, []
            for zeile in (ordner / "verlauf.txt").read_text(encoding="utf-8-sig").splitlines():
                f = zeile.split("\t")
                if f[0] == "ausgang":
                    quelle = self.geprueft(self.spielstaende / f[1], f[2])
                elif f[0] == "tag":
                    gefunden.append((int(f[1]), self.geprueft(ordner / f[2], f[3]), f[4]))
            if quelle is None or [t[0] for t in gefunden[:soll]] != list(range(1, soll + 1)):
                raise Abbruch(f"{ordner}/verlauf.txt: Ausgangsstand oder Tage 1–{soll} fehlen.")
            for nr, stand, uhr in gefunden[:soll]:
                m = re.fullmatch(r"(\d\d)/(\d\d)/(\d{4}) (\d\d:\d\d:\d\d)", uhr.strip())
                if not m:
                    raise Abbruch(f"{ordner}/verlauf.txt: Uhr {uhr!r}")
                self.tage.append((f"{verlauf}-tag{nr:02d}", quelle, f"{m[3]}-{m[1]}-{m[2]}T{m[4]}"))
                quelle = stand  # Modus „einzeln“: jeder Tag beginnt mit dem Original-Stand des Vortags

    @staticmethod
    def geprueft(pfad, sha):
        if not pfad.is_file():
            raise Abbruch(f"Spielstand fehlt: {pfad}")
        if hashlib.sha256(pfad.read_bytes()).hexdigest() != sha.strip().lower():
            raise Abbruch(f"SHA-256 von {pfad} passt nicht zu verlauf.txt.")
        return pfad


class Stand:
    """Ein Stand des Repos: Quelle, Bau und Ergebnisse unter <ablage>/<rolle>/."""

    def __init__(self, rolle, ablage, daten):
        self.rolle, self.daten = rolle, daten
        self.ordner = pathlib.Path(ablage) / rolle
        self.quelle = self.ordner / "quelle"
        self.quelle.mkdir(parents=True)
        self.name = rolle
        self.ablaeufe, self.gemeldet = [], []

    def aus_git(self, ref):
        sha = ausfuehren(["git", "rev-parse", "--verify", ref + "^{commit}"], WURZEL).stdout.strip()
        archiv = self.ordner / "quelle.tar"
        ausfuehren(["git", "archive", "-o", archiv, sha], WURZEL)
        ausfuehren(["tar", "-xf", archiv, "-C", self.quelle])
        archiv.unlink()
        self.name = sha
        return self

    @property
    def bin(self):
        return self.quelle / "src/EishockeyManager.Tools/bin/Release/net10.0"

    def bauen(self):
        ausfuehren(["dotnet", "build", self.quelle / "src/EishockeyManager.Tools", "-c", "Release", "-nologo", "-v", "q"], self.quelle, umgebung())
        for name in ASSEMBLIES:
            if not (self.bin / f"{name}.dll").is_file():
                raise Abbruch(f"{self.rolle}: {name}.dll nicht gebaut.")

    def emtool(self, *argumente, erlaubt=(0,), **env):
        return ausfuehren(["dotnet", self.bin / "emtool.dll", *argumente], self.ordner, umgebung(EM_SAVEGAMES=str(self.daten.spielstaende), **env), erlaubt)

    def schema(self):
        text = ausfuehren(["dotnet", STRUKTUR, "schema", self.bin / "EishockeyManager.Core.dll"], env=umgebung()).stdout
        (self.ordner / "schema.txt").write_text(text, encoding="utf-8")

    def tag(self, name, quelle, uhr, ohne_tag):
        """Ein Tag des Verlaufs bzw. (ohne_tag) die Rundreise des Ausgangsstands: Szenario verlauf-tag, dann Export als HOK."""
        ziel = self.ordner / "verlauf" / (name + ("-rundreise" if ohne_tag else ""))
        self.emtool("screens", self.daten.gamedata, ziel, "verlauf-tag", EM_VERLAUF_HOK=str(quelle), EM_VERLAUF_UHR=uhr,
                    EM_VERLAUF_SRAND=SRAND, EM_VERLAUF_OHNE_TAG="1" if ohne_tag else "0")
        for datei in ("tag.ems", "zuege.txt", "01_hauptmenue.png"):
            shutil.move(ziel / "verlauf-tag" / datei, ziel / datei)
        self.emtool("hok", "export", ziel / "tag.ems", ziel / "export.HOK", "--gamedata", self.daten.gamedata)
        zuege = [z for z in (ziel / "zuege.txt").read_text(encoding="utf-8").splitlines() if z and not z.startswith("#")]
        if not ohne_tag and not zuege:
            raise Abbruch(f"{self.rolle}: {name} ohne einen einzigen Zug – der Tag ist nicht gelaufen.")

    def bilder(self):
        """Alle Bildschirmfoto-Abläufe in einem Lauf; Soll ist die Liste von emtool und jede gemeldete Bilddatei."""
        hilfe = self.emtool("help").stdout
        m = re.search(r"^Abläufe für screens: (.+)$", hilfe, re.M)
        if not m:
            raise Abbruch(f"{self.rolle}: emtool nennt keine Abläufe.")
        self.ablaeufe = m[1].split(", ")
        ziel = self.ordner / "bilder"
        ausgabe = self.emtool("screens", self.daten.gamedata, ziel).stdout
        (self.ordner / "bilder.log").write_text(ausgabe, encoding="utf-8")
        ablauf, self.gemeldet = None, []
        for zeile in ausgabe.splitlines():
            if m := re.fullmatch(r"(\S+):", zeile):
                ablauf = m[1]
            elif m := re.fullmatch(r"  (.+\.png)", zeile):
                self.gemeldet.append(f"{ablauf}/{m[1]}")
        vorhanden = {p.relative_to(ziel).as_posix() for p in ziel.rglob("*.png")}
        ohne_bild = [a for a in self.ablaeufe if not any(g.startswith(a + "/") for g in self.gemeldet)]
        if ohne_bild:
            raise Abbruch(f"{self.rolle}: Abläufe ohne Bild: {', '.join(ohne_bild)}")
        if len(set(self.gemeldet)) != len(self.gemeldet):
            raise Abbruch(f"{self.rolle}: Bildname in einem Ablauf doppelt vergeben, das erste Bild ist überschrieben.")
        if set(self.gemeldet) != vorhanden:
            raise Abbruch(f"{self.rolle}: gemeldete und vorhandene Bilder verschieden: {sorted(set(self.gemeldet) ^ vorhanden)[:5]}")

    def laufen(self, teile, pool):
        """Startet die Läufe; bauen() muss fertig sein."""
        auftraege = []
        if "schema" in teile:
            auftraege.append(pool.submit(self.schema))
        if "bilder" in teile:
            auftraege.append(pool.submit(self.bilder))
        if "verlauf" in teile:
            for name, quelle, uhr in self.daten.tage:
                for ohne_tag in (False, True):
                    auftraege.append(pool.submit(self.tag, name, quelle, uhr, ohne_tag))
        return auftraege


def alle(*staende, teile):
    """Läufe aller Stände abwechselnd auf allen Kernen; beim ersten Fehler die übrigen nicht mehr beginnen."""
    with concurrent.futures.ThreadPoolExecutor(max_workers=os.cpu_count()) as pool:
        try:
            for gruppe in zip(*(s.laufen(teile, pool) for s in staende)):
                for auftrag in gruppe:
                    auftrag.result()
        except BaseException:
            pool.shutdown(wait=False, cancel_futures=True)
            raise


STRUKTUR = HIER / "struktur/bin/Release/net10.0/umbau-struktur.dll"


def struktur_bauen():
    ausfuehren(["dotnet", "build", HIER / "struktur", "-c", "Release", "-nologo", "-v", "q"], WURZEL, umgebung())


class Ergebnis:
    def __init__(self):
        self.zeilen, self.unterschiede = [], []

    def info(self, text):
        self.zeilen.append(text)

    def unterschied(self, teil, text):
        self.unterschiede.append((teil, text))
        self.zeilen.append(f"UNTERSCHIED [{teil}] {text}")

    def teile(self):
        return {t for t, _ in self.unterschiede}


def erste_abweichung(a, b):
    x, y = a.splitlines(), b.splitlines()
    for i, (p, q) in enumerate(zip(x, y)):
        if p != q:
            return f"Zeile {i + 1}: „{p}“ → „{q}“"
    return f"{len(x)} → {len(y)} Zeilen"


def bild_vergleichen(a, b, ausnahmen):
    """None = gleich, sonst Beschreibung. Pixel in den Ausnahmen zählen nicht."""
    (w, h, p), (w2, h2, q) = read_png(str(a)), read_png(str(b))
    if (w, h) != (w2, h2):
        return f"Größe {w}×{h} → {w2}×{h2}"
    treffer = [(i % w, i // w) for i in range(w * h) if p[i] != q[i]]
    offen = [(x, y) for x, y in treffer if not any(x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in ausnahmen)]
    if offen:
        xs, ys = [x for x, _ in offen], [y for _, y in offen]
        return f"{len(offen)} Pixel in ({min(xs)}|{min(ys)})–({max(xs)}|{max(ys)})"
    if not treffer:
        return "gleiche Pixel, aber andere Datei (Palette oder Bildformat)"
    return None


def vergleichen(base, head, teile, schemaunabhaengig=False, begruendet=None):
    e = Ergebnis()
    if "schema" in teile:
        a, b = ((s.ordner / "schema.txt").read_text(encoding="utf-8") for s in (base, head))
        gleich = a == b
        text = f"{len(a.splitlines())} → {len(b.splitlines())} Zeilen, {erste_abweichung(a, b)}" if not gleich else ""
        e.info(f"Schema: {a.splitlines()[0]}, {len(a.splitlines()) - 1} Zeilen; " + ("gleich" if gleich else "VERSCHIEDEN"))
        if not gleich and schemaunabhaengig:
            e.info(f"  nicht gewertet (--schemaunabhaengig): {text}")
        elif not gleich:
            e.unterschied("schema", text)
    if "struktur" in teile:
        for name in ASSEMBLIES:
            grund = [begruendet] if begruendet and name == MIT_BEGRUENDUNG else []
            r = ausfuehren(["dotnet", STRUKTUR, "vergleich", base.bin / f"{name}.dll", head.bin / f"{name}.dll", *grund], env=umgebung(), erlaubt=(0, 1))
            for zeile in r.stdout.splitlines():
                e.info("Struktur " + zeile if not zeile.startswith(" ") else "  " + zeile)
            if r.returncode:
                e.unterschied("struktur", r.stdout.splitlines()[-1])
    if "verlauf" in teile:
        gleich, ems_anders, soll = 0, [], 0
        for name, _, _ in base.daten.tage:
            for art in ("", "-rundreise"):
                soll += 1
                p, q = (s.ordner / "verlauf" / (name + art) for s in (base, head))
                anders = [d for d in ("tag.ems", "zuege.txt", "export.HOK", "01_hauptmenue.png") if (p / d).read_bytes() != (q / d).read_bytes()]
                if schemaunabhaengig and "tag.ems" in anders:
                    anders.remove("tag.ems")
                    ems_anders.append(name + art)
                if not anders:
                    gleich += 1
                    continue
                text = ", ".join(anders)
                if "zuege.txt" in anders:
                    text += "; " + erste_abweichung(*((x / "zuege.txt").read_text(encoding="utf-8") for x in (p, q)))
                e.unterschied("verlauf", f"{name + art}: {text}")
        e.info(f"Verlauf: {gleich} von {soll} Läufen gleich ({', '.join(f'{k} Tag 1–{v}' for k, v in VERLAEUFE.items())}, je Tag und Rundreise)")
        if schemaunabhaengig:
            e.info(f"  tag.ems nicht gewertet (--schemaunabhaengig): in {len(ems_anders)} Läufen verschieden")
    if "bilder" in teile:
        for a in sorted(set(base.ablaeufe) ^ set(head.ablaeufe)):
            e.unterschied("bilder", f"Ablauf {a} nur in {'Base' if a in base.ablaeufe else 'Head'}")
        for g in sorted(set(base.gemeldet) ^ set(head.gemeldet)):
            e.unterschied("bilder", f"Bild {g} nur in {'Base' if g in base.gemeldet else 'Head'}")
        gleich, ausgenommen = 0, 0
        gemeinsam = sorted(set(base.gemeldet) & set(head.gemeldet))
        for g in sorted(set(AUSNAHMEN) - set(base.gemeldet)):
            e.unterschied("bilder", f"Ausnahme für {g}, aber kein solches Bild (Liste AUSNAHMEN anpassen)")
        for g in gemeinsam:
            p, q = (s.ordner / "bilder" / g for s in (base, head))
            if p.read_bytes() == q.read_bytes():
                gleich += 1
                continue
            befund = bild_vergleichen(p, q, AUSNAHMEN.get(g, ()))
            if befund:
                e.unterschied("bilder", f"{g}: {befund}")
            else:
                gleich += 1
                ausgenommen += 1
        e.info(f"Bilder: Abläufe {len(base.ablaeufe)}/{len(head.ablaeufe)}, Bilder {len(base.gemeldet)}/{len(head.gemeldet)}, gleich {gleich}, "
               f"davon {ausgenommen} bis auf den Temp-Pfad (Ausnahmeliste {len(AUSNAHMEN)})")
    return e


def main():
    ap = argparse.ArgumentParser(description="Nachweis „Verhalten unverändert“ zwischen zwei Ständen", allow_abbrev=False)
    ap.add_argument("base")
    ap.add_argument("head")
    ap.add_argument("--struktur", action="store_true", help="zusätzlich Strukturvergleich (für reines Verschieben und Zusammenlegen)")
    ap.add_argument("--begruendet", type=pathlib.Path, help="Datei „Schlüssel⇥Begründung“ für reine Reihenfolgen von Anfangswerten im Kern")
    ap.add_argument("--schemaunabhaengig", action="store_true", help="tag.ems und Schema nicht werten (für Spuren, die Zustand umziehen)")
    ap.add_argument("--nur", help="nur diese Teile, durch Komma getrennt: " + ", ".join(TEILE))
    ap.add_argument("--gamedata", default=WURZEL / "gamedata")
    ap.add_argument("--spielstaende", help="Vorgabe: spielstaende neben dem aufgelösten Ordner gamedata")
    ap.add_argument("--ablage", type=pathlib.Path, help="Ergebnisse hier behalten (muss leer sein; sonst Temp-Ordner, der bei Gleichheit gelöscht wird)")
    a = ap.parse_args()
    if a.begruendet and not a.struktur:
        ap.error("--begruendet braucht --struktur")
    if a.struktur and a.schemaunabhaengig:
        ap.error("--struktur und --schemaunabhaengig schließen sich aus: wer Zustand umzieht, ändert die Struktur")
    voll = [t for t in TEILE if t != "struktur" or a.struktur]
    teile = a.nur.split(",") if a.nur else voll
    if any(t not in voll for t in teile):
        ap.error("--nur: unbekannter Teil (struktur nur zusammen mit --struktur)")

    start = time.monotonic()
    ablage = a.ablage or pathlib.Path(tempfile.mkdtemp(prefix="umbau-nachweis-"))
    if a.ablage:
        ablage.mkdir(parents=True, exist_ok=True)
        if any(ablage.iterdir()):
            ap.error(f"--ablage {ablage} ist nicht leer")
    try:
        # Ein nicht eingecheckter Stand würde unbemerkt nicht mitgeprüft.
        if ausfuehren(["git", "status", "--porcelain", "--", "src"], WURZEL).stdout.strip():
            raise Abbruch("Nicht eingecheckte Änderungen unter src/: geprüft würde nur der eingecheckte Stand.")
        daten = Daten(a.gamedata, a.spielstaende)
        base, head = Stand("base", ablage, daten).aus_git(a.base), Stand("head", ablage, daten).aus_git(a.head)
        struktur_bauen()
        base.bauen()
        head.bauen()
        gebaut = time.monotonic()
        alle(base, head, teile=teile)
        e = vergleichen(base, head, teile, a.schemaunabhaengig, a.begruendet)
    except Exception as fehler:  # auch Unerwartetes ist „unvollständig“, nie Rückgabe 1
        print(f"Nachweis gescheitert: {fehler if isinstance(fehler, Abbruch) else f'{type(fehler).__name__}: {fehler}'}\nErgebnis: UNVOLLSTÄNDIG (Ablage {ablage})")
        return 2

    kopf = [f"Umbau-Nachweis: Base {base.name}, Head {head.name}",
            f"Teile: {', '.join(teile)}{' (TEILLAUF)' if set(teile) != set(voll) else ''}; "
            f"Vergleich: {'schemaunabhängig' if a.schemaunabhaengig else 'voll'}"]
    if base.name == head.name:
        kopf.append("Hinweis: Base und Head sind derselbe Commit.")
    zeit = time.monotonic() - start
    fuss = [f"Laufzeit {zeit:.0f} s (davon Bau {gebaut - start:.0f} s, {os.cpu_count()} Kerne)"]
    if e.unterschiede:
        rueckgabe, urteil = 1, f"{len(e.unterschiede)} UNTERSCHIEDE (Ablage {ablage})"
    elif set(teile) != set(voll):
        rueckgabe, urteil = 3, "kein Unterschied in den gelaufenen Teilen – KEIN vollständiger Nachweis"
    else:
        rueckgabe, urteil = 0, "kein Unterschied"
    text = "\n".join(kopf + e.zeilen + fuss + [f"Ergebnis: {urteil}"])
    print(text)
    if a.ablage or e.unterschiede:
        (ablage / "ergebnis.txt").write_text(text + "\n", encoding="utf-8")
    else:
        shutil.rmtree(ablage)
    return rueckgabe


if __name__ == "__main__":
    sys.exit(main())
