package routes

import (
	"toba-backend/middleware"

	"github.com/gofiber/fiber/v2"
)

func RegisterRoutes(
	app *fiber.App,
	api fiber.Router,
	authLimiter fiber.Handler,
) {
	RegisterPublicRoutes(api, authLimiter)

	adminAuth := api.Group("/admin", middleware.AdminAuthMiddleware)
	RegisterAdminRoutes(adminAuth)

	auth := api.Group("/", middleware.AuthMiddleware)

	RegisterPlayerRoutes(auth)
	RegisterLocationRoutes(auth)
	RegisterTriviaRoutes(auth)
	RegisterBattleRoutes(auth)
	RegisterChallengeRoutes(auth)

	RegisterWSRoutes(app)
	RegisterStaticRoutes(app)
}
