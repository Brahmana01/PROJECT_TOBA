package admin

import (
	"encoding/json"
	"io"
	"net/http/httptest"
	"testing"

	"github.com/gofiber/fiber/v2"
)

func TestAdminInputValidation(t *testing.T) {
	// Bagian 1: parseUint (helpers.go) mengubah teks ID menjadi angka.
	// Teks yang tidak bisa dibaca menghasilkan 0.
	parseTests := []struct {
		name  string
		input string
		want  uint
	}{
		{"ID angka valid", "5", 5},
		{"ID angka besar", "123456", 123456},
		{"ID bernilai nol", "0", 0},
		{"ID bukan angka", "abc", 0},
		{"ID kosong", "", 0},
		{"ID bernilai negatif", "-5", 0},
		{"ID diawali angka diikuti huruf", "12abc", 12},
	}

	for _, tt := range parseTests {
		t.Run(tt.name, func(t *testing.T) {
			got := parseUint(tt.input)
			if got != tt.want {
				t.Errorf("parseUint(%q) = %d; harapan %d", tt.input, got, tt.want)
			}
		})
	}

	// Bagian 2: handler admin menolak ID yang tidak valid sebelum menyentuh
	// database, sehingga bisa diuji lewat request simulasi.
	app := fiber.New()
	app.Get("/locations/:id/questions", AdminGetLocationQuestions)
	app.Put("/battle-questions/:id", AdminUpdateBattleQuestion)
	app.Delete("/battle-questions/:id", AdminDeleteBattleQuestion)
	app.Delete("/trivia-questions/:id", AdminDeleteTriviaQuestion)
	app.Get("/trivia-categories/:id/questions", AdminGetTriviaQuestions)

	idTests := []struct {
		name        string
		method      string
		path        string
		wantMessage string
	}{
		{"ID lokasi soal Jelajah bukan angka", "GET", "/locations/abc/questions", "ID lokasi tidak valid"},
		{"ID soal Battle bukan angka", "PUT", "/battle-questions/abc", "ID soal tidak valid"},
		{"ID soal Battle bernilai nol", "DELETE", "/battle-questions/0", "ID soal tidak valid"},
		{"ID soal Trivia bernilai negatif", "DELETE", "/trivia-questions/-1", "ID soal tidak valid"},
		{"ID kategori Trivia bukan angka", "GET", "/trivia-categories/abc/questions", "ID kategori tidak valid"},
		{"ID soal melebihi batas angka", "DELETE", "/battle-questions/99999999999999999999", "ID soal tidak valid"},
	}

	for _, tt := range idTests {
		t.Run(tt.name, func(t *testing.T) {
			req := httptest.NewRequest(tt.method, tt.path, nil)

			resp, err := app.Test(req)
			if err != nil {
				t.Fatalf("request gagal dijalankan: %v", err)
			}
			defer resp.Body.Close()

			if resp.StatusCode != 400 {
				t.Errorf("status = %d; harapan 400", resp.StatusCode)
			}

			raw, err := io.ReadAll(resp.Body)
			if err != nil {
				t.Fatalf("gagal membaca response: %v", err)
			}
			var body map[string]interface{}
			if err := json.Unmarshal(raw, &body); err != nil {
				t.Fatalf("response bukan JSON valid: %v (isi: %s)", err, raw)
			}
			message, _ := body["message"].(string)
			if message != tt.wantMessage {
				t.Errorf("message = %q; harapan %q", message, tt.wantMessage)
			}
		})
	}
}
