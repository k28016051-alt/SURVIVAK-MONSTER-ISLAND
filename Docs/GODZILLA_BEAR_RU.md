# Годзилла и медведь — SURVIVAK: MONSTER ISLAND

## Проверка
До этого изменения в исходниках не было Godzilla/Godzilla egg и отдельного Bear prefab/компонента. Была общая система CreatureEgg/EggIncubator и боссы.

## Годзилла
Создать prefab Godzilla_Boss с моделью, коллайдерами, CreatureAI (Role = Boss) и GodzillaBossController. Выставить большое здоровье и урон в CreatureAI. Назначить точку breathOrigin у пасти, настроить targetLayers. Для онлайна добавить NetworkObject/NetworkTransform и зарегистрировать prefab. Способности: атомное дыхание с splash-уроном, удар хвостом, топот по площади и рёв с небольшим уроном. Спавнить через BossSpawnZone, назначив prefab в Boss Prefab.

## Яйцо
Создать prefab Godzilla_Egg с мешем и GodzillaEgg. В godzillaHatchlingPrefab назначить отдельный детский prefab; incubationSeconds по умолчанию 1800 секунд (30 минут). Включить startIncubationOnStart или вызвать BeginIncubation() из будущего интерфейса.

## Медведь
Создать prefab Bear_Wild с моделью, коллайдером, CreatureAI (Role = Defensive), PetCompanionController, PetSaveIdentity и BearTaming. В meatItem назначить существующий InventoryItemData сырого мяса, meatRequired по умолчанию 8. Создать CombatItemData деревянной дубины (ItemType = WoodenClub). Удар дубиной добавляет оглушение; после оглушения FeedMeat(ItemInventory, Transform) кормит медведя до приручения. Добавить prefab в CreatureSpawnZone Highlands.

## Ограничения
Это кодовая основа и инструкции, не готовые 3D-модели. Префабы, анимации, спавн-точки и ссылки на ScriptableObject назначаются в Unity. Приручение и атаки пока не полностью сервер-авторитетны. Unity Editor compile/build в этом изменении не выполнялся.
