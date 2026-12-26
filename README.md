## Сетевые предметы, бой, ресурсы и существа

Подробная инструкция: [NETWORK_ITEMS_COMBAT_CREATURES_RU.md](Docs/NETWORK_ITEMS_COMBAT_CREATURES_RU.md). В ней описаны серверные команды инвентаря, передачи и подбора предметов, оружия, строительства, сохранения профиля/мира, чата и генерации Годзиллы с яйцом и медведем. Публичный сервер и Unity-сборка ещё не проверены.

# SURVIVAK: MONSTER ISLAND

**Активная целевая версия: Godot 4.x (Android + Linux Dedicated Server).** Старый Unity 6/URP проект временно сохранён в репозитории как архив исходников на время переноса.

## Current status

This repository contains a growing set of C# gameplay systems, Unity Editor generators, project settings, and documentation. It is **not yet a complete or playable game** and no tested Android APK/AAB is available yet.

## Phone-only development note

Unity Editor cannot be run fully on an Android phone. GitHub can store and distribute the source project, and GitHub Actions can run source-level checks, but those checks do not compile the project with Unity or build an Android app.

A real Unity build requires Unity license secrets and a compatible build environment. Manual GitHub Actions workflows are included for Android AAB and Linux Dedicated Server; they have not been run successfully yet. Do not send passwords, account credentials, 2FA codes, signing keys, or Unity license files to anyone.

## Godot migration (active)

- Новый проект: [`godot/`](godot/)
- Инструкция и статус переноса: [`godot/README_GODOT_RU.md`](godot/README_GODOT_RU.md)
- Godot dedicated-server bootstrap: ENet, лимит 30 игроков, проверка подписанного аккаунт-токена через Auth API.
- Ежемесячный вайп по UTC очищает игровой мир и профили персонажей; учётные записи остаются.
- Перенос пока не завершён: игровые системы, сцены, модели и Android export ещё предстоит перенести и проверить в Godot.

## Project structure

- `godot/` — новая активная Godot 4 версия (перенос в процессе)
- `Assets/Scripts` — архивные Unity gameplay systems
- `Assets/Editor` — island/player generators and scene validation tools
- `Packages/manifest.json` — Unity package dependencies
- `ProjectSettings/ProjectVersion.txt` — target Unity Editor version
- `.github/workflows/source-integrity.yml` — static C# source structure check
- `.github/workflows/unity-android-build.yml` — manual Android AAB build (Unity license secrets required)
- `.github/workflows/unity-linux-server-build.yml` — manual Linux Dedicated Server build (Unity license secrets required)
- `.github/workflows/backend-check.yml` — .NET 8 account API compile check

## Archived Unity source (not the active target)

Инструкции ниже относятся к сохранённой Unity-версии и не являются планом дальнейшей разработки. Новые игровые системы разрабатываются в Godot.

## Legacy Unity editor setup (archive only)

1. Open this repository root in Unity Hub using the version in `ProjectSettings/ProjectVersion.txt`.
2. Let Unity import assets and resolve packages.
3. Run `SURVIVAK → Создать тестовый остров` and save the scene.
4. Run `SURVIVAK → Оформить тестовый остров` and save.
5. Run `SURVIVAK → Добавить игрока и мобильный интерфейс` and save.
6. Run `SURVIVAK → Проверить тестовую сцену`.
7. Inspect Console and test in Play Mode before attempting an Android build.

Editor generators create placeholder geometry and a capsule player, not final production art or a finished game. The scene validation tool checks scene composition only; it is not a Unity compilation or gameplay test.

## Prototype limitations

- Generated scenes and configured prefab registries are not included as finished assets.
- Offline PlayerPrefs saving is prototype-only; server profile/world JSON persistence is implemented but needs live-server restart and multi-client validation.
- Multiplayer gameplay systems and signed-account-auth scaffolding are in the source, but public server hosting, secure production database, anti-cheat hardening, and a 30-player load test are not completed.
- Google Play Billing and real purchase fulfillment are not connected.
- Android signing and a tested APK/AAB build are not available yet.

## Recent prototype systems

- Territory cupboard raid windows: by default, structure damage inside protected territory is allowed only from 08:00 to 23:00 Moscow time (05:00–20:00 UTC); the window is configurable in the Inspector. This is a local prototype using device UTC time, not server-authoritative.


- `PlayerTradeManager` adds local two-player resource trades with proximity checks, editable offers, double confirmation, and cancellation if players separate or resources change. It is not networked; authoritative server transactions are still required.


- Territory cupboard upkeep now uses UTC timestamps to catch up missed cycles on the next launch (capped at seven in-game days per launch); this remains local-only and is not server-authoritative.
- `NetworkClanCommands` routes clan operations to a server-side `ClanSystem`; the old UI still needs scene wiring and two-client testing.

## Recent prototype systems

- `PlayerChatManager` and `PlayerChatPanel` add local prototype channels for global, clan, and private messages with a mobile chat button; messages are stored only on the current device and are not delivered across the network.

## Automated checks

GitHub Actions runs `python tools/validate_csharp_sources.py` and a .NET 8 build for ServerBackend. Manual Unity 6 Android AAB and Linux Dedicated Server workflows are available but require Unity license secrets. Both use a build bootstrap that generates the starter scene and test assets in batch mode before building. Source integrity and .NET backend build do not prove that Unity compiles the project.

- Server browser prototype: PvP-only catalog and mobile server selection panel. It does not yet connect players or show live server status; network backend and server transport remain future work.


- Account API starter: `ServerBackend/README_RU.md`. The JSON user store is not production-ready; public release still requires PostgreSQL, HTTPS deployment, rate limiting, a dedicated game server, and secure secret configuration.
- Server interaction RPCs: see `Docs/NETWORK_ITEMS_COMBAT_CREATURES_RU.md`. Chest/cupboard/door and taming paths have been added but still need in-Unity multi-client validation.

- Account authentication starter and dedicated-server instructions: [ServerBackend/README_RU.md](ServerBackend/README_RU.md).


## Быстрая сборка стартовой сцены в Unity

После открытия проекта в Unity 6 запусти меню **SURVIVAK → СОБРАТЬ ВСЮ ИГРУ (стартовая сцена)**. Генератор создаёт тестовый остров, ресурсы, оружие, экипировку, подводных существ, Годзиллу/яйцо/медведя, игрока, мобильный интерфейс, сетевые префабы и сцену `Assets/Scenes/SURVIVAK_Main.unity`, затем добавляет её в Build Settings. Это процедурная стартовая сцена с placeholder-геометрией, а не готовая финальная графика.

## Развёртывание аккаунтов

Шаблон Docker Compose + Caddy для HTTPS Auth API находится в [deploy/README_RU.md](deploy/README_RU.md). Он требует собственного Linux VPS, домена и секретов. Это не разворачивает игровой Dedicated Server автоматически.

- [Инструкция по облачной Android/Linux-сборке через GitHub Actions](Docs/BUILD_RELEASE_RU.md).
