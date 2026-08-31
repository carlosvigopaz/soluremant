# Oracle Always Free Deployment

This repository is ready to run on a single OCI Always Free Ampere A1 VM using Docker Compose, PostgreSQL, Keycloak, the API, the React frontend, and Caddy TLS.

## Account Setup

Oracle account creation must be completed in your browser because it requires your real email address, email verification, identity details, and card verification. Use your Yahoo email at:

```text
https://signup.oraclecloud.com/
```

Choose your home region carefully; Oracle does not let you change it after signup.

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

Keycloak imports the realm on first startup. If you start Keycloak once with wrong domains or wrong initial passwords, fix it in the Keycloak admin console or remove the database volume and redeploy before adding real data.
