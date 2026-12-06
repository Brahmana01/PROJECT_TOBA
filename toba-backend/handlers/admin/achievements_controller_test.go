package admin

import "testing"

func TestValidateAchievementInput(t *testing.T) {
	// Pesan yang dikembalikan oleh validateAchievementInput (kosong = valid).
	const (
		msgRequired = "Nama dan deskripsi achievement wajib diisi"
		msgType     = "Tipe kondisi achievement tidak didukung"
		msgValue    = "Nilai kondisi harus lebih dari 0 dan reward tidak boleh negatif"
	)

	tests := []struct {
		name           string
		achName        string
		description    string
		conditionType  string
		conditionValue int
		rewardXP       int
		rewardStars    int
		want           string
	}{
		{"Input achievement valid", "Pendaki Pertama", "Selesaikan satu lokasi", "LOCATION", 1, 100, 5, ""},
		{"Tipe kondisi huruf kecil diterima", "Naik Level", "Capai level 5", "level", 5, 50, 1, ""},
		{"Tipe kondisi dengan spasi diterima", "Kolektor XP", "Kumpulkan XP", "  xp  ", 1000, 0, 2, ""},
		{"Reward nol diterima", "Bintang Awal", "Kumpulkan bintang", "STAR", 3, 0, 0, ""},
		{"Nama achievement kosong", "", "Deskripsi", "LEVEL", 1, 10, 1, msgRequired},
		{"Nama achievement hanya berisi spasi", "   ", "Deskripsi", "LEVEL", 1, 10, 1, msgRequired},
		{"Deskripsi achievement kosong", "Nama", "", "LEVEL", 1, 10, 1, msgRequired},
		{"Tipe kondisi tidak didukung", "Nama", "Deskripsi", "TERBANG", 1, 10, 1, msgType},
		{"Tipe kondisi kosong", "Nama", "Deskripsi", "", 1, 10, 1, msgType},
		{"Nilai kondisi nol", "Nama", "Deskripsi", "LEVEL", 0, 10, 1, msgValue},
		{"Nilai kondisi negatif", "Nama", "Deskripsi", "LEVEL", -1, 10, 1, msgValue},
		{"Reward XP negatif", "Nama", "Deskripsi", "LEVEL", 1, -10, 1, msgValue},
		{"Reward bintang negatif", "Nama", "Deskripsi", "LEVEL", 1, 10, -1, msgValue},
		{"Nama kosong diprioritaskan sebelum tipe kondisi", "", "Deskripsi", "TERBANG", 1, 10, 1, msgRequired},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			got := validateAchievementInput(
				tt.achName, tt.description, tt.conditionType,
				tt.conditionValue, tt.rewardXP, tt.rewardStars,
			)
			if got != tt.want {
				t.Errorf("validateAchievementInput() = %q; harapan %q", got, tt.want)
			}
		})
	}
}
