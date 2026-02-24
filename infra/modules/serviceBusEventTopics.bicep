// Provisions the domain event topics of ONE environment in the shared, existing Service Bus namespace.
// Each topic carries one event type and has one notification-hub subscription. The sales order topic and
// the BOM queue are managed separately by serviceBus.bicep.

@description('Name of the existing, shared Service Bus namespace')
param namespaceName string

@description('Full topic names, including the environment suffix')
param topicNames string[]

@description('Principal ID of the Notification Hub Function App (granted Service Bus Data Receiver on each topic). Empty skips the assignments.')
param receiverPrincipalId string = ''

@description('Principal ID of the API (granted Service Bus Data Sender on publisherTopicNames). Empty skips the assignments.')
param publisherPrincipalId string = ''

@description('Topics the API publishes to. Each must also be in topicNames.')
param publisherTopicNames string[] = []

// Must match SUBSCRIPTION_NAME and MAX_DELIVERY_COUNT in apps/functions-node/src/notifications.ts.
var subscriptionName = 'notification-hub'
var maxDeliveryCount = 3

var serviceBusDataReceiverRoleId = '4f6d3b9b-027b-4f4c-9142-0e5a2a2247e0'
var serviceBusDataSenderRoleId = '69a216fc-b8fb-44d8-bc22-1f3c2cd27a39'

resource serviceBusNamespace 'Microsoft.ServiceBus/namespaces@2024-01-01' existing = {
  name: namespaceName
}

resource topics 'Microsoft.ServiceBus/namespaces/topics@2024-01-01' = [
  for topicName in topicNames: {
    parent: serviceBusNamespace
    name: topicName
    properties: {
      defaultMessageTimeToLive: 'P1D'
    }
  }
]

// No rule is declared, so Service Bus adds its match-all $Default rule. Declaring a rule named $Default
// is what failed to persist in serviceBus.bicep.
resource subscriptions 'Microsoft.ServiceBus/namespaces/topics/subscriptions@2024-01-01' = [
  for (topicName, i) in topicNames: {
    parent: topics[i]
    name: subscriptionName
    properties: {
      defaultMessageTimeToLive: 'P1D'
      maxDeliveryCount: maxDeliveryCount
      deadLetteringOnMessageExpiration: true
    }
  }
]

resource receiverRoleAssignments 'Microsoft.Authorization/roleAssignments@2022-04-01' = [
  for (topicName, i) in topicNames: if (!empty(receiverPrincipalId)) {
    name: guid(topics[i].id, receiverPrincipalId, serviceBusDataReceiverRoleId)
    scope: topics[i]
    properties: {
      roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', serviceBusDataReceiverRoleId)
      principalId: receiverPrincipalId
      principalType: 'ServicePrincipal'
    }
  }
]

resource publisherRoleAssignments 'Microsoft.Authorization/roleAssignments@2022-04-01' = [
  for (topicName, i) in topicNames: if (!empty(publisherPrincipalId) && contains(publisherTopicNames, topicName)) {
    name: guid(topics[i].id, publisherPrincipalId, serviceBusDataSenderRoleId)
    scope: topics[i]
    properties: {
      roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', serviceBusDataSenderRoleId)
      principalId: publisherPrincipalId
      principalType: 'ServicePrincipal'
    }
  }
]
