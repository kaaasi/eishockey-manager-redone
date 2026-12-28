#!/usr/bin/env bash
# Probe Unter-Namensräume. Aufruf: namensraum.sh <Wegwerfkopie> <Statistik|alle>
set -euo pipefail; hier="$(cd "$(dirname "$0")" && pwd)"; ziel="$(cd "$1" && pwd)"
if [ "$2" = alle ]; then ordner=(); namen="Seasons Matches Squads Transfers Finances Cups National Statistics OriginalState Saves Randomness"
else ordner=(Statistik); namen=Statistics; fi
(cd "$hier/namensraum" && dotnet run -- "$ziel" apply "${ordner[@]}")
python3 "$hier/namensraum/qualifizierte.py" "$ziel"
python3 - "$ziel/Directory.Build.props" $namen <<'X'
import sys
p = sys.argv[1]; s = open(p).read().split("</Project>")[0]
aus = ["Struktur", "EishockeyManager.Formats", "EishockeyManager.Audio", "EishockeyManager.Viewer", "EishockeyManager.Formats.Tests", "EishockeyManager.Audio.Tests"]
s += '  <ItemGroup Condition="' + " and ".join(f"$(MSBuildProjectName) != '{n}'" for n in aus) + '">\n'
s += "".join(f'    <Using Include="EishockeyManager.Core.{n}" />\n' for n in sys.argv[2:]) + "  </ItemGroup>\n</Project>\n"
open(p, "w").write(s)
X
sed -i 's|GetType("EishockeyManager.Core.SaveGame", throwOnError: true)!|GetTypes().Single(t => t.Name == "SaveGame")|' "$ziel/tools/umbau-nachweis/struktur/SchemaReader.cs"
