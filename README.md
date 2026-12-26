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

This repository now includes a starter Unity 6 project structure with `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `.gitignore`, source scripts, and Editor generators. It is still not a finished playable project: generated Unity scenes, prefabs, final art, and a tested Android build are not included. Download the repository ZIP, open its root folder in Unity Hub with a compatible Unity 6 editor, and let Unity resolve packages. If Unity reports missing or incompatible packages, use the Package Manager/Console messages to correct them.

In Unity, use `SURVIVAK → Создать тестовый остров`, save the scene, then use `SURVIVAK → Добавить игрока и мобильный интерфейс` and save again. Press Play and inspect the Console. Both generators create placeholder geometry; they do not produce final art or an Android build. BuildingSaveSystem and TamedPetSaveSystem require prefab registries to be configured in the Inspector. Local PlayerPrefs saves are prototype-only and are not multiplayer/server persistence.

Do not commit passwords, access tokens, signing keys, or Unity license files.
