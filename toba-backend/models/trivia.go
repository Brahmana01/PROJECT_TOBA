package models

import "time"

type TriviaCategory struct {
	CreatedBy       *uint      `gorm:"column:created_by" json:"-"`
	UpdatedBy       *uint      `gorm:"column:updated_by" json:"-"`
	ID              uint       `gorm:"primaryKey" json:"id"`
	Name            string     `json:"name"`
	Description     string     `json:"description"`
	QuestionCount   int        `json:"question_count"`
	MinimumQuestion int        `json:"minimum_question"`
	DisplayOrder    int        `json:"display_order"`
	IsActive        bool       `json:"is_active"`
	DeletedAt       *time.Time `json:"deleted_at,omitempty"`
	CreatedAt       time.Time  `json:"created_at"`
	UpdatedAt       time.Time  `json:"updated_at"`

	Questions []TriviaQuestion      `gorm:"foreignKey:CategoryID;references:ID" json:"-"`
	Histories []PlayerTriviaHistory `gorm:"foreignKey:CategoryID;references:ID" json:"-"`
}

type TriviaQuestion struct {
	CreatedBy   *uint                  `gorm:"column:created_by" json:"-"`
	UpdatedBy   *uint                  `gorm:"column:updated_by" json:"-"`
	ID          uint                   `gorm:"primaryKey" json:"id"`
	CategoryID  uint                   `gorm:"not null" json:"category_id"`
	Question    string                 `json:"question"`
	Explanation string                 `json:"explanation"`
	IsActive    bool                   `json:"is_active"`
	Options     []TriviaQuestionOption `gorm:"foreignKey:QuestionID;references:ID" json:"options"`
	CreatedAt   time.Time              `json:"created_at"`
	UpdatedAt   time.Time              `json:"updated_at"`

	Category TriviaCategory       `gorm:"foreignKey:CategoryID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Answers  []PlayerTriviaAnswer `gorm:"foreignKey:QuestionID;references:ID" json:"-"`
}

type TriviaQuestionOption struct {
	ID         uint   `gorm:"primaryKey" json:"id"`
	QuestionID uint   `gorm:"not null" json:"question_id"`
	OptionText string `json:"option_text"`
	IsCorrect  bool   `json:"is_correct"`

	Question TriviaQuestion `gorm:"foreignKey:QuestionID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type PlayerTriviaHistory struct {
	QuizSessionID *uint     `json:"-"`
	ID            uint      `gorm:"primaryKey" json:"id"`
	PlayerID      uint      `gorm:"not null" json:"player_id"`
	CategoryID    uint      `gorm:"not null" json:"category_id"`
	Score         int       `json:"score"`
	CorrectAnswer int       `json:"correct_answer"`
	WrongAnswer   int       `json:"wrong_answer"`
	XPEarned      int       `json:"xp_earned"`
	StarsEarned   int       `json:"stars_earned"`
	PlayedAt      time.Time `json:"played_at"`

	Player   Player               `gorm:"foreignKey:PlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Category TriviaCategory       `gorm:"foreignKey:CategoryID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Answers  []PlayerTriviaAnswer `gorm:"foreignKey:HistoryID;references:ID" json:"-"`
}

type PlayerTriviaAnswer struct {
	ID               uint      `gorm:"primaryKey" json:"id"`
	HistoryID        uint      `gorm:"not null" json:"history_id"`
	QuestionID       uint      `gorm:"not null" json:"question_id"`
	SelectedOptionID *uint     `json:"selected_option_id"`
	IsCorrect        bool      `json:"is_correct"`
	AnsweredAt       time.Time `json:"answered_at"`

	History  PlayerTriviaHistory `gorm:"foreignKey:HistoryID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Question TriviaQuestion      `gorm:"foreignKey:QuestionID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type GameSetting struct {
	UpdatedBy    *uint     `gorm:"column:updated_by" json:"-"`
	ID           uint      `gorm:"primaryKey" json:"id"`
	SettingKey   string    `gorm:"unique" json:"setting_key"`
	SettingValue string    `json:"setting_value"`
	Description  string    `json:"description"`
	UpdatedAt    time.Time `json:"updated_at"`
}
