# Быстрый запуск стартового игрока SURVIVAK

## Подготовка проекта
В текущем репозитории хранятся исходные C#-скрипты и Editor-генераторы. Полной Unity-структуры пока нет: отсутствуют Packages/manifest.json, ProjectSettings, готовые сцены и prefab. Создай новый проект Unity 6 с шаблоном Universal 3D (URP), затем перенеси в него папку Assets из репозитория.

## Создание тестовой сцены
1. Открой проект в Unity Editor.
2. Выполни меню `SURVIVAK → Создать тестовый остров`.
3. Сохрани сцену.
4. Выполни меню `SURVIVAK → Добавить игрока и мобильный интерфейс`.
5. Сохрани сцену ещё раз.
6. Нажми Play и проверь перемещение, камеру, HUD, инвентарь, голод, жажду и кислород.
7. Проверь Console и исправь все ошибки до следующего этапа.

Генератор создаёт тестовую капсулу вместо финальной модели персонажа. UI-кнопки требуют EventSystem; генератор добавляет EventSystem с Legacy Input Module. В проекте должен быть включён старый Input Manager или режим Both, потому что базовый контроллер использует Input.GetAxisRaw.

## Что создаётся на игроке
- CharacterController и ThirdPersonPlayer
- Inventory и ItemInventory
- SurvivalNeeds, Health и OxygenSystem
- PlayerInteractor и PlayerSaveSystem
- MobilePerformanceSettings
- PlayerStatusHUD и MobileInventoryPanel

Сцена и компоненты создаются только после запуска меню в Unity Editor. GitHub не запускает Editor и не собирает APK.
