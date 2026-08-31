# Keycloak Development and Production Guide

This guide explains how to use Keycloak locally, how production differs, how to test Google/Yahoo/Hotmail identities, and how first-time users should be registered.

Last checked: 2026-08-31.

## Local Development Modes

Soluremant has two local auth modes.

### Mode 1: Fast Development Bypass

This is the default Aspire mode.

Start:

```powershell
dotnet run --project src/backend/soluremant.AppHost/soluremant.AppHost.csproj
```

Behavior:

```text
Frontend: VITE_AUTH_MODE=development
API:      Authentication__Mode=DevelopmentBypass
```

In this mode:

- the UI does not perform real Keycloak login
- the API accepts a fake local user
- the fake user has `Administrator`, `Manager`, and `Viewer`
- logout only logs out the frontend state
- clicking `Ingresar` logs you back in without username/password

Use this mode for normal CRUD/UI development.

### Mode 2: Real Local Keycloak Auth

Use this mode when you need to test real login, logout, roles, redirects, Google/Microsoft/Yahoo login, or first-time user flows.

Start from PowerShell:

```powershell
$env:SOLUREMANT_USE_KEYCLOAK_AUTH = "true"
dotnet run --project src/backend/soluremant.AppHost/soluremant.AppHost.csproj
```

When finished:

```powershell
Remove-Item Env:\SOLUREMANT_USE_KEYCLOAK_AUTH
```

Behavior:

```text
Frontend: VITE_AUTH_MODE=keycloak
API:      JWT bearer validation against Keycloak
```

In this mode Aspire also runs:

```text
scripts/configure-keycloak-dev-auth.ps1
```

That script:

- adds `Viewer` to the realm default roles
- creates Google, Microsoft/Hotmail, Facebook, GitHub, and Yahoo identity-provider records
- enables a provider only when its OAuth client ID and secret are present in `secrets/keycloak-dev-identity-providers.env`

Local URLs:

```text
Frontend:        http://localhost:5173
Keycloak admin:  http://localhost:8080/admin
Realm:           http://localhost:8080/realms/soluremant
```

Local Keycloak admin console:

```text
username: admin
password: admin
```

Development realm users:

```text
admin    / admin123    Administrator, Manager, Viewer
manager  / manager123  Manager, Viewer
viewer   / viewer123   Viewer
```

New users registered locally receive `Viewer` automatically. `Viewer` is read-only. Promote users to `Manager` or `Administrator` only when they need write access.

## Local Keycloak Data Persistence

Aspire stores the local Keycloak database in:

```text
secrets/keycloak-dev-data
```

That folder is ignored by git. It contains local users, registrations, sessions, role assignments, and identity provider configuration created through the Keycloak Admin Console or setup scripts.

Normal Aspire restarts should not delete local Keycloak users anymore. A registered Yahoo, Google, Microsoft, or local Keycloak user should still exist after stopping and starting the solution.

To intentionally reset local Keycloak back to a clean imported realm:

```powershell
.\scripts\reset-keycloak-dev-data.ps1 -ConfirmReset
```

Only run that command when you are sure you want to delete local Keycloak users and configuration.

## Important Local Realm Import Note

Keycloak imports `infrastructure/keycloak/soluremant-realm.json` when the realm is first created inside `secrets/keycloak-dev-data`.

If you change the JSON after Keycloak has already imported the realm, the existing Keycloak database may keep the old configuration. In that case, either update Keycloak through the Admin Console or recreate the local Keycloak container/data.

For Aspire, recreate local Keycloak data only with `scripts/reset-keycloak-dev-data.ps1 -ConfirmReset`. For Docker Compose production, remove Keycloak/PostgreSQL volumes only when you are sure you do not need that production data.

## Production Keycloak

Production uses:

```text
docker-compose.production.yml
secrets/oracle-production.env
secrets/keycloak/soluremant-realm.json
```

Production realm generation:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/render-production-config.ps1
```

Production identity-provider/default-role configuration:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/configure-keycloak-production-auth.ps1
```

The production provider secrets file is ignored by git:

```text
secrets/keycloak-production-identity-providers.env
```

Production Keycloak admin console:

```text
https://auth.presupuesto.soluremant.pe/admin
```

Production Keycloak admin credentials are in the ignored file:

```text
secrets/oracle-production.env
```

Relevant variables:

```text
POSTGRES_ADMIN_USER
POSTGRES_ADMIN_PASSWORD
SOLUREMANT_DB_NAME
SOLUREMANT_DB_USERNAME
SOLUREMANT_DB_PASSWORD
KEYCLOAK_DB_NAME
KEYCLOAK_DB_USERNAME
KEYCLOAK_DB_PASSWORD
KEYCLOAK_ADMIN
KEYCLOAK_ADMIN_PASSWORD
SOLUREMANT_ADMIN_USERNAME
SOLUREMANT_ADMIN_PASSWORD
SOLUREMANT_MANAGER_USERNAME
SOLUREMANT_MANAGER_PASSWORD
SOLUREMANT_VIEWER_USERNAME
SOLUREMANT_VIEWER_PASSWORD
APP_DOMAIN
API_DOMAIN
AUTH_DOMAIN
```

The production Docker Compose setup uses one PostgreSQL container but two separate databases:

```text
SOLUREMANT_DB_NAME  .NET API data
KEYCLOAK_DB_NAME    Keycloak users, roles, sessions, and identity providers
```

The databases also use separate usernames and passwords. This keeps application migrations away from Keycloak tables and keeps Keycloak schema upgrades away from application tables.

The production Postgres initialization script runs only when the `postgres-data` Docker volume is first created. If the volume already exists, changing these environment variables will not automatically create new databases inside that existing volume.

Do not commit this file.

## Using Google, Yahoo, and Hotmail for Development

The local realm is wired for these identity providers:

```text
Google
Microsoft / Hotmail / Outlook
Facebook
GitHub
Yahoo
```

Their local secrets live in an ignored file:

```text
secrets/keycloak-dev-identity-providers.env
```

The providers are created disabled when the secret values are empty. After you paste real provider credentials, rerun:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/configure-keycloak-dev-auth.ps1
```

or restart Aspire in real-Keycloak mode.

The shared implementation is:

```text
scripts/configure-keycloak-auth.ps1
```

Your target simulation can be:

```text
carlosvigopaz@gmail.com    -> Administrator
carlosvigopaz@yahoo.com    -> Manager
carlosvigopaz@hotmail.com  -> Viewer
```

Hotmail accounts authenticate through the Microsoft identity platform provider.

Yahoo is not one of the built-in social providers listed by Keycloak, but Yahoo supports OpenID Connect. Configure it as a generic `OpenID Connect v1.0` provider.

### Step 1: Run Real Local Keycloak Auth

```powershell
$env:SOLUREMANT_USE_KEYCLOAK_AUTH = "true"
dotnet run --project src/backend/soluremant.AppHost/soluremant.AppHost.csproj
```

Open:

```text
http://localhost:8080/admin
```

Log in:

```text
admin / admin
```

Switch from the `master` realm to:

```text
soluremant
```

### Step 2: Create External OAuth Applications

You still need real OAuth applications in each provider portal. This cannot be skipped because Google, Microsoft, Facebook, GitHub, and Yahoo issue unique client IDs/secrets only after you create an application in their developer consoles.

Use these redirect URIs:

```text
Google:              http://localhost:8080/realms/soluremant/broker/google/endpoint
Microsoft/Hotmail:   http://localhost:8080/realms/soluremant/broker/microsoft/endpoint
Facebook:            http://localhost:8080/realms/soluremant/broker/facebook/endpoint
GitHub:              http://localhost:8080/realms/soluremant/broker/github/endpoint
Yahoo:               http://localhost:8080/realms/soluremant/broker/yahoo/endpoint
```

Paste the resulting values into:

```text
secrets/keycloak-dev-identity-providers.env
```

Then rerun the config script.

### Step 3: Provider Notes

Google uses Keycloak's built-in `google` provider.

Microsoft/Hotmail/Outlook uses Keycloak's built-in `microsoft` provider. For personal Hotmail/Outlook accounts, configure the Microsoft app registration to allow personal Microsoft accounts.

Facebook uses Keycloak's built-in `facebook` provider.

GitHub uses Keycloak's built-in `github` provider.

Yahoo uses generic `OpenID Connect v1.0` because Yahoo is not one of the built-in social providers listed by Keycloak. The script configures Yahoo with these endpoints:

```text
authorizationUrl = https://api.login.yahoo.com/oauth2/request_auth
tokenUrl         = https://api.login.yahoo.com/oauth2/get_token
userInfoUrl      = https://api.login.yahoo.com/openid/v1/userinfo
jwksUrl          = https://api.login.yahoo.com/openid/v1/certs
issuer           = https://api.login.yahoo.com
```

All providers use:

```text
Trust Email: ON
Sync Mode: Import
First Login Flow: first broker login
```

### Step 4: First Login With Each Account

Open the app:

```text
http://localhost:5173
```

Log in once with each provider/account.

After the first successful login, Keycloak creates or links a local user in the `soluremant` realm.

The user receives `Viewer` automatically through the realm default role.

### Step 5: Promote Roles When Needed

In Keycloak Admin Console:

```text
Realm: soluremant
Users -> select user -> Role mapping -> Assign role
```

Promote only the accounts that need more than read-only access:

```text
carlosvigopaz@gmail.com    Administrator
carlosvigopaz@yahoo.com    Manager
carlosvigopaz@hotmail.com  keep Viewer
```

Log out and log back in after changing roles. The role claims are emitted in the next token.

## Role Assignment Best Practices

Use Keycloak as the source of truth for identity and coarse application roles.

Recommended Soluremant model:

```text
Default role for any new user: Viewer
Promotion to Manager/Admin:    explicit admin action
Owner account:                 Administrator
Normal office users:           Manager
Read-only/audit users:         Viewer
```

For the current size of this app, direct role management in the Keycloak Admin Console is the right default. It is secure, already audited by Keycloak, and avoids building a half-complete identity-management UI.

Build an in-app admin page later only if the workflow becomes operationally important. Good reasons to build one:

- admins should approve access without opening Keycloak
- users should request elevated access from inside Soluremant
- the owner needs notifications for new registrations
- non-technical staff need a simplified admin workflow
- you want a business audit trail such as `Carlos approved Maria as Manager`

The better long-term workflow is:

```text
New user registers -> gets Viewer automatically
Admin receives notification -> admin approves or promotes -> user logs in again
```

That approval workflow should live in Soluremant if it becomes a real business requirement. Keycloak should still remain the place where credentials, sessions, external identity links, and final role mappings are stored.

## Registration for a New User

There are two safe ways to register a first-time user.

### Recommended Production Flow: Admin-Created User

Use this for your cousin, the owner of Soluremant.

1. Log in to Keycloak Admin Console as the production Keycloak admin.
2. Select realm `soluremant`.
3. Go to `Users`.
4. Click `Add user`.
5. Enter username, email, first name, and last name.
6. Save.
7. Go to `Credentials`.
8. Set a temporary password.
9. Go to `Role mapping`.
10. Assign `Administrator`.
11. Send the user the app URL and temporary password through a private channel.

This avoids public anonymous registration in production.

### Optional Flow: Self-Registration

Development has self-registration enabled in:

```text
infrastructure/keycloak/soluremant-realm.json
```

When real local Keycloak auth is enabled, the Keycloak login page can show a registration link. Development registration uses the email address as the username, which avoids invalid test usernames such as names with spaces.

Production has self-registration disabled in:

```text
infrastructure/keycloak-templates/soluremant-realm.production.template.json
```

To enable it in production:

```text
Keycloak Admin Console
-> Realm: soluremant
-> Realm settings
-> Login
-> User registration: ON
```

Be careful: if registration is public, unknown people can create Keycloak accounts. They still cannot use protected Soluremant operations unless they receive `Viewer`, `Manager`, or `Administrator`, but public registration can still create administrative noise and security review work.

New self-registered users need roles. Assign roles manually or configure default roles only if every new user should receive the same baseline permission.

## Logout and Reconnect

In development bypass mode:

```text
Logout -> frontend state is cleared
Ingresar -> frontend logs in again as the fake development user
```

In Keycloak mode:

```text
Logout -> browser redirects to Keycloak logout
Keycloak clears session
browser returns to Soluremant
next access redirects to Keycloak login
```

Reconnect with a Keycloak realm user, such as:

```text
admin / admin123
```

or with one of the configured external providers.

## Troubleshooting Local Registration

### Browser keeps switching between `localhost:5173` and a `#state=...&code=...` URL

This means the browser returned from Keycloak but the frontend failed to finish processing the Keycloak callback.

The local app now avoids the two problems that caused this during development:

- React development `StrictMode` no longer double-runs Keycloak initialization.
- failed Keycloak callbacks clear the stale hash/query string and show a login error instead of leaving a blank page.

If the browser is still stuck after a code change, hard-refresh the page or clear site data for:

```text
http://localhost:5173
http://localhost:8080
```

Then open:

```text
http://localhost:5173
```

### New registered user sees read-only mode

That is expected.

Registration proves the user identity. The local dev setup automatically grants the minimum `Viewer` role, which allows reading but not creating, editing, or deleting.

The Soluremant UI hides write controls for `Viewer`, and the .NET API enforces the same rule server-side with `CanManage`.

### New registered user sees a pending-permissions message

That means the user does not have `Viewer`, `Manager`, or `Administrator`.

An administrator must go to:

```text
http://localhost:8080/admin
```

Then:

```text
Realm: soluremant
Users -> select user -> Role mapping -> Assign role
```

Assign at least:

```text
Viewer
```

Use `Manager` or `Administrator` only if the user needs write or admin privileges.

## Provider Redirect Warnings

External providers enforce their own redirect URI rules.

Google explicitly supports local testing redirect URIs such as `http://localhost:8080`.

Microsoft and Yahoo policies may require exact redirect URI matching and may change. Always copy the Redirect URI shown by Keycloak and paste that exact value into the provider app registration.

If a provider refuses plain `http://localhost`, test with a real HTTPS development domain or a tunnel, then use that HTTPS URL as the Keycloak base URL and provider redirect URI.

## Sources

- Keycloak realms/admin console: https://www.keycloak.org/docs/latest/server_admin/index.html
- Keycloak identity providers and broker flow: https://docs.redhat.com/en/documentation/red_hat_build_of_keycloak/26.0/html/server_administration_guide/identity_broker
- Keycloak JavaScript adapter: https://www.keycloak.org/securing-apps/javascript-adapter
- Google OAuth web app redirect URIs: https://developers.google.com/identity/protocols/oauth2/web-server
- Microsoft OpenID Connect and redirect URI setup: https://learn.microsoft.com/en-us/entra/identity-platform/v2-protocols-oidc
- Yahoo OpenID Connect: https://developer.yahoo.com/oauth2/guide/openid_connect/
