# SURVIVAK: MONSTER ISLAND

A 3D survival game for Android, built with Unity.

## Project status

Early prototype setup. This repository is not yet a complete or playable game.

## Planned first prototype

- Third-person player controller and follow camera
- One small jungle test area
- Resource gathering (wood and stone)
- Inventory and basic crafting foundations
- Building pieces with local persistence for placed structures and resource chests
- Tameable dinosaurs with local persistence for genetics, progression, breeding cooldown, equipment, and cargo

## Development notes

- Target platform: Android
- Engine target: Unity 6 (version to be confirmed in the Unity Editor)
- Rendering: Universal Render Pipeline (URP)
- Planned multiplayer capacity: up to 30 players per server (network backend and load testing are not implemented yet)

## Getting started

This repository currently contains source scripts and Editor generators, not a complete Unity project: scenes, prefabs, `Packages/manifest.json`, and `ProjectSettings` are not included yet. Create a new Unity 6 project with the Universal 3D (URP) template, then copy the `Assets` folder from this repository into it.

In Unity, use `SURVIVAK → Создать тестовый остров`, save the scene, then use `SURVIVAK → Добавить игрока и мобильный интерфейс` and save again. Press Play and inspect the Console. Both generators create placeholder geometry; they do not produce final art or an Android build. BuildingSaveSystem and TamedPetSaveSystem require prefab registries to be configured in the Inspector. Local PlayerPrefs saves are prototype-only and are not multiplayer/server persistence.

Do not commit passwords, access tokens, signing keys, or Unity license files.
