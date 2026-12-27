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
