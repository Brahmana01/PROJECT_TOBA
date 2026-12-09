package admin

import (
	"net/http/httptest"
	"strings"
	"testing"

	"github.com/gofiber/fiber/v2"
)

func TestAdminCRUDInvalidIDs(t *testing.T) {
	tests := []struct {
		name string
		handler fiber.Handler
	}{
		{"location", AdminDeleteLocation},
		{"fact", AdminDeleteLocationFact},
		{"jelajah", AdminDeleteLocationQuestion},
		{"trivia", AdminDeleteTriviaQuestion},
		{"battle", AdminDeleteBattleQuestion},
	}
	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			app := fiber.New()
			app.Delete("/:id", tc.handler)
			res, err := app.Test(httptest.NewRequest("DELETE", "/invalid", nil))
			if err != nil { t.Fatal(err) }
			defer res.Body.Close()
			if res.StatusCode != 400 { t.Fatalf("expected 400, got %d", res.StatusCode) }
		})
	}
}

func TestAdminCreateRejectsEmptyFact(t *testing.T) {
	app := fiber.New()
	app.Post("/:id", AdminCreateLocationFact)
	req := httptest.NewRequest("POST", "/1", strings.NewReader(`{"fact":"   "}`))
	req.Header.Set("Content-Type", "application/json")
	res, err := app.Test(req)
	if err != nil { t.Fatal(err) }
	defer res.Body.Close()
	if res.StatusCode != 400 { t.Fatalf("expected 400, got %d", res.StatusCode) }
}
