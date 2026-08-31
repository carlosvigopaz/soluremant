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

## Important Local Realm Reset Note

Keycloak imports `infrastructure/keycloak/soluremant-realm.json` when the realm is first created.

If you change the JSON after Keycloak has already imported the realm, the existing Keycloak database may keep the old configuration. In that case, either update Keycloak through the Admin Console or recreate the local Keycloak container/data.

For Aspire, stopping and restarting is usually enough if the Keycloak container has no persistent volume. For Docker Compose, remove the Keycloak/PostgreSQL volumes only when you are sure you do not need that local data.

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

Do not commit this file.

## Using Google, Yahoo, and Hotmail for Development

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

### Step 2: Configure Google

In Keycloak:

```text
Identity Providers -> Add provider -> Google
```

Copy the Redirect URI shown by Keycloak. For local development it should look like:

```text
http://localhost:8080/realms/soluremant/broker/google/endpoint
```

In Google Cloud Console, create an OAuth client for a web application and add that URI as an authorized redirect URI.

Back in Keycloak, paste:

```text
Client ID
Client Secret
```

Recommended Keycloak settings for development:

```text
Enabled: ON
Trust Email: ON
Sync Mode: Import
First Login Flow: first broker login
```

### Step 3: Configure Hotmail/Microsoft

In Keycloak:

```text
Identity Providers -> Add provider -> Microsoft
```

Copy the Redirect URI. For local development it should look like:

```text
http://localhost:8080/realms/soluremant/broker/microsoft/endpoint
```

In Microsoft Entra admin center:

```text
App registrations -> New registration -> Authentication -> Add platform -> Web
```

Add the Keycloak Redirect URI.

Back in Keycloak, paste:

```text
Client ID
Client Secret
```

For personal Hotmail/Outlook accounts, configure the Microsoft app registration to allow personal Microsoft accounts if that is the option you need.

### Step 4: Configure Yahoo

In Keycloak:

```text
Identity Providers -> Add provider -> OpenID Connect v1.0
```

Use:

```text
Alias: yahoo
Display Name: Yahoo
```

The Keycloak callback should be:

```text
http://localhost:8080/realms/soluremant/broker/yahoo/endpoint
```

Create a Yahoo developer application and configure that callback URL.

Use Yahoo OpenID Connect metadata/discovery in the Keycloak provider setup. Yahoo documents OpenID Connect and its discovery document under:

```text
https://developer.yahoo.com/oauth2/guide/openid_connect/
https://developer.yahoo.com/oauth2/guide/openid_connect/discovery.html
```

Back in Keycloak, paste the Yahoo client credentials.

Recommended Keycloak settings for development:

```text
Enabled: ON
Trust Email: ON
Sync Mode: Import
First Login Flow: first broker login
```

### Step 5: First Login With Each Account

Open the app:

```text
http://localhost:5173
```

Log in once with each provider/account.

After the first successful login, Keycloak creates or links a local user in the `soluremant` realm.

### Step 6: Assign Soluremant Roles

In Keycloak Admin Console:

```text
Realm: soluremant
Users -> select user -> Role mapping -> Assign role
```

Assign:

```text
carlosvigopaz@gmail.com    Administrator
carlosvigopaz@yahoo.com    Manager
carlosvigopaz@hotmail.com  Viewer
```

Log out and log back in after changing roles. The role claims are emitted in the next token.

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

### New registered user sees a pending-permissions message

That is expected.

Registration proves the user identity. It does not automatically grant Soluremant permissions.

An administrator must go to:

```text
http://localhost:8080/admin
```

Then:

```text
Realm: soluremant
Users -> select user -> Role mapping -> Assign role
```

Assign one of:

```text
Administrator
Manager
Viewer
```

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
