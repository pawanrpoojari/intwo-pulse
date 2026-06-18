#Requires -Version 5.1
param(
  [Parameter(Mandatory = $true)]
  [string] $KeyVaultName,

  [Parameter(Mandatory = $true)]
  [string] $SqlServerFqdn,

  [string] $DatabaseName = 'IntwoPulse'
)

$connectionString = "Server=tcp:$SqlServerFqdn,1433;Initial Catalog=$DatabaseName;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;Authentication=Active Directory Default;"

Write-Host "Storing SQL connection string in Key Vault as 'ConnectionStrings--Sql'..." -ForegroundColor Cyan
az keyvault secret set `
  --vault-name $KeyVaultName `
  --name 'ConnectionStrings--Sql' `
  --value $connectionString `
  --output none

Write-Host "Done. The API reads this as ConnectionStrings:Sql via Key Vault configuration." -ForegroundColor Green
