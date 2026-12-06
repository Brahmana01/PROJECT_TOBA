package admin

import "testing"

func TestValidateTriviaOptions(t *testing.T) {
	// opt membuat satu opsi jawaban Trivia (teks + penanda benar/salah).
	opt := func(text string, correct bool) adminTriviaOptionInput {
		return adminTriviaOptionInput{OptionText: text, IsCorrect: correct}
	}

	// Pesan error yang dikembalikan oleh validateTriviaOptions.
	const (
		errCount   = "setiap soal wajib memiliki tepat 4 pilihan jawaban"
		errEmpty   = "teks pilihan jawaban tidak boleh kosong"
		errCorrect = "setiap soal wajib memiliki tepat 1 jawaban benar"
	)

	tests := []struct {
		name    string
		options []adminTriviaOptionInput
		wantErr string // kosong ("") berarti input seharusnya valid
	}{
		{
			name: "Empat opsi Trivia valid dengan satu jawaban benar",
			options: []adminTriviaOptionInput{
				opt("A", true), opt("B", false), opt("C", false), opt("D", false),
			},
			wantErr: "",
		},
		{
			name: "Jumlah opsi Trivia kurang dari empat",
			options: []adminTriviaOptionInput{
				opt("A", true), opt("B", false), opt("C", false),
			},
			wantErr: errCount,
		},
		{
			name: "Jumlah opsi Trivia lebih dari empat",
			options: []adminTriviaOptionInput{
				opt("A", true), opt("B", false), opt("C", false), opt("D", false), opt("E", false),
			},
			wantErr: errCount,
		},
		{
			name:    "Daftar opsi Trivia kosong",
			options: []adminTriviaOptionInput{},
			wantErr: errCount,
		},
		{
			name: "Teks opsi Trivia kosong",
			options: []adminTriviaOptionInput{
				opt("A", true), opt("", false), opt("C", false), opt("D", false),
			},
			wantErr: errEmpty,
		},
		{
			name: "Teks opsi Trivia hanya berisi spasi",
			options: []adminTriviaOptionInput{
				opt("A", true), opt("   ", false), opt("C", false), opt("D", false),
			},
			wantErr: errEmpty,
		},
		{
			name: "Tidak ada jawaban benar pada soal Trivia",
			options: []adminTriviaOptionInput{
				opt("A", false), opt("B", false), opt("C", false), opt("D", false),
			},
			wantErr: errCorrect,
		},
		{
			name: "Lebih dari satu jawaban benar pada soal Trivia",
			options: []adminTriviaOptionInput{
				opt("A", true), opt("B", true), opt("C", false), opt("D", false),
			},
			wantErr: errCorrect,
		},
		{
			name: "Teks kosong Trivia diprioritaskan sebelum cek jawaban benar",
			options: []adminTriviaOptionInput{
				opt("A", false), opt("", false), opt("C", false), opt("D", false),
			},
			wantErr: errEmpty,
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			err := validateTriviaOptions(tt.options)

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
