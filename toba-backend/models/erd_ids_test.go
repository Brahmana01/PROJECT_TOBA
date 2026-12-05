package models

import "testing"

func TestOptionalID(t *testing.T) {
	if OptionalID(0) != nil || IDOrZero(nil) != 0 {
		t.Fatal("zero/NULL mismatch")
	}
	if IDOrZero(OptionalID(42)) != 42 {
		t.Fatal("ID changed")
	}
}
