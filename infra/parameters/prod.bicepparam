using '../main.bicep'

param environment = 'prod'
param location = 'uaenorth'
param sqlAdminLoginName = 'REPLACE-WITH-YOUR-AAD-GROUP-NAME'
param sqlAdminSid = 'REPLACE-WITH-YOUR-AAD-GROUP-OBJECT-ID'
param apiAppClientId = '1c7e89ef-3e17-44ba-a3e7-b61ee51db999'
param intwoAdminEntraTenantId = 'REPLACE-WITH-INTWO-ADMIN-TENANT-ID'
param appServicePlanSku = 'P1v3'
param createStagingSlot = true
param deployApim = false
