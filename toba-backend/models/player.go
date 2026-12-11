package models

import "time"

type Player struct {
	ID          uint       `gorm:"primaryKey" json:"id"`
	UserCode    string     `gorm:"not null" json:"user_code"`
	Username    string     `gorm:"not null" json:"username"`
	Name        string     `json:"name"`
	PinHash     string     `json:"-"`
	CharacterID int        `gorm:"not null" json:"character_id"`
	TitleID     int        `gorm:"not null" json:"title_id"`
	Level       int        `json:"level"`
	XP          int        `json:"xp"`
	Stars       int        `json:"stars"`
	IsActive    bool       `json:"is_active"`
	IsPremium   bool       `gorm:"not null;default:false" json:"is_premium"`
	LastLogin   *time.Time `json:"last_login,omitempty"`
	CreatedAt   time.Time  `json:"created_at"`
	UpdatedAt   time.Time  `json:"updated_at"`
	FCMToken    string     `gorm:"column:fcm_token" json:"fcm_token,omitempty"`

	// Associations are hidden from JSON to preserve the existing API response shape.
	Character               Character                 `gorm:"foreignKey:CharacterID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Title                   Title                     `gorm:"foreignKey:TitleID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	Sessions                []PlayerSession           `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	LocationProgresses      []PlayerLocationProgress  `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	GalleryCards            []PlayerGalleryCard       `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	TriviaHistories         []PlayerTriviaHistory     `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	HostedBattleRooms       []BattleRoom              `gorm:"foreignKey:HostPlayerID;references:ID" json:"-"`
	JoinedBattleRooms       []BattleRoom              `gorm:"foreignKey:GuestPlayerID;references:ID" json:"-"`
	WonBattleRooms          []BattleRoom              `gorm:"foreignKey:WinnerPlayerID;references:ID" json:"-"`
	BattleAnswers           []BattleAnswer            `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	Achievements            []PlayerAchievement       `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	ChallengeProgresses     []PlayerChallengeProgress `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	WeeklyChallengeSessions []WeeklyChallengeSession  `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
	QuizSessions            []QuizSession             `gorm:"foreignKey:PlayerID;references:ID" json:"-"`
}

type PlayerSession struct {
	ID         uint       `gorm:"primaryKey" json:"id"`
	PlayerID   uint       `gorm:"not null" json:"player_id"`
	Token      string     `gorm:"not null" json:"token"`
	DeviceName string     `json:"device_name"`
	DeviceID   string     `json:"device_id"`
	IsActive   bool       `json:"is_active"`
	LastLogin  time.Time  `json:"last_login"`
	ExpiredAt  *time.Time `json:"expired_at,omitempty"`
	CreatedAt  time.Time  `json:"created_at"`

	Player Player `gorm:"foreignKey:PlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}
