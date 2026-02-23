// Creates one container in an existing Cosmos DB database. No throughput is set, so the container uses the
// database's shared RU/s and stays within the free allotment. This module must be deployed with scope set
// to the Cosmos account's resource group.

@description('Name of the existing Cosmos DB account')
param accountName string

@description('Name of the existing database, which must have shared throughput')
param databaseName string

@description('Name of the container')
param containerName string

@description('Partition key path, for example /vendorId. It cannot be changed after the container is created.')
param partitionKeyPath string

resource account 'Microsoft.DocumentDB/databaseAccounts@2024-05-15' existing = {
  name: accountName
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-05-15' existing = {
  parent: account
  name: databaseName
}

resource container 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-05-15' = {
  parent: database
  name: containerName
  properties: {
    resource: {
      id: containerName
      partitionKey: {
        paths: [
          partitionKeyPath
        ]
        kind: 'Hash'
        version: 2
      }
    }
  }
}

output name string = container.name
