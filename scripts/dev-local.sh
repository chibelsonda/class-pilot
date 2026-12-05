#!/usr/bin/env bash

set -Eeuo pipefail

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
api_pid=""
ui_pid=""
mailpit_pid=""
mailpit_started=false

if ! command -v dotnet >/dev/null 2>&1; then
    printf 'Error: dotnet is required but was not found.\n' >&2
    exit 1
fi

if ! command -v npm >/dev/null 2>&1; then
    printf 'Error: npm is required but was not found.\n' >&2
    exit 1
fi

if ! command -v mailpit >/dev/null 2>&1; then
    printf 'Error: mailpit is required for local email testing but was not found.\n' >&2
    exit 1
fi

if [[ -f "$ROOT_DIR/.env.local" ]]; then
    set -a
    # shellcheck disable=SC1091
    source "$ROOT_DIR/.env.local"
    set +a
fi

API_URL="${CLASS_PILOT_API_URL:-${VITE_BACKEND_API_URL:-http://localhost:5080}}"
UI_HOST="${VITE_HOST:-localhost}"
UI_PORT="${VITE_PORT:-5173}"

if ! [[ "$UI_PORT" =~ ^[0-9]+$ ]] || ((UI_PORT < 1 || UI_PORT > 65535)); then
    printf 'Error: VITE_PORT must be a valid TCP port.\n' >&2
    exit 1
fi

while (echo >/dev/tcp/127.0.0.1/"$UI_PORT") 2>/dev/null; do
    if ((UI_PORT >= 65535)); then
        printf 'Error: no available UI port was found.\n' >&2
        exit 1
    fi

    UI_PORT=$((UI_PORT + 1))
done

UI_ORIGIN="${VITE_ORIGIN:-http://localhost:${UI_PORT}}"
MAILPIT_HOST="${MAILPIT_HOST:-127.0.0.1}"
MAILPIT_UI_PORT="${MAILPIT_UI_PORT:-8025}"
MAILPIT_SMTP_PORT="${MAILPIT_SMTP_PORT:-1025}"
MAILPIT_DATABASE="${MAILPIT_DATABASE:-$ROOT_DIR/.local/mailpit/mailpit.db}"
APPLY_LOCAL_MIGRATIONS="${APPLY_LOCAL_MIGRATIONS:-true}"

export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"
export ASPNETCORE_URLS="$API_URL"
export Cors__AllowedOrigins__0="$UI_ORIGIN"
# Keep the Vite client pointed at the API instance started by this script, even
# when a different local API URL was supplied through CLASS_PILOT_API_URL.
export VITE_BACKEND_API_URL="$API_URL"

if [[ "$APPLY_LOCAL_MIGRATIONS" == "true" ]]; then
    printf 'Applying pending local EF Core migrations.\n'
    cd "$ROOT_DIR"
    dotnet ef database update \
        --project backend/ClassPilot.Api.csproj \
        --startup-project backend/ClassPilot.Api.csproj
fi

stop_process_group() {
    local pid="$1"

    if [[ -z "$pid" ]]; then
        return
    fi

    kill -TERM -- "-$pid" 2>/dev/null || kill -TERM "$pid" 2>/dev/null || true
}

cleanup() {
    trap - EXIT INT TERM
    stop_process_group "$api_pid"
    stop_process_group "$ui_pid"
    if [[ "$mailpit_started" == true ]]; then
        stop_process_group "$mailpit_pid"
    fi
    wait "$api_pid" 2>/dev/null || true
    wait "$ui_pid" 2>/dev/null || true
    if [[ "$mailpit_started" == true ]]; then
        wait "$mailpit_pid" 2>/dev/null || true
    fi
}

trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

printf 'Starting ClassPilot API at %s\n' "$API_URL"
printf 'Starting ClassPilot UI at http://%s:%s\n' "$UI_HOST" "$UI_PORT"
printf 'Allowing browser origin %s\n' "$UI_ORIGIN"
if curl --fail --silent --show-error --max-time 2 \
    "http://${MAILPIT_HOST}:${MAILPIT_UI_PORT}/readyz" >/dev/null 2>&1; then
    printf 'Reusing Mailpit at http://%s:%s\n' "$MAILPIT_HOST" "$MAILPIT_UI_PORT"
else
    mkdir -p "$(dirname -- "$MAILPIT_DATABASE")"
    printf 'Starting Mailpit at http://%s:%s (SMTP %s)\n' \
        "$MAILPIT_HOST" "$MAILPIT_UI_PORT" "$MAILPIT_SMTP_PORT"
    setsid mailpit \
        --listen "${MAILPIT_HOST}:${MAILPIT_UI_PORT}" \
        --smtp "${MAILPIT_HOST}:${MAILPIT_SMTP_PORT}" \
        --database "$MAILPIT_DATABASE" \
        --disable-version-check &
    mailpit_pid=$!
    mailpit_started=true
fi
printf 'Press Ctrl+C to stop both processes.\n\n'

cd "$ROOT_DIR"
setsid dotnet run --project backend/ClassPilot.Api.csproj --no-launch-profile --urls "$API_URL" &
api_pid=$!

setsid npm run dev -- --host "$UI_HOST" --port "$UI_PORT" --strictPort &
ui_pid=$!

wait -n "$api_pid" "$ui_pid"
