package models

import "time"

type GalleryCard struct {
	CreatedBy   *uint     `gorm:"column:created_by" json:"-"`
	UpdatedBy   *uint     `gorm:"column:updated_by" json:"-"`
	ID          uint      `gorm:"primaryKey" json:"id"`
	LocationID  uint      `gorm:"not null" json:"location_id"`
	Title       string    `json:"title"`
	Image       string    `json:"image"`
	Description string    `json:"description"`
	CreatedAt   time.Time `json:"created_at"`

	Location    Location            `gorm:"foreignKey:LocationID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
	PlayerCards []PlayerGalleryCard `gorm:"foreignKey:GalleryCardID;references:ID" json:"-"`
}

type PlayerGalleryCard struct {
	ID            uint        `gorm:"primaryKey" json:"id"`
	PlayerID      uint        `gorm:"not null" json:"player_id"`
	GalleryCardID uint        `gorm:"not null" json:"gallery_card_id"`
	ObtainedAt    time.Time   `json:"obtained_at"`
	Card          GalleryCard `gorm:"foreignKey:GalleryCardID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"card"`

	Player Player `gorm:"foreignKey:PlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type Achievement struct {
	CreatedBy      *uint     `gorm:"column:created_by" json:"-"`
	UpdatedBy      *uint     `gorm:"column:updated_by" json:"-"`
	ID             uint      `gorm:"primaryKey" json:"id"`
	Name           string    `json:"name"`
	Description    string    `json:"description"`
	Icon           string    `json:"icon"`
	ConditionType  string    `json:"condition_type"`
	ConditionValue int       `json:"condition_value"`
	RewardXP       int       `json:"reward_xp"`
	RewardStars    int       `json:"reward_stars"`
	IsActive       bool      `json:"is_active"`
	CreatedAt      time.Time `json:"created_at"`

	PlayerAchievements []PlayerAchievement `gorm:"foreignKey:AchievementID;references:ID" json:"-"`
}

type PlayerAchievement struct {
	ID            uint        `gorm:"primaryKey" json:"id"`
	PlayerID      uint        `gorm:"not null" json:"player_id"`
	AchievementID uint        `gorm:"not null" json:"achievement_id"`
	Claimed       bool        `json:"claimed"`
	ObtainedAt    time.Time   `json:"obtained_at"`
	ClaimedAt     *time.Time  `json:"claimed_at,omitempty"`
	Achievement   Achievement `gorm:"foreignKey:AchievementID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"achievement"`

	Player Player `gorm:"foreignKey:PlayerID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}

type LeaderboardEntry struct {
	ID          uint   `json:"id"`
	Name        string `json:"name"`
	Username    string `json:"username"`
	Level       int    `json:"level"`
	Stars       int    `json:"stars"`
	XP          int    `json:"xp"`
	TitleName   string `json:"title_name"`
	CharacterID int    `json:"character_id"`
	Rank        int    `json:"rank"`
}

type Admin struct {
	ID           uint      `gorm:"primaryKey" json:"id"`
	Fullname     string    `json:"fullname"`
	Username     string    `gorm:"unique" json:"username"`
	PasswordHash string    `json:"-"`
	Role         string    `json:"role"`
	CreatedAt    time.Time `json:"created_at"`
	UpdatedAt    time.Time `json:"updated_at"`

	Sessions []AdminSession `gorm:"foreignKey:AdminID;references:ID" json:"-"`
}

type AdminSession struct {
	ID        uint      `gorm:"primaryKey" json:"id"`
	AdminID   uint      `gorm:"not null" json:"admin_id"`
	Token     string    `gorm:"uniqueIndex" json:"-"`
	IsActive  bool      `json:"is_active"`
	LastLogin time.Time `json:"last_login"`
	CreatedAt time.Time `json:"created_at"`

	Admin Admin `gorm:"foreignKey:AdminID;references:ID;constraint:OnUpdate:CASCADE,OnDelete:RESTRICT" json:"-"`
}
