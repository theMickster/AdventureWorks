// Provisions a Function App on its own Flex Consumption (FC1) plan, because Azure allows only one app per
// Flex plan. It scales to zero and has no always-ready instances, so an idle app costs nothing.
// Host storage and the deployment package use the system-assigned identity. The Sales Order Saga app has
// its own module (functionApp.bicep) because it also needs Durable Task settings and roles.

@description('Name of the Function App')
param name string

@description('Azure region')
param location string

@allowed(['node', 'custom'])
@description('Flex Consumption runtime name. This replaces the FUNCTIONS_WORKER_RUNTIME app setting, which Flex does not support.')
param runtimeName string

@description('Flex Consumption runtime version. Custom handlers use 1.0.')
param runtimeVersion string

@description('Name of the existing storage account used as host storage and for the deployment package')
param storageAccountName string

@description('Name of the blob container that holds the deployment package')
param deploymentContainerName string

@description('App settings other than host storage, which this module sets')
param appSettings array

@description('Browser origins allowed to call the app with credentials. Empty turns CORS off.')
param corsAllowedOrigins array = []

@description('Resource tags')
param tags object

resource storageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: storageAccountName
}

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${name}-plan'
  location: location
  tags: tags
  kind: 'functionapp'
  sku: {
    name: 'FC1'
    tier: 'FlexConsumption'
  }
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: name
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${storageAccount.properties.primaryEndpoints.blob}${deploymentContainerName}'
          authentication: {
            type: 'SystemAssignedIdentity'
          }
        }
      }
      scaleAndConcurrency: {
        maximumInstanceCount: 40
        instanceMemoryMB: 2048
      }
      runtime: {
        name: runtimeName
        version: runtimeVersion
      }
    }
    siteConfig: {
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      cors: empty(corsAllowedOrigins)
        ? null
        : {
            allowedOrigins: corsAllowedOrigins
            supportCredentials: true
          }
      appSettings: concat(
        [
          { name: 'AzureWebJobsStorage__accountName', value: storageAccountName }
          { name: 'AzureWebJobsStorage__credential', value: 'managedidentity' }
        ],
        appSettings
      )
    }
  }
}

// Storage Blob Data Owner is the documented minimum for the AzureWebJobsStorage identity connection and
// also covers the deployment package; Table Data Contributor lets the host raise diagnostic events when
// the app cannot start.
var hostStorageRoleIds = [
  'b7e6dc6d-f1e8-4753-8033-0f276bb0955b' // Storage Blob Data Owner
  '0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3' // Storage Table Data Contributor
]

resource hostStorageRoleAssignments 'Microsoft.Authorization/roleAssignments@2022-04-01' = [
  for roleId in hostStorageRoleIds: {
    name: guid(storageAccount.id, functionApp.id, roleId)
    scope: storageAccount
    properties: {
      roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roleId)
      principalId: functionApp.identity.principalId
      principalType: 'ServicePrincipal'
    }
  }
]

output name string = functionApp.name
output principalId string = functionApp.identity.principalId
output defaultHostName string = functionApp.properties.defaultHostName
