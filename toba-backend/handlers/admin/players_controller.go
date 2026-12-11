package admin

import (
	"toba-backend/config"
	"toba-backend/models"

	"github.com/gofiber/fiber/v2"
)

func GetAllPlayers(c *fiber.Ctx) error {
	players := make([]models.Player, 0)

	err := config.DB.
		Where("is_active = ?", true).
		Order("created_at DESC").
		Find(&players).
		Error

	if err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal mengambil data pemain",
		})
	}

	return c.JSON(fiber.Map{
		"total":   len(players),
		"players": players,
	})
}
