# Messung und Proben zu `docs/analyse/p5-schnitt-2.md` (wird nie gemergt)

Voraussetzung: `source ~/claude-tools/env.sh`, SDK 10.0.402, `dotnet build EishockeyManager.slnx -c Release`. Stand der Zahlen: `main` `baf2dc4`.

- Messung: `cd tools/p5-2/messung && dotnet run -- <repo> typen`
- Namensräume zählen: `cd tools/p5-2/namensraum && dotnet run -- <repo> count [Modulordner…]`
- Proben, je in einem eigenen Klon von `main` (nie im Arbeitsordner): `oben.sh`, `unten.sh`, `namensraum.sh`; danach dort bauen, einchecken und
  `tools/umbau-nachweis/nachweis.py HEAD~1 HEAD --gamedata <gamedata> --spielstaende <spielstaende>`.
