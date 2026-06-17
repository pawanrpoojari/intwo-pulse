targetScope = 'resourceGroup'

@description('Environment short name, e.g. dev or prod.')
@allowed([
  'dev'
  'prod'
])
param environment string = 'dev'

@description('Azure region for all resources. Playbook default: UAE North.')
param location string = resourceGroup().location

@description('Entra display name of the SQL administrator (group or user).')
param sqlAdminLoginName string

@description('Entra object ID of the SQL administrator.')
param sqlAdminSid string

param sqlAdminPrincipalType string = 'Group'

@description('Intwo Pulse API app registration client ID (confidential app).')
param apiAppClientId string

@description('Entra tenant ID where Intwo admins live.')
param intwoAdminEntraTenantId string

@description('App Service plan SKU. Use B1 for dev, P1v3 for production.')
param appServicePlanSku string = 'B1'

@description('Create a staging deployment slot for blue/green API releases.')
param createStagingSlot bool = false

@description('Deploy API Management (BasicV2). Costs extra — safe to leave false for first deployment.')
param deployApim bool = false

param apimPublisherEmail string = 'ops@intwo.cloud'
param apimPublisherName string = 'Intwo'

param staticWebAppSku string = 'Free'

param tags object = {
  application: 'intwo-pulse'
  environment: environment
  managedBy: 'bicep'
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring-${environment}'
  params: {
    location: location
    environment: environment
    tags: tags
  }
}

module keyVault 'modules/keyvault.bicep' = {
  name: 'keyvault-${environment}'
  params: {
    location: location
    environment: environment
    tags: tags
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql-${environment}'
  params: {
    location: location
    environment: environment
    tags: tags
    sqlAdminLoginName: sqlAdminLoginName
    sqlAdminSid: sqlAdminSid
    sqlAdminPrincipalType: sqlAdminPrincipalType
  }
}

module staticWebApp 'modules/staticwebapp.bicep' = {
  name: 'staticwebapp-${environment}'
  params: {
    location: location
    environment: environment
    tags: tags
    staticWebAppSku: staticWebAppSku
  }
}

module appService 'modules/appservice.bicep' = {
  name: 'appservice-${environment}'
  params: {
    location: location
    environment: environment
    tags: tags
    appServicePlanSku: appServicePlanSku
    apiAppClientId: apiAppClientId
    intwoAdminEntraTenantId: intwoAdminEntraTenantId
    portalOrigin: staticWebApp.outputs.portalUrl
    keyVaultUri: keyVault.outputs.keyVaultUri
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    createStagingSlot: createStagingSlot
  }
}

module apim 'modules/apim.bicep' = if (deployApim) {
  name: 'apim-${environment}'
  params: {
    location: location
    environment: environment
    tags: tags
    publisherEmail: apimPublisherEmail
    publisherName: apimPublisherName
    backendUrl: appService.outputs.apiUrl
    portalOrigin: staticWebApp.outputs.portalUrl
  }
}

module keyVaultRbac 'modules/keyvault-rbac.bicep' = {
  name: 'keyvault-rbac-${environment}'
  params: {
    keyVaultName: keyVault.outputs.keyVaultName
    apiPrincipalId: appService.outputs.apiPrincipalId
    stagingPrincipalId: createStagingSlot ? appService.outputs.stagingPrincipalId : ''
  }
}

output resourceGroupName string = resourceGroup().name
output keyVaultName string = keyVault.outputs.keyVaultName
output keyVaultUri string = keyVault.outputs.keyVaultUri
output sqlServerName string = sql.outputs.sqlServerName
output sqlDatabaseName string = sql.outputs.sqlDatabaseName
output sqlConnectionStringTemplate string = sql.outputs.sqlConnectionStringTemplate
output apiAppName string = appService.outputs.apiAppName
output apiUrl string = appService.outputs.apiUrl
output portalUrl string = staticWebApp.outputs.portalUrl
output staticWebAppName string = staticWebApp.outputs.staticWebAppName
output appInsightsName string = monitoring.outputs.appInsightsName
output apimGatewayUrl string = deployApim ? apim!.outputs.apimGatewayUrl : ''
