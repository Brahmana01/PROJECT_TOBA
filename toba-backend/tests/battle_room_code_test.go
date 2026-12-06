package tests

import (
	"regexp"
	"testing"
	"toba-backend/services/battle"
)

func TestBattleRoomCode(t *testing.T) {
	t.Run("Length", func(t *testing.T) {
		c := battle.GenerateRoomCode()
		if len(c) != 6 {
			t.Fatal(c)
		}
		t.Log(c)
	})
	t.Run("Characters", func(t *testing.T) {
		c := battle.GenerateRoomCode()
		if !regexp.MustCompile(`^[A-Z0-9]+$`).MatchString(c) {
			t.Fatal(c)
		}
		t.Log(c)
	})
	t.Run("RepeatedFormat", func(t *testing.T) {
		p := regexp.MustCompile(`^[A-Z0-9]{6}$`)
		for i := 0; i < 1000; i++ {
			if c := battle.GenerateRoomCode(); !p.MatchString(c) {
				t.Fatal(c)
			}
		}
		t.Log("1000 valid formats")
	})
}
