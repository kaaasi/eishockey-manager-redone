"""#1100 (track saisonende, part 3): single premium "bester Torhueter" at the season end FILE84 -> FILE85.

Original:  em.exe 0x25E30 (Ov 0xC8, entry 0xC8:0x20, argument 1 = flags only), called per manager at Datei 0x5576E - before the
           promotion/relegation swaps (Datei 0x56137 ff.), so with the league of the old season (manager field DGROUP 0x9746,
           Datei 0x25E41-0x25E50). It ranks only the player pool far:8253 (indices 1-199, 33 bytes each):
           key (Datei 0x25F64-0x260B6) goalie (+0x18 = 0) with minutes +0x1F > 399: -(goals against +0x1B * 6000 / minutes),
           else -99999; exchange sort, tie: fewer games +0x1C first. Admission (Datei 0x26365-0x26414): club +0x1D within the
           league range DGROUP 0x7C6/0x7C7 + 2 * league, goalie minutes >= 399. Flag (Datei 0x26482-0x264D7): the first admitted
           goalie belongs to the club of the manager on turn (DGROUP 0x966F + 0x1AF * m == +0x1D) and that club is a manager club
           (club field +0x16 != 0). Not modelled: the copy of squad slot +3 into +0x1B for the manager squads (Datei 0x25E6E) and
           the days between FILE84 and the 29th of April; neither touches the 2. Liga goalies of FILE84 (Weisswasser's squad
           goalies stay below 399 minutes, DIETZSCH and DE RAAF have no squad slot).
Remake:    PlayerStatistics.BestGoalie over the pool slots like em.exe (#1100, decision E1 = C; before: all players of the league's
           squads, A198) after HokCompare.Import and the run to the season end (as a667_saisonwechsel.py). Skip with --ohne-remake.

Usage: python3 -I a1100_bester_torhueter.py [--spielstaende DIR] [--gamedata DIR] [--ohne-remake]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import a667_saisonwechsel as a667  # noqa: E402

hokread = a667.hokread
LEAGUE_FIRST = (0, 12, 24)  # DGROUP 0x7C6 + 2 * league (no writer, A713); last = first + 11 (0x7C7)


def word(b, off):
    return b[off] | b[off + 1] << 8


def original(save):
    names = a667.names(save)
    pool = save.block("far:8253")
    rows = []
    for i in range(1, 200):
        e = pool[33 * i:33 * i + 33]
        rows.append({"i": i, "name": e[:0x12].split(b"\0")[0].decode("cp437").translate(a667.GAME_TEXT), "role": e[0x18],
                     "ga": e[0x1B], "games": e[0x1C], "club": e[0x1D], "min": word(e, 0x1F)})
    for r in rows:
        r["key"] = (-(r["ga"] * 6000 // r["min"]) if r["min"] > 399 else -99999) if r["role"] == 0 else None
    goalies = [r for r in rows if r["role"] == 0]
    order = goalies[:]  # skaters do not change the relative order of the goalies (separate keys never compared here)
    for x in range(len(order)):
        for y in range(x + 1, len(order)):
            p, q = order[x], order[y]
            if q["key"] > p["key"] or (q["key"] == p["key"] and q["games"] < p["games"]):
                order[x], order[y] = q, p
    result = []
    for m in range(save.b(0x386)):
        league = save.manager(m, 0x9746)[0]
        club = save.manager(m, 0x966F)[0]
        lo = LEAGUE_FIRST[league]
        listed = [r for r in order if lo <= r["club"] <= lo + 11 and r["min"] >= 399]
        first = listed[0] if listed else None
        flag = bool(first) and first["club"] == club and save.club(club, 0x16)[0] != 0
        result.append((m, names[club], league, listed, flag))
    return names, result


def main():
    saves = a667.SAVES
    s84 = hokread.Save(saves / "FILE84.HOK")
    names, result = original(s84)
    print("== Original (Pool FILE84, Schlüssel 0x25F64, Liga vor dem Austausch)")
    for m, club, league, listed, flag in result:
        print(f"   Manager {m} {club}, Liga {a667.LEAGUES[league]}: Kennung bester Torhüter = {int(flag)}")
        for r in listed[:4]:
            print(f"      Pool {r['i']:3d} {r['name']:12s} {names[r['club']]:20s} {r['min']:5d} min, {r['ga']:3d} Gegentore, Schlüssel {r['key']}")
    if "--ohne-remake" in sys.argv:
        return 0
    season_change = "g.Seasons.StartNextSeason();"
    if a667.HARNESS.count(season_change) != 1:
        sys.exit(f"„{season_change}“ steht nicht genau einmal im Programm von a667_saisonwechsel.py; der Remake-Teil fehlte sonst still.")
    a667.HARNESS = a667.HARNESS.replace(season_change, """
foreach (var m in r.Managers)
{
    var goalie = PlayerStatistics.BestGoalie(g, m.League);
    Console.WriteLine($"EVENTS|GOALIE|{N(m.Club)}|{m.League}|{goalie?.Player.Name}|{goalie?.Club.Name}|{goalie?.Player.GoalieMinutes}|{goalie?.Player.GoalsAgainst}");
}
g.Seasons.StartNextSeason();""")
    rem = a667.remake(saves / "FILE84.HOK")
    print("\n== Remake (Poolplätze wie em.exe, #1100)")
    for e in rem["EVENTS"]:
        if e[0] == "GOALIE":
            print(f"   {e[1]}, Liga {e[2]}: bester Torhüter {e[3]} ({e[4]}), {e[5]} min, {e[6]} Gegentore")
        elif e[0] != "ORDER" and not e[0].startswith("ORDER"):
            print(f"   Ereignisse {e[0]}: {e[1]}, {e[2]}, Prämie {e[3]} DM")
    return 0


if __name__ == "__main__":
    sys.exit(main())
