# Сборка Android и Linux Dedicated Server через GitHub Actions

Unity Editor на Android не запускается как обычный редактор. Для сборки используем GitHub Actions на облачной машине.

## 1. Подготовить Unity license secrets

В GitHub открой репозиторий → Settings → Secrets and variables → Actions → New repository secret. Добавь:

- `UNITY_LICENSE` — содержимое Unity license-файла в формате, который поддерживает GameCI.
- `UNITY_EMAIL` — email Unity ID.
- `UNITY_PASSWORD` — пароль Unity ID.

Не вставляй эти значения в исходники, Issues, коммиты или сообщения. Если у аккаунта включена дополнительная защита, используй поддерживаемый GameCI способ активации лицензии для своего типа лицензии.

## 2. Собрать Android AAB

1. Открой вкладку Actions.
2. Выбери workflow **Unity Android AAB**.
3. Нажми **Run workflow** на ветке `main`.
4. Дождись завершения всех шагов.
5. Если результат успешный, внизу запуска открой Artifacts и скачай `SURVIVAK-Android-AAB`.
6. Перед публикацией проверь AAB на реальных Android-устройствах, разрешения, подпись, версию, Google Play Billing и политику конфиденциальности.

Workflow создаёт сцену `Assets/Scenes/SURVIVAK_Main.unity` из редакторских генераторов, затем собирает AAB. Успешная сборка не заменяет тестирование управления, FPS, памяти, сетевых переподключений и сохранений.

## 3. Собрать Linux Dedicated Server

1. В Actions выбери **Unity Linux Dedicated Server**.
2. Нажми **Run workflow** на ветке `main`.
3. После успешного запуска скачай артефакт `SURVIVAK-Linux-Dedicated-Server`.
4. Разверни его на Linux VPS, настрой UDP-порт Unity Transport (по умолчанию 7777), firewall, постоянную папку данных и мониторинг.
5. На сервере задай `SURVIVAK_REQUIRE_AUTH=1` и `SURVIVAK_TOKEN_SECRET`, совпадающий с секретом Auth API.

## Ограничения

- В репозитории есть workflow, но пока нет подтверждённого успешного Unity AAB или Dedicated Server build.
- Не публикуй сервер без проверки двух и более клиентов, авторизации, reconnect, сохранения мира после рестарта и защиты аккаунтов.
- Auth API хранит учётные записи в JSON для тестового запуска; перед коммерческим запуском требуется PostgreSQL, резервное копирование и восстановление аккаунта.
- Финальные 3D-модели, скелеты и анимации существ ещё не поставлены.
