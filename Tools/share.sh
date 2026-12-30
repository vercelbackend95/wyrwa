#!/bin/bash
# Parallel art work: every artist has a private copy of the project and owns some files.
# share.sh pub <artist>   copy the files this artist owns from the private copy into the main project
# share.sh get <artist>   bring everybody else's published files into the private copy
M=/c/dev/Game; C=$(cygpath "$TEMP")/wyrwa_swarm/$2; A=Assets/Wyrwa
own() { case $1 in
world) echo "Art/Blender/textures.py Art/Blender/m_nature.py Art/Blender/models_nature.blend $A/Textures $A/Resources/Art/Models/nature.fbx $A/Shaders/Terrain.shader $A/Shaders/Foliage.shader $A/Game/TerrainView.cs $A/Game/MatchView.World.cs $A/Game/Critters.cs $A/Game/Art.World.cs $A/Core/MapData.cs";;
hero) echo "Art/Blender/m_hero.py Art/Blender/m_items.py Art/Blender/icons_items.py Art/Blender/models_hero.blend Art/Blender/models_items.blend $A/Resources/Art/Models/hero.fbx $A/Resources/Art/Models/items.fbx $A/Shaders/Toon.shader $A/Game/HeroView.cs $A/Game/MatchView.Things.cs $(cd $M/$A/Resources/Art/Icons; for n in hero bazooka0 bazooka1 bazooka2 bazooka3 crate0 crate1 crate2 crate3 drill bomb medkit foam fire doom slam hero_face; do echo $A/Resources/Art/Icons/$n.png; done)";;
deep) echo "Art/Blender/m_under.py Art/Blender/models_under.blend $A/Resources/Art/Models/under.fbx $A/Resources/Art/Models/under.fbx.meta $A/Shaders/Common.hlsl $A/Shaders/Sky.shader $A/Shaders/Fog.shader $A/Shaders/Fog.shader.meta $A/Game/MatchView.Light.cs $A/Game/MatchView.Under.cs $A/Game/SkyLight.cs $A/Game/SkyLight.cs.meta $A/Settings $A/Editor/Setup.cs";;
impact) echo "Art/Blender/m_gore.py Art/Blender/models_gore.blend $A/Resources/Art/Models/gore.fbx $A/Resources/Art/Models/gore.fbx.meta $A/Shaders/Fx.shader $A/Shaders/Stain.hlsl $A/Game/Effects.cs $A/Game/Effects.Slam.cs $A/Game/Stains.cs $A/Game/Stains.cs.meta $A/Game/Sfx.cs $A/Game/MatchView.React.cs";;
ui) echo "Art/Blender/icons_ui.py Art/Blender/font.py $A/Resources/Art/Icons/logo.png $A/Resources/Art/Icons/skull.png $A/Resources/Art/Icons/jump.png $A/Resources/UI $A/Resources/Fonts $A/Game/Ui.cs";;
esac; }
[ "$2" = world ] || [ "$1" ] || exit 1
cpy() { for f in $3; do for g in "$f" "$f.meta"; do [ -e "$1/$g" ] || continue; mkdir -p "$(dirname "$2/$g")"; if [ -d "$1/$g" ]; then cp -r "$1/$g/." "$2/$g/"; else cp "$1/$g" "$2/$g"; fi; done; done; }
if [ "$1" = list ]; then for f in $(own $2); do echo "#$f"; done
elif [ "$1" = pub ]; then cpy "$C" "$M" "$(own $2)"; echo "published $2"
elif [ "$1" = get ]; then for o in world hero deep impact ui; do [ $o = $2 ] || cpy "$M" "$C" "$(own $o)"; done; echo "$2 is up to date"
elif [ "$1" = rules ]; then for f in $A/Core/Basics.cs $A/Core/Movement.cs $A/Core/World.cs $A/Core/Bot.cs $A/Net/Wire.cs $A/Game/Controls.cs $A/Game/SelfTest.cs Tools/share.sh Tools/look.sh ART_DIRECTION.md; do cp $M/$f "$C/$f"; done; echo "rules copied to $2"
elif [ "$1" = new ]; then mkdir -p "$C"; for d in Assets Art Tools Packages ProjectSettings Library UserSettings ART_DIRECTION.md PRODUCT.md; do cp -r $M/$d "$C"/; done; echo "copy ready $C"; fi
