package admin

import "testing"

func TestValidateBattleQuestionInput(t *testing.T) {
	// opt membuat satu opsi jawaban Battle (teks + penanda benar/salah).
	opt := func(text string, correct bool) battleOptionInput {
		return battleOptionInput{OptionText: text, IsCorrect: correct}
	}

	// fourOptions menghasilkan empat opsi valid (satu jawaban benar).
	fourOptions := func() []battleOptionInput {
		return []battleOptionInput{
			opt("A", true), opt("B", false), opt("C", false), opt("D", false),
		}
	}

	// Pesan error yang dikembalikan oleh validateBattleQuestionInput.
	const (
		errRequired = "pertanyaan dan penjelasan wajib diisi"
		errCount    = "setiap soal Battle wajib memiliki tepat 4 opsi"
		errEmpty    = "seluruh teks opsi wajib diisi"
		errCorrect  = "setiap soal Battle wajib memiliki tepat 1 jawaban benar"
	)

	tests := []struct {
		name            string
		input           battleQuestionInput
		wantErr         string // kosong ("") berarti input seharusnya valid
		wantQuestion    string // jika diisi: pertanyaan setelah dirapikan
		wantExplanation string // jika diisi: penjelasan setelah dirapikan
		wantOptionText  string // jika diisi: teks opsi pertama setelah dirapikan
	}{
		{
			name: "Input soal Battle valid dengan empat opsi",
			input: battleQuestionInput{
				Question: "Apa nama alat musik tradisional Batak?", Explanation: "Gondang adalah alat musik Batak.",
				Options: fourOptions(),
			},
		},
		{
			name: "Pertanyaan Battle kosong",
			input: battleQuestionInput{
				Question: "", Explanation: "Penjelasan", Options: fourOptions(),
			},
			wantErr: errRequired,
		},
		{
			name: "Pertanyaan Battle hanya berisi spasi",
			input: battleQuestionInput{
				Question: "   ", Explanation: "Penjelasan", Options: fourOptions(),
			},
			wantErr: errRequired,
		},
		{
			name: "Penjelasan Battle kosong",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "", Options: fourOptions(),
			},
			wantErr: errRequired,
		},
		{
			name: "Jumlah opsi Battle kurang dari empat",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "Penjelasan",
				Options: []battleOptionInput{opt("A", true), opt("B", false), opt("C", false)},
			},
			wantErr: errCount,
		},
		{
			name: "Jumlah opsi Battle lebih dari empat",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "Penjelasan",
				Options: []battleOptionInput{
					opt("A", true), opt("B", false), opt("C", false), opt("D", false), opt("E", false),
				},
			},
			wantErr: errCount,
		},
		{
			name: "Teks opsi Battle kosong",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "Penjelasan",
				Options: []battleOptionInput{opt("A", true), opt("", false), opt("C", false), opt("D", false)},
			},
			wantErr: errEmpty,
		},
		{
			name: "Teks opsi Battle hanya berisi spasi",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "Penjelasan",
				Options: []battleOptionInput{opt("A", true), opt("   ", false), opt("C", false), opt("D", false)},
			},
			wantErr: errEmpty,
		},
		{
			name: "Tidak ada jawaban benar pada soal Battle",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "Penjelasan",
				Options: []battleOptionInput{opt("A", false), opt("B", false), opt("C", false), opt("D", false)},
			},
			wantErr: errCorrect,
		},
		{
			name: "Lebih dari satu jawaban benar pada soal Battle",
			input: battleQuestionInput{
				Question: "Pertanyaan", Explanation: "Penjelasan",
				Options: []battleOptionInput{opt("A", true), opt("B", true), opt("C", false), opt("D", false)},
			},
			wantErr: errCorrect,
		},
		{
			name: "Pertanyaan kosong diprioritaskan sebelum cek opsi",
			input: battleQuestionInput{
				Question: "", Explanation: "Penjelasan",
				Options: []battleOptionInput{opt("A", true), opt("B", false), opt("C", false)},
			},
			wantErr: errRequired,
		},
		{
			name: "Spasi di awal dan akhir teks dirapikan",
			input: battleQuestionInput{
				Question: "  Apa nama alat musik?  ", Explanation: "  Gondang adalah alat musik.  ",
				Options: []battleOptionInput{opt("  Gondang  ", true), opt("B", false), opt("C", false), opt("D", false)},
			},
			wantQuestion:    "Apa nama alat musik?",
			wantExplanation: "Gondang adalah alat musik.",
			wantOptionText:  "Gondang",
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			// Fungsi menerima pointer dan merapikan isinya, jadi pakai salinan.
			input := tt.input
			err := validateBattleQuestionInput(&input)

			if tt.wantErr != "" {
				if err == nil {
					t.Fatalf("diharapkan error %q, tetapi tidak ada error", tt.wantErr)
				}
				if err.Error() != tt.wantErr {
					t.Errorf("pesan error = %q; harapan %q", err.Error(), tt.wantErr)
				}
				return
			}

			if err != nil {
				t.Fatalf("tidak diharapkan error, tetapi dapat %q", err.Error())
			}
			if tt.wantQuestion != "" && input.Question != tt.wantQuestion {
				t.Errorf("pertanyaan = %q; harapan %q", input.Question, tt.wantQuestion)
			}
			if tt.wantExplanation != "" && input.Explanation != tt.wantExplanation {
				t.Errorf("penjelasan = %q; harapan %q", input.Explanation, tt.wantExplanation)
			}
			if tt.wantOptionText != "" && input.Options[0].OptionText != tt.wantOptionText {
				t.Errorf("teks opsi pertama = %q; harapan %q", input.Options[0].OptionText, tt.wantOptionText)
			}
		})
	}
}
