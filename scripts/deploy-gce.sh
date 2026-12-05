#!/usr/bin/env bash

set -Eeuo pipefail
umask 077

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
TEMPLATE_DIR="$ROOT_DIR/deploy/gce"
APP_NAME=class-pilot
SERVICE_USER="${CLASSPILOT_SERVICE_USER:-classpilot}"
INSTALL_ROOT="${CLASSPILOT_INSTALL_ROOT:-/opt/class-pilot}"
WEB_ROOT="${CLASSPILOT_WEB_ROOT:-/var/www/class-pilot}"
ENV_FILE="${CLASSPILOT_ENV_FILE:-/etc/class-pilot/class-pilot.env}"
UI_ENV_FILE="${CLASSPILOT_UI_ENV_FILE:-$ROOT_DIR/.env.local}"
API_PORT="${CLASSPILOT_API_PORT:-5080}"
DOMAIN="${CLASSPILOT_DOMAIN:-_}"
PUBLIC_ORIGIN="${CLASSPILOT_PUBLIC_ORIGIN:-}"
SKIP_UI_BUILD=false
SKIP_MIGRATIONS=false

usage() {
    cat <<'EOF'
Usage: sudo scripts/deploy-gce.sh --domain example.com --public-origin https://example.com

Deploy ClassPilot to a Debian/Ubuntu Google Compute Engine VM without Docker.

Required:
  --domain HOST             Nginx server_name; use the VM IP before DNS is ready.
  --public-origin URL       Browser origin used for the UI build and API CORS.

Optional:
  --env-file PATH           Backend secrets file (default: /etc/class-pilot/class-pilot.env)
  --ui-env-file PATH        Vite environment file (default: repository .env.local)
  --api-port PORT           Loopback API port (default: 5080)
  --skip-ui-build           Reuse an existing ui/dist directory.
  --skip-migrations         Do not apply EF Core migrations.
  --help                    Show this help.

The backend secrets file must contain shell-compatible assignments for:
  CLASSPILOT_DATABASE_URL='Host=127.0.0.1;Port=5432;Database=class_scheduler;Username=classpilot_api;Password=...'
  CLASSPILOT_JWT_SIGNING_KEY='a-long-random-secret'
EOF
}

die() {
    printf 'Error: %s\n' "$1" >&2
    exit 1
}

require_command() {
    command -v "$1" >/dev/null 2>&1 || die "required command '$1' was not found"
}

escape_sed_replacement() {
    printf '%s' "$1" | sed 's/[&\\|]/\\&/g'
}

render_template() {
    local source="$1"
    local destination="$2"
    local domain origin env_file install_root web_root service_user api_port storage_root
    domain="$(escape_sed_replacement "$DOMAIN")"
    origin="$(escape_sed_replacement "$PUBLIC_ORIGIN")"
    env_file="$(escape_sed_replacement "$ENV_FILE")"
    install_root="$(escape_sed_replacement "$INSTALL_ROOT")"
    web_root="$(escape_sed_replacement "$WEB_ROOT")"
    service_user="$(escape_sed_replacement "$SERVICE_USER")"
    api_port="$(escape_sed_replacement "$API_PORT")"
    storage_root="$(escape_sed_replacement "$INSTALL_ROOT/storage")"
    sed \
        -e "s|@DOMAIN@|$domain|g" \
        -e "s|@PUBLIC_ORIGIN@|$origin|g" \
        -e "s|@ENV_FILE@|$env_file|g" \
        -e "s|@INSTALL_ROOT@|$install_root|g" \
        -e "s|@WEB_ROOT@|$web_root|g" \
        -e "s|@SERVICE_USER@|$service_user|g" \
        -e "s|@API_PORT@|$api_port|g" \
        -e "s|@STORAGE_ROOT@|$storage_root|g" \
        "$source" > "$destination"
}

while (($# > 0)); do
    case "$1" in
        --domain) (($# >= 2)) || die "--domain requires a value"; DOMAIN="$2"; shift 2 ;;
        --public-origin) (($# >= 2)) || die "--public-origin requires a value"; PUBLIC_ORIGIN="$2"; shift 2 ;;
        --env-file) (($# >= 2)) || die "--env-file requires a value"; ENV_FILE="$2"; shift 2 ;;
        --ui-env-file) (($# >= 2)) || die "--ui-env-file requires a value"; UI_ENV_FILE="$2"; shift 2 ;;
        --api-port) (($# >= 2)) || die "--api-port requires a value"; API_PORT="$2"; shift 2 ;;
        --skip-ui-build) SKIP_UI_BUILD=true; shift ;;
        --skip-migrations) SKIP_MIGRATIONS=true; shift ;;
        --help|-h) usage; exit 0 ;;
        *) die "unknown option: $1" ;;
    esac
done

[[ "$(id -u)" == 0 ]] || die "run this script with sudo or as root"
[[ -d "$ROOT_DIR/backend" && -d "$ROOT_DIR/ui" ]] || die "run from the ClassPilot repository"
[[ -f "$TEMPLATE_DIR/class-pilot.service" && -f "$TEMPLATE_DIR/nginx-class-pilot.conf" ]] || die "deployment templates are missing"
[[ -f "$ENV_FILE" ]] || die "backend environment file not found: $ENV_FILE"
[[ "$API_PORT" =~ ^[0-9]+$ ]] && ((API_PORT >= 1024 && API_PORT <= 65535)) || die "API port must be between 1024 and 65535"
[[ "$PUBLIC_ORIGIN" =~ ^https?://[^[:space:]]+$ ]] || die "--public-origin must be an http(s) URL"
[[ "$DOMAIN" != */* && "$DOMAIN" != *:* ]] || die "--domain must be a hostname or IP address"
grep -Eq '^CLASSPILOT_DATABASE_URL[[:space:]]*=' "$ENV_FILE" || die "CLASSPILOT_DATABASE_URL is missing from $ENV_FILE"
grep -Eq '^CLASSPILOT_JWT_SIGNING_KEY[[:space:]]*=' "$ENV_FILE" || die "CLASSPILOT_JWT_SIGNING_KEY is missing from $ENV_FILE"

for command_name in dotnet npm nginx systemctl curl install runuser sed; do
    require_command "$command_name"
done

if ! id "$SERVICE_USER" >/dev/null 2>&1; then
    useradd --system --home-dir "$INSTALL_ROOT" --shell /usr/sbin/nologin "$SERVICE_USER"
fi

RELEASE_ID="$(date -u +%Y%m%d%H%M%S)-$$"
RELEASE_ROOT="$INSTALL_ROOT/releases/$RELEASE_ID"
API_RELEASE_DIR="$RELEASE_ROOT/api"
UI_RELEASE_DIR="$RELEASE_ROOT/ui"
TEMP_DIR="$(mktemp -d)"
trap 'rm -rf "$TEMP_DIR"' EXIT

install -d -o "$SERVICE_USER" -g "$SERVICE_USER" -m 0750 "$INSTALL_ROOT" "$INSTALL_ROOT/releases" "$INSTALL_ROOT/storage"
install -d -o root -g root -m 0755 "$WEB_ROOT" "$WEB_ROOT/releases"
chmod 0600 "$ENV_FILE"

printf 'Publishing API to %s\n' "$API_RELEASE_DIR"
install -d -o "$SERVICE_USER" -g "$SERVICE_USER" -m 0750 "$API_RELEASE_DIR"
dotnet publish "$ROOT_DIR/backend/ClassPilot.Api.csproj" --configuration Release --runtime linux-x64 --self-contained false --output "$API_RELEASE_DIR" --nologo

if [[ "$SKIP_UI_BUILD" == false ]]; then
    [[ -f "$UI_ENV_FILE" ]] || die "UI environment file not found: $UI_ENV_FILE"
    printf 'Building UI with %s as the public API origin\n' "$PUBLIC_ORIGIN"
    set -a
    # shellcheck disable=SC1090
    source "$UI_ENV_FILE"
    set +a
    export VITE_APP_ENV=production
    export VITE_BACKEND_API_URL="$PUBLIC_ORIGIN"
    export NODE_OPTIONS="${NODE_OPTIONS:---max-old-space-size=512}"
    npm ci --ignore-scripts --prefix "$ROOT_DIR"
    npm run build --prefix "$ROOT_DIR"
fi

[[ -d "$ROOT_DIR/ui/dist" ]] || die "ui/dist does not exist; build the UI or remove --skip-ui-build"
install -d -o root -g root -m 0755 "$UI_RELEASE_DIR"
cp -a "$ROOT_DIR/ui/dist/." "$UI_RELEASE_DIR/"
chown -R root:root "$UI_RELEASE_DIR"
ln -sfn "$RELEASE_ROOT" "$INSTALL_ROOT/current"
ln -sfn "$UI_RELEASE_DIR" "$WEB_ROOT/current"

render_template "$TEMPLATE_DIR/class-pilot.service" "$TEMP_DIR/class-pilot.service"
install -o root -g root -m 0644 "$TEMP_DIR/class-pilot.service" "/etc/systemd/system/$APP_NAME.service"
render_template "$TEMPLATE_DIR/nginx-class-pilot.conf" "$TEMP_DIR/nginx-class-pilot.conf"
install -o root -g root -m 0644 "$TEMP_DIR/nginx-class-pilot.conf" "/etc/nginx/sites-available/$APP_NAME"
ln -sfn "/etc/nginx/sites-available/$APP_NAME" "/etc/nginx/sites-enabled/$APP_NAME"
nginx -t
systemctl daemon-reload

if [[ "$SKIP_MIGRATIONS" == false ]]; then
    printf 'Applying EF Core migrations\n'
    set -a
    # shellcheck disable=SC1090
    source "$ENV_FILE"
    set +a
    [[ -n "${CLASSPILOT_DATABASE_URL:-}" && -n "${CLASSPILOT_JWT_SIGNING_KEY:-}" ]] || die "database URL and JWT signing key must be non-empty"
    runuser -u "$SERVICE_USER" -- env PATH="$PATH" HOME="$INSTALL_ROOT" ASPNETCORE_ENVIRONMENT=Production CLASSPILOT_DATABASE_URL="$CLASSPILOT_DATABASE_URL" CLASSPILOT_JWT_SIGNING_KEY="$CLASSPILOT_JWT_SIGNING_KEY" Storage__RootPath="$INSTALL_ROOT/storage" dotnet "$API_RELEASE_DIR/ClassPilot.Api.dll" migrate-database
fi

systemctl enable "$APP_NAME.service"
systemctl restart "$APP_NAME.service"
systemctl reload nginx || systemctl restart nginx

for attempt in {1..30}; do
    if curl --fail --silent --show-error "http://127.0.0.1:$API_PORT/health/live" >/dev/null; then
        printf '\nClassPilot deployment completed.\nUI:  %s\nAPI: %s/api/v1\nLogs: journalctl -u %s -f\n' "$PUBLIC_ORIGIN" "$PUBLIC_ORIGIN" "$APP_NAME.service"
        exit 0
    fi
    sleep 1
done

systemctl --no-pager --full status "$APP_NAME.service" || true
die "the API did not become healthy; inspect journalctl -u $APP_NAME.service"
