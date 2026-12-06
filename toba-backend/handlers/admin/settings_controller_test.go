package admin

import (
	"encoding/json"
	"io"
	"net/http/httptest"
	"strings"
	"testing"

	"github.com/gofiber/fiber/v2"
)

// Pengujian ini memanggil AdminUpdateSetting lewat request simulasi (tanpa server
// sungguhan). Hanya skenario yang ditolak SEBELUM menyentuh database yang diuji,
// sehingga tidak membutuhkan koneksi database.
func TestAdminUpdateSettingValidation(t *testing.T) {
	app := fiber.New()
	app.Put("/settings/:key", AdminUpdateSetting)

	const (
		msgLocked = "Setting ini dikunci karena merupakan aturan inti gameplay TOBA"
		msgEmpty  = "Nilai setting tidak boleh kosong"
		msgNumber = "Nilai harus berupa bilangan bulat lebih dari 0"
		msgInput  = "Input tidak valid"
	)

	tests := []struct {
		name        string
		key         string
		body        string
		wantStatus  int
		wantMessage string
	}{
		{"Setting jumlah soal Jelajah dikunci", "quiz_question_count", `{"value":"20"}`, 409, msgLocked},
		{"Setting jumlah soal Trivia dikunci", "trivia_question_count", `{"value":"20"}`, 409, msgLocked},
		{"Setting minimal jawaban benar dikunci", "min_correct_to_pass", `{"value":"3"}`, 409, msgLocked},
		{"Setting jumlah soal Battle dikunci", "battle_question_count", `{"value":"20"}`, 409, msgLocked},
		{"Setting bank soal Battle dikunci", "battle_bank_question_count", `{"value":"50"}`, 409, msgLocked},
		{"Setting XP per level dikunci", "xp_per_level", `{"value":"100"}`, 409, msgLocked},
		{"Alias lama jumlah soal Jelajah dikunci", "location_question_count", `{"value":"20"}`, 409, msgLocked},
		{"Setting dikunci ditolak sebelum nilai diperiksa", "quiz_question_count", `{"value":""}`, 409, msgLocked},
		{"Nilai setting kosong", "quiz_time_limit", `{"value":""}`, 400, msgEmpty},
		{"Nilai setting hanya berisi spasi", "quiz_time_limit", `{"value":"   "}`, 400, msgEmpty},
		{"Batas waktu kuis bukan angka", "quiz_time_limit", `{"value":"abc"}`, 400, msgNumber},
		{"Batas waktu kuis bernilai nol", "quiz_time_limit", `{"value":"0"}`, 400, msgNumber},
		{"Batas waktu kuis bernilai negatif", "quiz_time_limit", `{"value":"-5"}`, 400, msgNumber},
		{"Waktu per soal Battle berupa desimal", "battle_time_per_question", `{"value":"1.5"}`, 400, msgNumber},
		{"Batas waktu matchmaking bukan angka", "matchmaking_timeout", `{"value":"cepat"}`, 400, msgNumber},
		{"Body request bukan JSON valid", "quiz_time_limit", `{`, 400, msgInput},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			req := httptest.NewRequest("PUT", "/settings/"+tt.key, strings.NewReader(tt.body))
			req.Header.Set("Content-Type", "application/json")

			resp, err := app.Test(req)
			if err != nil {
				t.Fatalf("request gagal dijalankan: %v", err)
			}
			defer resp.Body.Close()

			if resp.StatusCode != tt.wantStatus {
				t.Errorf("status = %d; harapan %d", resp.StatusCode, tt.wantStatus)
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

			// Untuk setting yang dikunci, response juga harus menyebut key-nya.
			if tt.wantStatus == 409 {
				settingKey, _ := body["setting_key"].(string)
				if settingKey != tt.key {
					t.Errorf("setting_key = %q; harapan %q", settingKey, tt.key)
				}
			}
		})
	}
}
