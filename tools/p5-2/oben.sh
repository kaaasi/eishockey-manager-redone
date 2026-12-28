#!/usr/bin/env bash
# Probe „Sitzung“: Spielstand, GameSession und Aktionen als eigenes Projekt über dem Kern. Aufruf: oben.sh <Wegwerfkopie>
set -euo pipefail; cd "$1"
N=src/EishockeyManager.Session; C=src/EishockeyManager.Core; mkdir $N
git mv $C/Spielstand/GameSession*.cs $C/Spielstand/SaveGame*.cs $C/*/*Actions.cs $C/Transfer/TransferReferences.cs $N/
cat > $N/EishockeyManager.Session.csproj <<'X'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <RootNamespace>EishockeyManager.Core</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <InternalsVisibleTo Include="EishockeyManager.Core.Tests" />
    <InternalsVisibleTo Include="EishockeyManager.UI.Tests" />
    <InternalsVisibleTo Include="emtool" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\EishockeyManager.Core\EishockeyManager.Core.csproj" />
  </ItemGroup>
</Project>
X
sed -i 's|    <InternalsVisibleTo Include="emtool" />|&\n    <InternalsVisibleTo Include="EishockeyManager.Session" />|' $C/EishockeyManager.Core.csproj
sed -i 's|\(.*\)<ProjectReference Include="..\\EishockeyManager.Core\\EishockeyManager.Core.csproj" />|&\n    <ProjectReference Include="..\\EishockeyManager.Session\\EishockeyManager.Session.csproj" />|' src/EishockeyManager.UI/EishockeyManager.UI.csproj
sed -i 's|.*src\\EishockeyManager.Core\\EishockeyManager.Core.csproj" />|&\n    <ProjectReference Include="..\\..\\src\\EishockeyManager.Session\\EishockeyManager.Session.csproj" />|' tests/EishockeyManager.Core.Tests/EishockeyManager.Core.Tests.csproj
sed -i 's|.*EishockeyManager.Core.csproj" />|&\n    <Project Path="src/EishockeyManager.Session/EishockeyManager.Session.csproj" />|' EishockeyManager.slnx
# Der Umbau-Nachweis liest das Schema aus der Assembly, in der SaveGame jetzt steht.
sed -i 's|"schema", self.bin / "EishockeyManager.Core.dll"\]|"schema", next(d for d in (self.bin / "EishockeyManager.Session.dll", self.bin / "EishockeyManager.Core.dll") if d.is_file())]|' tools/umbau-nachweis/nachweis.py
# Nach unten.sh angewandt (beide Schnitte): Die Sitzung benutzt auch internal-Mitglieder der Grundlagen.
B=src/EishockeyManager.Basics/EishockeyManager.Basics.csproj
if [ -f $B ]; then sed -i 's|    <InternalsVisibleTo Include="emtool" />|&\n    <InternalsVisibleTo Include="EishockeyManager.Session" />|' $B; fi
