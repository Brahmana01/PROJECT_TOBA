package battle

import (
	"fmt"
	"testing"
	"time"
	"toba-backend/models"
)

func TestBattleBotLogic(t *testing.T) {
	for _, c := range []struct{ in, want int }{{0, 1}, {1, 1}, {2, 2}, {9, 9}, {10, 10}, {11, 10}} {
		t.Run(fmt.Sprintf("Level_%d", c.in), func(t *testing.T) {
			if got := botLevelForPlayer(c.in); got != c.want {
				t.Fatalf("got %d want %d", got, c.want)
			}
		})
	}
	for _, c := range []struct {
		level int
		want  uint64
	}{{1, 35}, {3, 35}, {4, 55}, {7, 55}, {8, 75}, {10, 75}} {
		t.Run(fmt.Sprintf("Accuracy_%d", c.level), func(t *testing.T) {
			if got := botAccuracyPercent(c.level); got != c.want {
				t.Fatalf("got %d want %d", got, c.want)
			}
		})
	}
	t.Run("DelayRange", func(t *testing.T) {
		for id := uint(1); id <= 100; id++ {
			for i := 1; i <= 10; i++ {
				d := botThinkDelay(id, i)
				if d < 700*time.Millisecond || d > 1599*time.Millisecond {
					t.Fatal(d)
				}
			}
		}
	})
	t.Run("Deterministic", func(t *testing.T) {
		for i := 1; i <= 10; i++ {
			a, d := botAnswersCorrectly(42, i, 5), botThinkDelay(42, i)
			for j := 0; j < 10; j++ {
				if a != botAnswersCorrectly(42, i, 5) || d != botThinkDelay(42, i) {
					t.Fatal("unstable bot")
				}
			}
		}
	})
	t.Run("NormalizeBot", func(t *testing.T) {
		r := models.BattleRoom{Status: "PLAYING"}
		normalizeBotRoom(&r)
		if !r.IsBot || r.BotName != "Bot Toba" || r.BotLevel != 1 {
			t.Fatalf("wrong defaults: %+v", r)
		}
	})
	t.Run("HumanRoom", func(t *testing.T) {
		id := uint(2)
		r := models.BattleRoom{Status: "PLAYING", GuestPlayerID: &id}
		if isBotRoom(r) {
			t.Fatal("human classified as bot")
		}
		normalizeBotRoom(&r)
		if r.IsBot || r.BotName != "" {
			t.Fatal("human modified")
		}
	})
}
