#!/bin/bash
# Builds the rule tests and runs the groups side by side. The network group plays 20 to 60 s in real time.
D="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; cd "$(dirname "$0")/CoreTests" || exit 1
"$D" build -c Release -v q --nologo > build.log 2>&1 || { grep error build.log | sort -u | cut -c1-240 | head -20; exit 1; }
E=$(find bin/Release -name CoreTests.dll | head -1); r=0; p=()
for k in ${@:-move skill sight duo spindle aqua grok frost agent devil crates match level-me level-hm level-he level-same flag flagbots flagnet teams teamnet smith hoard net join online}; do "$D" "$E" $k > out_$k.txt 2>&1 & p+=($!); done
for i in "${p[@]}"; do wait $i || r=1; done
for k in ${@:-move skill sight duo spindle aqua grok frost agent devil crates match level-me level-hm level-he level-same flag flagbots flagnet teams teamnet smith hoard net join online}; do cut -c1-380 out_$k.txt; rm -f out_$k.txt; done; exit $r
