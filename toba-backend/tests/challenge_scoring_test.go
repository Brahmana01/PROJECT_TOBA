package tests

import (
	"testing"
	"toba-backend/services/challenge"
)

func TestChallengeScoring(t *testing.T) {
	cases := []struct {
		name, game, key, answers string
		score, total             int
	}{
		{"MatchingCorrect", "MATCHING", `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, 2, 2},
		{"MatchingWrong", "MATCHING", `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, `{"pairs":[{"batak":"A","indo":"Y"},{"batak":"B","indo":"X"}]}`, 0, 2},
		{"MatchingDuplicate", "MATCHING", `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"X"}]}`, -1, 0},
		{"GuessCorrect", "GUESS_IMAGE", `[{"answer":"A","options":["A","B","C","D"]}]`, `{"answers":[{"question_index":0,"selected_option":"A"}]}`, 1, 1},
		{"GuessWrong", "GUESS_IMAGE", `[{"answer":"A","options":["A","B","C","D"]}]`, `{"answers":[{"question_index":0,"selected_option":"B"}]}`, 0, 1},
		{"GuessUnknown", "GUESS_IMAGE", `[{"answer":"A","options":["A","B","C","D"]}]`, `{"answers":[{"question_index":0,"selected_option":"Z"}]}`, -1, 0},
		{"WordCorrect", "WORD_ARRANGE", `["AB"]`, `{"answers":[{"question_index":0,"answer":" a b "}]}`, 1, 1},
		{"WordWrong", "WORD_ARRANGE", `["AB"]`, `{"answers":[{"question_index":0,"answer":"BA"}]}`, 0, 1},
		{"WordMissing", "WORD_ARRANGE", `["AB"]`, `{"answers":[]}`, -1, 0},
		{"OrderCorrect", "ORDER", `["A","B"]`, `{"ordered_items":["A","B"]}`, 1, 1},
		{"OrderWrong", "ORDER", `["A","B"]`, `{"ordered_items":["B","A"]}`, 0, 1},
		{"OrderDuplicate", "ORDER", `["A","B"]`, `{"ordered_items":["A","A"]}`, -1, 0},
		{"MemoryCorrect", "MEMORY_CARD", `{"pairs":[{"first_card_id":"a","second_card_id":"b"},{"first_card_id":"c","second_card_id":"d"}]}`, `{"matches":[{"first_card_id":"b","second_card_id":"a"},{"first_card_id":"c","second_card_id":"d"}]}`, 2, 2},
		{"MemoryWrong", "MEMORY_CARD", `{"pairs":[{"first_card_id":"a","second_card_id":"b"},{"first_card_id":"c","second_card_id":"d"}]}`, `{"matches":[{"first_card_id":"a","second_card_id":"c"},{"first_card_id":"b","second_card_id":"d"}]}`, 0, 2},
		{"MemoryReuse", "MEMORY_CARD", `{"pairs":[{"first_card_id":"a","second_card_id":"b"},{"first_card_id":"c","second_card_id":"d"}]}`, `{"matches":[{"first_card_id":"a","second_card_id":"b"},{"first_card_id":"a","second_card_id":"d"}]}`, -1, 0},
		{"CategorizeCorrect", "CATEGORIZE", `{"a":"A","b":"A","c":"B","d":"B"}`, `{"assignments":[{"item":"a","category":"A"},{"item":"b","category":"A"},{"item":"c","category":"B"},{"item":"d","category":"B"}]}`, 4, 4},
		{"CategorizePartial", "CATEGORIZE", `{"a":"A","b":"A","c":"B","d":"B"}`, `{"assignments":[{"item":"a","category":"A"},{"item":"b","category":"B"},{"item":"c","category":"B"},{"item":"d","category":"B"}]}`, 3, 4},
		{"CategorizeUnknown", "CATEGORIZE", `{"a":"A","b":"A","c":"B","d":"B"}`, `{"assignments":[{"item":"a","category":"Z"},{"item":"b","category":"A"},{"item":"c","category":"B"},{"item":"d","category":"B"}]}`, -1, 0},
	}
	for _, c := range cases {
		t.Run(c.name, func(t *testing.T) {
			score, total, err := challenge.ScoreChallengeAnswers(c.game, c.key, c.answers)
			if c.score < 0 {
				if err == nil {
					t.Fatal("expected rejection")
				}
				t.Log(err)
				return
			}
			if err != nil || score != c.score || total != c.total {
				t.Fatalf("got %d/%d err=%v, want %d/%d", score, total, err, c.score, c.total)
			}
			t.Logf("score=%d/%d", score, total)
		})
	}
}
