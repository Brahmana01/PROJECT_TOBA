package models

import "time"

type Location struct {
	CreatedBy      *uint      `gorm:"column:created_by" json:"-"`
	UpdatedBy      *uint      `gorm:"column:updated_by" json:"-"`
	ID             uint       `gorm:"primaryKey" json:"id"`
	Name           string     `json:"name"`
	Description    string     `json:"description"`
	Image          string     `json:"image"`
	RewardXP       int        `json:"reward_xp"`
	RewardStars    int        `json:"reward_stars"`
	QuestionCount  int        `json:"question_count"`
	MinimumCorrect int        `json:"minimum_correct"`
	LevelOrder     int        `gorm:"unique" json:"level_order"`
	IsActive       bool       `json:"is_active"`
	DeletedAt      *time.Time `json:"deleted_at,omitempty"`
	CreatedAt      time.Time  `json:"created_at"`
	UpdatedAt      time.Time  `json:"updated_at"`

	Facts        []LocationFact           `gorm:"foreignKey:LocationID;references:ID" json:"-"`
	Questions    []LocationQuestion       `gorm:"foreignKey:LocationID;references:ID" json:"-"`
	Progresses   []PlayerLocationProgress `gorm:"foreignKey:LocationID;references:ID" json:"-"`
	GalleryCards []GalleryCard            `gorm:"foreignKey:LocationID;references:ID" json:"-"`
}

type LocationFact struct {
	CreatedBy  *uint     `gorm:"column:created_by" json:"-"`
	ID         uint      `gorm:"primaryKey" json:"id"`
	LocationID uint      `gorm:"not null" json:"location_id"`
	Fact       string    `json:"fact"`
	CreatedAt  time.Time `json:"created_at"`

	Location Location `gorm:"foreignKey:LocationID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type LocationQuestion struct {
	CreatedBy   *uint                    `gorm:"column:created_by" json:"-"`
	UpdatedBy   *uint                    `gorm:"column:updated_by" json:"-"`
	ID          uint                     `gorm:"primaryKey" json:"id"`
	LocationID  uint                     `gorm:"not null" json:"location_id"`
	Question    string                   `json:"question"`
	Explanation string                   `json:"explanation"`
	IsActive    bool                     `json:"is_active"`
	Options     []LocationQuestionOption `gorm:"foreignKey:QuestionID;references:ID" json:"options"`

	Location Location `gorm:"foreignKey:LocationID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type LocationQuestionOption struct {
	ID         uint   `gorm:"primaryKey" json:"id"`
	QuestionID uint   `gorm:"not null" json:"question_id"`
	OptionText string `json:"option_text"`
	IsCorrect  bool   `json:"is_correct"`

	Question LocationQuestion `gorm:"foreignKey:QuestionID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type PlayerLocationProgress struct {
	ID            uint       `gorm:"primaryKey" json:"id"`
	PlayerID      uint       `gorm:"not null" json:"player_id"`
	LocationID    uint       `gorm:"not null" json:"location_id"`
	AttemptCount  int        `json:"attempt_count"`
	Score         int        `json:"score"`
	BestScore     int        `json:"best_score"`
	CorrectAnswer int        `json:"correct_answer"`
	WrongAnswer   int        `json:"wrong_answer"`
	XPEarned      int        `json:"xp_earned"`
	StarsEarned   int        `json:"stars_earned"`
	IsUnlocked    bool       `json:"is_unlocked"`
	IsCompleted   bool       `json:"is_completed"`
	CompletedAt   *time.Time `json:"completed_at,omitempty"`
	CreatedAt     time.Time  `json:"created_at"`
	UpdatedAt     time.Time  `json:"updated_at"`

	Player   Player   `gorm:"foreignKey:PlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Location Location `gorm:"foreignKey:LocationID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}
