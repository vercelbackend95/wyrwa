#!/bin/bash
# backdrops.sh [folder]   backgrounds of the menus: takes pictures of the empty maps in the built game and writes them, darkened for text, to Resources/UI
# menu_tlo (the vault), wybor_tlo (the cave with two torches), pokoj0 and pokoj1 (behind a room on that map), mapa0 and mapa1 (cards of the maps), cien (the shade under the menu)
P=$(cd "$(dirname "$0")/.." && pwd); OUT=$(cygpath -m "${1:-$TEMP/wyrwa_backdrops}"); mkdir -p "$OUT/a0" "$OUT/a1"; W="$OUT"; UI=$(cygpath -m "$P/Assets/Wyrwa/Resources/UI")
take() { "$P"/Tools/slot.sh play 3 timeout 110 "$P"/${WYRWA_BUILD:-Build/Windows}/Wyrwa.exe -batchmode -selftest "$W/a$1" -plan views -arena $1 -size 3840x2160 -views "$2" -logFile "$W/a$1.log" >/dev/null 2>&1; grep -hE "SELFTEST|Exception" "$W/a$1.log"; }
[ -z "$KEEP" ] && { take 0 "menu,51,8.1,21;pick,56,19.7,20.5;room,56,37,40" & take 1 "room,56,37,44" & wait; }
shade() { magick "$1" -alpha off -resize 2048x1152 $3 \( -size 2048x1152 radial-gradient:white-gray30 -level 0,85% \) -compose multiply -composite -strip "PNG24:$2"; }
shade "$OUT/a0/x_menu_a.png" "$UI/menu_tlo.png" "-modulate 88,96" & shade "$OUT/a0/x_pick_a.png" "$UI/wybor_tlo.png" "-modulate 104,96" &
for i in 0 1; do shade "$OUT/a$i/x_room_a.png" "$UI/pokoj$i.png" "-gaussian-blur 0x3 -modulate 58,82" & magick "$OUT/a$i/x_room_a.png" -alpha off -resize 1024x576 -unsharp 0x.7 -strip "PNG24:$UI/mapa$i.png" & done
magick -size 4x512 gradient:'rgba(10,8,8,0.94)-rgba(10,8,8,0)' -rotate -90 -strip "PNG32:$UI/cien.png"; wait; ls -la "$UI"/{menu_tlo,wybor_tlo,pokoj0,pokoj1,mapa0,mapa1,cien}.png
