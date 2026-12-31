# Wyrwa: art direction, version 2

Bartko's verdict on version 1: "for children aged 2+". Wanted: 15+. Bold, darker, adult, professional. Mechanics stay exactly as they are. No new weapons, items or equipment.

## The idea in one line
**An old enchanted forest grew over a mine that should have stayed closed.** Above: a living, colourful, slightly fairy-tale wood at the end of the day. Below: the deeper you go, the darker and worse it gets. Blowing a hole in the roof lets the evening light fall into the dark.

## Bar
Think painted key art of a premium team game: strong silhouettes, chipped and worn materials, carved bevels, deliberate light. The finish of Dota 2 and Crash Bandicoot 4, the mood of Diablo in the tunnels, the readability of Brawlhalla. These are references for mood and finish. Never copy a character, creature, logo, prop or layout from them.

What made v1 childish, so do not do it: pastel peach and pink ground, round balloon trees, big-eyed smiling face with rosy cheeks, everything the same smooth plastic, thick uniform outlines, even bright light everywhere, candy crystals, rounded pill panels, floating toy islands.

What makes it adult: angular planes with a few big bevels, varied material response (wet stone, rusted iron, split wood, cloth), value contrast, asymmetry, age and damage, restraint in saturation with a few intense accents, light that has a source.

## Hard rules
1. **No scenery behind the map.** Bartko: a background gets confused with the levels. Behind the level there is only open sky (soft gradient, sun glow, thin haze) and, underground, the dark back wall. No distant islands, mountains, towers, shapes with an edge.
2. **What you can stand on is always obvious in one second, on a phone.** Every walkable top edge carries a lighter lip (moss and grass above, a pale worn edge or rim of light below). Back wall is at least two value steps darker and less saturated than the front ground. Decoration never looks like a platform: nothing flat, wide and horizontal that cannot be stood on, nothing decorative in front of players taller than knee height.
3. **Players are readable everywhere, also in the darkest cave.** Team blue and team red as rim light plus large cloth areas. Heroes keep a value contrast to whatever is behind them.
4. **Indestructible iron looks different from everything** (black iron, rivets, cold rim), and brick walls look breakable (cracks).
5. Dark means "few light sources and deep colour", not "grey soup". Darkest playable area still reads on a phone in a lit room. Black is never pure: deep blue-green or oxblood.
6. 15+, not 18+: blood sprays, drips and stains, bones and skulls as dressing. No organs, no severed body parts, no torture, no real religious or political symbols.
7. The simulation (Core rules, numbers, bots, networking) is not touched. Hit box: 0.84 wide, 1.7 tall, feet at the origin.
8. The product is a native game for modern iPhones and Android phones (Metal and Vulkan, tile-based GPUs, notch and rounded corners), and the battery matters. The graphics should look clearly richer than a typical 2D platformer. Keep draw calls and overdraw sane: at most about 12 lights on screen, no full-screen effect beyond what URP already runs plus one cheap pass, models under about 3k triangles for props, hero under 25k in total. The Windows build must stay above 100 fps at 1600 x 900 on this PC.

## Colour script (sRGB hex)
| Zone (world height) | Light | Ground | Accent |
|---|---|---|---|
| Sky, levels 4 and 5 (y 40 to 64) | low gold sun FFC27A from the upper left, cool sky fill 6E8FB0 | weathered oak 7A5636, iron 23282E, moss 5E7A34 | rust red banners 8E2F25 |
| Forest surface, level 3 (y 28 to 40) | same sun, long shadows, light shafts | loam 5A4232, roots 3D2C22, grass 6F8F3A to B7B552, | amber and crimson leaves D98A2B, B5402A, small pale blue flowers 9CC4D9, butterflies |
| Upper tunnels, level 2 (y 14 to 28) | torches FF9A3D, shafts from holes | grey-brown stone 4A4340, timber 5B3F2A | torch orange only |
| Deep, level 1 (y 0 to 14) | embers D9421E in wall cracks, sickly green-teal glow 3FA08A from fungus and water | near-black slate 26262C, oxblood 3A1A1C | bone C9B99A |
Sky: top 2F5C7E, middle 8FB3B5, horizon F0B77A. Interface: soot 15130F to 1E1B16, bone text E9DFC9, dried-blood red 9E2B21, brass C79A4B. Teams: blue 2F7DE0, red D8372F. Blood 7A0F12 fresh, 3E0A0C dry.

## The hero
**The hero is the Devil (Diabeł), invented by Bartko.** Further heroes and weapons are Bartko's ideas only. About 4.5 to 5 heads tall within the 1.7 unit height, charcoal to oxblood hide with ember seams, long bony goat-like face, ram horns with one broken, digitigrade legs with hooves, clawed hands, long tail, iron collar with broken chain, cloth in team colour. No wings. Skills: fire breath, Doom (silences), slam from above.

**The slam is worship (Bartko's idea).** Rising, the devil is possessed and untouchable: arms flung wide, head thrown back, the sign behind him in blood red. Where he lands, a big ring with the same star tears open around the crater, as wide as the blow reaches. Red is only for his own sign, violet only for the curse on others.

**Doom is possession (Bartko's idea).** Its sign is a pentagram: a five-pointed star in a rough circle, scratched and burning in Doom violet. It flares in front of the devil when he casts, spins on the bolt, brands the ground and the body of whoever is hit, and stays with the victim while he is silenced: violet eyes, twitching, black veins, smoke. Dark and unsettling, 15+. Our own drawing, no signs of real religions, no letters.

**Spindle the Tech Wiz (Bartko's idea and picture).** A small tinkerer with a big head: spiky white hair, dark goggles with two cyan lenses, black headset, orange scarf, charcoal suit with worn orange plates, huge gloves and boots, a pack with an antenna, a detonator in his hand. Worn orange is his own colour, so team colour sits on the pack, sleeves and cuffs. Skills: a mine nobody else sees until it is touched, himself as a steered drill bomb, a robot spider that hunts on its own and takes on the colour of the ground for its enemies.

## Colour meanings, valid in the world and the interface
- Blue: only our team. Bright red (FF4A45): only enemies. Blood is very dark (6D0716).
- Violet (CDA6FF, glow A45CFF): only Doom. So crystals and cave light are never violet.
- Ember orange (FF5A16): fire, heat, the torn edge. It never means a team.
- Bone (EADFC8): main action, own health.

## Interface
- Backgrounds are pictures of the game world itself (vault, cave, the chosen map out of focus), never painted scenery.
- Plates are dark slate in riveted iron, quiet enough for text. Brass marks what is chosen and what matters most; the one bone button on a screen starts the match.
- Heroes are always shown with their own heads, never as a generic person. Enemy heroes stay secret until the match starts, enemy names do not.
- The score hangs from the upper edge: clock in a keystone, a blue wing on the left, a red one on the right. The groove in a wing fills on the way to victory; heads under it go dark and count down while their heroes are dead.

## Crates (three contents, told apart at once)
- Medkit: nailed plank box, zinc corners, padlock; a cross, green light 38EB73, low pillar. Green means healing and nothing else.
- Armour: cobalt chest with silver bands and crystals through the lid; a steel shield, azure 29A8FF, short pillar. The one exception to "blue is only our team", so it leans to cyan and never has a blue rim on a hero-like shape.
- Frenzy: horned gold and oxblood chest, skull lock, lid ajar; a flame, ember light FF751F, tall pillar and turning rays.
- Shape, size and the floating sign differ first, colour second, so they also read for colour-blind players.
- On the hero: three steel shields circle him while he wears armour, their middle in the colour of his side; they burst when they stop a blow. In a frenzy he burns, behind him, so face and hands stay clear.

## Level of detail (Bartko on the effects proposal: fine, but more detailed, higher quality, "like 4K")
Finer detail everywhere it is seen: crisp textures at 1440p and on a phone's full resolution, small secondary shapes on models, leaves, cracks, splinters, sparks and thin smoke wisps instead of big smooth blobs, clean anti-aliased edges. Still a clear big shape first, and still smooth: 60 frames on a modern phone.

## Motion
Weight. Fast attack, slow settle. Heavy impacts get a few frames of hold in the picture only (never in the simulation). Trees and grass sway, leaves fall, butterflies and birds react to explosions, torches flicker, water drips, dust falls from the ceiling when something explodes above.
