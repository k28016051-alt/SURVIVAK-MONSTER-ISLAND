#!/usr/bin/env bash
set -euo pipefail

PORT="${SURVIVAK_SMOKE_PORT:-5088}"
BASE="http://127.0.0.1:${PORT}"
DATA_DIR="$(mktemp -d)"
export ASPNETCORE_URLS="$BASE"
export SURVIVAK_DATA_DIR="$DATA_DIR"
export SURVIVAK_TOKEN_SECRET="survivak-smoke-test-secret-at-least-32-bytes-long"

dotnet ServerBackend/bin/Release/net8.0/ServerBackend.dll >"$DATA_DIR/server.log" 2>&1 &
SERVER_PID=$!
cleanup() {
  kill "$SERVER_PID" 2>/dev/null || true
  wait "$SERVER_PID" 2>/dev/null || true
  rm -rf "$DATA_DIR"
}
trap cleanup EXIT

for attempt in $(seq 1 40); do
  if curl --silent --fail "$BASE/health" >/dev/null; then break; fi
  if ! kill -0 "$SERVER_PID" 2>/dev/null; then
    cat "$DATA_DIR/server.log"
    exit 1
  fi
  sleep 0.5
done
curl --silent --fail "$BASE/health" >/dev/null

REGISTER="$(curl --silent --show-error --fail \
  -H 'Content-Type: application/json' \
  -d '{"userName":"smoke_user","password":"correct-horse-battery","displayName":"Smoke Test"}' \
  "$BASE/auth/register")"
TOKEN="$(printf '%s' "$REGISTER" | jq -r '.token')"
ACCOUNT_ID="$(printf '%s' "$REGISTER" | jq -r '.accountId')"
test -n "$TOKEN" && test "$TOKEN" != "null"
test -n "$ACCOUNT_ID" && test "$ACCOUNT_ID" != "null"

VERIFY="$(curl --silent --show-error --fail \
  -H 'Content-Type: application/json' \
  -d "$(printf '{"token":"%s"}' "$TOKEN")" \
  "$BASE/auth/verify")"
VERIFY_ID="$(printf '%s' "$VERIFY" | jq -r '.accountId')"
test "$VERIFY_ID" = "$ACCOUNT_ID"

TAMPERED_TOKEN="${TOKEN}x"
VERIFY_STATUS="$(curl --silent -o /dev/null -w '%{http_code}' \
  -H 'Content-Type: application/json' \
  -d "$(printf '{"token":"%s"}' "$TAMPERED_TOKEN")" \
  "$BASE/auth/verify")"
test "$VERIFY_STATUS" = "401"

LOGIN="$(curl --silent --show-error --fail \
  -H 'Content-Type: application/json' \
  -d '{"userName":"smoke_user","password":"correct-horse-battery"}' \
  "$BASE/auth/login")"
LOGIN_TOKEN="$(printf '%s' "$LOGIN" | jq -r '.token')"
test -n "$LOGIN_TOKEN" && test "$LOGIN_TOKEN" != "null"

STATUS="$(curl --silent -o /dev/null -w '%{http_code}' \
  -H 'Content-Type: application/json' \
  -d '{"userName":"smoke_user","password":"wrong-password"}' \
  "$BASE/auth/login")"
test "$STATUS" = "401"

STATUS="$(curl --silent -o /dev/null -w '%{http_code}' \
  -H 'Content-Type: application/json' \
  -d '{"userName":"smoke_user","password":"correct-horse-battery"}' \
  "$BASE/auth/register")"
test "$STATUS" = "409"

echo "SURVIVAK Auth API smoke test passed: health, register, login, token verification, tampered token rejection, invalid password, duplicate account."
