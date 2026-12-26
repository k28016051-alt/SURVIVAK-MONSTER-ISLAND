# Настройка анимаций и звуков боя

## Оружие
1. Добавь WeaponVisualFeedback на объект игрока.
2. В Weapon Transform перетащи модель оружия, которую нужно слегка отводить назад при выстреле.
3. При наличии Animator назначь Weapon Animator и добавь Trigger-параметры Fire и Reload (или укажи другие имена в компоненте).
4. Добавь Particle System на дуло и назначь Muzzle Flash.
5. Для короткой вспышки создай небольшой Point Light и назначь Muzzle Light.
6. Добавь AudioSource на игрока и назначь Fire Sound, Reload Sound и Impact Sound.
7. При желании назначь Impact Effect Prefab с Particle System.
8. WeaponCombatController автоматически найдёт WeaponVisualFeedback на том же объекте игрока.

## Динозавры
1. На корневой объект динозавра добавь Animator и CreatureAnimationDriver.
2. В Animator Controller создай float Speed и trigger Attack и Death.
3. Подключи состояния Idle, Walk/Run, Attack и Death.
4. Укажи параметр Grounded, если он есть в контроллере; иначе оставь поле пустым.
5. Настрой Death Disable Delay под длину анимации смерти.

## Примечание
Скрипты запускают триггеры и эффекты, но не создают сами 3D-модели, клипы анимации, звуковые файлы или Animator Controller. Эти ресурсы нужно импортировать и назначить в Unity Editor. Код в Unity пока не запускался.
