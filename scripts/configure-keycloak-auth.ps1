param(
  [string]$KeycloakUrl = "http://localhost:8080",
  [string]$Realm = "soluremant",
  [string]$AdminUsername = "admin",
  [string]$AdminPassword = "admin",
  [string]$EnvFile = "secrets/keycloak-dev-identity-providers.env"
)

$ErrorActionPreference = "Stop"

function Read-EnvFile {
  param([string]$Path)

  $values = @{}
  if (-not (Test-Path -LiteralPath $Path)) {
    return $values
  }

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

function Invoke-KeycloakJson {
  param(
    [string]$Method,
    [string]$Path,
    [object]$Body = $null
  )

  $uri = "$KeycloakUrl$Path"
  $headers = @{ Authorization = "Bearer $script:AdminToken" }
  if ($null -eq $Body) {
    return Invoke-RestMethod -Method $Method -Uri $uri -Headers $headers -TimeoutSec 30
  }

  $json = ConvertTo-Json -InputObject $Body -Depth 20
  return Invoke-RestMethod -Method $Method -Uri $uri -Headers $headers -Body $json -ContentType "application/json" -TimeoutSec 30
}

function Set-DefaultViewerRole {
  $viewer = Invoke-KeycloakJson -Method Get -Path "/admin/realms/$Realm/roles/Viewer"
  $defaultRole = Invoke-KeycloakJson -Method Get -Path "/admin/realms/$Realm/roles/default-roles-$Realm"
  $composites = Invoke-KeycloakJson -Method Get -Path "/admin/realms/$Realm/roles-by-id/$($defaultRole.id)/composites/realm"
  $alreadyAssigned = @($composites | Where-Object { $_.name -eq "Viewer" }).Count -gt 0

  if ($alreadyAssigned) {
    Write-Host "Default role already includes Viewer"
    return
  }

  Invoke-KeycloakJson -Method Post -Path "/admin/realms/$Realm/roles-by-id/$($defaultRole.id)/composites" -Body @($viewer) | Out-Null
  Write-Host "Added Viewer to default-roles-$Realm"
}

function Get-EnvValue {
  param(
    [hashtable]$Values,
    [string]$Name
  )

  if ($Values.ContainsKey($Name)) {
    return $Values[$Name]
  }

  return ""
}

function Upsert-IdentityProvider {
  param(
    [string]$Alias,
    [string]$DisplayName,
    [string]$ProviderId,
    [hashtable]$Config
  )

  $clientId = Get-EnvValue -Values $Config -Name "clientId"
  $clientSecret = Get-EnvValue -Values $Config -Name "clientSecret"
  $enabled = -not [string]::IsNullOrWhiteSpace($clientId) -and -not [string]::IsNullOrWhiteSpace($clientSecret)

  $body = @{
    alias = $Alias
    displayName = $DisplayName
    providerId = $ProviderId
    enabled = $enabled
    trustEmail = $true
    storeToken = $false
    addReadTokenRoleOnCreate = $false
    authenticateByDefault = $false
    linkOnly = $false
    firstBrokerLoginFlowAlias = "first broker login"
    config = $Config
  }

  try {
    Invoke-KeycloakJson -Method Get -Path "/admin/realms/$Realm/identity-provider/instances/$Alias" | Out-Null
    Invoke-KeycloakJson -Method Put -Path "/admin/realms/$Realm/identity-provider/instances/$Alias" -Body $body | Out-Null
    Write-Host "Updated identity provider $Alias enabled=$enabled"
  }
  catch {
    Invoke-KeycloakJson -Method Post -Path "/admin/realms/$Realm/identity-provider/instances" -Body $body | Out-Null
    Write-Host "Created identity provider $Alias enabled=$enabled"
  }
}

$envValues = Read-EnvFile -Path $EnvFile

$tokenResponse = $null
foreach ($attempt in 1..30) {
  try {
    $tokenResponse = Invoke-RestMethod `
      -Method Post `
      -Uri "$KeycloakUrl/realms/master/protocol/openid-connect/token" `
      -ContentType "application/x-www-form-urlencoded" `
      -Body @{
        client_id = "admin-cli"
        username = $AdminUsername
        password = $AdminPassword
        grant_type = "password"
      } `
      -TimeoutSec 10
    break
  }
  catch {
    if ($attempt -eq 30) {
      throw
    }
    Start-Sleep -Seconds 2
  }
}

$script:AdminToken = $tokenResponse.access_token

Set-DefaultViewerRole

Upsert-IdentityProvider -Alias "google" -DisplayName "Google" -ProviderId "google" -Config @{
  clientId = Get-EnvValue -Values $envValues -Name "GOOGLE_CLIENT_ID"
  clientSecret = Get-EnvValue -Values $envValues -Name "GOOGLE_CLIENT_SECRET"
  defaultScope = "openid profile email"
  syncMode = "IMPORT"
  prompt = "select_account"
}

Upsert-IdentityProvider -Alias "microsoft" -DisplayName "Microsoft / Hotmail" -ProviderId "microsoft" -Config @{
  clientId = Get-EnvValue -Values $envValues -Name "MICROSOFT_CLIENT_ID"
  clientSecret = Get-EnvValue -Values $envValues -Name "MICROSOFT_CLIENT_SECRET"
  defaultScope = "openid profile email"
  syncMode = "IMPORT"
}

Upsert-IdentityProvider -Alias "facebook" -DisplayName "Facebook" -ProviderId "facebook" -Config @{
  clientId = Get-EnvValue -Values $envValues -Name "FACEBOOK_CLIENT_ID"
  clientSecret = Get-EnvValue -Values $envValues -Name "FACEBOOK_CLIENT_SECRET"
  defaultScope = "email,public_profile"
  syncMode = "IMPORT"
}

Upsert-IdentityProvider -Alias "github" -DisplayName "GitHub" -ProviderId "github" -Config @{
  clientId = Get-EnvValue -Values $envValues -Name "GITHUB_CLIENT_ID"
  clientSecret = Get-EnvValue -Values $envValues -Name "GITHUB_CLIENT_SECRET"
  defaultScope = "read:user user:email"
  syncMode = "IMPORT"
}

Upsert-IdentityProvider -Alias "yahoo" -DisplayName "Yahoo" -ProviderId "oidc" -Config @{
  clientId = Get-EnvValue -Values $envValues -Name "YAHOO_CLIENT_ID"
  clientSecret = Get-EnvValue -Values $envValues -Name "YAHOO_CLIENT_SECRET"
  defaultScope = "openid profile email"
  syncMode = "IMPORT"
  authorizationUrl = "https://api.login.yahoo.com/oauth2/request_auth"
  tokenUrl = "https://api.login.yahoo.com/oauth2/get_token"
  userInfoUrl = "https://api.login.yahoo.com/openid/v1/userinfo"
  jwksUrl = "https://api.login.yahoo.com/openid/v1/certs"
  issuer = "https://api.login.yahoo.com"
  validateSignature = "true"
  useJwksUrl = "true"
}

Write-Host "Keycloak auth configuration complete"
