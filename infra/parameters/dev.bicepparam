using '../main.bicep'

param environment = 'dev'
param location = 'westeurope'
param sqlAdminLoginName = 'Demo Admin'
param sqlAdminSid = '4bd3f297-d9a5-4bf6-9325-c9151691288b'
param sqlAdminPrincipalType = 'User'
param apiAppClientId = '1c7e89ef-3e17-44ba-a3e7-b61ee51db999'
param intwoAdminEntraTenantId = '8e9110bf-0024-4b5d-8b22-b9f2a38d7427'
param appServicePlanSku = 'B1'
param createStagingSlot = false
param deployApim = false
