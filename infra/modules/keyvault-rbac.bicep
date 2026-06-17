@description('Grant Key Vault Secrets User to the API managed identity(ies).')
param keyVaultName string
param apiPrincipalId string
param stagingPrincipalId string = ''

var keyVaultSecretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource apiAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(subscription().id, resourceGroup().name, keyVaultName, apiPrincipalId, 'api-kv-secrets')
  scope: keyVault
  properties: {
    roleDefinitionId: keyVaultSecretsUserRoleId
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
  }
}

resource stagingAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(stagingPrincipalId)) {
  name: guid(subscription().id, resourceGroup().name, keyVaultName, stagingPrincipalId, 'staging-kv-secrets')
  scope: keyVault
  properties: {
    roleDefinitionId: keyVaultSecretsUserRoleId
    principalId: stagingPrincipalId
    principalType: 'ServicePrincipal'
  }
}
