#Requires -Version 5.1
<#
.SYNOPSIS
  Creates an Entra app registration + federated credential so GitHub Actions can deploy without stored passwords.

.PARAMETER ResourceGroupName
  Resource group GitHub Actions may deploy into (e.g. rg-intwopulse-dev).

.PARAMETER GitHubOrg
  GitHub organisation or username.

.PARAMETER GitHubRepo
  Repository name (default intwo-pulse).

.EXAMPLE
  .\bootstrap-github-oidc.ps1 -ResourceGroupName rg-intwopulse-dev -GitHubOrg myorg -GitHubRepo intwo-pulse
#>
param(
  [Parameter(Mandatory = $true)]
  [string] $ResourceGroupName,

  [Parameter(Mandatory = $true)]
  [string] $GitHubOrg,

  [string] $GitHubRepo = 'intwo-pulse',

  [string] $AppDisplayName = 'github-intwopulse-deploy'
)

$ErrorActionPreference = 'Stop'

Write-Host "Creating app registration '$AppDisplayName'..." -ForegroundColor Cyan
$appJson = az ad app create --display-name $AppDisplayName --query '{appId:appId,id:id}' -o json | ConvertFrom-Json
$clientId = $appJson.appId
$appObjectId = $appJson.id

Write-Host "Creating service principal..." -ForegroundColor Cyan
$spObjectId = az ad sp create --id $clientId --query id -o tsv

$subscriptionId = az account show --query id -o tsv
$tenantId = az account show --query tenantId -o tsv
$scope = "/subscriptions/$subscriptionId/resourceGroups/$ResourceGroupName"

Write-Host "Granting Contributor on $scope ..." -ForegroundColor Cyan
az role assignment create `
  --assignee-object-id $spObjectId `
  --assignee-principal-type ServicePrincipal `
  --role Contributor `
  --scope $scope `
  --output none

$federatedName = "github-$GitHubOrg-$GitHubRepo-main"
Write-Host "Adding federated credential for repo $GitHubOrg/$GitHubRepo (branch main)..." -ForegroundColor Cyan
$mainCredential = @{
  name        = $federatedName
  issuer      = 'https://token.actions.githubusercontent.com'
  subject     = "repo:${GitHubOrg}/${GitHubRepo}:ref:refs/heads/main"
  description = 'GitHub Actions main branch'
  audiences   = @('api://AzureADTokenExchange')
}
$mainCredentialFile = Join-Path $env:TEMP "federated-credential-main.json"
$mainCredential | ConvertTo-Json -Depth 5 | Set-Content -Path $mainCredentialFile -Encoding utf8
az ad app federated-credential create --id $appObjectId --parameters "@$mainCredentialFile" --output none
Remove-Item -Path $mainCredentialFile -ErrorAction SilentlyContinue

$envFederatedName = "github-$GitHubOrg-$GitHubRepo-production"
Write-Host "Adding federated credential for GitHub environment production..." -ForegroundColor Cyan
$envCredential = @{
  name        = $envFederatedName
  issuer      = 'https://token.actions.githubusercontent.com'
  subject     = "repo:${GitHubOrg}/${GitHubRepo}:environment:production"
  description = 'GitHub Actions production environment'
  audiences   = @('api://AzureADTokenExchange')
}
$envCredentialFile = Join-Path $env:TEMP "federated-credential-production.json"
$envCredential | ConvertTo-Json -Depth 5 | Set-Content -Path $envCredentialFile -Encoding utf8
az ad app federated-credential create --id $appObjectId --parameters "@$envCredentialFile" --output none
Remove-Item -Path $envCredentialFile -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "SUCCESS. Add these GitHub repository secrets (Settings → Secrets → Actions):" -ForegroundColor Green
Write-Host "  AZURE_CLIENT_ID       = $clientId"
Write-Host "  AZURE_TENANT_ID       = $tenantId"
Write-Host "  AZURE_SUBSCRIPTION_ID = $subscriptionId"
Write-Host "  AZURE_RESOURCE_GROUP  = $ResourceGroupName"
Write-Host ""
Write-Host "After infra deploy, also add:" -ForegroundColor Yellow
Write-Host "  AZURE_API_WEBAPP_NAME = app-intwopulse-api-dev   (from Bicep output)"
Write-Host "  AZURE_STATIC_WEB_APPS_API_TOKEN = (see checklist step — Azure portal or CLI)"
