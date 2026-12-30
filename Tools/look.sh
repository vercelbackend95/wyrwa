#!/bin/bash
# look.sh <folder> [names]   build, then take art pictures with fixed cameras. Names: menu,select,wide,surface,left,bridges,tunnel,hall,deep,deepside,heroes,heroesdeep,boom,kill,boomdeep,fire,doom,slam,firedeep,doomdeep,slamdeep
# PLAN=castles with EXTRA="-arena 1" goes through the second map instead: choose,select,wide,keep,redkeep,flag,redflag,hall,gate,tower,crag,cellar,catacombs,roof,taken,carry,both,dropped,beside,score,ruin,play,end
# WYRWA_BUILD=Build/Next builds and plays another folder, for when the game is open and its files are in use.
# Set PREPARE=1 when textures, icons, models, shaders or fonts were added or changed.
P=$(cd "$(dirname "$0")/.." && pwd); OUT="$1"; mkdir -p "$OUT"; W=$(cygpath -w "$OUT"); M=BuildWindows; [ -n "$PREPARE" ] && M=PrepareAndBuild
"$P"/Tools/slot.sh unity 3 "$P"/Tools/unity.sh Wyrwa.EditorTools.Setup.$M "$W\\build.log" -buildTarget Win64
grep -q "build Succeeded" "$OUT/build.log" || { echo "BUILD FAILED"; exit 1; }
rm -f "$OUT"/look/*.png; [ -n "$2" ] && O="-only $2"
"$P"/Tools/slot.sh play 3 timeout 125 "$P"/${WYRWA_BUILD:-Build/Windows}/Wyrwa.exe -batchmode -selftest "$W\look" -plan ${PLAN:-look} ${SIZE:+-size $SIZE} $O $EXTRA -logFile "$W\\look.log" >/dev/null 2>&1; echo "play exit $?"
grep -hE "SELFTEST|Exception|Error|error" "$OUT/look.log" | cut -c1-200 | sort | uniq -c | head -20
cd "$OUT/look" && for f in *_a.png; do n=${f%_a.png}; if [ "${n#x_}" != "$n" ]; then magick $f -alpha off -quality 92 ${n#x_}.jpg; else magick $f -alpha off ${n}_b.png -compose over -composite -quality 92 $n.jpg; fi; done; rm -f *.png; ls
