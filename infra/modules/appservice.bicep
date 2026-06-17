@description('Linux App Service plan + .NET 10 API web app with system-assigned managed identity.')
param location string
param environment string
param tags object
param appServicePlanSku string
param apiAppClientId string
param intwoAdminEntraTenantId string
param portalOrigin string
param keyVaultUri string
param appInsightsConnectionString string
param createStagingSlot bool

var planName = 'asp-intwopulse-${environment}'
var apiAppName = 'app-intwopulse-api-${environment}'

resource appServicePlan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: planName
  location: location
  tags: tags
  sku: {
    name: appServicePlanSku
  }
  kind: 'linux'
  properties: {
    reserved: true
  }
}

resource apiApp 'Microsoft.Web/sites@2023-12-01' = {
  name: apiAppName
  location: location
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: appServicePlanSku != 'B1' && appServicePlanSku != 'F1'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'KeyVault__Uri'
          value: keyVaultUri
        }
        {
          name: 'AzureAd__ClientId'
          value: apiAppClientId
        }
        {
          name: 'AzureAd__TenantId'
          value: 'organizations'
        }
        {
          name: 'AzureAd__Audience'
          value: 'api://${apiAppClientId}'
        }
        {
          name: 'EntraClients__ApiClientId'
          value: apiAppClientId
        }
        {
          name: 'IntwoAdmin__EntraTenantId'
          value: intwoAdminEntraTenantId
        }
        {
          name: 'Cors__PortalOrigin'
          value: portalOrigin
        }
        {
          name: 'IntwoPortal__AdminConsentRedirectUri'
          value: '${portalOrigin}/auth/admin-consent-callback'
        }
        {
          name: 'Dynamics__DemoMode'
          value: 'false'
        }
        {
          name: 'Dynamics__OboCertificateSecretName'
          value: 'intwo-obo-cert'
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsightsConnectionString
        }
        {
          name: 'ApplicationInsightsAgent_EXTENSION_VERSION'
          value: '~3'
        }
      ]
    }
  }
}

resource stagingSlot 'Microsoft.Web/sites/slots@2023-12-01' = if (createStagingSlot) {
  parent: apiApp
  name: 'staging'
  location: location
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: appServicePlanSku != 'B1' && appServicePlanSku != 'F1'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      appSettings: apiApp.properties.siteConfig.appSettings
    }
  }
}

output apiAppName string = apiApp.name
output apiPrincipalId string = apiApp.identity.principalId
output stagingPrincipalId string = createStagingSlot ? stagingSlot!.identity.principalId : ''
output apiDefaultHostName string = apiApp.properties.defaultHostName
output apiUrl string = 'https://${apiApp.properties.defaultHostName}'
