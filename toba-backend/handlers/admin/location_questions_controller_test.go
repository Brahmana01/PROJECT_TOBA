package admin

import "testing"

func TestValidateFourOptions(t *testing.T) {
	// opt membuat satu opsi jawaban (teks + penanda benar/salah).
	opt := func(text string, correct bool) adminLocationOptionInput {
		return adminLocationOptionInput{OptionText: text, IsCorrect: correct}
	}

	// Pesan error yang dikembalikan oleh validateFourOptions.
	const (
		errCount   = "setiap soal wajib memiliki tepat 4 pilihan jawaban"
		errEmpty   = "teks pilihan jawaban tidak boleh kosong"
		errCorrect = "setiap soal wajib memiliki tepat 1 jawaban benar"
	)

	tests := []struct {
		name    string
		options []adminLocationOptionInput
		wantErr string // kosong ("") berarti input seharusnya valid
	}{
		{
			name: "Empat opsi valid dengan satu jawaban benar",
			options: []adminLocationOptionInput{
				opt("A", true), opt("B", false), opt("C", false), opt("D", false),
			},
			wantErr: "",
		},
		{
			name: "Jumlah opsi kurang dari empat",
			options: []adminLocationOptionInput{
				opt("A", true), opt("B", false), opt("C", false),
			},
			wantErr: errCount,
		},
		{
			name: "Jumlah opsi lebih dari empat",
			options: []adminLocationOptionInput{
				opt("A", true), opt("B", false), opt("C", false), opt("D", false), opt("E", false),
			},
			wantErr: errCount,
		},
		{
			name:    "Daftar opsi kosong",
			options: []adminLocationOptionInput{},
			wantErr: errCount,
		},
		{
			name: "Teks opsi kosong",
			options: []adminLocationOptionInput{
				opt("A", true), opt("", false), opt("C", false), opt("D", false),
			},
			wantErr: errEmpty,
		},
		{
			name: "Teks opsi hanya berisi spasi",
			options: []adminLocationOptionInput{
				opt("A", true), opt("   ", false), opt("C", false), opt("D", false),
			},
			wantErr: errEmpty,
		},
		{
			name: "Tidak ada jawaban benar",
			options: []adminLocationOptionInput{
				opt("A", false), opt("B", false), opt("C", false), opt("D", false),
			},
			wantErr: errCorrect,
		},
		{
			name: "Lebih dari satu jawaban benar",
			options: []adminLocationOptionInput{
				opt("A", true), opt("B", true), opt("C", false), opt("D", false),
			},
			wantErr: errCorrect,
		},
		{
			name: "Teks kosong diprioritaskan sebelum cek jawaban benar",
			options: []adminLocationOptionInput{
				opt("A", false), opt("", false), opt("C", false), opt("D", false),
			},
			wantErr: errEmpty,
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			err := validateFourOptions(tt.options)

			if tt.wantErr == "" {
				if err != nil {
					t.Errorf("tidak diharapkan error, tetapi dapat %q", err.Error())
				}
				return
			}

			if err == nil {
				t.Fatalf("diharapkan error %q, tetapi tidak ada error", tt.wantErr)
			}
			if err.Error() != tt.wantErr {
				t.Errorf("pesan error = %q; harapan %q", err.Error(), tt.wantErr)
			}
		})
	}
}
