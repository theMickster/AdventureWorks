// Package inventory reads AdventureWorks inventory data. It never writes.
package inventory

import (
	"context"
	"database/sql"
	"errors"
	"fmt"
	"time"

	"github.com/microsoft/go-mssqldb/azuread"
)

const (
	countStockRowsQuery = "SELECT COUNT(*) FROM Production.ProductInventory"
	queryTimeout        = 30 * time.Second
)

// Store reads inventory from SQL Server.
type Store struct {
	db *sql.DB
}

// Open prepares a connection pool; it does not connect until the first query. The azuread connector signs in
// with Entra ID when the string has an Authentication key, and with the SQL login otherwise.
func Open(connectionString string) (*Store, error) {
	connector, err := azuread.NewConnector(connectionString)
	if err != nil {
		// The driver's parse errors can quote values from the string, so they are not wrapped.
		return nil, errors.New("the AdventureWorks connection string could not be parsed")
	}
	return &Store{db: sql.OpenDB(connector)}, nil
}

// CountStockRows returns the number of product and location rows in Production.ProductInventory.
func (s *Store) CountStockRows(ctx context.Context) (int, error) {
	ctx, cancel := context.WithTimeout(ctx, queryTimeout)
	defer cancel()

	var count int
	if err := s.db.QueryRowContext(ctx, countStockRowsQuery).Scan(&count); err != nil {
		return 0, fmt.Errorf("count stock rows: %w", err)
	}
	return count, nil
}

// Close closes the connection pool.
func (s *Store) Close() error {
	return s.db.Close()
}
