#!/bin/bash
# onlinetest.sh <folder> [server]   two copies of the built game meet in a room on the server and play, a third one goes through the screens. Without a server the address in the game is used.
P=$(cd "$(dirname "$0")/.." && pwd); OUT="$1"; mkdir -p "$OUT"; W=$(cygpath -w "$OUT"); R=${2:+-relay $2}; rm -f "$OUT"/code.txt "$OUT"/*.png
run() { timeout 150 "$P"/${WYRWA_BUILD:-Build/Windows}/Wyrwa.exe -batchmode -onlinetest "$W" -plan $1 $R -seconds ${SECONDS_PLAYED:-20} $EXTRA -logFile "$W\\online_$1.log" >/dev/null 2>&1; echo "$1 exit $?"; }
for k in ${PLANS:-host guest screens}; do run $k & done; wait
for k in ${PLANS:-host guest screens}; do grep -hE "ONLINETEST|Exception|Button not found" "$OUT/online_$k.log" | cut -c1-240; done
cd "$OUT" && for f in *_a.png; do n=${f%_a.png}; magick "$f" -alpha off "${n}_b.png" -compose over -composite -quality 90 "$n.jpg" & done; wait; rm -f *_a.png *_b.png; ls *.jpg
