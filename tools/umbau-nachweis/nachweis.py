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
# Verglichene Assemblies und ihr Projektordner unter src/; Änderungen in anderen Projekten nennt das Ergebnis.
ASSEMBLIES = {"EishockeyManager.Formats": "EishockeyManager.Formats", "EishockeyManager.Basics": "EishockeyManager.Basics",
              "EishockeyManager.Core": "EishockeyManager.Core", "EishockeyManager.Session": "EishockeyManager.Session",
              "EishockeyManager.Audio": "EishockeyManager.Audio", "EishockeyManager.UI": "EishockeyManager.UI", "emtool": "EishockeyManager.Tools"}
# Projekte des Spielkerns: Sie gelten im Strukturvergleich als eine Assembly, ein Umzug zwischen ihnen ist kein Unterschied. Ältere Stände
# haben nur Core.
KERN = ("EishockeyManager.Basics", "EishockeyManager.Core", "EishockeyManager.Session")
GRUPPEN = {name: KERN if name == "EishockeyManager.Core" else (name,) for name in ASSEMBLIES if name not in KERN or name == "EishockeyManager.Core"}
MIT_BEGRUENDUNG = "EishockeyManager.Core"

GAMEDATA_DATEIEN = 166  # so viele Einträge gamedata/ hat original/SHA256SUMS im Referenz-Repo
# Spielstände der Bildschirmfoto-Abläufe. original/SHA256SUMS führt keine Spielstände; die Summen stehen im Referenz-Repo in
# original/spielstaende/README.md. Ein Ablauf, der einen anderen Stand braucht, scheitert, bis der Stand hier eingetragen ist.
SPIELSTAENDE = {
    "A706.HOK": "c877496d61c06219494c64436dfc94fa1e525102f6892b48bfb968faf7c18dcb",
    "A706BN.HOK": "5215f2d521082300cfaa4c3e65eb9c049b74dbad2bccbe093ea7de9f102a614a",
    "FILE05.HOK": "333abf3cb71ad76941ff7103d1281cb8f142f48c9a1b4003f91ab943d37a99c7",
    "FILE11.HOK": "80a97c521f6a04081ea0d452f5b8a5526bdc00fb57d7ce915cecd21694582441",
    "FILE18.HOK": "a5a72d7d7e4edf3e7ede1ef2d84d9671b7270578b3fe7ea6bfeae99da92d0855",
    "FILE29.HOK": "267dc11a7bded5dc6fdd314ff8ae1aaf50b95aa3c643afbcc5474a1c649d3dbf",
    "FILE40.HOK": "5354f62bd0d4ba6230c3d407e2c619815ec0f9bb0f76f060d60abf45678172e0",
    "FILE46.HOK": "5617f79b6bffa95c4ab9897c4fb306bb3c8bc3ce867cd57adba85a6688c787b9",
    "FILE85.HOK": "24c2906ee69140a927b17ec488c9d8c23754649646122649acede34bde659106",
    "FILE89.HOK": "a0d7f8ce2d5bf1ff81bef5626118f9f90038f6757bb7e92cc180b4438659dba8",
    "verlauf/file80-weltkugel/TAG07.HOK": "684e133d6f7662b3c1fc01bc7b372984ed79924fbcbd498cdde982dd0ede579a",
    "KAPUTT.HOK": "282bfc81a6e3572edc414dfbd1d6f831c5eb4c9b89c40e98116ac8bf3bdafa69",
}

# Benannte Ausnahme: Die Dialoge „Laden/Speichern“ zeigen den Temp-Ordner des Ablaufs, dessen Name (32 Hexziffern) bei jedem Lauf neu
# gewürfelt wird. In diesen Bildern wird der Name mit dem Zeichensatz des Spiels gelesen; nur seine Ziffern dürfen abweichen. Angegeben ist
# das Ende des festen Teils vor dem Namen („…/em-speichern-“, vorn vom Spiel gekürzt).
AUSNAHMEN = {
    **{f"{n}.png": ende for ende, namen in {
        "rt-": ("hok-import/01_laden_liste",),
        "el-": ("pixel-file85/pixel_laden", "pixel-file85/pixel_sichern"),
        "rn-": ("speichern/01_sichern_leer", "speichern/02_name_getippt", "speichern/03_laden_liste", "speichern/04_gewaehlt",
                "speichern/05_meldung_neuere_version", "speichern/06_ueberschreiben_fragen", "speichern/07_laden_aus_spielvorbereitung",
                "speichern-original/01_seite1", "speichern-original/02_seite2", "speichern-original/03_infofeld"),
    }.items() for n in namen},
}
INFOFELD = "speichern-original/03_infofeld.png"  # zeigt den Namen zusätzlich in der Zeile „SPIELSTAND:…“
HEX = "0123456789abcdef"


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
    """Originaldaten, Spielstände und die Tage der Verläufe, alle gegen Prüfsummen geprüft.

    Die Läufe bekommen Kopien, in denen nur die geprüften Dateien liegen: Eine fehlende Datei fällt so auch dann auf, wenn das Spiel einen
    Ersatz hätte, und ein Ablauf kann keine ungeprüfte Datei lesen.
    """

    def __init__(self, gamedata, spielstaende):
        self.gamedata = pathlib.Path(gamedata).resolve()
        self.spielstaende = pathlib.Path(spielstaende).resolve() if spielstaende else self.gamedata.parent / "spielstaende"
        if not self.gamedata.is_dir():
            raise Abbruch(f"Originaldaten fehlen: {self.gamedata}")
        if not self.spielstaende.is_dir():
            raise Abbruch(f"Spielstände fehlen: {self.spielstaende}")
        self._kopie = tempfile.TemporaryDirectory(prefix="umbau-daten-")  # wird mit diesem Objekt gelöscht
        kopie = pathlib.Path(self._kopie.name)
        self.gamedata_kopie, self.spielstaende_kopie = kopie / "gamedata", kopie / "spielstaende"
        for name, sha in self.pruefsummen().items():
            self.kopieren(self.gamedata / name, sha, self.gamedata_kopie / name, "original/SHA256SUMS")
        for name, sha in SPIELSTAENDE.items():
            self.kopieren(self.spielstaende / name, sha, self.spielstaende_kopie / name, "SPIELSTAENDE in nachweis.py")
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

    def pruefsummen(self):
        """Einträge gamedata/ aus SHA256SUMS des Referenz-Repos, neben gamedata oder neben spielstaende."""
        orte = [ordner.parent / "SHA256SUMS" for ordner in (self.gamedata, self.spielstaende)]
        datei = next((o for o in orte if o.is_file()), None)
        if datei is None:
            raise Abbruch(f"Prüfsummen fehlen: {orte[0]} (original/SHA256SUMS aus dem Referenz-Repo)")
        summen = {}
        for zeile in datei.read_text(encoding="utf-8").splitlines():
            sha, _, name = zeile.partition("  ")
            if name.startswith("gamedata/"):
                summen[name.removeprefix("gamedata/")] = sha
        if len(summen) != GAMEDATA_DATEIEN:
            raise Abbruch(f"{datei}: {len(summen)} Einträge für gamedata/, erwartet {GAMEDATA_DATEIEN}")
        return summen

    @staticmethod
    def geprueft(pfad, sha, quelle="verlauf.txt"):
        if not pfad.is_file():
            raise Abbruch(f"Datei fehlt: {pfad} (verlangt von {quelle})")
        if hashlib.sha256(pfad.read_bytes()).hexdigest() != sha.strip().lower():
            raise Abbruch(f"SHA-256 von {pfad} passt nicht zu {quelle}.")
        return pfad

    @classmethod
    def kopieren(cls, pfad, sha, ziel, quelle):
        ziel.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(cls.geprueft(pfad, sha, quelle), ziel)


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
            if (name not in KERN or name == "EishockeyManager.Core" or self.hat(name)) and not self.dll(name).is_file():
                raise Abbruch(f"{self.rolle}: {name}.dll nicht gebaut.")

    def hat(self, name):
        """Gibt es das Projekt dieser Assembly in diesem Stand?"""
        return (self.quelle / "src" / ASSEMBLIES[name]).is_dir()

    def dll(self, name):
        return self.bin / f"{name}.dll"

    def gruppe(self, name):
        """Die Assemblies einer Gruppe, die es in diesem Stand gibt, durch Komma getrennt."""
        return ",".join(str(self.dll(n)) for n in GRUPPEN[name] if self.hat(n))

    def emtool(self, *argumente, erlaubt=(0,), **env):
        return ausfuehren(["dotnet", self.bin / "emtool.dll", *argumente], self.ordner, umgebung(EM_SAVEGAMES=str(self.daten.spielstaende_kopie), **env), erlaubt)

    def schema(self):
        # SaveGame steht im Projekt Session, in älteren Ständen in Core.
        dll = self.dll("EishockeyManager.Session" if self.hat("EishockeyManager.Session") else "EishockeyManager.Core")
        text = ausfuehren(["dotnet", STRUKTUR, "schema", dll], env=umgebung()).stdout
        (self.ordner / "schema.txt").write_text(text, encoding="utf-8")

    def tag(self, name, quelle, uhr, ohne_tag):
        """Ein Tag des Verlaufs bzw. (ohne_tag) die Rundreise des Ausgangsstands: Szenario verlauf-tag, dann Export als HOK."""
        ziel = self.ordner / "verlauf" / (name + ("-rundreise" if ohne_tag else ""))
        self.emtool("screens", self.daten.gamedata_kopie, ziel, "verlauf-tag", EM_VERLAUF_HOK=str(quelle), EM_VERLAUF_UHR=uhr,
                    EM_VERLAUF_SRAND=SRAND, EM_VERLAUF_OHNE_TAG="1" if ohne_tag else "0")
        for datei in ("tag.ems", "zuege.txt", "01_hauptmenue.png"):
            shutil.move(ziel / "verlauf-tag" / datei, ziel / datei)
        self.emtool("hok", "export", ziel / "tag.ems", ziel / "export.HOK", "--gamedata", self.daten.gamedata_kopie)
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
        ausgabe = self.emtool("screens", self.daten.gamedata_kopie, ziel).stdout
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
        self.zeilen, self.unterschiede, self.hinweis = [], [], None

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


class Zeichensatz:
    """Zeichensatz „mini“ (6 Pixel hoch) aus em.exe, Aufbau wie in src/EishockeyManager.Formats (BitmapFont)."""

    def __init__(self, exe):
        inhalt = exe.read_bytes()

        def wort(ort):
            return int.from_bytes(inhalt[ort:ort + 2], "little")

        segment = (wort(8) + 0x0BBF) * 16
        kopf = segment + wort(segment + 0x06CD + 2)
        self.hoehe = wort(kopf + 2)
        self.zeichen = {}  # Zeichen → (Breite, gesetzte Pixel)
        for i in range(96):
            ort = segment + wort(kopf + 6 + 2 * i)
            breite, je_zeile = inhalt[ort], (inhalt[ort] + 7) // 8
            self.zeichen[chr(0x20 + i)] = breite, {(x, y) for y in range(self.hoehe) for x in range(breite)
                                                   if inhalt[ort + 1 + y * je_zeile + x // 8] & (0x80 >> (x % 8))}

    def breite(self, text):
        return sum(self.zeichen[z][0] for z in text)

    def pixel(self, text, x, y):
        ergebnis = set()
        for z in text:
            breite, punkte = self.zeichen[z]
            ergebnis |= {(x + px, y + py) for px, py in punkte}
            x += breite
        return ergebnis


class Bild:
    """Ein Bild, in dem Zeilen mit dem Temp-Namen gelesen werden."""

    def __init__(self, pfad):
        self.breite, self.hoehe, self.pixel = read_png(str(pfad))
        inhalt = pfad.read_bytes()
        ort = inhalt.find(b"PLTE")
        self.palette = inhalt[ort:ort + 4 + int.from_bytes(inhalt[ort - 4:ort], "big")] if ort > 0 else b""
        self.maske, self.farben = {}, []  # Pixel der gelesenen Zeilen → Nummer der Farbe

    def farbe(self, x, y):
        return self.pixel[y * self.breite + x]

    def lesen(self, schrift, vorn, hinten, x, y, ziffern):
        """Text vorn + Hexziffern + hinten ab (x|y) in einer einzigen Farbe; die möglichen Hexziffern oder nichts."""
        kandidaten = schrift.pixel(vorn, x, y)
        farbe = self.farbe(*min(kandidaten))

        def passt(text, ab):
            breite = schrift.breite(text)
            soll = schrift.pixel(text, ab, y)
            return ab + breite <= self.breite and all((self.farbe(px, py) == farbe) == ((px, py) in soll)
                                                      for px in range(ab, ab + breite) for py in range(y, y + schrift.hoehe))

        staende = [("", x + schrift.breite(vorn))] if passt(vorn, x) else []
        for _ in range(ziffern):
            staende = [(text + z, ab + schrift.breite(z)) for text, ab in staende for z in HEX if passt(z, ab)]
        return [text for text, ab in staende if not hinten or passt(hinten, ab)]

    def merken(self, schrift, text, x, y, bis_y):
        """Pixel der Zeile und ihres Schattens (1 Pixel nach rechts unten) der Maske zuordnen; jede der beiden Farben muss einheitlich sein."""
        zeile = schrift.pixel(text, x, y)
        schatten = {(px, py) for px, py in schrift.pixel(text, x + 1, y + 1) if py < bis_y} - zeile
        for punkte in (zeile, schatten):
            farben = {self.farbe(*p) for p in punkte}
            if len(farben) != 1:
                return False
            self.maske.update(dict.fromkeys(punkte, len(self.farben)))
            self.farben += farben
        return True

    def temp_zeilen(self, schrift, ende, infofeld):
        """Liest die Zeilen mit dem Temp-Namen; Fehlertext, wenn eine nicht genau so dasteht wie vom Spiel vorgesehen."""
        vorn = "VERZEICHNIS: ..." + ende
        namen = self.lesen(schrift, vorn, "", 35, 188, 32)
        if len(namen) != 1 or not self.merken(schrift, vorn + namen[0], 35, 188, 195):
            return f"Zeile „{vorn}<32 Hexziffern>“ ab (35|188) nicht gefunden"
        if infofeld:
            # Mittig um x 167, vorn so weit gekürzt, dass die Zeile höchstens 178 Pixel breit ist; der Name ist derselbe wie oben. Der
            # Schatten endet über der Trennlinie y 83.
            texte = [f"SPIELSTAND:...{namen[0][-n:]}_KOPIE28.HOK" for n in range(1, 33)]
            text = max((t for t in texte if schrift.breite(t) <= 178), key=len)
            x = 167 - schrift.breite(text) // 2
            if not self.lesen(schrift, text, "", x, 77, 0) or not self.merken(schrift, text, x, 77, 83):
                return f"Zeile „SPIELSTAND:...<Hexziffern>_KOPIE28.HOK“ mittig ab ({x}|77) nicht gefunden"
        return None


def bild_vergleichen(a, b, schrift=None, ende=None, infofeld=False):
    """None = gleich, sonst Beschreibung. Mit ende darf der Temp-Name abweichen, sonst nichts."""
    p, q = Bild(a), Bild(b)
    if (p.breite, p.hoehe) != (q.breite, q.hoehe):
        return f"Größe {p.breite}×{p.hoehe} → {q.breite}×{q.hoehe}"
    if ende:
        for rolle, bild in (("Base", p), ("Head", q)):
            if fehler := bild.temp_zeilen(schrift, ende, infofeld):
                return f"{rolle}: {fehler}"
        if p.farben != q.farben:
            return f"Farben der Zeile mit dem Temp-Pfad: {p.farben} → {q.farben}"
    # Wo auf einer Seite Text der gelesenen Zeilen steht, zählt auf der anderen nur, dass dort Text oder der einfarbige Untergrund steht.
    grund = p.farbe(34, 188)
    offen = []
    for i in range(p.breite * p.hoehe):
        if p.pixel[i] != q.pixel[i]:
            ort = i % p.breite, i // p.breite
            if not (ort in p.maske or ort in q.maske) or any(ort not in s.maske and s.pixel[i] != grund for s in (p, q)):
                offen.append(ort)
    if offen:
        xs, ys = [x for x, _ in offen], [y for _, y in offen]
        return f"{len(offen)} Pixel in ({min(xs)}|{min(ys)})–({max(xs)}|{max(ys)})"
    if p.palette != q.palette:
        return "gleiche Pixel, aber andere Palette"
    if p.pixel == q.pixel:
        return "gleiche Pixel, aber andere Datei"
    return None


def temp_ausnahme(daten, bild):
    """Argumente von bild_vergleichen für ein Bild der Ausnahmeliste, sonst leer."""
    if bild not in AUSNAHMEN:
        return {}
    return {"schrift": Zeichensatz(daten.gamedata_kopie / "em.exe"), "ende": AUSNAHMEN[bild], "infofeld": bild == INFOFELD}


def nicht_verglichen(base, head):
    """Projekte unter src/, die nicht verglichen werden, deren Dateien sich aber unterscheiden, mit Zahl der Dateien."""
    def dateien(stand):
        src = stand.quelle / "src"
        return {p.relative_to(src): p.read_bytes() for p in src.rglob("*") if p.is_file()
                and p.relative_to(src).parts[0] not in ASSEMBLIES.values() and not {"bin", "obj"} & set(p.relative_to(src).parts)}

    a, b = dateien(base), dateien(head)
    zahl = {}
    for p in sorted(a.keys() | b.keys()):
        if a.get(p) != b.get(p):
            zahl[p.parts[0]] = zahl.get(p.parts[0], 0) + 1
    return zahl


def vergleichen(base, head, teile, schemaunabhaengig=False, begruendet=None):
    e = Ergebnis()
    if zahl := nicht_verglichen(base, head):
        e.hinweis = "nicht verglichen: " + ", ".join(f"{projekt} ({n} geänderte Dateien)" for projekt, n in zahl.items())
        e.info(f"Hinweis: {e.hinweis}")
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
        for name in GRUPPEN:
            grund = [begruendet] if begruendet and name == MIT_BEGRUENDUNG else []
            r = ausfuehren(["dotnet", STRUKTUR, "vergleich", "--kern=" + ",".join(KERN), f"--name={name}", base.gruppe(name), head.gruppe(name), *grund], env=umgebung(), erlaubt=(0, 1))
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
            befund = bild_vergleichen(p, q, **temp_ausnahme(base.daten, g))
            if befund:
                e.unterschied("bilder", f"{g}: {befund}")
            else:
                gleich += 1
                ausgenommen += 1
        e.info(f"Bilder: Abläufe {len(base.ablaeufe)}/{len(head.ablaeufe)}, Bilder {len(base.gemeldet)}/{len(head.gemeldet)}, gleich {gleich}, "
               f"davon {ausgenommen} bis auf den Temp-Namen (Ausnahmeliste {len(AUSNAHMEN)})")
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
    if e.hinweis:
        urteil += f"; {e.hinweis}"
    text = "\n".join(kopf + e.zeilen + fuss + [f"Ergebnis: {urteil}"])
    print(text)
    if a.ablage or e.unterschiede:
        (ablage / "ergebnis.txt").write_text(text + "\n", encoding="utf-8")
    else:
        shutil.rmtree(ablage)
    return rueckgabe


if __name__ == "__main__":
    sys.exit(main())
