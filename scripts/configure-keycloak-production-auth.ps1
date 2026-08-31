param(
  [string]$ProductionEnvFile = "secrets/oracle-production.env",
  [string]$ProviderEnvFile = "secrets/keycloak-production-identity-providers.env"
)

$ErrorActionPreference = "Stop"

function Read-EnvFile {
  param([string]$Path)

  if (-not (Test-Path -LiteralPath $Path)) {
    throw "Environment file not found: $Path"
  }

  $values = @{}
  foreach ($line in Get-Content -LiteralPath $Path) {
    if ($line -match '^\s*$' -or $line -match '^\s*#') {
      continue
    }

    if ($line -notmatch '^\s*([^#=\s]+)\s*=\s*(.*)\s*$') {
      continue
    }

    $name = $Matches[1]
    $value = $Matches[2].Trim()
    if (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'"))) {
      $value = $value.Substring(1, $value.Length - 2)
    }

    $values[$name] = $value
  }

  return $values
}

$production = Read-EnvFile -Path $ProductionEnvFile
$required = @("AUTH_DOMAIN", "KEYCLOAK_ADMIN", "KEYCLOAK_ADMIN_PASSWORD")
$missing = $required | Where-Object { -not $production.ContainsKey($_) -or [string]::IsNullOrWhiteSpace($production[$_]) }
if ($missing.Count -gt 0) {
  throw "Missing required production environment values: $($missing -join ', ')"
}

& powershell -ExecutionPolicy Bypass -File "scripts/configure-keycloak-auth.ps1" `
  -KeycloakUrl "https://$($production["AUTH_DOMAIN"])" `
  -Realm "soluremant" `
  -AdminUsername $production["KEYCLOAK_ADMIN"] `
  -AdminPassword $production["KEYCLOAK_ADMIN_PASSWORD"] `
  -EnvFile $ProviderEnvFile
