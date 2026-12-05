package admin

import "github.com/gofiber/fiber/v2"

func auditAdminID(c *fiber.Ctx) *uint {
	id, ok := c.Locals("admin_id").(uint)
	if !ok || id == 0 {
		return nil
	}
	return &id
}
