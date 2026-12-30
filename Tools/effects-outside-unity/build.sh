# usage: build.sh SRC_DIR(with Assets)   compiles the game's shaders
set -e
S=$1/Assets/Wyrwa/Shaders; cd /tmp/chk/gl
sed -n '/HLSLPROGRAM/,/ENDHLSL/p' $S/Fx.shader | grep -v "HLSLPROGRAM\|ENDHLSL\|#pragma" > fx.hlsl
G=$(grep -c "define STAIN_GLOW" $S/Terrain.shader || true); D=""; [ "$G" != "0" ] && D="-DSTAIN_GLOW"
for x in "fx v vert" "fx f frag" "scene v vert" "scene f frag"; do set -- $x; glslangValidator -D -V --aml --amb -I. -I$S -DFAKE -D_ADDITIONAL_LIGHTS $D -S $3 -e $2 -o $1.$3.spv $1.hlsl > log.txt 2>&1 || { grep -i error log.txt; exit 1; }; spirv-cross --version 430 --no-420pack-extension $1.$3.spv --output $1.$3; spirv-cross $1.$3.spv --reflect > $1.$3.json; done
