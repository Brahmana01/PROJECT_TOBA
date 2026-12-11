package admin

import (
	"strconv"

	"toba-backend/config"
	"toba-backend/models"

	"github.com/gofiber/fiber/v2"
)

type UpdatePremiumRequest struct {
	IsPremium *bool `json:"is_premium"`
}

func AdminUpdatePlayerPremium(c *fiber.Ctx) error {
	playerID, err := strconv.ParseUint(
		c.Params("id"), 10, 32,
	)

	if err != nil || playerID == 0 {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "Player ID tidak valid",
		})
	}

	var req UpdatePremiumRequest

	if err := c.BodyParser(&req); err != nil {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "Request tidak valid",
		})
	}

	if req.IsPremium == nil {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "Status premium wajib diisi",
		})
	}

	result := config.DB.
		Model(&models.Player{}).
		Where("id = ?", playerID).
		Update("is_premium", *req.IsPremium)

	if result.Error != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal memperbarui status premium",
		})
	}

	if result.RowsAffected == 0 {
		return c.Status(fiber.StatusNotFound).JSON(fiber.Map{
			"message": "Pemain tidak ditemukan",
		})
	}

	message := "Premium berhasil dinonaktifkan"

	if *req.IsPremium {
		message = "Premium berhasil diaktifkan"
	}

	return c.JSON(fiber.Map{
		"message":    message,
		"player_id":  playerID,
		"is_premium": *req.IsPremium,
	})
}
