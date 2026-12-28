#!/usr/bin/env bash
# Probe „Grundlagen“: Typen unter dem Kreis als eigenes Projekt. Aufruf: unten.sh <Wegwerfkopie> (EishockeyManager.Formats dort mit -c Release gebaut)
set -euo pipefail; hier="$(cd "$(dirname "$0")" && pwd)"; ziel="$(cd "$1" && pwd)"
(cd "$hier/messung" && dotnet run -- "$ziel" unten "$ziel/src/EishockeyManager.Basics" | tail -1)
cd "$ziel"; B=src/EishockeyManager.Basics/EishockeyManager.Basics.csproj; C=src/EishockeyManager.Core/EishockeyManager.Core.csproj
cp $C $B; sed -i 's|    <InternalsVisibleTo Include="emtool" />|&\n    <InternalsVisibleTo Include="EishockeyManager.Core" />|' $B
sed -i 's|.*Formats.csproj" />|&\n    <ProjectReference Include="..\\EishockeyManager.Basics\\EishockeyManager.Basics.csproj" />|' $C
sed -i 's|.*EishockeyManager.Core.csproj" />|    <Project Path="src/EishockeyManager.Basics/EishockeyManager.Basics.csproj" />\n&|' EishockeyManager.slnx
# Ohne diese beiden Stellen kennt der Spielstand die Typen des neuen Projekts nicht und bricht ab.
sed -i 's/|| assembly == FormatsAssembly;/|| assembly == FormatsAssembly || assembly == typeof(OriginalRandom).Assembly;/; s/CoreAssembly.GetTypes().Concat(FormatsAssembly.GetTypes())/CoreAssembly.GetTypes().Concat(typeof(OriginalRandom).Assembly.GetTypes()).Concat(FormatsAssembly.GetTypes())/' src/EishockeyManager.Core/Spielstand/SaveGame.cs
