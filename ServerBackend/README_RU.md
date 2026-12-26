# SURVIVAK Account API

Минимальный сервис регистрации/входа для тестового PvP backend.

## Публикация контейнера

Собери приложение .NET 8 в каталоге ServerBackend:
dotnet publish -c Release -o publish

Затем собери контейнер:
docker build -t survivak-auth:latest ServerBackend

Запусти с постоянным томом и секретом:
docker run -d --name survivak-auth --restart unless-stopped \
  -p 8080:8080 -v survivak-auth-data:/data \
  -e SURVIVAK_TOKEN_SECRET="<random-secret-at-least-32-bytes>" \
  survivak-auth:latest

Обязательно поставь HTTPS reverse proxy (например, Caddy/Nginx) перед API. Не публикуй HTTP порт в открытый интернет без TLS. Секрет держи только на сервере и в переменных окружения выделенного игрового сервера; не коммить его в GitHub и не встраивай в Android-клиент.

## API

- GET /health
- POST /auth/register: { "userName": "...", "password": "...", "displayName": "..." }
- POST /auth/login: { "userName": "...", "password": "..." }

Ответ содержит короткоживущий HMAC-SHA256 token. Пароли хешируются PBKDF2-SHA256 с индивидуальной случайной солью. Хранилище users.json — стартовая реализация для небольшого теста, не production database; для публичного релиза замени его на PostgreSQL, добавь подтверждение email, восстановление аккаунта, anti-abuse, ротацию ключей, аудит и резервное копирование. Сейчас регистрации и вход ограничены 10 запросами в минуту с IP через reverse proxy.

Игровой сервер должен проверять подпись токена тем же секретом через Netcode ConnectionApproval. Не запускай публичный сервер до включения обязательной проверки токенов и HTTPS.

## Игровой dedicated server

В Unity-сцене включи autoStartDedicatedServer у PvPNetworkSession либо запускай Linux Server build с аргументом `-survivak-server`. На машине игрового сервера задай `SURVIVAK_TOKEN_SECRET` тем же значением, что и у Auth API, и `SURVIVAK_REQUIRE_AUTH=1`. Так обязательная проверка токена включается на сервере и локальный Host отключается. Не включай публичный доступ, пока не настроишь TLS для API, UDP firewall/порт для Unity Transport и persistent storage для серверных профилей/мира.

GitHub Actions workflow `.github/workflows/unity-linux-server-build.yml` вручную собирает Linux Dedicated Server (Unity 6.0.35f1); ему нужны те же Unity license secrets, что и Android workflow. Успешная source check или .NET build не заменяет Unity Dedicated Server build.


## Автоматические тесты

При каждом изменении `ServerBackend/**` GitHub Actions собирает API через .NET 8 и запускает `smoke-test.sh`: проверяет health, регистрацию, вход, отказ при неверном пароле и конфликт повторной регистрации. Это проверяет Auth API, но не Unity Dedicated Server и не сетевую игру.
