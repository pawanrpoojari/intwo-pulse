#Requires -Version 5.1
<#
.SYNOPSIS
  Creates a self-signed OBO certificate, stores the PFX in Key Vault, and exports the public .cer for Entra.

.EXAMPLE
  .\create-obo-certificate.ps1 -KeyVaultName kv-intwopulse-dev
#>
param(
  [Parameter(Mandatory = $true)]
  [string] $KeyVaultName,

  [string] $SecretName = 'intwo-obo-cert',

  [string] $CertSubject = 'CN=Intwo Pulse OBO',

  [int] $ValidYears = 2,

  [string] $OutputFolder = (Join-Path $env:USERPROFILE 'Desktop')
)

$ErrorActionPreference = 'Stop'

function Write-Step([string] $Message) {
  Write-Host $Message -ForegroundColor Cyan
}

try {
  Write-Step "Creating self-signed certificate (valid $ValidYears years)..."
  $cert = New-SelfSignedCertificate `
    -Subject $CertSubject `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -KeyExportPolicy Exportable `
    -KeySpec Signature `
    -KeyLength 2048 `
    -KeyAlgorithm RSA `
    -HashAlgorithm SHA256 `
    -NotAfter (Get-Date).AddYears($ValidYears)

  if (-not (Test-Path -LiteralPath $OutputFolder)) {
    New-Item -ItemType Directory -Path $OutputFolder | Out-Null
  }

  $cerPath = Join-Path $OutputFolder 'intwo-obo-public.cer'
  $pfxPath = Join-Path $OutputFolder 'intwo-obo-private.pfx'

  Write-Step "Exporting certificate files to $OutputFolder ..."
  $emptyPassword = New-Object System.Security.SecureString
  Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $emptyPassword -Force | Out-Null
  Export-Certificate -Cert $cert -FilePath $cerPath -Force | Out-Null

  if (-not (Test-Path -LiteralPath $cerPath)) {
    throw "Public certificate was not created at $cerPath"
  }

  $pfxBytes = [IO.File]::ReadAllBytes($pfxPath)
  $pfxBase64 = [Convert]::ToBase64String($pfxBytes)

  Write-Step "Checking Azure login..."
  $account = az account show 2>$null | ConvertFrom-Json
  if (-not $account) {
    throw "Not logged in to Azure. Run: az login"
  }

  Write-Step "Storing PFX (base64) in Key Vault secret '$SecretName'..."
  $kvOk = $true
  try {
    az keyvault secret set `
      --vault-name $KeyVaultName `
      --name $SecretName `
      --value $pfxBase64 `
      --content-type 'application/x-pkcs12' `
      --only-show-errors | Out-Null
    if ($LASTEXITCODE -ne 0) {
      $kvOk = $false
    }
  }
  catch {
    $kvOk = $false
  }

  Write-Host ""
  if ($kvOk) {
    Write-Host "SUCCESS - certificate created and Key Vault secret saved." -ForegroundColor Green
  }
  else {
    Write-Host "PARTIAL SUCCESS - certificate files were created, but Key Vault upload failed." -ForegroundColor Yellow
    Write-Host "Common causes: infra not deployed yet, wrong vault name, or you lack Key Vault Secrets Officer role." -ForegroundColor Yellow
    Write-Host "You can still upload the .cer file to Entra now. Re-run this script after fixing Key Vault access." -ForegroundColor Yellow
  }
  Write-Host ""
  Write-Host "Public certificate for Entra (upload this file):" -ForegroundColor Yellow
  Write-Host "  $cerPath"
  Write-Host ""
  Write-Host "Private PFX (also copied for backup; Key Vault has the secret the API uses):" -ForegroundColor DarkGray
  Write-Host "  $pfxPath"
  Write-Host ""
  Write-Host "Next steps in the Entra website:" -ForegroundColor White
  Write-Host "  1. Open https://entra.microsoft.com"
  Write-Host "  2. App registrations -> Intwo Pulse API"
  Write-Host "  3. Certificates and secrets -> Upload certificate"
  Write-Host "  4. Choose: $cerPath"
  Write-Host ""
}
catch {
  Write-Host ""
  Write-Host "FAILED: $($_.Exception.Message)" -ForegroundColor Red
  if ($_.ScriptStackTrace) {
    Write-Host $_.ScriptStackTrace -ForegroundColor DarkGray
  }
  exit 1
}
