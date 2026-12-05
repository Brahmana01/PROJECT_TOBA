package battle

import (
	"errors"
	"gorm.io/gorm"
	"gorm.io/gorm/clause"
	"toba-backend/models"
)

// The SQL migration creates the unique room_code index before this code is deployed.
func createRoomWithUniqueCode(db *gorm.DB, room *models.BattleRoom) error {
	for i := 0; i < 12; i++ {
		if i > 0 || room.RoomCode == "" {
			room.RoomCode = GenerateRoomCode()
		}
		room.ID = 0
		result := db.Clauses(clause.OnConflict{
			Columns: []clause.Column{{Name: "room_code"}}, DoNothing: true,
		}).Create(room)
		if result.Error != nil {
			return result.Error
		}
		if result.RowsAffected == 1 {
			return nil
		}
	}
	return errors.New("gagal memperoleh kode room unik")
}
