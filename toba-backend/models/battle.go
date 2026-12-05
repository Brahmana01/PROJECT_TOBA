package models

import "time"

type BattleQuestion struct {
	CreatedBy   *uint                  `gorm:"column:created_by" json:"-"`
	UpdatedBy   *uint                  `gorm:"column:updated_by" json:"-"`
	ID          uint                   `gorm:"primaryKey" json:"id"`
	Question    string                 `json:"question"`
	Explanation string                 `json:"explanation"`
	IsActive    bool                   `json:"is_active"`
	Options     []BattleQuestionOption `gorm:"foreignKey:QuestionID;references:ID" json:"options"`
	CreatedAt   time.Time              `json:"created_at"`
	UpdatedAt   time.Time              `json:"updated_at"`

	RoomQuestions []BattleRoomQuestion `gorm:"foreignKey:QuestionID;references:ID" json:"-"`
	Answers       []BattleAnswer       `gorm:"foreignKey:QuestionID;references:ID" json:"-"`
}

type BattleQuestionOption struct {
	ID         uint   `gorm:"primaryKey" json:"id"`
	QuestionID uint   `gorm:"not null" json:"question_id"`
	OptionText string `json:"option_text"`
	IsCorrect  bool   `json:"is_correct"`

	Question BattleQuestion `gorm:"foreignKey:QuestionID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type BattleRoom struct {
	ID               uint       `gorm:"primaryKey" json:"id"`
	RoomCode         string     `gorm:"not null" json:"room_code"`
	HostPlayerID     uint       `gorm:"not null" json:"host_player_id"`
	GuestPlayerID    *uint      `json:"guest_player_id,omitempty"`
	WinnerPlayerID   *uint      `json:"winner_player_id,omitempty"`
	Status           string     `json:"status"`
	CreatedAt        time.Time  `json:"created_at"`
	StartedAt        *time.Time `json:"started_at,omitempty"`
	FinishedAt       *time.Time `json:"finished_at,omitempty"`
	ExpiredAt        *time.Time `json:"expired_at,omitempty"`
	IsBot            bool       `gorm:"not null;default:false" json:"is_bot"`
	BotName          string     `gorm:"size:80" json:"bot_name,omitempty"`
	BotLevel         int        `gorm:"not null;default:0" json:"bot_level"`
	BotScore         int        `gorm:"not null;default:0" json:"bot_score"`
	BotAnsweredCount int        `gorm:"not null;default:0" json:"bot_answered_count"`
	FinishReason     string     `gorm:"size:24" json:"finish_reason,omitempty"`

	HostPlayer   Player               `gorm:"foreignKey:HostPlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	GuestPlayer  *Player              `gorm:"foreignKey:GuestPlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	WinnerPlayer *Player              `gorm:"foreignKey:WinnerPlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Questions    []BattleRoomQuestion `gorm:"foreignKey:RoomID;references:ID" json:"-"`
	Answers      []BattleAnswer       `gorm:"foreignKey:RoomID;references:ID" json:"-"`
}

type BattleRoomQuestion struct {
	ID            uint `gorm:"primaryKey" json:"id"`
	RoomID        uint `gorm:"not null" json:"room_id"`
	QuestionID    uint `gorm:"not null" json:"question_id"`
	QuestionOrder int  `gorm:"not null" json:"question_order"`

	Room     BattleRoom     `gorm:"foreignKey:RoomID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Question BattleQuestion `gorm:"foreignKey:QuestionID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type BattleAnswer struct {
	ID               uint      `gorm:"primaryKey" json:"id"`
	RoomID           uint      `gorm:"not null" json:"room_id"`
	PlayerID         uint      `gorm:"not null" json:"player_id"`
	QuestionID       uint      `gorm:"not null" json:"question_id"`
	SelectedOptionID *uint     `json:"selected_option_id"`
	IsCorrect        bool      `json:"is_correct"`
	AnsweredAt       time.Time `json:"answered_at"`

	Room     BattleRoom     `gorm:"foreignKey:RoomID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Player   Player         `gorm:"foreignKey:PlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Question BattleQuestion `gorm:"foreignKey:QuestionID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}
