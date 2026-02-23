// Provisions the Azure SignalR service for the Notification Hub: Free tier, serverless mode, Entra ID only
// (access keys are disabled). Free allows 20 concurrent connections and 20,000 messages a day.
// The subscription must have the Microsoft.SignalRService resource provider registered.

@description('Name of the SignalR service')
param name string

@description('Azure region')
param location string

@description('Browser origins allowed to connect')
param corsAllowedOrigins array

@description('Principal ID of the Notification Hub Function App (granted SignalR Service Owner)')
param hubPrincipalId string

@description('Resource tags')
param tags object

// The role the Functions SignalR bindings require in serverless mode.
var signalRServiceOwnerRoleId = '7e4f1700-ea5a-4f59-8f37-079cfe29dce3'

resource signalR 'Microsoft.SignalRService/signalR@2024-03-01' = {
  name: name
  location: location
  tags: tags
  kind: 'SignalR'
  sku: {
    name: 'Free_F1'
    tier: 'Free'
    capacity: 1
  }
  properties: {
    disableLocalAuth: true
    features: [
      {
        flag: 'ServiceMode'
        value: 'Serverless'
      }
    ]
    cors: {
      allowedOrigins: corsAllowedOrigins
    }
  }
}

resource hubRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(signalR.id, hubPrincipalId, signalRServiceOwnerRoleId)
  scope: signalR
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', signalRServiceOwnerRoleId)
    principalId: hubPrincipalId
    principalType: 'ServicePrincipal'
  }
}
