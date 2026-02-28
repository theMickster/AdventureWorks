// Compute, messaging and data infrastructure for the polyglot Function Apps (Feature 608, stories 794 and
// 795). Deployed separately from main.bicep, because deploying main.bicep replaces the API's app settings
// and drops the ones the pipeline adds.
// The Service Bus namespace, Cosmos account, SQL server, App Insights and web app already exist and are only
// referenced. The C# saga app (functionApp.bicep) and the Rust app (functionAppRust.bicep, on the shared B1
// plan) are deployed by main.bicep; this file only grants them access to the new data resources.
targetScope = 'resourceGroup'

@allowed(['dev', 'prod'])
@description('Deployment environment')
param environment string

@description('Azure region for all resources')
param location string

@description('Project name used for tagging')
param projectName string

@description('Name of the existing Application Insights resource (same RG)')
param appInsightsName string

@description('Base name prefix for the resources')
param namingPrefix string = 'mick-adventureworks'

@description('Name of the existing Cosmos DB account')
param cosmosAccountName string = 'mickcosmos'

@description('Resource group containing the existing Cosmos DB account')
param cosmosResourceGroup string = 'Mick-West-US-3-CosmosDb'

@description('Client ID of the Entra API app registration. The Notification Hub accepts the tokens Angular already gets for it.')
param entraClientId string

@description('Name of the existing Rust Function App to grant access to the photo containers. Empty skips the grants.')
param rustFunctionAppName string = ''

@description('Name of the existing C# Function App to grant access to the reports container and analytics-views. Empty skips the grants.')
param csharpFunctionAppName string = ''

@description('Name of the existing Azure SQL server the Go Function App reads from')
param sqlServerName string = 'mletofsky'

@description('Name of the existing AdventureWorks database')
param sqlDatabaseName string = 'AdventureWorks'

@description('Whether to deploy the Go Function App (apps/functions-go).')
param deployGoFunction bool = false

@description('Whether to also create the -local event topics, for running the apps on a developer machine against real Service Bus.')
param provisionLocalMessaging bool = false

// --- Naming ---
var envSuffix = environment == 'prod' ? '' : '-${environment}'
var notificationHubAppName = '${namingPrefix}-notifications${envSuffix}'
var signalRName = '${namingPrefix}-signalr${envSuffix}'
var goFunctionAppName = '${namingPrefix}-go${envSuffix}'
var webAppName = '${namingPrefix}-web${envSuffix}'
var apiAppName = '${namingPrefix}-api${envSuffix}'
// Storage account names allow only 3-24 lowercase letters and digits, so they cannot use namingPrefix.
var notificationHubStorageAccountName = 'awhubfn${environment}'
var goStorageAccountName = 'awgofn${environment}'
var dataStorageAccountName = 'awdata${environment}'
var serviceBusNamespaceName = 'mick-adventureworks-events'
var cosmosDatabaseName = 'PlatformDatabases'
var vendorScorecardsContainerName = 'vendor-scorecards${envSuffix}'
var analyticsViewsContainerName = 'analytics-views${envSuffix}'

// Setting names come from apps/functions-node/src/events.ts. This one list creates the topics and the hub's
// app settings, so the two always agree.
var eventTopics = [
  { setting: 'ServiceBusOrderStatusChangedTopicName', topic: 'order-status-changed' }
  { setting: 'ServiceBusInventoryLowTopicName', topic: 'inventory-low' }
  { setting: 'ServiceBusEmployeeHiredTopicName', topic: 'employee-hired' }
  { setting: 'ServiceBusEmployeeTerminatedTopicName', topic: 'employee-terminated' }
  { setting: 'ServiceBusProductPhotoProcessedTopicName', topic: 'product-photo-processed' }
  { setting: 'ServiceBusVendorAlertTopicName', topic: 'vendor-alert' }
  { setting: 'ServiceBusReportReadyTopicName', topic: 'report-ready' }
]

// The events the API publishes. pipelines/templates/deploy-stage.yml sets the matching API app settings.
var apiPublishedTopics = ['employee-hired', 'employee-terminated']

// --- Tags ---
var tags = {
  Environment: environment
  Project: projectName
  ManagedBy: 'Bicep'
}

// --- Existing Resources ---

resource appInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: appInsightsName
}

resource webApp 'Microsoft.Web/sites@2024-04-01' existing = {
  name: webAppName
}

resource apiApp 'Microsoft.Web/sites@2024-04-01' existing = {
  name: apiAppName
}

resource rustFunctionApp 'Microsoft.Web/sites@2024-04-01' existing = if (!empty(rustFunctionAppName)) {
  name: rustFunctionAppName
}

resource csharpFunctionApp 'Microsoft.Web/sites@2024-04-01' existing = if (!empty(csharpFunctionAppName)) {
  name: csharpFunctionAppName
}

var webAppOrigin = 'https://${webApp.properties.defaultHostName}'

// --- Notification Hub (apps/functions-node) ---

module notificationHubStorage 'modules/storageAccount.bicep' = {
  name: 'notificationHubStorage-${environment}'
  params: {
    name: notificationHubStorageAccountName
    location: location
    tags: tags
  }
}

module notificationHub 'modules/functionAppFlex.bicep' = {
  name: 'notificationHub-${environment}'
  params: {
    name: notificationHubAppName
    location: location
    runtimeName: 'node'
    runtimeVersion: '26'
    storageAccountName: notificationHubStorage.outputs.name
    deploymentContainerName: notificationHubStorage.outputs.deploymentContainerName
    // The SignalR client sends credentials with the negotiate request.
    corsAllowedOrigins: [webAppOrigin]
    appSettings: concat(
      [
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
        {
          name: 'ServiceBusConnection__fullyQualifiedNamespace'
          value: '${serviceBusNamespaceName}.servicebus.windows.net'
        }
        // Built from the name, not read from the SignalR module: that module needs this app's identity.
        { name: 'AzureSignalRConnectionString__serviceUri', value: 'https://${signalRName}.service.signalr.net' }
        { name: 'AzureSignalRConnectionString__credential', value: 'managedidentity' }
        { name: 'EntraTenantId', value: tenant().tenantId }
        { name: 'EntraClientId', value: entraClientId }
        { name: 'EntraRequiredScope', value: 'access_via_group_assignments' }
      ],
      map(eventTopics, event => { name: event.setting, value: '${event.topic}${envSuffix}' })
    )
    tags: tags
  }
}

module signalR 'modules/signalR.bicep' = {
  name: 'signalR-${environment}'
  params: {
    name: signalRName
    location: location
    corsAllowedOrigins: [webAppOrigin]
    hubPrincipalId: notificationHub.outputs.principalId
    tags: tags
  }
}

module eventTopicsForEnvironment 'modules/serviceBusEventTopics.bicep' = {
  name: 'eventTopics-${environment}'
  params: {
    namespaceName: serviceBusNamespaceName
    topicNames: map(eventTopics, event => '${event.topic}${envSuffix}')
    receiverPrincipalId: notificationHub.outputs.principalId
    publisherPrincipalId: apiApp.identity.principalId
    publisherTopicNames: map(apiPublishedTopics, topic => '${topic}${envSuffix}')
  }
}

// No app in Azure uses the -local topics, so no identity is granted here. A developer's own login needs
// Service Bus Data Sender and Receiver on them.
module eventTopicsLocal 'modules/serviceBusEventTopics.bicep' = if (provisionLocalMessaging) {
  name: 'eventTopicsLocal-${environment}'
  params: {
    namespaceName: serviceBusNamespaceName
    topicNames: map(eventTopics, event => '${event.topic}-local')
  }
}

// --- Data ---

module dataStorage 'modules/dataStorage.bicep' = {
  name: 'dataStorage-${environment}'
  params: {
    name: dataStorageAccountName
    location: location
    rustPrincipalId: empty(rustFunctionAppName) ? '' : rustFunctionApp!.identity.principalId
    csharpPrincipalId: empty(csharpFunctionAppName) ? '' : csharpFunctionApp!.identity.principalId
    tags: tags
  }
}

module vendorScorecardsContainer 'modules/cosmosContainer.bicep' = {
  name: 'vendorScorecards-${environment}'
  scope: resourceGroup(cosmosResourceGroup)
  params: {
    accountName: cosmosAccountName
    databaseName: cosmosDatabaseName
    containerName: vendorScorecardsContainerName
    partitionKeyPath: '/vendorId'
  }
}

module analyticsViewsContainer 'modules/cosmosContainer.bicep' = {
  name: 'analyticsViews-${environment}'
  scope: resourceGroup(cosmosResourceGroup)
  params: {
    accountName: cosmosAccountName
    databaseName: cosmosDatabaseName
    containerName: analyticsViewsContainerName
    partitionKeyPath: '/viewType'
  }
}

module csharpCosmosAccess 'modules/cosmosRoleAssignment.bicep' = if (!empty(csharpFunctionAppName)) {
  name: 'csharpCosmosAccess-${environment}'
  scope: resourceGroup(cosmosResourceGroup)
  params: {
    accountName: cosmosAccountName
    databaseName: cosmosDatabaseName
    containerName: analyticsViewsContainer.outputs.name
    principalId: csharpFunctionApp!.identity.principalId
  }
}

// --- Go Function App ---

module goStorage 'modules/storageAccount.bicep' = if (deployGoFunction) {
  name: 'goStorage-${environment}'
  params: {
    name: goStorageAccountName
    location: location
    tags: tags
  }
}

module goFunctionApp 'modules/functionAppFlex.bicep' = if (deployGoFunction) {
  name: 'goFunctionApp-${environment}'
  params: {
    name: goFunctionAppName
    location: location
    runtimeName: 'go'
    runtimeVersion: '1.0'
    storageAccountName: goStorage!.outputs.name
    deploymentContainerName: goStorage!.outputs.deploymentContainerName
    appSettings: [
      { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
      // No secret: the app signs in to SQL with its managed identity, which needs a database user created by
      // hand (see infra/AZURE_FUNCTIONS_SETUP.md).
      {
        name: 'ConnectionStrings__AdventureWorks'
        value: 'Server=tcp:${sqlServerName}${az.environment().suffixes.sqlServerHostname},1433;Database=${sqlDatabaseName};Encrypt=True;Authentication=Active Directory Managed Identity'
      }
      {
        name: 'ServiceBusConnection__fullyQualifiedNamespace'
        value: '${serviceBusNamespaceName}.servicebus.windows.net'
      }
      { name: 'ServiceBusInventoryLowTopicName', value: 'inventory-low${envSuffix}' }
      { name: 'InventoryMonitorSchedule', value: '0 */5 * * * *' }
    ]
    tags: tags
  }
}

module goInventoryLowSender 'modules/serviceBusSenderRole.bicep' = if (deployGoFunction) {
  name: 'goInventoryLowSender-${environment}'
  params: {
    namespaceName: serviceBusNamespaceName
    topicName: 'inventory-low${envSuffix}'
    principalId: goFunctionApp!.outputs.principalId
  }
  dependsOn: [eventTopicsForEnvironment]
}

// --- Outputs ---
output notificationHubAppName string = notificationHub.outputs.name
output notificationHubHostName string = notificationHub.outputs.defaultHostName
output dataStorageAccountName string = dataStorage.outputs.name
output goFunctionAppName string = deployGoFunction ? goFunctionApp!.outputs.name : ''
