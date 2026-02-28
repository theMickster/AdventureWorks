// Command functions-go is the read-only inventory low-stock monitor, run by the Azure Functions Go worker.
package main

import (
	"context"
	"log/slog"
	"os"
	"time"

	"github.com/azure/azure-functions-golang-worker/sdk"
	"github.com/azure/azure-functions-golang-worker/worker"

	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/config"
	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/inventory"
	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/messaging"
	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/monitor"
)

const closeTimeout = 5 * time.Second

func main() {
	if err := run(); err != nil {
		slog.Error("inventory monitor did not start", "error", err)
		os.Exit(1)
	}
}

func run() error {
	settings, err := config.Load(os.Getenv)
	if err != nil {
		return err
	}
	store, err := inventory.Open(settings.SQLConnectionString)
	if err != nil {
		return err
	}
	defer func() {
		if err := store.Close(); err != nil {
			slog.Warn("close the database pool", "error", err)
		}
	}()
	// Nothing publishes yet. Creating the publisher here makes a bad Service Bus setting fail at startup.
	publisher, err := messaging.NewPublisher(settings)
	if err != nil {
		return err
	}
	defer func() {
		ctx, cancel := context.WithTimeout(context.Background(), closeTimeout)
		defer cancel()
		if err := publisher.Close(ctx); err != nil {
			slog.Warn("close the Service Bus publisher", "error", err)
		}
	}()

	app := sdk.FunctionApp()
	app.Timer("inventory-monitor", monitor.NewHandler(store, slog.Default()),
		sdk.WithSchedule("%InventoryMonitorSchedule%"))
	worker.Start(app)
	return nil
}
