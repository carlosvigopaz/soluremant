param(
  [switch]$ConfirmReset
)

$ErrorActionPreference = "Stop"

if (-not $ConfirmReset) {
  throw "This deletes all local Keycloak users, sessions, and provider configuration. Re-run with -ConfirmReset if you intentionally want a clean local Keycloak database."
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$keycloakDataPath = Join-Path $repoRoot "secrets/keycloak-dev-data"

if (-not (Test-Path $keycloakDataPath)) {
  Write-Host "No local Keycloak data folder exists at $keycloakDataPath"
  exit 0
}

Remove-Item -LiteralPath $keycloakDataPath -Recurse -Force
Write-Host "Deleted local Keycloak data at $keycloakDataPath"
