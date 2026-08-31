# Keycloak Primer for Soluremant

This document explains the Keycloak concepts used by Soluremant and how they map to the realm JSON, frontend code, and .NET authorization code.

Last checked: 2026-08-31.

## What Keycloak Does Here

Keycloak is the identity server. It owns users, login sessions, passwords, external identity-provider links, and roles.

Soluremant does not store application passwords. The app trusts tokens issued by Keycloak.

The production flow is:

```text
Browser
-> Soluremant frontend
-> Keycloak login
-> Keycloak issues token
-> Frontend sends token to .NET API
-> .NET API validates token and checks roles
```

## Core Concepts

### Keycloak Server

The running Keycloak instance. Locally, it runs as a Docker container through Aspire or Docker Compose. In production, it runs as a Docker container behind Caddy.

### Realm

A realm is an isolated identity space. It contains users, clients, roles, groups, and identity-provider configuration.

Soluremant uses one application realm:

```text
soluremant
```

Do not configure Soluremant users in the `master` realm. The `master` realm is for Keycloak administration.

### Admin Console

The admin UI used to manage Keycloak.

Local:

```text
http://localhost:8080/admin
```

Production:

```text
https://auth.presupuesto.soluremant.pe/admin
```

### User

A Keycloak user represents a person who can log in. A user may have a local Keycloak password, an external provider identity, or both.

Examples:

```text
admin
manager
viewer
carlosvigopaz@gmail.com
carlosvigopaz@yahoo.com
carlosvigopaz@hotmail.com
```

### Client

A client is an application that asks Keycloak to authenticate users or validate tokens.

Soluremant has two clients:

```text
soluremant-web
soluremant-api
```

`soluremant-web` is the browser application. It is a public client because it runs in the browser and cannot safely keep a secret.

`soluremant-api` represents the backend API. It accepts bearer tokens issued by Keycloak.

### Realm Roles

Realm roles are global roles inside the `soluremant` realm. The .NET API uses them for authorization.

Soluremant roles:

```text
Administrator
Manager
Viewer
```

Authorization model:

```text
Viewer          can read
Manager         can read and write operational data
Administrator  can read, write, and administer settings
```

The minimum role is:

```text
Viewer
```

In real local Keycloak mode, `scripts/configure-keycloak-dev-auth.ps1` adds `Viewer` to the realm's default role so newly registered users can enter the app with read-only permissions.

Read-only means:

```text
can view dashboards, catalog records, projects, and estimates
cannot create, edit, delete, or create estimates
```

The frontend hides write controls for `Viewer`, but the .NET API remains the real security boundary.

### Identity Provider

An identity provider lets users authenticate with an external account, such as Google, Microsoft/Hotmail, Facebook, or Yahoo.

In that setup, Keycloak acts as a broker:

```text
Soluremant -> Keycloak -> Google/Microsoft/Yahoo -> Keycloak -> Soluremant
```

The app still only trusts Keycloak. Google, Yahoo, or Microsoft authenticate the user, then Keycloak issues the final Soluremant token.

Local development is wired for:

```text
Google
Microsoft / Hotmail / Outlook
Facebook
GitHub
Yahoo
```

The provider definitions are created by `scripts/configure-keycloak-dev-auth.ps1`. Providers remain disabled until their OAuth client ID and secret are present in the ignored file `secrets/keycloak-dev-identity-providers.env`.

### Redirect URI

A redirect URI is the callback URL where the external provider sends the browser after login.

For Keycloak identity providers, the pattern is:

```text
{KEYCLOAK_BASE_URL}/realms/{REALM}/broker/{ALIAS}/endpoint
```

Local examples:

```text
http://localhost:8080/realms/soluremant/broker/google/endpoint
http://localhost:8080/realms/soluremant/broker/microsoft/endpoint
http://localhost:8080/realms/soluremant/broker/yahoo/endpoint
```

Production examples:

```text
https://auth.presupuesto.soluremant.pe/realms/soluremant/broker/google/endpoint
https://auth.presupuesto.soluremant.pe/realms/soluremant/broker/microsoft/endpoint
https://auth.presupuesto.soluremant.pe/realms/soluremant/broker/yahoo/endpoint
```

## Realm JSON

Development realm import:

```text
infrastructure/keycloak/soluremant-realm.json
```

Production realm template:

```text
infrastructure/keycloak-templates/soluremant-realm.production.template.json
```

Generated production realm, ignored by git:

```text
secrets/keycloak/soluremant-realm.json
```

### Realm Settings

```json
{
  "realm": "soluremant",
  "enabled": true,
  "displayName": "Soluremant",
  "registrationAllowed": true,
  "registrationEmailAsUsername": true,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
  "resetPasswordAllowed": true
}
```

Meaning:

```text
realm                    URL/name of the identity space
enabled                  realm can be used
displayName              UI label
registrationAllowed      users can create their own account from login page
registrationEmailAsUsername registration uses the email address as the username
loginWithEmailAllowed    users can log in with email address
duplicateEmailsAllowed   prevents multiple users with the same email
resetPasswordAllowed     allows password reset if email is configured
```

Development has `registrationAllowed: true` to make testing easier.

Production has `registrationAllowed: false` by default. Turn it on only if public self-registration is a deliberate business decision.

### Roles

```json
{
  "roles": {
    "realm": [
      { "name": "Administrator" },
      { "name": "Manager" },
      { "name": "Viewer" }
    ]
  }
}
```

These are the roles the .NET API expects.

### Frontend Client

```json
{
  "clientId": "soluremant-web",
  "publicClient": true,
  "standardFlowEnabled": true,
  "redirectUris": [
    "http://localhost:5173/*"
  ],
  "webOrigins": [
    "http://localhost:5173"
  ],
  "attributes": {
    "pkce.code.challenge.method": "S256"
  }
}
```

The React app uses Authorization Code Flow with PKCE. That is the right pattern for a browser application.

### API Client

```json
{
  "clientId": "soluremant-api",
  "bearerOnly": true
}
```

The API does not log users in. It only receives bearer tokens and validates them.

### Users

```json
{
  "username": "admin",
  "credentials": [
    { "type": "password", "value": "admin123", "temporary": false }
  ],
  "realmRoles": ["Administrator", "Manager", "Viewer"]
}
```

Development users are included in the tracked JSON. Production users are generated from ignored secrets.

Do not put real production passwords in tracked realm JSON.

## .NET Integration

Relevant files:

```text
src/backend/soluremant.Api/Program.cs
src/backend/soluremant.Api/Security/AuthConstants.cs
src/backend/soluremant.Api/Security/DevelopmentAuthHandler.cs
```

### Auth Mode

In `Program.cs`, the API uses one of two modes:

```text
DevelopmentBypass  fake local user, no Keycloak token required
JwtBearer          real Keycloak token required
```

Default Aspire development uses `DevelopmentBypass`.

Real local Keycloak testing uses JWT bearer mode by setting:

```text
SOLUREMANT_USE_KEYCLOAK_AUTH=true
```

### Token Validation

The API validates:

```text
Authentication__Authority = Keycloak realm URL
Authentication__Audience  = soluremant-api
```

The authority must match the issuer in the Keycloak token.

Local:

```text
http://localhost:8080/realms/soluremant
```

Production:

```text
https://auth.presupuesto.soluremant.pe/realms/soluremant
```

### Role Extraction

Keycloak emits roles inside JSON claims such as:

```text
realm_access
resource_access
```

`Program.cs` reads those claims and converts each role into .NET role claims:

```text
ClaimTypes.Role
```

That is why `[RequireRole]` style policies work in the API.

### Authorization Policies

`AuthConstants.cs` defines:

```text
CanView
CanManage
CanAdminister
```

`Program.cs` maps them:

```text
CanView       Administrator, Manager, Viewer
CanManage     Administrator, Manager
CanAdminister Administrator
```

Endpoints then require one of those policies.

## Frontend Integration

Relevant file:

```text
src/frontend/soluremant-web/src/auth/AuthProvider.tsx
```

Modes:

```text
VITE_AUTH_MODE=development  no real Keycloak login
VITE_AUTH_MODE=keycloak     browser redirects to Keycloak
```

When Keycloak mode is enabled, the frontend uses:

```text
VITE_KEYCLOAK_URL
VITE_KEYCLOAK_REALM
VITE_KEYCLOAK_CLIENT_ID
```

The frontend sends the access token to the API through the shared API client.

## Sources

- Keycloak realms and admin console: https://www.keycloak.org/docs/latest/server_admin/index.html
- Keycloak realm import/export: https://www.keycloak.org/server/importExport
- Keycloak identity brokering: https://docs.redhat.com/en/documentation/red_hat_build_of_keycloak/26.0/html/server_administration_guide/identity_broker
- Keycloak JavaScript adapter: https://www.keycloak.org/securing-apps/javascript-adapter
