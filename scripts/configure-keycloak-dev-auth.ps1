param(
  [string]$KeycloakUrl = "http://localhost:8080",
  [string]$Realm = "soluremant",
  [string]$AdminUsername = "admin",
  [string]$AdminPassword = "admin",
  [string]$EnvFile = "secrets/keycloak-dev-identity-providers.env"
)

$ErrorActionPreference = "Stop"

& powershell -ExecutionPolicy Bypass -File "scripts/configure-keycloak-auth.ps1" `
  -KeycloakUrl $KeycloakUrl `
  -Realm $Realm `
  -AdminUsername $AdminUsername `
  -AdminPassword $AdminPassword `
  -EnvFile $EnvFile
