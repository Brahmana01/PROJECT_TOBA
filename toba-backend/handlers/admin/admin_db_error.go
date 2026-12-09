package admin

import (
	"errors"
	"log"

	"github.com/gofiber/fiber/v2"
	"github.com/jackc/pgx/v5/pgconn"
)

func adminDBError(c *fiber.Ctx, message string, err error) error {
	log.Printf("admin write: %s: %v", message, err)
	var pgErr *pgconn.PgError
	if errors.As(err, &pgErr) {
		switch pgErr.Code {
		case "23505":
			return c.Status(fiber.StatusConflict).JSON(fiber.Map{"message": message + ": data atau ID sudah digunakan. Periksa data dan sequence database."})
		case "23503":
			return c.Status(fiber.StatusConflict).JSON(fiber.Map{"message": message + ": data terkait tidak tersedia atau masih digunakan."})
		case "23502", "23514", "22001":
			return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{"message": message + ": data tidak memenuhi aturan database."})
		}
	}
	return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{"message": message})
}
