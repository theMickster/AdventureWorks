package monitor

import (
	"bytes"
	"context"
	"errors"
	"log/slog"
	"strings"
	"testing"

	"github.com/azure/azure-functions-golang-worker/sdk"
	"github.com/azure/azure-functions-golang-worker/sdk/bindings"

	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/inventory"
)

type fakeCounter struct {
	count int
	err   error
}

func (f fakeCounter) CountStockRows(context.Context) (int, error) {
	return f.count, f.err
}

// run invokes the handler the way the worker does and returns what it logged.
func run(t *testing.T, counter StockRowCounter) (string, error) {
	t.Helper()
	var logs bytes.Buffer
	handler := NewHandler(counter, slog.New(slog.NewJSONHandler(&logs, nil)))
	ctx := sdk.NewContext(t.Context(), &sdk.InvocationContext{InvocationID: "invocation-1"})

	err := handler(ctx, bindings.TimerInfo{})

	return logs.String(), err
}

func assertContains(t *testing.T, logs string, wants ...string) {
	t.Helper()
	for _, want := range wants {
		if !strings.Contains(logs, want) {
			t.Errorf("log %q does not contain %q", logs, want)
		}
	}
}

func TestHandler_logsTheRowCountWithTheCorrelationID(t *testing.T) {
	logs, err := run(t, fakeCounter{count: 1069})

	if err != nil {
		t.Fatalf("handler: %v", err)
	}
	assertContains(t, logs, `"correlationId":"invocation-1"`, `"stockRows":1069`)
}

func TestHandler_failureIsLoggedAndReturned(t *testing.T) {
	failure := errors.New("database is down")

	logs, err := run(t, fakeCounter{err: failure})

	if !errors.Is(err, failure) {
		t.Errorf("error = %v, want %v", err, failure)
	}
	assertContains(t, logs, `"level":"ERROR"`, `"correlationId":"invocation-1"`, "database is down")
}

// Uses the real driver against a closed port, so the errors are the ones an unreachable server produces.
func TestHandler_unreachableServerDoesNotExposeTheConnectionString(t *testing.T) {
	const password = "s3cret-value"
	const connectionString = "Server=127.0.0.1,1;Database=AdventureWorks;User ID=aw;Password=" + password +
		";Encrypt=True;Dial Timeout=2;Connection Timeout=2"
	store, err := inventory.Open(connectionString)
	if err != nil {
		t.Fatalf("Open: %v", err)
	}
	t.Cleanup(func() { _ = store.Close() })

	logs, err := run(t, store)

	if err == nil {
		t.Fatal("handler succeeded, want an error")
	}
	for _, secret := range []string{password, connectionString} {
		if strings.Contains(err.Error(), secret) || strings.Contains(logs, secret) {
			t.Errorf("the connection string is exposed; error %q, log %q", err, logs)
		}
	}
}
