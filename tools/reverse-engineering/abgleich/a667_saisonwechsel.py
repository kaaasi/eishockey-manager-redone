"""A667 (track abgleich-a667, part 1): season change FILE84 -> FILE85 (double forced relegation) in three versions.

Original:     league of every club before (FILE84) and after (FILE85) the season change; in a save the club record slot is
              the league (slots 0-11 Bundesliga, 12-23 2. Liga, 24-35 Oberliga), the name is the record field +0x00 (0x16 bytes).
Replica:      the season change of em.exe from its bytes (`../hok/zwangsabstieg.py`, Datei 0x55F00-0x563AD) on the group
              tables, place list and managers of FILE84. Besides the leagues it reads the promotion/relegation lists of the
              window "Saisonende" (DGROUP 0xD0E7 + 2 * group + k: slot of the lower league, 0xD0ED + 2 * group + k: slot of the
              upper league; filled with the arguments of each swap 0x36169, Datei 0x56339-0x5636D). The window prints the club
              that stands on the listed slot (Datei 0x4CBD5-0x4CC59 -> 0x4CCB4): green under league L = 0xD0ED[2L + k], red
              under league L >= 1 = 0xD0E7[2(L - 1) + k].
Remake:       `emtool`-like run (HokCompare.Import/OnMainMenu/Continue) from FILE84 to the season end, then the season review
              (SeasonRecord: PromotedInto, SeasonModule.ShownRelegatedInto, manager events) and StartNextSeason. Built as a temporary
              console project next to the repository (needs the .NET SDK; skip with --ohne-remake).

The new Oberliga clubs (group 2, Oberliga/regional) are drawn at random in every version (replica: fixed sequence).
Usage: python3 -I a667_saisonwechsel.py [--spielstaende DIR] [--exe em.exe] [--gamedata DIR] [--ohne-remake]
"""
import os
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
sys.path.insert(0, str(HERE.parent / "abweichungen"))
sys.path.insert(0, str(HERE.parent / "hok"))
import emu16  # noqa: E402
import hokread  # noqa: E402
import zwangsabstieg  # noqa: E402

LEAGUES = ("Bundesliga", "ZweiteLiga", "Oberliga")


def opt(name, default=None):
    return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else default


SAVES = Path(opt("--spielstaende", str(Path.home() / "referenz/original/spielstaende")))
EXE = opt("--exe")
GAMEDATA = opt("--gamedata", str(REPO / "gamedata"))


GAME_TEXT = str.maketrans("[\\]{|}~", "ÄÖÜäöüß")  # game charset (GameText.Decode); CP437 umlauts also occur


def names(save):
    off = hokread.BLOCKS["far:9657"][0]
    raw = (save.plain[off + 0x3D * s:off + 0x3D * s + 0x16].split(b"\0")[0] for s in range(64))
    return [r.decode("cp437").translate(GAME_TEXT).strip() for r in raw]


def place_lists(save, club_names):
    """Place list DGROUP 0x5CCB (league * 12 + place -> club record): table order, start order of a new season (#1127)."""
    places = save.block("5CCB")
    return {LEAGUES[lg]: [club_names[i] for i in places[12 * lg:12 * lg + 12]] for lg in range(3)}


def leagues_by_slot(club_names):
    return {LEAGUES[lg]: sorted(club_names[12 * lg:12 * lg + 12]) for lg in range(3)}


def replica(path, before):
    _, groups, managers, places = zwangsabstieg.from_hok(path)
    run = zwangsabstieg.Run(EXE, groups, managers, places).go()
    moved = run.slot_of_club()                      # original slot -> slot after the swaps
    at = {after: before[orig] for orig, after in moved.items()}
    c = run.c
    shown = {}
    for lg in range(3):
        green = [at[c.db(0xD0ED + 2 * lg + k)] for k in range(2) if c.db(0xD0ED + 2 * lg + k) != 100]
        red = [at[c.db(0xD0E7 + 2 * (lg - 1) + k)] for k in range(2) if lg and c.db(0xD0E7 + 2 * (lg - 1) + k) != 100]
        shown[LEAGUES[lg]] = (red, green)
    status = [c.db(0x974E + zwangsabstieg.MGR * m) for m in range(len(managers))]
    return {LEAGUES[lg]: sorted(at[s] for s in range(12 * lg, 12 * lg + 12)) for lg in range(3)}, shown, run.swaps, status


HARNESS = r"""
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tools;
var g = HokCompare.Import(args[0], ClubDatabase.Load(GameData.Locate(args[1])), HokCompare.DefaultSeed);
League[] all = [League.Bundesliga, League.ZweiteLiga, League.Oberliga];
string N(int c) => g.Clubs[c].Name;
g.OnMainMenu(g.ActiveManager, isReturn: false);
for (var i = 0; i < 20000 && g.Seasons.Phase != SeasonPhase.SeasonOver; i++) { g.Continue(); g.OnMainMenu(g.ActiveManager, isReturn: false); }
Console.WriteLine($"HALT|{HokCompare.Halt(g)}");
var r = g.Seasons.History[^1];
foreach (var l in all)
    Console.WriteLine($"SHOWN|{l}|{string.Join(";", l == League.Bundesliga ? [] : SeasonModule.ShownRelegatedInto(r, l).Select(N))}|{string.Join(";", SeasonModule.ShownPromotedInto(r, l).Select(N))}");
foreach (var m in r.Managers)
    Console.WriteLine($"EVENTS|{N(m.Club)}|{m.Rank}. Platz {m.League}|{string.Join(",", m.Events)}|{m.Premium}");
g.Seasons.StartNextSeason();
foreach (var l in all)
    Console.WriteLine($"LEAGUE|{l}|{string.Join(";", Enumerable.Range(0, g.Clubs.Count).Where(c => g.Clubs[c].League == l).Select(N))}");
foreach (var l in all)
    Console.WriteLine($"ORDER|{l}|{string.Join(";", LeagueTable.Compute(g, l, TableView.Gesamt, 0).Select(x => N(x.Club.Index)))}");
"""


def remake(path):
    with tempfile.TemporaryDirectory(prefix="a667-") as tmp:
        tools = REPO / "src/EishockeyManager.Tools/EishockeyManager.Tools.csproj"
        Path(tmp, "a667.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>'
            '<ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>'
            f'<ItemGroup><ProjectReference Include="{tools}" /></ItemGroup></Project>', encoding="utf-8")
        Path(tmp, "Program.cs").write_text(HARNESS, encoding="utf-8")
        out = subprocess.run(["dotnet", "run", "-c", "Release", "--project", tmp, "--", str(path), GAMEDATA],
                             capture_output=True, text=True, env=dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1"))
    if out.returncode:
        raise SystemExit(out.stdout[-2000:] + out.stderr[-2000:])
    res = {"LEAGUE": {}, "ORDER": {}, "SHOWN": {}, "EVENTS": [], "HALT": ""}
    for line in out.stdout.splitlines():
        part = line.split("|")
        if part[0] == "LEAGUE":
            res["LEAGUE"][part[1]] = sorted(x for x in part[2].split(";") if x)
        elif part[0] == "ORDER":
            res["ORDER"][part[1]] = [x for x in part[2].split(";") if x]
        elif part[0] == "SHOWN":
            res["SHOWN"][part[1]] = ([x for x in part[2].split(";") if x], [x for x in part[3].split(";") if x])
        elif part[0] == "EVENTS":
            res["EVENTS"].append(part[1:])
        elif part[0] == "HALT":
            res["HALT"] = part[1]
    return res


def main():
    s84, s85 = hokread.Save(SAVES / "FILE84.HOK"), hokread.Save(SAVES / "FILE85.HOK")
    n84, n85 = names(s84), names(s85)
    print(f"Prüfsummen gültig: FILE84 {s84.checksums_ok}, FILE85 {s85.checksums_ok}")
    before, after = leagues_by_slot(n84), leagues_by_slot(n85)
    rep, shown, swaps, status = replica(SAVES / "FILE84.HOK", n84)
    print("Nachbildung: Tausche 0x36169 " + ", ".join(f"({a},{b})" for a, b, _ in swaps)
          + "; Statusbyte je Manager " + ", ".join(f"{x:#04x}" for x in status))
    rem = None if "--ohne-remake" in sys.argv else remake(SAVES / "FILE84.HOK")
    if rem:
        print(f"Remake: Halt {rem['HALT']}")
    ok = True
    for lg in LEAGUES:
        print(f"\n== {lg} (neue Saison)")
        o, r = set(after[lg]), set(rep[lg])
        print(f"   vorher (FILE84):           {', '.join(before[lg])}")
        print(f"   Original (FILE85):         {', '.join(after[lg])}")
        print(f"   Nachbildung − Original:    {', '.join(sorted(r - o)) or '–'} / fehlt: {', '.join(sorted(o - r)) or '–'}")
        if rem:
            m = set(rem["LEAGUE"][lg])
            print(f"   Remake − Original:         {', '.join(sorted(m - o)) or '–'} / fehlt: {', '.join(sorted(o - m)) or '–'}")
        if lg != "Oberliga":
            ok &= r == o and (not rem or set(rem["LEAGUE"][lg]) == o)
        else:
            new = o - set(before["ZweiteLiga"]) - set(before["Oberliga"]) - set(before["Bundesliga"])
            print(f"   (Neulinge aus der Regionalliga, zufällig: Original {', '.join(sorted(new))})")
            fixed = o - new
            ok &= fixed <= r and (not rem or fixed <= set(rem["LEAGUE"][lg]))
    if rem:
        # #1127 (Review #1123 P2-1): compare the order, not only the sorted members. Oberliga: the two new regional clubs are
        # random, their places are skipped.
        order85 = place_lists(s85, n85)
        print("\n== Startordnung der neuen Saison (Platzliste 0x5CCB, Bild file85_17)")
        for lg in LEAGUES:
            new = set(order85[lg]) - set(n84[:36])
            soll = [x if x not in new else "*" for x in order85[lg]]
            ist = [x if s != "*" else "*" for x, s in zip(rem["ORDER"][lg], soll)]
            same = ist == soll
            ok &= same
            print(f"   {lg:10s} Original: {', '.join(soll)}")
            print(f"   {'':10s} Remake:   {', '.join(ist)}  {'gleich' if same else 'ABWEICHUNG'}")
    print("\n== Fenster „Saisonende“: rot (Absteiger hinein) / grün (Aufsteiger hinein); Bild file85_01")
    for lg in LEAGUES:
        red, green = shown[lg]
        print(f"   {lg:10s} Nachbildung: rot {', '.join(red) or '–'} | grün {', '.join(green)}")
        if rem:
            rr, rg = rem["SHOWN"][lg]
            print(f"   {'':10s} Remake:      rot {', '.join(rr) or '–'} | grün {', '.join(rg)}")
    if rem:
        print("\n== Fenster „Ereignisse“ (Remake; Bilder file85_02, file85_03)")
        for club, place, events, premium in rem["EVENTS"]:
            print(f"   {club}: {place}, {events}, Prämie {premium} DM")
    print(f"\nLigen und Startordnung ohne Zufallsneulinge gleich: {'ja' if ok else 'NEIN'}")
    return 0 if ok else 4


if __name__ == "__main__":
    sys.exit(main())
