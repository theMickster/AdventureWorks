// Package monitor runs the scheduled inventory check.
package monitor

import (
	"context"
	"log/slog"

	"github.com/azure/azure-functions-golang-worker/sdk"
	"github.com/azure/azure-functions-golang-worker/sdk/bindings"
)

// StockRowCounter reads how many stock rows there are.
type StockRowCounter interface {
	CountStockRows(ctx context.Context) (int, error)
}

// NewHandler returns the timer handler. A returned error marks the run as failed.
func NewHandler(counter StockRowCounter, logger *slog.Logger) sdk.TimerHandler {
	return func(ctx context.Context, _ bindings.TimerInfo) error {
		log := logger
		if invocation, ok := sdk.FromContext(ctx); ok {
			log = logger.With("correlationId", invocation.InvocationID)
		}

		count, err := counter.CountStockRows(ctx)
		if err != nil {
			log.ErrorContext(ctx, "inventory monitor run failed", "error", err)
			return err
		}
		log.InfoContext(ctx, "inventory monitor run completed", "stockRows", count)
		return nil
	}
}
