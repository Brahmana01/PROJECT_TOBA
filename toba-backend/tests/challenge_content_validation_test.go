package tests

import (
	"testing"
	"toba-backend/services/challenge"
)

func TestChallengeContentValidation(t *testing.T) {
	cases := []struct {
		name, game, data string
		invalid          bool
	}{
		{"MATCHING_Valid", "MATCHING", `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, false},
		{"GUESS_IMAGE_Valid", "GUESS_IMAGE", `{"questions":[{"image":"a.png","answer":"A","options":["A","B","C","D"]}]}`, false},
		{"WORD_ARRANGE_Valid", "WORD_ARRANGE", `{"words":[{"scrambled":"BA","answer":"AB","hint":"hint"}]}`, false},
		{"MEMORY_CARD_Valid", "MEMORY_CARD", `{"cards":[{"id":"a","label":"A"},{"id":"b","label":"B"}]}`, false},
		{"ORDER_Valid", "ORDER", `{"question":"Urutkan","correct_order":["A","B"]}`, false},
		{"CATEGORIZE_Valid", "CATEGORIZE", `{"categories":[{"name":"A","items":["a","b"]},{"name":"B","items":["c","d"]}]}`, false},
		{"MATCHING_1_Pairs", "MATCHING", `{"pairs":[{"batak":"A0","indo":"B0"}]}`, true},
		{"MATCHING_2_Pairs", "MATCHING", `{"pairs":[{"batak":"A0","indo":"B0"},{"batak":"A1","indo":"B1"}]}`, false},
		{"MATCHING_8_Pairs", "MATCHING", `{"pairs":[{"batak":"A0","indo":"B0"},{"batak":"A1","indo":"B1"},{"batak":"A2","indo":"B2"},{"batak":"A3","indo":"B3"},{"batak":"A4","indo":"B4"},{"batak":"A5","indo":"B5"},{"batak":"A6","indo":"B6"},{"batak":"A7","indo":"B7"}]}`, false},
		{"MATCHING_9_Pairs", "MATCHING", `{"pairs":[{"batak":"A0","indo":"B0"},{"batak":"A1","indo":"B1"},{"batak":"A2","indo":"B2"},{"batak":"A3","indo":"B3"},{"batak":"A4","indo":"B4"},{"batak":"A5","indo":"B5"},{"batak":"A6","indo":"B6"},{"batak":"A7","indo":"B7"},{"batak":"A8","indo":"B8"}]}`, true},
		{"MATCHING_Duplicate", "MATCHING", `{"pairs":[{"batak":"A","indo":"X"},{"batak":" a ","indo":"Y"}]}`, true},
		{"MATCHING_EmptyWord", "MATCHING", `{"pairs":[{"batak":"","indo":"X"},{"batak":"B","indo":"Y"}]}`, true},
		{"GUESS_IMAGE_ThreeOptions", "GUESS_IMAGE", `{"questions":[{"image":"a","answer":"A","options":["A","B","C"]}]}`, true},
		{"GUESS_IMAGE_UnknownAnswer", "GUESS_IMAGE", `{"questions":[{"image":"a","answer":"Z","options":["A","B","C","D"]}]}`, true},
		{"WORD_ARRANGE_DifferentLetters", "WORD_ARRANGE", `{"words":[{"scrambled":"AC","answer":"AB"}]}`, true},
		{"MEMORY_CARD_DuplicateID", "MEMORY_CARD", `{"cards":[{"id":"a","label":"A"},{"id":"a","label":"B"}]}`, true},
		{"ORDER_Duplicate", "ORDER", `{"question":"Q","correct_order":["A","A"]}`, true},
		{"CATEGORIZE_ThreeItems", "CATEGORIZE", `{"categories":[{"name":"A","items":["a"]},{"name":"B","items":["b","c"]}]}`, true},
		{"Unsupported", "UNKNOWN", `{}`, true},
		{"MalformedJSON", "MATCHING", `{`, true}, {"EmptyJSON", "MATCHING", "", true},
	}
	for _, c := range cases {
		t.Run(c.name, func(t *testing.T) {
			err := challenge.ValidateChallengeContent(c.game, c.data)
			if (err != nil) != c.invalid {
				t.Fatalf("expected rejection=%v, got %v", c.invalid, err)
			}
			t.Logf("error=%v", err)
		})
	}
}
