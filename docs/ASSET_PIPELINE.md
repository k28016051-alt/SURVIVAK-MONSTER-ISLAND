# SURVIVAK asset sourcing and license register

This project targets Godot 4.x Compatibility renderer and Android ARM64 (Adreno 610 class). Prefer GLB/glTF, baked PBR textures, LODs, 1K-2K mobile texture variants, and simple collision meshes. Never import an asset solely because its preview is attractive: verify the exact download license, commercial-use permission, redistribution rules, rig, texture set, and file size first.

## Candidate creature models

These are candidates, not yet imported into the game. Confirm the current download page and license again immediately before downloading.

| Creature / use | Candidate | License | Source |
|---|---|---|---|
| Triceratops | Smithsonian Triceratops horridus | CC0 / Public Domain | https://sketchfab.com/3d-models/triceratops-horridus-marsh-e9c507f179ed4455aac3b208c9e6c973 |
| Spinosaurus | Spinosaurus by kenchoo | CC BY 4.0; attribution required | https://sketchfab.com/3d-models/spinosaurus-d17af5b56182427dbc8fce9d6aed93ae |
| T-Rex | T-Rex dinosaur by Paleo Modelist | CC BY; attribution required | https://sketchfab.com/3d-models/t-rex-dinosaur-40b6cff015fb44b2bb93f40d113783e6 |
| Large herbivore / boss scale reference | Animated Argentinosaurus by Anees Animates | CC BY; attribution required | https://sketchfab.com/3d-models/animated-argentinosaurus-free-e5f130a58bb04eb18520bc25f9f01576 |
| Additional low-poly dinosaur variants | Filtered CC BY collection; inspect individual pages | CC BY 4.0; attribution required | https://paprika3d.com/docs/models/dinosaurs |

Do not use ripped Jurassic Park / commercial-game models, or any model marked NC (non-commercial), ND (no derivatives), or with unclear rights. A CC BY model needs its creator and license credited in the shipped credits file.

## Environment, surface and prop sources

- Poly Haven (rocks, driftwood, palms, HDRIs, PBR environment textures): https://polyhaven.com — all assets are CC0, including commercial use.
- ambientCG (sand, wet sand, rock, wood, metal, concrete and terrain PBR materials): https://ambientcg.com — assets are CC0, including commercial use.
- FreeGameUI coast collection (basalt, boulders, cliffs, reeds, palms): https://3d.freegameui.net/en/models/scene/riverside-coast — page states CC0; check each package contents and size.
- Yoo Game Art free 3D props (barrels, crates, tools, rocks, ruins, campfires): https://yoogameart.itch.io/free-3d-game-props — page states CC0; stylized pack, so use only if art style matches.

## Asset coverage to build

1. Dinosaurs: raptor, T-Rex, triceratops, spinosaurus, pteranodon, sauropod; each needs mobile LOD, collision capsule, idle/walk/run/attack/hit/death clips, and species-specific AI tuning.
2. Bosses: original Titan/Godzilla-inspired kaiju, dragon boss, deep-sea leviathan. Use original designs or explicitly licensed models; do not assume the Godzilla character name/design is free to redistribute.
3. Island: modular cliffs, palms, jungle understory, beach sand, wet shoreline, driftwood, basalt, caves and ruins.
4. Water: custom Godot shader for shallow-to-deep color, Fresnel, animated normals, foam at shore, underwater fog and caustics; marine creature models need swim loops and buoyancy/underwater collision.
5. Equipment: pickaxe, hatchet, spear, bow, firearms, ammunition, explosives; each needs first/third-person view models, icons, pickup meshes, reload/fire/hit effects and authoritative damage logic.
6. Resources: wood, stone, fiber, iron, crystal, sulfur, metal ingots and HQ metal; each needs world mesh, inventory icon, pickup amount and mining drop table.
7. Building: wood/stone/metal tiers, foundation, wall, doorframe, door, roof, stairs, storage, campfire, crafting station, repair and upgrade UI.
8. Inventory: item icons, stack limits, weight, drag/drop, quickbar, equipment slots, crafting recipes and server-side validation.

## Current building economy (server-side)

- Wood foundation: 40 wood + 10 fiber.
- Wood wall: 20 wood + 5 fiber.
- Wood door: 25 wood + 8 fiber.
- Wood chest: 30 wood + 10 fiber.
- Campfire: 18 wood + 12 stone.
- Upgrade tier 1 to tier 2: 30 wood + 20 stone.
- Upgrade tier 2 to tier 3: 50 wood + 40 stone + 10 metal.
- Maximum building level: 3. Upgrades are owner-only and require the player to be within 6 metres.

The current upgrade RPC increases structure health and stores its level. It does not yet swap the visible building mesh/material to a stone or metal appearance; that visual tier integration is a separate task.


## Expanded free asset shortlist (researched 2026-12-27)

### Dinosaurs and eggs
- Vinish.Dev dinosaur collection: 10 GLB/glTF/OBJ/STL assets including T. rex, Triceratops, Stegosaurus, Brachiosaurus, Ankylosaurus, Parasaurolophus, Velociraptor, Pteranodon, animated egg nest and cycad; CC BY 4.0, attribution required. https://vinish.dev/free-3d-models/dinosaurs
- Mint dinosaur/reptile/dragon CC0 collection: broad choice including Amargasaurus, Ankylosaurus, Brachiosaurus, Ceratosaurus, baby T. rex and egg nest; check each model page for rigging because many are static. https://mint.gg/free-3d-models/collection/dinosaurs-reptiles-and-dragons
- Mint predator collection: Allosaurus, Baryonyx, Carnotaurus, Dilophosaurus, feathered Velociraptor, Giganotosaurus, Spinosaurus and T. rex variants; CC0, mostly static posed models. https://mint.gg/free-3d-models/collection/carnivore-dinosaurs-trex
- Mint realistic dinosaurs: broad CC0 selection, but static posed meshes; do not treat as animated rigs. https://mint.gg/free-3d-models/style/realistic/dinosaurs

### Marine life
- Vinish.Dev animated sea life: shark, dolphin, whale, reef fish, fish school, turtle, octopus, crab, jellyfish, manta ray, seahorse and coral; GLB and CC BY 4.0. https://vinish.dev/free-3d-models/sea-life
- Mint marine life CC0: 120+ options including sharks, whales, dolphins, octopus, jellyfish, crabs and corals; inspect individual mesh/animation details. https://mint.gg/free-3d-models/collection/ocean-fish-sharks-and-marine-life

### Human character
- Shyr Base Character: rigged low-poly FBX, Mixamo-compatible with sample locomotion clips; CC0 commercial use. https://shyr.itch.io/base-character
- Vinish.Dev rigged mannequin animation set: two 65-bone humanoids with 36 GLB clips; CC BY 4.0. https://vinish.dev/free-3d-models/character-animations
- Plewr rigged character: GLB, CC0. https://plewr.itch.io/3d-rigged-character

### Trees, beach, world and materials
- 3DAssets.dev Tropical Island and Palm Trees: 70 models, 6.4 MB, CC0, GLB; good for palms and coastal vegetation. https://3dassets.dev/packs/tropical-island-ecology
- Poly Haven: CC0 HDRIs, PBR textures and environment models. https://polyhaven.com
- ambientCG: CC0 PBR materials for sand, wet sand, wood, rocks and metal. https://ambientcg.com
- Godot Water shader with caustics: CC0 community shader featuring refraction, depth and shore foam; evaluate its performance and renderer compatibility before integrating. https://forum.godotengine.org/t/free-water-shader-with-caustics-cc0/134925

### Tools, weapons and construction
- AkaLabs Survival & Fantasy Tools: 50 GLB props including pickaxes, axes, shovels, hammers, spears, bows and shields; CC0. https://akalabs.itch.io/survival-fantasy-tools-50
- 3DAssets.dev Modular Survival Base Builder: 182-piece modular foundations, floors, walls, door/window sections, roofs, stairs and ramps; CC0, GLB. https://3dassets.dev/packs/modular-survival-base-builder
- 3DAssets.dev FPS Survival Forest Outpost: 109 models, modular outpost pieces, weapons, vehicles and rigged characters; CC0. https://3dassets.dev/packs/fps-survival-forest-outpost
- Touhid-HZ shooter asset library: 3,300+ GLB assets across weapons, characters, enemies, vehicles, buildings and nature; CC0. https://github.com/Touhid-HZ/shooter-asset-library
- JaronKBragg ModKit: 38 modular building and prop assets, GLB/FBX, CC0. https://github.com/JaronKBragg7337/asset-pack-ue-threejs-blender-unity

### Ores and mining props
- Grab3D Cozy Mining & Resources Kit: 30 GLB assets including ore boulders, ingots, mine entrance, rails, minecart, crusher and furnace; CC0. https://grab3d.com/kits/cozy-mining/
- Grab3D Iron Ore Boulder: CC0, GLB/FBX/Blend, 2K textures. https://grab3d.com/models/nature/iron-ore-rock/
- Grab3D Crystal Ore Boulder: CC0, GLB/FBX/Blend, 2K textures. https://grab3d.com/models/nature/ore-rock-crystal/
- Mint minerals: CC0 mineral set including amethyst, quartz, diamond, geode and volcanic rock. https://mint.gg/free-3d-mineral-models

## Integration and license gates
1. Download the original asset from its creator's page; do not scrape previews or rehost from a third-party CDN.
2. Keep a per-asset record of creator, original URL, license version, date checked, attribution text and source filename.
3. Inspect GLB in Godot 4.8 Compatibility renderer; check materials, texture paths, skeleton, animation clips, scale, forward axis and origin.
4. Static posed dinosaurs are suitable only for distant background/statues until rigged and animated; they are not drop-in substitutes for animated creatures.
5. For Android, create LODs, simplify collision, atlas materials, resize textures to 1K/2K and test frame time on Adreno 610. Avoid loading every creature at full detail simultaneously.
6. No Godzilla trademarked character/model is assumed free. Build an original kaiju design or use a model with explicit commercial rights; do not import a ripped movie/game asset.


## Coastal camp and 200 MB target

- A terrain-following dirt road now links the beach spawn to the first camp; gravel shoulders and four roadside barrels mark the route.
- A starter workbench is registered near the beach camp. Its procedural model includes legs, a timber top and metal tool details.
- Crafting recipes include bow, club, workbench and barrel in addition to the existing survival tools, ammunition, campfire and armor.
- Keep Android content near 200 MB where practical with 1K textures, mesh compression, LODs and shared materials. This is a target, not a hard cap: exceed it only when a higher-quality model materially improves the game and APK/device-memory checks justify it. Current additions are procedural and add negligible asset-file size.
