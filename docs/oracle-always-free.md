# Oracle Always Free Deployment

This repository is ready to run on a single OCI Always Free Ampere A1 VM using Docker Compose, PostgreSQL, Keycloak, the API, the React frontend, and Caddy TLS.

## Account Setup

Oracle account creation must be completed in your browser because it requires your real email address, email verification, identity details, and card verification. Use your Yahoo email at:

```text
https://signup.oraclecloud.com/
```

Choose your home region carefully; Oracle does not let you change it after signup.

## Domain FAQ

### Does Oracle give me a random public domain?

No. For this kind of deployment, Oracle gives the VM a public IP address if you launch it in a public subnet and enable public IPv4. Oracle can also create internal VCN hostnames for private network resolution, but that is not the same thing as a public app domain that users can open in a browser.

For production, plan on using a domain or subdomain you own, then point DNS records to the Oracle VM public IP.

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

Create these DNS records wherever the domain is managed, such as your registrar, Cloudflare, or OCI DNS:

```text
presupuesto.soluremant.pe       A    ORACLE_VM_PUBLIC_IP
api.presupuesto.soluremant.pe   A    ORACLE_VM_PUBLIC_IP
auth.presupuesto.soluremant.pe  A    ORACLE_VM_PUBLIC_IP
```

All three records can point to the same VM because Caddy routes requests by hostname.

### Can I deploy without a domain?

You can test low-level connectivity with the public IP, but it is not a good production setup for this app.

The frontend, API CORS, Keycloak redirect URIs, and Caddy HTTPS certificates are all domain-based. Caddy also needs real public DNS pointing to the VM to automatically issue trusted TLS certificates.

### Can I change the domain later?

Yes, without changing application code. You must update config and redeploy the containers that depend on domain values.

Update `secrets/oracle-production.env`:

```text
APP_DOMAIN=new-domain.example
API_DOMAIN=api.new-domain.example
AUTH_DOMAIN=auth.new-domain.example
```

Then render Keycloak config again and rebuild:

```bash
pwsh ./scripts/render-production-config.ps1
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml up -d --build
```

The frontend build embeds the API and Keycloak URLs, so rebuilding the frontend image is required. Keycloak also needs the new redirect URI and hostname. If Keycloak was already initialized, update the client redirect URI in the Keycloak admin console or recreate the Keycloak/PostgreSQL data before real users and real data are added.

## VM Shape

Use an Always Free eligible VM:

- Shape: `VM.Standard.A1.Flex`
- OCPUs: `2`
- Memory: `12 GB`
- Boot volume: `100 GB`
- OS: Ubuntu 24.04 or the latest Ubuntu LTS available in OCI

Open ingress ports `80` and `443` to the internet. Keep SSH on `22` restricted to your IP if possible.

## First Boot

Install Docker and the Compose plugin on the VM:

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

Create `secrets/oracle-production.env` from the local copy generated on the development machine, then replace the placeholder domains with your real DNS names:

```text
POSTGRES_ADMIN_USER=postgres
POSTGRES_ADMIN_PASSWORD=<strong-admin-password>
SOLUREMANT_DB_NAME=soluremant_app
SOLUREMANT_DB_USERNAME=soluremant_app
SOLUREMANT_DB_PASSWORD=<strong-app-db-password>
KEYCLOAK_DB_NAME=keycloak
KEYCLOAK_DB_USERNAME=keycloak
KEYCLOAK_DB_PASSWORD=<strong-keycloak-db-password>
APP_DOMAIN=soluremant.example.com
API_DOMAIN=api.soluremant.example.com
AUTH_DOMAIN=auth.soluremant.example.com
```

Create DNS `A` records for all three names pointing to the VM public IP.

Render the production Keycloak realm:

```powershell
pwsh ./scripts/render-production-config.ps1
```

If PowerShell is not installed on the VM, render the file locally and copy the `secrets/keycloak/soluremant-realm.json` file to the VM.

Run database migrations and start the stack:

```bash
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml --profile migrate run --rm migrate
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml up -d --build
```

Check the containers:

```bash
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml ps
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml logs -f caddy keycloak api
```

Open:

```text
https://soluremant.example.com
```

## Notes

Production uses one PostgreSQL container with two separate databases:

```text
soluremant_app  used by the .NET API
keycloak        used by Keycloak
```

Each database has its own username and password. The Postgres admin user exists only to initialize and operate the server.

The database initialization script runs only when the `postgres-data` Docker volume is created for the first time. If you previously started production with the old single-database layout and there is no real data yet, remove the old volume before redeploying:

```bash
docker compose --env-file secrets/oracle-production.env -f docker-compose.production.yml down -v
```

If real production data already exists, do not use `down -v`. Back up the database first and migrate deliberately.

Keycloak imports the realm on first startup. If you start Keycloak once with wrong domains or wrong initial passwords, fix it in the Keycloak admin console or remove the database volume and redeploy before adding real data.

Do not run `docker compose down -v` against production unless you have a verified backup and intentionally want to delete the PostgreSQL and Caddy volumes. That command deletes application data and Keycloak users.
