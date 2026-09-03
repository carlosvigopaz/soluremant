# netcup VPS Deployment

This repository is ready to run on a single netcup VPS using Docker Compose, PostgreSQL, Keycloak, the .NET API, the React frontend, and Caddy TLS.

## Account Setup

Create a netcup account and order a Linux VPS. For this application, use a VPS with at least:

```text
2 vCPU
4 GB RAM
80 GB disk
Ubuntu 24.04 LTS
x86_64 architecture
```

A smaller 2 GB server may boot the stack, but Keycloak, PostgreSQL, the API, and Caddy will be tight. For a production app, 4 GB RAM is the practical minimum.

## Domain FAQ

### Does netcup give me a random public domain?

No. A VPS provider gives you a public IP address. For production, use a domain or subdomain you own, then point DNS records to the VPS public IP.

### Is `soluremant.example.com` free?

No. `example.com` is a reserved documentation domain. It is only a placeholder in this repo and cannot be used for production.

Replace it before deploying:

```text
APP_DOMAIN=presupuesto.soluremant.pe
API_DOMAIN=api.presupuesto.soluremant.pe
AUTH_DOMAIN=auth.presupuesto.soluremant.pe
```

### Can I use `presupuesto.soluremant.pe`?

Yes, if you own or control DNS for `soluremant.pe`.

Create these DNS records wherever the domain is managed, such as your registrar, Cloudflare, or netcup DNS:

```text
presupuesto.soluremant.pe       A    VPS_PUBLIC_IP
api.presupuesto.soluremant.pe   A    VPS_PUBLIC_IP
auth.presupuesto.soluremant.pe  A    VPS_PUBLIC_IP
```

All three records can point to the same VPS because Caddy routes requests by hostname.

### Can I use DuckDNS for a temporary demo?

Yes. DuckDNS gives you direct hostnames under `duckdns.org`, not nested subdomains.

This works:

```text
soluremant.duckdns.org
soluremant-api.duckdns.org
soluremant-auth.duckdns.org
```

This usually does not work:

```text
api.soluremant.duckdns.org
auth.soluremant.duckdns.org
```

For a DuckDNS demo, create three separate DuckDNS domains and point all three to the same VPS public IP:

```text
soluremant
soluremant-api
soluremant-auth
```

Then set production config like this:

```text
APP_DOMAIN=soluremant.duckdns.org
API_DOMAIN=soluremant-api.duckdns.org
AUTH_DOMAIN=soluremant-auth.duckdns.org
```

The names do not have to be exactly those. If one is taken, choose another clear suffix, for example `soluremant-test-api.duckdns.org`.

### Can I deploy without a domain?

You can test low-level connectivity with the public IP, but it is not a good production setup for this app.

The frontend, API CORS, Keycloak redirect URIs, and Caddy HTTPS certificates are all domain-based. Caddy also needs real public DNS pointing to the VPS to automatically issue trusted TLS certificates.

### Can I change the domain later?

Yes, without changing application code. You must update config and redeploy the containers that depend on domain values.

Update `secrets/production.env`:

```text
APP_DOMAIN=new-domain.example
API_DOMAIN=api.new-domain.example
AUTH_DOMAIN=auth.new-domain.example
```

Then render Keycloak config again and rebuild:

```bash
pwsh ./scripts/render-production-config.ps1
docker compose --env-file secrets/production.env -f docker-compose.production.yml up -d --build
```

The frontend build embeds the API and Keycloak URLs, so rebuilding the frontend image is required. Keycloak also needs the new redirect URI and hostname. If Keycloak was already initialized, update the client redirect URI in the Keycloak admin console or recreate the Keycloak/PostgreSQL data before real users and real data are added.

## VPS Shape

Recommended starting point:

```text
Provider: netcup
Class: VPS Lite or regular VPS
CPU: 2 vCPU minimum
RAM: 4 GB minimum
Disk: 80 GB minimum
OS: Ubuntu 24.04 LTS
Architecture: x86_64
```

Open ingress ports `80` and `443` to the internet. Keep SSH on `22` restricted to your IP if possible. If restricting SSH by IP is inconvenient, use SSH keys and disable password login.

## First Boot

Install Docker and the Compose plugin on the VPS:

```bash
sudo apt-get update
sudo apt-get install -y ca-certificates curl gnupg git
sudo install -m 0755 -d /etc/apt/keyrings
curl -fsSL https://download.docker.com/linux/ubuntu/gpg | sudo gpg --dearmor -o /etc/apt/keyrings/docker.gpg
sudo chmod a+r /etc/apt/keyrings/docker.gpg
. /etc/os-release
echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.gpg] https://download.docker.com/linux/ubuntu $VERSION_CODENAME stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
sudo usermod -aG docker "$USER"
```

Sign out and back in after adding your user to the Docker group.

## Deploy

Clone the public repository:

```bash
git clone https://github.com/carlosvigopaz/soluremant.git
cd soluremant
```

Create `secrets/production.env` from the local copy generated on the development machine, then replace the placeholder domains with your real DNS names:

```text
POSTGRES_ADMIN_USER=postgres
POSTGRES_ADMIN_PASSWORD=<strong-admin-password>
SOLUREMANT_DB_NAME=soluremant_app
SOLUREMANT_DB_USERNAME=soluremant_app
SOLUREMANT_DB_PASSWORD=<strong-app-db-password>
KEYCLOAK_DB_NAME=keycloak
KEYCLOAK_DB_USERNAME=keycloak
KEYCLOAK_DB_PASSWORD=<strong-keycloak-db-password>
APP_DOMAIN=presupuesto.soluremant.pe
API_DOMAIN=api.presupuesto.soluremant.pe
AUTH_DOMAIN=auth.presupuesto.soluremant.pe
```

Create DNS `A` records for all three names pointing to the VPS public IP.

Render the production Keycloak realm:

```powershell
pwsh ./scripts/render-production-config.ps1
```

If PowerShell is not installed on the VPS, render the file locally and copy the `secrets/keycloak/soluremant-realm.json` file to the VPS.

Run database migrations and start the stack:

```bash
docker compose --env-file secrets/production.env -f docker-compose.production.yml --profile migrate run --rm migrate
docker compose --env-file secrets/production.env -f docker-compose.production.yml up -d --build
```

Check the containers:

```bash
docker compose --env-file secrets/production.env -f docker-compose.production.yml ps
docker compose --env-file secrets/production.env -f docker-compose.production.yml logs -f caddy keycloak api
```

Open:

```text
https://presupuesto.soluremant.pe
```

## Data Layout

Production uses one PostgreSQL container with two separate databases:

```text
soluremant_app  used by the .NET API
keycloak        used by Keycloak
```

Each database has its own username and password. The Postgres admin user exists only to initialize and operate the server.

The database initialization script runs only when the `postgres-data` Docker volume is created for the first time. If you previously started production with an old layout and there is no real data yet, remove the old volume before redeploying:

```bash
docker compose --env-file secrets/production.env -f docker-compose.production.yml down -v
```

If real production data already exists, do not use `down -v`. Back up the database first and migrate deliberately.

Keycloak imports the realm on first startup. If you start Keycloak once with wrong domains or wrong initial passwords, fix it in the Keycloak admin console or remove the database volume and redeploy before adding real data.

Do not run `docker compose down -v` against production unless you have a verified backup and intentionally want to delete the PostgreSQL and Caddy volumes. That command deletes application data and Keycloak users.

## Backups

Create a backup directory:

```bash
mkdir -p backups
```

Back up both production databases:

```bash
docker compose --env-file secrets/production.env -f docker-compose.production.yml exec -T postgres pg_dump -U "$POSTGRES_ADMIN_USER" -d "$SOLUREMANT_DB_NAME" -Fc > backups/soluremant_app_$(date +%Y%m%d_%H%M%S).dump
docker compose --env-file secrets/production.env -f docker-compose.production.yml exec -T postgres pg_dump -U "$POSTGRES_ADMIN_USER" -d "$KEYCLOAK_DB_NAME" -Fc > backups/keycloak_$(date +%Y%m%d_%H%M%S).dump
```

Copy backups off the VPS. A backup that lives only on the same VPS does not protect against disk loss.
