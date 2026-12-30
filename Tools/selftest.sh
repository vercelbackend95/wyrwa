#!/bin/bash
P=$(cd "$(dirname "$0")/.." && pwd)
# Plays the built game with no window and saves pictures. Runs all four scenarios at once (under a minute).
OUT="$1"; EXE="$P"/${WYRWA_BUILD:-Build/Windows}/Wyrwa.exe; rm -f "$OUT"/st_*/*.png "$OUT"/st_*.log; W=$(cygpath -w "$OUT")
run() { "$EXE" -batchmode -selftest "$W\\st_$1" -plan $1 $2 $EXTRA -logFile "$W\\st_$1.log" >/dev/null 2>&1; echo "$1 exit $?"; }
run main & run touch "-size 1560x720" & run host & (sleep 1; run guest) & wait
for d in main touch host guest; do cd "$OUT/st_$d" 2>/dev/null || continue; for f in *_a.png; do n=${f%_a.png}; magick $n"_a.png" -alpha off $n"_b.png" -compose over -composite -quality 90 $n.jpg; done; done
grep -hE "SELFTEST|Exception|Error|error" "$OUT"/st_*.log | cut -c1-200 | sort | uniq -c | head -40
