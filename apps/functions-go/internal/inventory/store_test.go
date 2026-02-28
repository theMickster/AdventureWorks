package inventory

import (
	"strings"
	"testing"
)

func TestOpen_unparseableConnectionStringIsNotEchoed(t *testing.T) {
	const secret = "s3cret-value"

	_, err := Open("Server=localhost;User ID=aw;Password=" + secret + ";Encrypt=" + secret)

	if err == nil {
		t.Fatal("Open succeeded, want an error")
	}
	if strings.Contains(err.Error(), secret) {
		t.Errorf("error holds part of the connection string: %q", err)
	}
}
