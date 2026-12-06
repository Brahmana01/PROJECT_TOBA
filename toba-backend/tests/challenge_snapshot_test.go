package tests

import (
	"encoding/json"
	"reflect"
	"sort"
	"testing"
	"toba-backend/services/challenge"
)

func TestChallengeSnapshot(t *testing.T) {
	cases := []struct {
		game, data, key string
		fields          []string
	}{
		{"MATCHING", `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, `{"pairs":[{"batak":"A","indo":"X"},{"batak":"B","indo":"Y"}]}`, []string{"batak_words", "indo_words"}},
		{"GUESS_IMAGE", `{"questions":[{"image":"a.png","answer":"A","options":["A","B","C","D"]}]}`, `[{"answer":"A","options":["A","B","C","D"]}]`, []string{"questions"}},
		{"WORD_ARRANGE", `{"words":[{"scrambled":"BA","answer":"AB","hint":"hint"}]}`, `["AB"]`, []string{"words"}},
		{"MEMORY_CARD", `{"cards":[{"id":"a","label":"A"},{"id":"b","label":"B"}]}`, "", []string{"cards"}},
		{"ORDER", `{"question":"Urutkan","correct_order":["A","B"]}`, `["A","B"]`, []string{"question", "items"}},
		{"CATEGORIZE", `{"categories":[{"name":"A","items":["a","b"]},{"name":"B","items":["c","d"]}]}`, `{"a":"A","b":"A","c":"B","d":"B"}`, []string{"categories", "items"}},
	}
	for _, c := range cases {
		t.Run(c.game, func(t *testing.T) {
			pub, key, err := challenge.BuildChallengeSnapshot(c.game, c.data)
			if err != nil {
				t.Fatal(err)
			}
			var m map[string]json.RawMessage
			if err = json.Unmarshal([]byte(pub), &m); err != nil {
				t.Fatal(err)
			}
			if len(m) != len(c.fields) {
				t.Fatalf("unexpected public fields: %s", pub)
			}
			for _, f := range c.fields {
				if _, ok := m[f]; !ok {
					t.Fatalf("missing %s", f)
				}
			}
			if c.key != "" {
				var a, b interface{}
				if json.Unmarshal([]byte(key), &a) != nil || json.Unmarshal([]byte(c.key), &b) != nil || !reflect.DeepEqual(a, b) {
					t.Fatalf("wrong key: %s", key)
				}
			}
			checkList := func(raw json.RawMessage, want []string) {
				t.Helper()
				var got []string
				if json.Unmarshal(raw, &got) != nil {
					t.Fatal("invalid list")
				}
				sort.Strings(got)
				sort.Strings(want)
				if !reflect.DeepEqual(got, want) {
					t.Fatalf("got %v want %v", got, want)
				}
			}
			switch c.game {
			case "MATCHING":
				checkList(m["batak_words"], []string{"A", "B"})
				checkList(m["indo_words"], []string{"X", "Y"})
			case "GUESS_IMAGE":
				var qs []map[string]json.RawMessage
				if json.Unmarshal(m["questions"], &qs) != nil || len(qs) != 1 || len(qs[0]) != 2 || string(qs[0]["image"]) != `"a.png"` {
					t.Fatalf("bad public questions: %s", pub)
				}
				checkList(qs[0]["options"], []string{"A", "B", "C", "D"})
			case "WORD_ARRANGE":
				var ws []map[string]string
				if json.Unmarshal(m["words"], &ws) != nil || len(ws) != 1 || !reflect.DeepEqual(ws[0], map[string]string{"scrambled": "BA", "hint": "hint"}) {
					t.Fatalf("bad public words: %s", pub)
				}
			case "ORDER":
				checkList(m["items"], []string{"A", "B"})
				if string(m["question"]) != `"Urutkan"` {
					t.Fatal("question changed")
				}
			case "CATEGORIZE":
				checkList(m["items"], []string{"a", "b", "c", "d"})
				var cats []map[string]string
				if json.Unmarshal(m["categories"], &cats) != nil || !reflect.DeepEqual(cats, []map[string]string{{"name": "A"}, {"name": "B"}}) {
					t.Fatal("bad categories")
				}
			case "MEMORY_CARD":
				var cards []struct{ ID, Label string }
				var k struct {
					Pairs []struct {
						First  string `json:"first_card_id"`
						Second string `json:"second_card_id"`
					}
				}
				if json.Unmarshal(m["cards"], &cards) != nil || json.Unmarshal([]byte(key), &k) != nil || len(cards) != 4 || len(k.Pairs) != 2 {
					t.Fatal("bad deck/key")
				}
				ids := map[string]string{}
				for _, card := range cards {
					if card.ID == "" || ids[card.ID] != "" {
						t.Fatal("duplicate/empty ID")
					}
					ids[card.ID] = card.Label
				}
				used := map[string]bool{}
				for _, pair := range k.Pairs {
					if pair.First == pair.Second || used[pair.First] || used[pair.Second] || ids[pair.First] == "" || ids[pair.First] != ids[pair.Second] {
						t.Fatal("invalid pair")
					}
					used[pair.First] = true
					used[pair.Second] = true
				}
			}
			t.Log("public content and private key verified")
		})
	}
	t.Run("InvalidContent", func(t *testing.T) {
		a, b, e := challenge.BuildChallengeSnapshot("MATCHING", `{}`)
		if e == nil || a != "" || b != "" {
			t.Fatal("invalid content accepted")
		}
	})
}
