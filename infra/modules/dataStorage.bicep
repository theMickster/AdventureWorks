// Provisions the storage account for application data: product photos and generated reports.
// Access is identity-based only, and each app is granted only the containers it uses. The Function Apps'
// host storage is separate (storageAccount.bicep).

@description('Name of the storage account')
param name string

@description('Azure region')
param location string

@description('Principal ID of the Rust Function App (granted Blob Data Contributor on the photo containers). Empty skips the assignments.')
param rustPrincipalId string = ''

@description('Principal ID of the C# Function App (granted Blob Data Contributor on the reports container). Empty skips the assignment.')
param csharpPrincipalId string = ''

@description('Resource tags')
param tags object

var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'

var containers = [
  { name: 'product-photos-inbox', principalId: rustPrincipalId }
  { name: 'product-photos', principalId: rustPrincipalId }
  { name: 'reports', principalId: csharpPrincipalId }
]

resource storageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: name
  location: location
  tags: tags
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    minimumTlsVersion: 'TLS1_2'
    allowSharedKeyAccess: false
    allowBlobPublicAccess: false
    supportsHttpsTrafficOnly: true
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storageAccount
  name: 'default'
}

resource blobContainers 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = [
  for container in containers: {
    parent: blobService
    name: container.name
    properties: {
      publicAccess: 'None'
    }
  }
]

resource containerRoleAssignments 'Microsoft.Authorization/roleAssignments@2022-04-01' = [
  for (container, i) in containers: if (!empty(container.principalId)) {
    name: guid(blobContainers[i].id, container.principalId, storageBlobDataContributorRoleId)
    scope: blobContainers[i]
    properties: {
      roleDefinitionId: subscriptionResourceId(
        'Microsoft.Authorization/roleDefinitions',
        storageBlobDataContributorRoleId
      )
      principalId: container.principalId
      principalType: 'ServicePrincipal'
    }
  }
]

output name string = storageAccount.name
