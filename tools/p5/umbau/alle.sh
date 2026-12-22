# Zählt für jedes Modul (Modulkarte), was der Umbau ändern würde
R=/home/claude/eishockey-manager-redone; cd $R/src/EishockeyManager.Core
f() { awk -F';' -v m="$1" 'NR>1&&$1==m{print $2}' ~/p5/out/mitglieder.csv | sort -u; }
cd ~/p5mod
for p in Saison:SeasonModule Spiel:MatchModule Kader:SquadModule Transfer:TransferModule Finanzen:FinanceModule Wettbewerbe:CompetitionModule Nationalmannschaft:NationalModule Statistik:StatisticsModule Originalstand:OriginalModule; do
 ./bin/Release/net10.0/p5mod $R ${p#*:} ${p#*:} count $(f ${p%:*}) | grep -v "Fehler im"; done
