package battle

import (
	"testing"

	"toba-backend/models"
)

// uintPtr membuat pointer ke uint, karena field GuestPlayerID dan
// WinnerPlayerID bertipe *uint (boleh kosong/nil).
func uintPtr(v uint) *uint {
	return &v
}

func TestWinnerTypeForRoom(t *testing.T) {
	// Room PvP: ada host (ID 1) dan guest (ID 2), bukan bot.
	pvpRoom := models.BattleRoom{
		HostPlayerID:  1,
		GuestPlayerID: uintPtr(2),
		IsBot:         false,
		Status:        "FINISHED",
		FinishReason:  "COMPLETED",
	}

	// Room bot: tidak ada guest, IsBot true.
	botRoom := models.BattleRoom{
		HostPlayerID: 1,
		IsBot:        true,
		Status:       "FINISHED",
		FinishReason: "COMPLETED",
	}

	// Room PvP yang berakhir karena salah satu pemain disconnect.
	disconnectRoom := func(winner *uint) models.BattleRoom {
		room := pvpRoom
		room.FinishReason = "DISCONNECT"
		room.WinnerPlayerID = winner
		return room
	}

	// Room bot yang berakhir karena disconnect.
	botDisconnectRoom := botRoom
	botDisconnectRoom.FinishReason = "DISCONNECT"

	tests := []struct {
		name       string
		room       models.BattleRoom
		hostScore  int64
		guestScore int64
		expected   string
	}{
		{"Host menang pada battle PvP", pvpRoom, 7, 4, "HOST"},
		{"Guest menang pada battle PvP", pvpRoom, 3, 8, "GUEST"},
		{"Skor sama pada battle PvP", pvpRoom, 5, 5, "DRAW"},
		{"Skor sama nol pada battle PvP", pvpRoom, 0, 0, "DRAW"},
		{"Pemain menang melawan bot", botRoom, 8, 6, "PLAYER"},
		{"Bot menang melawan pemain", botRoom, 4, 9, "BOT"},
		{"Skor sama melawan bot", botRoom, 5, 5, "DRAW"},
		{"Guest disconnect host menang", disconnectRoom(uintPtr(1)), 0, 0, "HOST"},
		{"Host disconnect guest menang", disconnectRoom(uintPtr(2)), 0, 0, "GUEST"},
		{"Disconnect tanpa pemenang", disconnectRoom(nil), 0, 0, "DRAW"},
		{"Disconnect pada room bot", botDisconnectRoom, 0, 0, "BOT"},
		{"Disconnect mengabaikan skor", disconnectRoom(uintPtr(1)), 2, 9, "HOST"},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			got := winnerTypeForRoom(tt.room, tt.hostScore, tt.guestScore)
			if got != tt.expected {
				t.Errorf("winnerTypeForRoom() = %q; harapan %q", got, tt.expected)
			}
		})
	}
}
