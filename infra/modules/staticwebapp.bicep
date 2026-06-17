@description('Azure Static Web App for the Intwo Pulse admin portal.')
param location string
param environment string
param tags object
param staticWebAppSku string = 'Free'

var staticWebAppName = 'swa-intwopulse-portal-${environment}'

resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: staticWebAppName
  location: location
  tags: tags
  sku: {
    name: staticWebAppSku
    tier: staticWebAppSku
  }
  properties: {
    stagingEnvironmentPolicy: 'Enabled'
    allowConfigFileUpdates: true
    enterpriseGradeCdnStatus: 'Disabled'
  }
}

output staticWebAppName string = staticWebApp.name
output staticWebAppDefaultHostname string = staticWebApp.properties.defaultHostname
output portalUrl string = 'https://${staticWebApp.properties.defaultHostname}'
