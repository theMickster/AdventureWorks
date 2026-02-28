package config

import (
	"strings"
	"testing"
)

func TestLoad(t *testing.T) {
	complete := map[string]string{
		"ConnectionStrings__AdventureWorks": "Server=localhost",
		"ServiceBusConnection":              "Endpoint=sb://localhost",
		"ServiceBusInventoryLowTopicName":   "inventory-low",
		"InventoryMonitorSchedule":          "0 */5 * * * *",
	}
	namespace := "ServiceBusConnection__fullyQualifiedNamespace"

	tests := []struct {
		name        string
		remove      []string
		add         map[string]string
		wantMissing []string
	}{
		{name: "connection string"},
		{
			name:   "namespace instead of a connection string",
			remove: []string{"ServiceBusConnection"},
			add:    map[string]string{namespace: "example.servicebus.windows.net"},
		},
		{
			name:        "no SQL connection string",
			remove:      []string{"ConnectionStrings__AdventureWorks"},
			wantMissing: []string{"ConnectionStrings__AdventureWorks"},
		},
		{
			name:        "no Service Bus setting",
			remove:      []string{"ServiceBusConnection"},
			wantMissing: []string{"ServiceBusConnection or " + namespace},
		},
		{
			name:        "no topic",
			remove:      []string{"ServiceBusInventoryLowTopicName"},
			wantMissing: []string{"ServiceBusInventoryLowTopicName"},
		},
		{
			name:        "no schedule",
			remove:      []string{"InventoryMonitorSchedule"},
			wantMissing: []string{"InventoryMonitorSchedule"},
		},
		{
			name:        "several missing",
			remove:      []string{"ConnectionStrings__AdventureWorks", "InventoryMonitorSchedule"},
			wantMissing: []string{"ConnectionStrings__AdventureWorks", "InventoryMonitorSchedule"},
		},
	}

	for _, test := range tests {
		t.Run(test.name, func(t *testing.T) {
			values := map[string]string{}
			for name, value := range complete {
				values[name] = value
			}
			for _, name := range test.remove {
				delete(values, name)
			}
			for name, value := range test.add {
				values[name] = value
			}

			settings, err := Load(func(name string) string { return values[name] })

			if len(test.wantMissing) == 0 {
				if err != nil {
					t.Fatalf("Load: %v", err)
				}
				want := Settings{
					SQLConnectionString:        values["ConnectionStrings__AdventureWorks"],
					ServiceBusConnectionString: values["ServiceBusConnection"],
					ServiceBusNamespace:        values[namespace],
					InventoryLowTopic:          values["ServiceBusInventoryLowTopicName"],
				}
				if settings != want {
					t.Errorf("settings = %+v, want %+v", settings, want)
				}
				return
			}
			if err == nil {
				t.Fatal("Load succeeded, want an error")
			}
			for _, name := range test.wantMissing {
				if !strings.Contains(err.Error(), name) {
					t.Errorf("error %q does not name %q", err, name)
				}
			}
		})
	}
}
