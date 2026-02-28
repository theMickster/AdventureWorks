// Package messaging publishes domain events to Service Bus.
package messaging

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"

	"github.com/Azure/azure-sdk-for-go/sdk/azidentity"
	"github.com/Azure/azure-sdk-for-go/sdk/messaging/azservicebus"

	"github.com/theMickster/AdventureWorks/apps/functions-go/internal/config"
)

const contentType = "application/json"

// Publisher sends events to the inventory-low topic.
type Publisher struct {
	client *azservicebus.Client
	sender *azservicebus.Sender
}

// NewPublisher uses the connection string when there is one, and otherwise signs in to the namespace with
// Entra ID. It does not connect until the first send.
func NewPublisher(settings config.Settings) (*Publisher, error) {
	client, err := newClient(settings)
	if err != nil {
		return nil, err
	}
	sender, err := client.NewSender(settings.InventoryLowTopic, nil)
	if err != nil {
		return nil, fmt.Errorf("create the Service Bus sender: %w", err)
	}
	return &Publisher{client: client, sender: sender}, nil
}

func newClient(settings config.Settings) (*azservicebus.Client, error) {
	if settings.ServiceBusConnectionString != "" {
		client, err := azservicebus.NewClientFromConnectionString(settings.ServiceBusConnectionString, nil)
		if err != nil {
			// The parse errors can quote values from the string, so they are not wrapped.
			return nil, errors.New("the Service Bus connection string could not be parsed")
		}
		return client, nil
	}

	credential, err := azidentity.NewDefaultAzureCredential(nil)
	if err != nil {
		return nil, fmt.Errorf("create the Azure credential: %w", err)
	}
	client, err := azservicebus.NewClient(settings.ServiceBusNamespace, credential, nil)
	if err != nil {
		return nil, fmt.Errorf("create the Service Bus client: %w", err)
	}
	return client, nil
}

// Publish sends event as JSON. The event's JSON tags must follow the camelCase contract in
// libs/typescript/event-contracts.
func (p *Publisher) Publish(ctx context.Context, correlationID string, event any) error {
	message, err := newMessage(correlationID, event)
	if err != nil {
		return err
	}
	if err := p.sender.SendMessage(ctx, message, nil); err != nil {
		return fmt.Errorf("send the event: %w", err)
	}
	return nil
}

func newMessage(correlationID string, event any) (*azservicebus.Message, error) {
	body, err := json.Marshal(event)
	if err != nil {
		return nil, fmt.Errorf("serialize the event: %w", err)
	}
	return &azservicebus.Message{
		Body:          body,
		ContentType:   new(contentType),
		CorrelationID: &correlationID,
	}, nil
}

// Close closes the sender and the connection.
func (p *Publisher) Close(ctx context.Context) error {
	return errors.Join(p.sender.Close(ctx), p.client.Close(ctx))
}
