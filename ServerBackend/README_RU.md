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

Ответ содержит короткоживущий HMAC-SHA256 token. Пароли хешируются PBKDF2-SHA256 с индивидуальной случайной солью. Хранилище users.json — стартовая реализация для небольшого теста, не production database; для публичного релиза замени его на PostgreSQL, добавь rate limiting, email/anti-abuse, ротацию ключей, аудит и резервное копирование.

Игровой сервер должен проверять подпись токена тем же секретом через Netcode ConnectionApproval. Не запускай публичный сервер до включения обязательной проверки токенов и HTTPS.
