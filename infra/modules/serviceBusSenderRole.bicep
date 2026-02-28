// Grants one identity Service Bus Data Sender on one existing topic. serviceBusEventTopics.bicep takes only
// one publisher, so an app that publishes a single topic gets its role here.

@description('Name of the existing, shared Service Bus namespace')
param namespaceName string

@description('Full name of the existing topic, including the environment suffix')
param topicName string

@description('Principal ID of the identity that publishes to the topic')
param principalId string

var serviceBusDataSenderRoleId = '69a216fc-b8fb-44d8-bc22-1f3c2cd27a39'

resource serviceBusNamespace 'Microsoft.ServiceBus/namespaces@2024-01-01' existing = {
  name: namespaceName

  resource topic 'topics' existing = {
    name: topicName
  }
}

resource senderRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(serviceBusNamespace::topic.id, principalId, serviceBusDataSenderRoleId)
  scope: serviceBusNamespace::topic
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', serviceBusDataSenderRoleId)
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}
