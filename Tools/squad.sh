#!/bin/bash
# squad.sh   puts the six heroes together for the main menu: Resources/UI/druzyna_tyl.png (three behind, in the shade) and druzyna_przod.png (three in front). Run it again when a picture of a hero changes.
P=$(cygpath -m "$(cd "$(dirname "$0")/.." && pwd)"); I="$P/Assets/Wyrwa/Resources/Art/Icons"; UI="$P/Assets/Wyrwa/Resources/UI"; T=$(cygpath -m "$(mktemp -d)"); W=1700; H=1180
# one <name> <height> <middle x> <feet y> <flop or empty> <modulate>   cut to its outline, darker towards the feet, warm light from the fire on the edges
one() { magick "$I/$1.png" -trim +repage $5 -resize x$2 -modulate $6 "$T/$1.png"; local w=$(magick identify -format %w "$T/$1.png"); local h=$(magick identify -format %h "$T/$1.png")
  magick "$T/$1.png" \( +clone -alpha extract \( -size ${w}x${h} gradient:white-gray45 \) -compose multiply -composite -write mpr:m +delete \) \( -size ${w}x${h} gradient:white-gray38 \) -compose multiply -composite "$T/$1.png" -compose copyopacity -composite "$T/$1.png"
  echo "( $T/$1.png -repage +$(( $3 - w / 2 ))+$(( $4 - h )) )"; }
layer() { magick -size ${W}x${H} xc:none "$T/shadow_$1.png" -compose over -composite ${@:3} -background none -layers flatten -strip "PNG32:$UI/$2.png"; }
floor() { local d=(); for q in ${@:2}; do IFS=, read x y r <<<"$q"; d+=(-draw "ellipse $x,$y $r,$(( r / 7 )) 0,360"); done; magick -size ${W}x${H} xc:none -fill 'rgba(6,4,3,0.85)' "${d[@]}" -blur 0x14 "$T/shadow_$1.png"; }
floor tyl 340,1052,150 850,1040,170 1330,1052,190; floor przod 620,1140,250 1080,1146,260 1470,1140,170
B=$(one frost 860 330 1060 "" 66,88; one aqua 960 860 1050 "" 66,88; one spindle 900 1330 1062 "-flop" 68,88)
F=$(one agent 900 590 1150 "" 96,100; one grok 700 1435 1150 "-flop" 96,96; one hero 1010 1020 1160 "-flop" 104,104)
layer tyl druzyna_tyl $B & layer przod druzyna_przod $F & wait; rm -r "$T"
