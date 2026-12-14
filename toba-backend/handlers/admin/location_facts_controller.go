package admin

import (
	"errors"
	"strconv"
	"strings"
	"toba-backend/config"
	"toba-backend/models"

	"github.com/gofiber/fiber/v2"
	"gorm.io/gorm"
)

func AdminGetLocationFacts(c *fiber.Ctx) error {
	id, err := strconv.ParseUint(c.Params("id"), 10, 64)
	if err != nil || id == 0 {
		return c.Status(400).JSON(fiber.Map{"message": "ID lokasi tidak valid"})
	}
	facts := []models.LocationFact{}
	if err := config.DB.Where("location_id = ?", uint(id)).Order("id ASC").Find(&facts).Error; err != nil {
		return adminDBError(c, "Gagal mengambil fakta lokasi", err)
	}
	return c.JSON(facts)
}

func AdminCreateLocationFact(c *fiber.Ctx) error {
	id, err := strconv.ParseUint(c.Params("id"), 10, 64)
	if err != nil || id == 0 {
		return c.Status(400).JSON(fiber.Map{"message": "ID lokasi tidak valid"})
	}
	var input struct { Fact string `json:"fact"` }
	if err := c.BodyParser(&input); err != nil {
		return c.Status(400).JSON(fiber.Map{"message": "Input tidak valid"})
	}
	input.Fact = strings.TrimSpace(input.Fact)
	if input.Fact == "" {
		return c.Status(400).JSON(fiber.Map{"message": "Fakta budaya wajib diisi"})
	}
	var location models.Location
	if err := config.DB.Where("id = ? AND deleted_at IS NULL", uint(id)).First(&location).Error; err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return c.Status(404).JSON(fiber.Map{"message": "Lokasi tidak ditemukan"})
		}
		return adminDBError(c, "Gagal memeriksa lokasi", err)
	}
	fact := models.LocationFact{CreatedBy: auditAdminID(c), LocationID: uint(id), Fact: input.Fact}
	if err := config.DB.Create(&fact).Error; err != nil {
		return adminDBError(c, "Gagal membuat fakta lokasi", err)
	}
	return c.Status(201).JSON(fact)
}

func AdminDeleteLocationFact(c *fiber.Ctx) error {
	id, err := strconv.ParseUint(c.Params("id"), 10, 64)
	if err != nil || id == 0 {
		return c.Status(400).JSON(fiber.Map{"message": "ID fakta tidak valid"})
	}
	result := config.DB.Delete(&models.LocationFact{}, uint(id))
	if result.Error != nil {
		return adminDBError(c, "Gagal menghapus fakta lokasi", result.Error)
	}
	if result.RowsAffected == 0 {
		return c.Status(404).JSON(fiber.Map{"message": "Fakta lokasi tidak ditemukan"})
	}
	return c.JSON(fiber.Map{"message": "Fakta berhasil dihapus"})
}

// In-place edit preserves fact identity and relationships.
func AdminUpdateLocationFact(c *fiber.Ctx) error {
    id, err := strconv.ParseUint(c.Params("id"), 10, 64)
    if err != nil || id == 0 {
        return c.Status(400).JSON(fiber.Map{"message": "ID fakta tidak valid"})
    }
    var input struct { Fact string `json:"fact"` }
    if err := c.BodyParser(&input); err != nil {
        return c.Status(400).JSON(fiber.Map{"message": "Input tidak valid"})
    }
    input.Fact = strings.TrimSpace(input.Fact)
    if input.Fact == "" {
        return c.Status(400).JSON(fiber.Map{"message": "Fakta budaya wajib diisi"})
    }
    result := config.DB.Model(&models.LocationFact{}).Where("id = ?", uint(id)).Update("fact", input.Fact)
    if result.Error != nil {
        return adminDBError(c, "Gagal memperbarui fakta lokasi", result.Error)
    }
    if result.RowsAffected == 0 {
        return c.Status(404).JSON(fiber.Map{"message": "Fakta lokasi tidak ditemukan"})
    }
    return c.JSON(fiber.Map{"id": id, "fact": input.Fact, "message": "Fakta berhasil diperbarui"})
}
