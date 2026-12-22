# tag.ems und zuege.txt je Tag: Base gegen Probe
source ~/claude-tools/env.sh; S=~/referenz/original/spielstaende
lauf() { # repo ausgabe
 for v in file52 file84; do prev=$S/${v^^}.HOK; for k in 01 02 03 04 05 06 07 08; do t=$S/verlauf/$v/TAG$k.HOK; [ -f $t ] || continue
  u=$(tr -d '\r' < $S/verlauf/$v/verlauf.txt | awk -F'\t' -v k=$k '$1=="tag"&&$2==k{split($5,a,/[\/ ]/); print a[3]"-"a[1]"-"a[2]"T"a[4]}')
  EM_VERLAUF_HOK=$prev EM_VERLAUF_UHR=$u dotnet $1/src/EishockeyManager.Tools/bin/Release/net10.0/emtool.dll screens $1/gamedata $2/$v-$k verlauf-tag > $2/$v-$k.log 2>&1 || echo "FEHLER $v $k"; prev=$t
 done; done; }
rm -rf ~/v; mkdir -p ~/v/base ~/v/probe; lauf /home/claude/eishockey-manager-redone ~/v/base; lauf ~/probe2 ~/v/probe
cd ~/v/base; find . -name tag.ems -o -name zuege.txt | sort | while read f; do cmp -s $f ../probe/$f && echo gleich || echo "ungleich $f"; done | sort | uniq -c
