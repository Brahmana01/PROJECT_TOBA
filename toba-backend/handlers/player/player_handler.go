package player

import (
	"strings"
	"errors"
	"toba-backend/config"
	"toba-backend/models"

	"toba-backend/middleware"
	playerService "toba-backend/services/player"

	"github.com/gofiber/fiber/v2"
	"gorm.io/gorm"
	"gorm.io/gorm/clause"
)

// ============================================================
// PROFILE
// GET /api/profile/:id
// ============================================================

func GetProfile(c *fiber.Ctx) error {
	playerID, err := middleware.RequirePathPlayerID(
		c,
		c.Params("id"),
	)

	if err != nil {
		return err
	}

	result, err := playerService.GetProfile(playerID)

	if err != nil {
		return c.Status(fiber.StatusNotFound).JSON(fiber.Map{
			"message": "Player tidak ditemukan",
		})
	}

	return c.JSON(result)
}

// ============================================================
// FCM TOKEN
// POST /api/player/fcm-token
// ============================================================

func UpdateFCMToken(c *fiber.Ctx) error {
	type Input struct {
		PlayerID uint   `json:"player_id"`
		FCMToken string `json:"fcm_token"`
	}

	var input Input

	if err := c.BodyParser(&input); err != nil {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "Input tidak valid",
		})
	}

	playerID, err := middleware.RequirePlayerID(
		c,
		input.PlayerID,
	)

	if err != nil {
		return err
	}

	token := strings.TrimSpace(input.FCMToken)

	if token == "" {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "FCM token tidak boleh kosong",
		})
	}

	if err := playerService.UpdateFCMToken(playerID, token); err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal memperbarui FCM token",
		})
	}

	return c.JSON(fiber.Map{
		"message": "FCM token berhasil diperbarui",
	})
}

// ============================================================
// LEADERBOARD
// GET /api/leaderboard
// ============================================================

func GetLeaderboard(c *fiber.Ctx) error {
	result, err := playerService.GetLeaderboard()

	if err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal mengambil leaderboard",
		})
	}

	return c.JSON(result)
}

// UpdateCharacter modifies only the authenticated player's character.
// The level requirement is enforced by the server, not PlayerPrefs.
func UpdateCharacter(c *fiber.Ctx) error {
    var input struct { CharacterID int `json:"character_id"` }
    if err := c.BodyParser(&input); err != nil || (input.CharacterID != 1 && input.CharacterID != 2) {
        return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{"message": "Karakter tidak valid"})
    }
    playerID, ok := middleware.AuthenticatedPlayerID(c)
    if !ok { return c.Status(fiber.StatusUnauthorized).JSON(fiber.Map{"message":"Sesi tidak valid"}) }
    locked := errors.New("level belum mencapai 5")
    err := config.DB.Transaction(func(tx *gorm.DB) error {
        var p models.Player
        if err := tx.Clauses(clause.Locking{Strength:"UPDATE"}).First(&p, playerID).Error; err != nil { return err }
        if p.Level < 5 { return locked }
        var character models.Character
        if err := tx.First(&character, input.CharacterID).Error; err != nil { return err }
        return tx.Model(&models.Player{}).Where("id = ?", playerID).Update("character_id", input.CharacterID).Error
    })
    if errors.Is(err, locked) { return c.Status(fiber.StatusForbidden).JSON(fiber.Map{"message":"Ganti karakter tersedia di Level 5!"}) }
    if err != nil { return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{"message":"Gagal mengganti karakter"}) }
    return c.JSON(fiber.Map{"message":"Karakter berhasil diganti", "character_id":input.CharacterID})
}
