// Provisions a Basic Azure Container Registry. Sign-in is through Entra only: the admin user stays disabled.

@description('Name of the container registry (globally unique, letters and digits only)')
param name string

@description('Azure region')
param location string

@description('Resource tags')
param tags object

resource containerRegistry 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: 'Basic'
  }
  properties: {
    adminUserEnabled: false
  }
}

output loginServer string = containerRegistry.properties.loginServer
