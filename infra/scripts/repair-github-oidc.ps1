#Requires -Version 5.1
<#
.SYNOPSIS
  Adds missing GitHub OIDC federated credentials to an existing deploy app registration.

.DESCRIPTION
  api-ci and infra-deploy use GitHub Environment "production", which requires a
  federated credential subject of repo:ORG/REPO:environment:production.
  Workflows without an environment need repo:ORG/REPO:ref:refs/heads/main.

.EXAMPLE
  .\repair-github-oidc.ps1 -GitHubOrg pawanrpoojari -GitHubRepo intwo-pulse
#>
param(
  [Parameter(Mandatory = $true)]
  [string] $GitHubOrg,

  [string] $GitHubRepo = 'intwo-pulse',

  [string] $AppDisplayName = 'github-intwopulse-deploy',

  [string] $GitHubEnvironment = 'production'
)

$ErrorActionPreference = 'Stop'

function Ensure-FederatedCredential {
  param(
    [string] $AppObjectId,
    [string] $Name,
    [string] $Subject,
    [string] $Description
  )

  $existing = az ad app federated-credential list --id $AppObjectId -o json | ConvertFrom-Json
  if ($existing | Where-Object { $_.name -eq $Name -or $_.subject -eq $Subject }) {
    Write-Host "  Already exists: $Name" -ForegroundColor DarkGray
    return
  }

  $credential = @{
    name        = $Name
    issuer      = 'https://token.actions.githubusercontent.com'
    subject     = $Subject
    description = $Description
    audiences   = @('api://AzureADTokenExchange')
  }

  $tempFile = Join-Path $env:TEMP "federated-credential-$Name.json"
  $credential | ConvertTo-Json -Depth 5 | Set-Content -Path $tempFile -Encoding utf8

  Write-Host "  Creating: $Name ($Subject)" -ForegroundColor Cyan
  try {
    az ad app federated-credential create --id $AppObjectId --parameters "@$tempFile" --output none
  }
  finally {
    Remove-Item -Path $tempFile -ErrorAction SilentlyContinue
  }
}

Write-Host "Looking up app registration '$AppDisplayName'..." -ForegroundColor Cyan
$apps = az ad app list --display-name $AppDisplayName --query '[].{appId:appId,id:id}' -o json | ConvertFrom-Json
if (-not $apps -or $apps.Count -eq 0) {
  throw "App '$AppDisplayName' not found. Run bootstrap-github-oidc.ps1 first."
}

$app = $apps[0]
$clientId = $app.appId
$appObjectId = $app.id

Write-Host "App object id: $appObjectId" -ForegroundColor Green
Write-Host "Client id:     $clientId" -ForegroundColor Green

Write-Host "Ensuring federated credentials..." -ForegroundColor Cyan
Ensure-FederatedCredential `
  -AppObjectId $appObjectId `
  -Name "github-$GitHubOrg-$GitHubRepo-main" `
  -Subject "repo:${GitHubOrg}/${GitHubRepo}:ref:refs/heads/main" `
  -Description 'GitHub Actions main branch'

Ensure-FederatedCredential `
  -AppObjectId $appObjectId `
  -Name "github-$GitHubOrg-$GitHubRepo-$GitHubEnvironment" `
  -Subject "repo:${GitHubOrg}/${GitHubRepo}:environment:$GitHubEnvironment" `
  -Description "GitHub Actions $GitHubEnvironment environment"

Write-Host ""
Write-Host "Done. Verify GitHub secret AZURE_CLIENT_ID = $clientId" -ForegroundColor Green
Write-Host "Re-run api-ci in GitHub Actions." -ForegroundColor Green
