// Container registry for the SQL Server baseline image that the pipeline's SQL-backed tests use (story 1141).
// Deployed separately from main.bicep, because deploying main.bicep replaces the API's app settings and drops
// the ones the pipeline adds.
targetScope = 'resourceGroup'

@description('Azure region for the registry')
param location string = 'westus3'

@description('Project name used for tagging')
param projectName string = 'AdventureWorks'

@description('Name of the container registry. pipelines/templates/start-sql-server.yml pulls from it.')
param registryName string = 'mickadventureworks'

// No Environment tag: every environment's builds share the registry.
var tags = {
  Project: projectName
  ManagedBy: 'Bicep'
}

module containerRegistry 'modules/containerRegistry.bicep' = {
  name: 'containerRegistry'
  params: {
    name: registryName
    location: location
    tags: tags
  }
}

output loginServer string = containerRegistry.outputs.loginServer
