#!/bin/bash
# botstats.sh   48 bot matches in four processes, for comparing two versions of the bots. Build first with coretests.sh.
D="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; cd "$(dirname "$0")/CoreTests" || exit 1; E=$(find bin/Release -name CoreTests.dll | head -1)
for k in 0 12 24 36; do "$D" "$E" stats 12 $k > stats_$k.txt 2>&1 & done; wait
grep -hE '^ +[0-9]+:' stats_*.txt; grep -h Unhandled stats_*.txt
grep -h '^DATA' stats_*.txt | tr , . | awk '{n+=$2;e+=$3;f+=$4;k+=$5;if(NR==1||$6<l)l=$6;t+=$7;i+=$8;s+=$9;b+=$10}END{printf "%d matches: %d ended, %d by reaching the goal, eliminations avg %.1f least %d, length avg %.0f s, standing still %.0f%%, an enemy in sight %.0f%% of the time, shots with no enemy in sight %.0f a match\n",n,e,f,k/n,l,t/n,100*i/n,100*s/n,b/n}'; rm -f stats_*.txt
