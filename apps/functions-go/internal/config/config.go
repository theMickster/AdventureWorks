// Package config loads the app settings the Function App needs.
package config

import (
	"fmt"
	"strings"
)

// Setting names, shared with infra/functions-platform.bicep and the Aspire AppHost.
const (
	sqlConnectionSetting        = "ConnectionStrings__AdventureWorks"
	serviceBusConnectionSetting = "ServiceBusConnection"
	serviceBusNamespaceSetting  = "ServiceBusConnection__fullyQualifiedNamespace"
	inventoryLowTopicSetting    = "ServiceBusInventoryLowTopicName"
	// The Functions host reads the schedule. It is checked here so that a missing one is reported by name.
	scheduleSetting = "InventoryMonitorSchedule"
)

// Settings holds the values read from the environment. One of ServiceBusConnectionString and
// ServiceBusNamespace is set.
type Settings struct {
	SQLConnectionString        string
	ServiceBusConnectionString string
	ServiceBusNamespace        string
	InventoryLowTopic          string
}

// Load reads the settings through getenv. The error names every missing setting and never holds a value.
func Load(getenv func(string) string) (Settings, error) {
	var missing []string
	required := func(name string) string {
		value := getenv(name)
		if value == "" {
			missing = append(missing, name)
		}
		return value
	}

	settings := Settings{
		SQLConnectionString:        required(sqlConnectionSetting),
		ServiceBusConnectionString: getenv(serviceBusConnectionSetting),
		ServiceBusNamespace:        getenv(serviceBusNamespaceSetting),
		InventoryLowTopic:          required(inventoryLowTopicSetting),
	}
	required(scheduleSetting)
	if settings.ServiceBusConnectionString == "" && settings.ServiceBusNamespace == "" {
		missing = append(missing, serviceBusConnectionSetting+" or "+serviceBusNamespaceSetting)
	}

	if len(missing) > 0 {
		return Settings{}, fmt.Errorf("missing settings: %s", strings.Join(missing, ", "))
	}
	return settings, nil
}
