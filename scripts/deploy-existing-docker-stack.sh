#!/usr/bin/env bash

set -Eeuo pipefail
umask 077

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
REMOTE="${CLASSPILOT_REMOTE:-root@139.59.127.100}"
REMOTE_ROOT="${CLASSPILOT_REMOTE_ROOT:-/opt/class-pilot}"
EXAM_REVIEWER_ROOT="${EXAM_REVIEWER_ROOT:-/opt/exam-reviewer}"
EXAM_REVIEWER_API_CONTAINER="${EXAM_REVIEWER_API_CONTAINER:-}"
PUBLIC_ORIGIN="${CLASSPILOT_PUBLIC_ORIGIN:-https://class.cyfrintech.com}"
API_IMAGE="class-pilot-api:local"
ENV_FILE="${CLASSPILOT_REMOTE_ENV_FILE:-/etc/class-pilot/class-pilot.env}"
PRODUCTION_DATABASE="class_pilot"
STACK_NETWORK="exam-reviewer_default"
UI_ROOT="${EXAM_REVIEWER_ROOT}/deploy/landing/class-pilot"

die() {
    printf 'Error: %s\n' "$1" >&2
    exit 1
}

require_command() {
    command -v "$1" >/dev/null 2>&1 || die "required command '$1' was not found"
}

usage() {
    cat <<'EOF'
Usage: scripts/deploy-existing-docker-stack.sh

Deploy ClassPilot to the existing DigitalOcean Docker stack.

Environment overrides:
  CLASSPILOT_REMOTE              SSH target (default: root@139.59.127.100)
  CLASSPILOT_PUBLIC_ORIGIN       Browser origin (default: https://class.cyfrintech.com)
  CLASSPILOT_REMOTE_ROOT         ClassPilot remote root (default: /opt/class-pilot)
  EXAM_REVIEWER_ROOT             Existing stack root (default: /opt/exam-reviewer)
  EXAM_REVIEWER_API_CONTAINER    Existing API container (auto-detected when omitted)
  CLASSPILOT_REMOTE_ENV_FILE     Remote secrets path (default: /etc/class-pilot/class-pilot.env)

The script never transfers local .env files. On first run it creates the remote secrets file
with generated credentials; subsequent deployments preserve the existing database password and
JWT signing key so active sessions are not invalidated by a routine deployment. It reuses the
server-side Resend API key already configured for the ExamReviewer API; the key is never committed
or printed.
EOF
}

while (($# > 0)); do
    case "$1" in
        --help|-h) usage; exit 0 ;;
        *) die "unknown option: $1" ;;
    esac
done

for command_name in ssh scp tar openssl grep sed tr cut curl; do
    require_command "$command_name"
done

[[ -d "$ROOT_DIR/backend" && -d "$ROOT_DIR/ui" ]] || die "run from the ClassPilot repository"
[[ -f "$ROOT_DIR/package-lock.json" ]] || die "package-lock.json is required for a reproducible UI build"

PUBLIC_HOST="${PUBLIC_ORIGIN#http://}"
PUBLIC_HOST="${PUBLIC_HOST#https://}"
PUBLIC_HOST="${PUBLIC_HOST%%/*}"
[[ -n "$PUBLIC_HOST" ]] || die "CLASSPILOT_PUBLIC_ORIGIN must include a hostname or IP"
if [[ "$PUBLIC_ORIGIN" == https://* ]]; then
    CADDY_SITE_ADDRESS="$PUBLIC_HOST"
else
    CADDY_SITE_ADDRESS="http://$PUBLIC_HOST"
fi

printf 'Checking the existing Docker stack on %s\n' "$REMOTE"
ssh -o BatchMode=yes -o ConnectTimeout=10 "$REMOTE" \
    "docker network inspect '$STACK_NETWORK' >/dev/null && docker ps --format '{{.Names}}\t{{.Status}}' | grep -E '^exam-reviewer-(caddy|postgres)-1'"

if [[ -z "$EXAM_REVIEWER_API_CONTAINER" ]]; then
    EXAM_REVIEWER_API_CONTAINER="$(ssh -o BatchMode=yes "$REMOTE" \
        "docker ps --format '{{.Names}}' | grep -E '^exam-reviewer-(api|backend)-1$' | head -n 1 || true")"
fi
[[ -n "$EXAM_REVIEWER_API_CONTAINER" ]] || die "the existing ExamReviewer API container was not found"
printf 'Using the existing ExamReviewer API container: %s\n' "$EXAM_REVIEWER_API_CONTAINER"

printf 'Preparing isolated ClassPilot database credentials\n'
DB_PASSWORD="$(ssh -o BatchMode=yes "$REMOTE" \
    "sed -n 's/^CLASSPILOT_DATABASE_URL=.*Password=\\([^;]*\\).*$/\\1/p' '$ENV_FILE' 2>/dev/null | head -n 1 || true")"
JWT_KEY="$(ssh -o BatchMode=yes "$REMOTE" \
    "sed -n 's/^CLASSPILOT_JWT_SIGNING_KEY=//p' '$ENV_FILE' 2>/dev/null | head -n 1 || true")"
RESEND_API_KEY="$(ssh -o BatchMode=yes "$REMOTE" \
    "docker inspect '$EXAM_REVIEWER_API_CONTAINER' --format '{{range .Config.Env}}{{println .}}{{end}}' 2>/dev/null | sed -n 's/^Email__ResendApiKey=//p' | head -n 1 || true")"
if [[ -z "$DB_PASSWORD" ]]; then
    DB_PASSWORD="$(openssl rand -base64 48 | tr -dc 'A-Za-z0-9' | cut -c1-40)"
fi
if [[ -z "$JWT_KEY" ]]; then
    JWT_KEY="$(openssl rand -base64 96 | tr -dc 'A-Za-z0-9' | cut -c1-128)"
fi
[[ ${#DB_PASSWORD} -ge 32 && ${#JWT_KEY} -ge 64 ]] || die "failed to generate sufficiently long credentials"
[[ -n "$RESEND_API_KEY" ]] || die "the existing ExamReviewer API does not expose a configured Resend API key"

TMP_DIR="$(mktemp -d)"
trap 'rm -rf "$TMP_DIR"' EXIT
ARCHIVE="$TMP_DIR/class-pilot-source.tar"
ENV_PAYLOAD="$TMP_DIR/class-pilot.env"
UI_ENV_PAYLOAD="$TMP_DIR/ui.env.production.local"

cat > "$ENV_PAYLOAD" <<EOF
CLASSPILOT_DATABASE_URL=Host=postgres;Port=5432;Database=${PRODUCTION_DATABASE};Username=classpilot_api;Password=${DB_PASSWORD};Timeout=5;Command Timeout=30
CLASSPILOT_JWT_SIGNING_KEY=${JWT_KEY}
Cors__AllowedOrigins__0=${PUBLIC_ORIGIN}
PasswordReset__PublicOrigin=${PUBLIC_ORIGIN}
PasswordReset__Provider=Resend
PasswordReset__ResendApiKey=${RESEND_API_KEY}
PasswordReset__ResendApiUrl=https://api.resend.com/emails
PasswordReset__FromEmail=no-reply@cyfrintech.com
PasswordReset__FromName=ClassPilot
PasswordReset__SendTimeoutSeconds=10
Storage__RootPath=/app/storage
Storage__MaxFileSizeBytes=2097152
Scheduling__Worker__Enabled=false
Jwt__AccessTokenMinutes=120
Jwt__RefreshTokenDays=30
ForwardedHeaders__KnownNetworks__0=172.16.0.0/12
EOF

if [[ -f "$ROOT_DIR/.env.local" ]]; then
    grep '^VITE_' "$ROOT_DIR/.env.local" > "$UI_ENV_PAYLOAD" || true
else
    grep '^VITE_' "$ROOT_DIR/.env.example" > "$UI_ENV_PAYLOAD" || true
fi
printf 'VITE_APP_ENV=production\nVITE_BACKEND_API_URL=%s\n' "$PUBLIC_ORIGIN" >> "$UI_ENV_PAYLOAD"

printf 'Transferring source without local secrets or build outputs\n'
tar --exclude='./.git' \
    --exclude='./.env' \
    --exclude='./.env.*' \
    --exclude='./node_modules' \
    --exclude='./ui/node_modules' \
    --exclude='./ui/dist' \
    --exclude='./coverage' \
    --exclude='./playwright-report' \
    --exclude='./test-results' \
    --exclude='./backend/bin' \
    --exclude='./backend/obj' \
    -cf "$ARCHIVE" -C "$ROOT_DIR" .

ssh -o BatchMode=yes "$REMOTE" "install -d -m 0750 '$REMOTE_ROOT' '$REMOTE_ROOT/source' '$REMOTE_ROOT/storage'; install -d -m 0750 /etc/class-pilot"
scp -q "$ARCHIVE" "$REMOTE:$REMOTE_ROOT/class-pilot-source.tar"
scp -q "$ENV_PAYLOAD" "$REMOTE:$REMOTE_ROOT/class-pilot.env.new"
scp -q "$UI_ENV_PAYLOAD" "$REMOTE:$REMOTE_ROOT/ui.env.production.local"
ssh -o BatchMode=yes "$REMOTE" "tar -xf '$REMOTE_ROOT/class-pilot-source.tar' -C '$REMOTE_ROOT/source'; install -o root -g root -m 0600 '$REMOTE_ROOT/class-pilot.env.new' '$ENV_FILE'; install -o root -g root -m 0600 '$REMOTE_ROOT/ui.env.production.local' '$REMOTE_ROOT/source/.env.production.local'; rm -f '$REMOTE_ROOT/class-pilot-source.tar' '$REMOTE_ROOT/class-pilot.env.new' '$REMOTE_ROOT/ui.env.production.local'; chown -R 1654:1654 '$REMOTE_ROOT/storage'; install -d -o 1654 -g 1654 -m 0750 '$REMOTE_ROOT/storage'"

printf 'Creating the isolated PostgreSQL role and database\n'
POSTGRES_ADMIN_USER="$(ssh -o BatchMode=yes "$REMOTE" "docker inspect exam-reviewer-postgres-1 --format '{{range .Config.Env}}{{println .}}{{end}}' | sed -n 's/^POSTGRES_USER=//p'")"
[[ -n "$POSTGRES_ADMIN_USER" ]] || die "the existing PostgreSQL container does not expose POSTGRES_USER"
if ssh -o BatchMode=yes "$REMOTE" "docker exec exam-reviewer-postgres-1 psql -U '$POSTGRES_ADMIN_USER' -d postgres -Atqc \"SELECT 1 FROM pg_roles WHERE rolname = 'classpilot_api'\"" | grep -q '^1$'; then
    ssh -o BatchMode=yes "$REMOTE" "docker exec exam-reviewer-postgres-1 psql -U '$POSTGRES_ADMIN_USER' -d postgres -v ON_ERROR_STOP=1 -c \"ALTER ROLE classpilot_api WITH LOGIN PASSWORD '$DB_PASSWORD';\""
else
    ssh -o BatchMode=yes "$REMOTE" "docker exec exam-reviewer-postgres-1 psql -U '$POSTGRES_ADMIN_USER' -d postgres -v ON_ERROR_STOP=1 -c \"CREATE ROLE classpilot_api LOGIN PASSWORD '$DB_PASSWORD';\""
fi
ssh -o BatchMode=yes "$REMOTE" "docker exec exam-reviewer-postgres-1 psql -U '$POSTGRES_ADMIN_USER' -d postgres -v ON_ERROR_STOP=1 -tc \"SELECT 1 FROM pg_database WHERE datname = '$PRODUCTION_DATABASE'\" | grep -q 1 || docker exec exam-reviewer-postgres-1 createdb -U '$POSTGRES_ADMIN_USER' -O classpilot_api '$PRODUCTION_DATABASE'"

printf 'Building the ClassPilot API image on the VPS\n'
ssh -o BatchMode=yes "$REMOTE" "docker build --pull -f '$REMOTE_ROOT/source/deploy/docker/class-pilot-api.Dockerfile' -t '$API_IMAGE' '$REMOTE_ROOT/source'"

printf -v release_command 'bash -s -- %q %q %q' "$REMOTE_ROOT" "$UI_ROOT" "$PUBLIC_ORIGIN"
ssh -o BatchMode=yes "$REMOTE" "$release_command" <<'RELEASE'
set -Eeuo pipefail

source_dir="$1/source"
ui_root="$2"
public_origin="$3"
staged_ui="$(mktemp -d "$1/ui-build.XXXXXX")"
staged_index=""
cleanup() {
    rm -rf -- "$staged_ui"
    if [[ -n "$staged_index" ]]; then
        rm -f -- "$staged_index"
    fi
}
trap cleanup EXIT

printf 'Building the static ClassPilot UI on the VPS\n'
docker buildx build --pull --build-arg "VITE_BACKEND_API_URL=$public_origin" \
    -f "$source_dir/deploy/docker/class-pilot-ui.Dockerfile" \
    --output "type=local,dest=$staged_ui" "$source_dir"
test -s "$staged_ui/index.html"

printf 'Applying EF Core migrations and starting the API\n'
compose=(docker compose -f "$source_dir/deploy/docker/docker-compose.class-pilot.yml")
"${compose[@]}" stop api
"${compose[@]}" run --rm api migrate-database
"${compose[@]}" up -d

printf 'Publishing the built ClassPilot UI\n'
install -d -m 0755 "$ui_root"
for path in "$staged_ui"/*; do
    [[ "$path" == "$staged_ui/index.html" ]] && continue
    cp -a -- "$path" "$ui_root/"
done
staged_index="$(mktemp "$ui_root/.index.XXXXXX")"
install -m 0644 "$staged_ui/index.html" "$staged_index"
mv -fT -- "$staged_index" "$ui_root/index.html"
RELEASE

printf 'Updating the existing Caddy container\n'
ssh -o BatchMode=yes "$REMOTE" "if grep -qF '# BEGIN CLASSPILOT' '$EXAM_REVIEWER_ROOT/deploy/Caddyfile'; then sed -i '/# BEGIN CLASSPILOT/,/# END CLASSPILOT/d' '$EXAM_REVIEWER_ROOT/deploy/Caddyfile'; fi; cat >> '$EXAM_REVIEWER_ROOT/deploy/Caddyfile' <<'CADDY'

# BEGIN CLASSPILOT
$CADDY_SITE_ADDRESS {
	encode zstd gzip
	header {
		X-Content-Type-Options \"nosniff\"
		Referrer-Policy \"strict-origin-when-cross-origin\"
		Permissions-Policy \"camera=(), microphone=(), geolocation=()\"
		X-Frame-Options \"DENY\"
		Cross-Origin-Opener-Policy \"same-origin\"
		Cross-Origin-Resource-Policy \"same-origin\"
		Content-Security-Policy \"default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; connect-src 'self'; font-src 'self' data:; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'\"
		-Server
	}
	handle /api/* {
		reverse_proxy classpilot-api:8080
	}
	handle /health/* {
		reverse_proxy classpilot-api:8080
	}
	handle {
		root * /srv/landing/class-pilot
		try_files {path} {path}/index.html /index.html
		file_server
	}
}
# END CLASSPILOT
CADDY
docker exec exam-reviewer-caddy-1 caddy validate --config /etc/caddy/Caddyfile; docker exec exam-reviewer-caddy-1 caddy reload --config /etc/caddy/Caddyfile"

printf 'Running deployment smoke checks\n'
ready=false
for attempt in {1..30}; do
    if curl --fail --silent --location --max-time 5 "${PUBLIC_ORIGIN%/}/health/ready" >/dev/null &&
        curl --fail --silent --location --max-time 5 "${PUBLIC_ORIGIN%/}/" | grep -Fq 'id="app"'; then
        ready=true
        break
    fi
    sleep 1
done
[[ "$ready" == true ]] || die "ClassPilot UI or API failed the public smoke checks at $PUBLIC_ORIGIN"
ssh -o BatchMode=yes "$REMOTE" "docker ps --format '{{.Names}}\t{{.Status}}' | grep -E '^class-pilot-api|^exam-reviewer-(caddy|postgres)-1'"

printf '\nClassPilot deployment completed.\nUI: %s\nAPI: %s/api/v1\nSecrets: %s\n' "$PUBLIC_ORIGIN" "$PUBLIC_ORIGIN" "$ENV_FILE"
printf 'Next: sign in through the UI and run the tenant/API smoke workflow against the isolated %s database.\n' "$PRODUCTION_DATABASE"
