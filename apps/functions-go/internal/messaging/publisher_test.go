package messaging

import (
	"context"
	"os"
	"testing"
	"time"

	"github.com/Azure/azure-sdk-for-go/sdk/messaging/azservicebus"

	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/config"
)

// testEvent has the shape of InventoryLowEvent in libs/typescript/event-contracts.
type testEvent struct {
	CorrelationID  string `json:"correlationId"`
	OccurredAt     string `json:"occurredAt"`
	ProductID      int    `json:"productId"`
	ProductName    string `json:"productName"`
	QuantityOnHand int    `json:"quantityOnHand"`
	ReorderPoint   int    `json:"reorderPoint"`
}

func newTestEvent(correlationID string) testEvent {
	return testEvent{
		CorrelationID:  correlationID,
		OccurredAt:     "2026-12-27T12:00:00Z",
		ProductID:      316,
		ProductName:    "Blade",
		QuantityOnHand: 12,
		ReorderPoint:   600,
	}
}

func TestNewMessage(t *testing.T) {
	message, err := newMessage("abc-123", newTestEvent("abc-123"))
	if err != nil {
		t.Fatalf("newMessage: %v", err)
	}

	const wantBody = `{"correlationId":"abc-123","occurredAt":"2026-12-27T12:00:00Z","productId":316,` +
		`"productName":"Blade","quantityOnHand":12,"reorderPoint":600}`
	if string(message.Body) != wantBody {
		t.Errorf("body = %s, want %s", message.Body, wantBody)
	}
	if message.ContentType == nil || *message.ContentType != "application/json" {
		t.Errorf("content type = %v, want application/json", message.ContentType)
	}
	if message.CorrelationID == nil || *message.CorrelationID != "abc-123" {
		t.Errorf("correlation ID = %v, want abc-123", message.CorrelationID)
	}
}

// Needs a Service Bus emulator with the inventory-low topic and its notification-hub subscription. Stop the
// notification-hub app first, or it consumes the message.
func TestPublish_reachesTheSubscription(t *testing.T) {
	connectionString := os.Getenv("SERVICEBUS_TEST_CONNECTION")
	if connectionString == "" {
		t.Skip("SERVICEBUS_TEST_CONNECTION is not set")
	}
	const topic, subscription = "inventory-low", "notification-hub"
	ctx, cancel := context.WithTimeout(t.Context(), time.Minute)
	defer cancel()

	publisher, err := NewPublisher(config.Settings{ServiceBusConnectionString: connectionString, InventoryLowTopic: topic})
	if err != nil {
		t.Fatalf("NewPublisher: %v", err)
	}
	defer func() {
		if err := publisher.Close(context.Background()); err != nil {
			t.Errorf("Close: %v", err)
		}
	}()
	correlationID := "go-round-trip-" + time.Now().UTC().Format("20060102T150405.000000000")
	if err := publisher.Publish(ctx, correlationID, newTestEvent(correlationID)); err != nil {
		t.Fatalf("Publish: %v", err)
	}

	client, err := azservicebus.NewClientFromConnectionString(connectionString, nil)
	if err != nil {
		t.Fatalf("create the client: %v", err)
	}
	defer func() { _ = client.Close(context.Background()) }()
	receiver, err := client.NewReceiverForSubscription(topic, subscription, nil)
	if err != nil {
		t.Fatalf("create the receiver: %v", err)
	}

	for {
		messages, err := receiver.ReceiveMessages(ctx, 10, nil)
		if err != nil {
			t.Fatalf("the message did not arrive: %v", err)
		}
		for _, message := range messages {
			if message.CorrelationID == nil || *message.CorrelationID != correlationID {
				if err := receiver.AbandonMessage(ctx, message, nil); err != nil {
					t.Fatalf("abandon another message: %v", err)
				}
				continue
			}
			if err := receiver.CompleteMessage(ctx, message, nil); err != nil {
				t.Fatalf("complete the message: %v", err)
			}
			return
		}
	}
}
