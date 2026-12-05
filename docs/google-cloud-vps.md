# Google Cloud VM deployment without Docker

This runbook deploys the Vue application, ASP.NET API, and PostgreSQL directly on a small
Debian/Ubuntu Compute Engine VM. Nginx serves the built UI and reverse-proxies `/api/` to the API
on loopback. Docker and Docker Compose are not used.

The free-tier VM is resource constrained. Keep the advanced scheduling worker disabled until the
VM has been sized and monitored:

    Scheduling__Worker__Enabled=false
    VITE_ADVANCED_SOLVER_AVAILABLE=false
    VITE_BROWSER_SOLVER_AVAILABLE=false

## 1. Create the VM and firewall rules

Create an e2-micro VM in an eligible free-tier region with a current Ubuntu LTS image. Reserve a
static IP if the application will have DNS. Allow only SSH, HTTP, and HTTPS in the VPC firewall;
do not expose PostgreSQL publicly.

Install host prerequisites using the official repositories for the VM image:

    sudo apt-get update
    sudo apt-get install -y nginx postgresql postgresql-contrib curl ca-certificates git rsync

Install the .NET 10 runtime/SDK and Node.js 22/npm using their official Microsoft and NodeSource
instructions for the VM's Ubuntu/Debian release. The deployment script intentionally does not
install packages or Docker automatically.

    dotnet --version
    node --version
    npm --version
    nginx -v
    psql --version

## 2. Prepare PostgreSQL

Create a dedicated database role with a strong password and a database owned by that role. Keep
PostgreSQL bound to localhost unless another private service requires access.

    sudo -u postgres createuser --pwprompt classpilot_api
    sudo -u postgres createdb --owner=classpilot_api class_scheduler

Create `/etc/class-pilot/class-pilot.env` as root with mode `0600`. It is a shell-compatible
environment file; quote connection strings and secrets:

    CLASSPILOT_DATABASE_URL='Host=127.0.0.1;Port=5432;Database=class_scheduler;Username=classpilot_api;Password=replace-me;Timeout=5;Command Timeout=10'
    CLASSPILOT_JWT_SIGNING_KEY='generate-a-long-random-value-with-a-password-manager'
    Scheduling__Worker__Enabled=false
    ForwardedHeaders__KnownNetworks__0=127.0.0.0/8

Generate the JWT key outside the repository, for example with a password manager or:

    openssl rand -base64 48

## 3. Build and deploy

Clone the repository on the VM. Keep `.env.local` out of Git; pass a deployment-specific Vite
environment file with public values only:

    git clone git@github.com:chibelsonda/class-pilot.git /opt/src/class-pilot
    cd /opt/src/class-pilot
    cp .env.example .env.production.local

Edit `.env.production.local` so only tested feature flags are enabled. It must not contain database
passwords or JWT secrets. The deployment script overrides `VITE_APP_ENV` to `production` and
`VITE_BACKEND_API_URL` to the supplied public origin.

Deploy with a DNS name:

    sudo scripts/deploy-gce.sh --domain scheduler.example.com --public-origin https://scheduler.example.com --ui-env-file /opt/src/class-pilot/.env.production.local

For an initial IP-only smoke test:

    sudo scripts/deploy-gce.sh --domain 203.0.113.10 --public-origin http://203.0.113.10 --ui-env-file /opt/src/class-pilot/.env.production.local

The script publishes the API under `/opt/class-pilot`, serves the UI from `/var/www/class-pilot`,
installs a `class-pilot.service` systemd unit, applies EF Core migrations, validates Nginx, and
checks `/health/live`. It does not delete old releases.

Inspect the deployment:

    sudo systemctl status class-pilot.service
    sudo journalctl -u class-pilot.service -f
    curl --fail http://127.0.0.1:5080/health/live
    curl --fail http://127.0.0.1:5080/health/ready

## 4. Enable HTTPS before real use

Do not use the IP-only HTTP deployment for real accounts. Point DNS at the static IP and issue a
certificate with Certbot:

    sudo apt-get install -y certbot python3-certbot-nginx
    sudo certbot --nginx -d scheduler.example.com

Use the `https://` public origin in the deployment command once DNS is pointing at the VM, then
issue the certificate. Confirm HTTP redirects to HTTPS and renewals are scheduled. If you rerun the
deployment after Certbot has edited the Nginx site, run Certbot again to restore its TLS directives.

## 5. Updates and rollback

For an update, pull the reviewed commit and rerun the same deployment command. Back up PostgreSQL
before migrations and verify the restore path. The script creates timestamped API/UI releases and
switches `current` symlinks only after publishing. If a deployment fails, inspect the journal and
point the symlinks back to the last known-good release before restarting the service.

This VM setup is a lightweight deployment baseline, not a substitute for backups, monitoring,
resource alerts, TLS, malware scanning for uploaded media, or a production security review.
