package config

import (
	"fmt"
	"log"
	"os"
	"toba-backend/models"

	"github.com/joho/godotenv"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/logger"
)

var DB *gorm.DB

func ConnectDatabase() {
	err := godotenv.Load()
	if err != nil {
		log.Println("File .env tidak ditemukan, menggunakan environment variable sistem")
	}

	dsn := fmt.Sprintf(
		"host=%s user=%s password=%s dbname=%s port=%s sslmode=disable TimeZone=Asia/Jakarta",
		os.Getenv("DB_HOST"),
		os.Getenv("DB_USER"),
		os.Getenv("DB_PASSWORD"),
		os.Getenv("DB_NAME"),
		os.Getenv("DB_PORT"),
	)

	db, err := gorm.Open(postgres.Open(dsn), &gorm.Config{
		Logger: logger.Default.LogMode(logger.Info),
		// ERD constraints are managed by the versioned startup migration.
		DisableForeignKeyConstraintWhenMigrating: true,
	})
	if err != nil {
		log.Fatal("Gagal koneksi ke database: ", err)
	}

	DB = db
	log.Println("✅ Database terkoneksi!")

	// Serialize startup migrations, create/update all 30 models, then apply
	// the ERD constraints atomically before starting the API or running seed.
	if err := migrateDatabase(db); err != nil {
		log.Fatal("Gagal melakukan migrasi database: ", err)
	}
	log.Println("✅ Auto migrate dan migrasi ERD selesai!")
}

func autoMigrate(tx *gorm.DB) error {
	return tx.AutoMigrate(
		&models.Character{},
		&models.Title{},
		&models.Admin{},
		&models.AdminSession{},
		&models.Player{},
		&models.PlayerSession{},
		&models.Location{},
		&models.LocationFact{},
		&models.LocationQuestion{},
		&models.LocationQuestionOption{},
		&models.PlayerLocationProgress{},
		&models.TriviaCategory{},
		&models.TriviaQuestion{},
		&models.TriviaQuestionOption{},
		&models.PlayerTriviaHistory{},
		&models.PlayerTriviaAnswer{},
		&models.BattleQuestion{},
		&models.BattleQuestionOption{},
		&models.BattleRoom{},
		&models.BattleRoomQuestion{},
		&models.BattleAnswer{},
		&models.GalleryCard{},
		&models.PlayerGalleryCard{},
		&models.Achievement{},
		&models.PlayerAchievement{},
		&models.GameSetting{},
		&models.WeeklyChallenge{},
		&models.PlayerChallengeProgress{},
		&models.WeeklyChallengeSession{},
		&models.QuizSession{},
	)
}
