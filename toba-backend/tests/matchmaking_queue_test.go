package tests

import (
	"testing"
	"time"
	"toba-backend/services/battle"
)

func TestMatchmakingQueue(t *testing.T) {
	add := func(t *testing.T, id uint, level int, at time.Time) {
		t.Helper()
		battle.RemoveMatchmakingEntry(id)
		battle.AddMatchmakingEntry(battle.MatchEntry{PlayerID: id, Level: level, EnteredAt: at})
		t.Cleanup(func() { battle.RemoveMatchmakingEntry(id) })
	}
	t.Run("AddFind", func(t *testing.T) {
		add(t, 910001, 5, time.Now())
		e := battle.FindMatchmakingEntry(910001)
		if e == nil || e.Level != 5 {
			t.Fatal(e)
		}
	})
	t.Run("Remove", func(t *testing.T) {
		add(t, 910001, 5, time.Now())
		battle.RemoveMatchmakingEntry(910001)
		if battle.FindMatchmakingEntry(910001) != nil {
			t.Fatal("not removed")
		}
	})
	for _, c := range []struct {
		name  string
		level int
		match bool
	}{{"Difference2", 7, true}, {"Difference3", 8, true}, {"Difference4", 9, false}, {"NegativeDifference3", 2, true}} {
		t.Run(c.name, func(t *testing.T) {
			add(t, 910002, c.level, time.Now())
			e := battle.PopMatchmakingOpponent(910001, 5)
			if c.match {
				if e == nil || e.PlayerID != 910002 || battle.FindMatchmakingEntry(910002) != nil {
					t.Fatal("wrong opponent or not removed")
				}
			} else if e != nil {
				t.Fatal("unexpected opponent")
			}
		})
	}
	t.Run("ExcludeSelf", func(t *testing.T) {
		add(t, 910001, 5, time.Now())
		if battle.PopMatchmakingOpponent(910001, 5) != nil {
			t.Fatal("matched self")
		}
	})
	t.Run("ClosestLevel", func(t *testing.T) {
		add(t, 910002, 8, time.Now())
		add(t, 910003, 6, time.Now())
		e := battle.PopMatchmakingOpponent(910001, 5)
		if e == nil || e.PlayerID != 910003 {
			t.Fatal("not closest")
		}
	})
	t.Run("ExpiredEntry", func(t *testing.T) {
		add(t, 910002, 5, time.Now().Add(-6*time.Minute))
		add(t, 910003, 5, time.Now().Add(-4*time.Minute))
		battle.CleanMatchmakingQueue()
		if battle.FindMatchmakingEntry(910002) != nil || battle.FindMatchmakingEntry(910003) == nil {
			t.Fatal("wrong expiry")
		}
	})
}
