param(
  [string]$EnvFile = "secrets/oracle-production.env",
  [string]$TemplatePath = "infrastructure/keycloak-templates/soluremant-realm.production.template.json",
  [string]$OutputPath = "secrets/keycloak/soluremant-realm.json"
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

function ConvertTo-JsonStringContent {
  param([string]$Value)

  $json = ConvertTo-Json $Value -Compress
  return $json.Substring(1, $json.Length - 2)
}

$envValues = Read-EnvFile -Path $EnvFile
$required = @(
  "APP_DOMAIN",
  "SOLUREMANT_ADMIN_USERNAME",
  "SOLUREMANT_ADMIN_PASSWORD",
  "SOLUREMANT_MANAGER_USERNAME",
  "SOLUREMANT_MANAGER_PASSWORD",
  "SOLUREMANT_VIEWER_USERNAME",
  "SOLUREMANT_VIEWER_PASSWORD"
)

$missing = $required | Where-Object { -not $envValues.ContainsKey($_) -or [string]::IsNullOrWhiteSpace($envValues[$_]) }
if ($missing.Count -gt 0) {
  throw "Missing required environment values: $($missing -join ', ')"
}

$content = Get-Content -Raw -LiteralPath $TemplatePath
foreach ($key in $required) {
  $content = $content.Replace('$' + "{$key}", (ConvertTo-JsonStringContent -Value $envValues[$key]))
}

$outputDirectory = Split-Path -Parent $OutputPath
if ($outputDirectory) {
  New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}

Set-Content -LiteralPath $OutputPath -Value $content -Encoding utf8
Write-Host "Rendered $OutputPath"
