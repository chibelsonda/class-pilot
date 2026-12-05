#!/usr/bin/env bash

set -Eeuo pipefail

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
MAILPIT_HOST="${MAILPIT_HOST:-127.0.0.1}"
MAILPIT_UI_PORT="${MAILPIT_UI_PORT:-8025}"
MAILPIT_SMTP_PORT="${MAILPIT_SMTP_PORT:-1025}"
MAILPIT_DATABASE="${MAILPIT_DATABASE:-$ROOT_DIR/.local/mailpit/mailpit.db}"

if ! command -v mailpit >/dev/null 2>&1; then
    printf 'Error: mailpit is required but was not found.\n' >&2
    exit 1
fi

if curl --fail --silent --show-error --max-time 2 \
    "http://${MAILPIT_HOST}:${MAILPIT_UI_PORT}/readyz" >/dev/null 2>&1; then
    printf 'Mailpit is already running at http://%s:%s\n' "$MAILPIT_HOST" "$MAILPIT_UI_PORT"
    exit 0
fi

mkdir -p "$(dirname -- "$MAILPIT_DATABASE")"
exec mailpit \
    --listen "${MAILPIT_HOST}:${MAILPIT_UI_PORT}" \
    --smtp "${MAILPIT_HOST}:${MAILPIT_SMTP_PORT}" \
    --database "$MAILPIT_DATABASE" \
    --disable-version-check
