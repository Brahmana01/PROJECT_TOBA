package auth

import (
	"crypto/rand"
	"encoding/hex"
	"errors"
	"fmt"
	mathrand "math/rand"
	"strings"
	"time"

	"toba-backend/config"
	"toba-backend/models"

	"github.com/gofiber/fiber/v2"
	"golang.org/x/crypto/bcrypt"
	"gorm.io/gorm"
)

// ============================================================
// POST /api/register
// ============================================================
func Register(c *fiber.Ctx) error {
	type RegisterInput struct {
		Name        string `json:"name"`
		Pin         string `json:"pin"`
		CharacterID int    `json:"character_id"`
		DeviceID    string `json:"device_id"`
	}

	input := new(RegisterInput)
	if err := c.BodyParser(input); err != nil {
		return c.Status(400).JSON(fiber.Map{"message": "Input tidak valid"})
	}
	if len(input.Pin) != 6 {
		return c.Status(400).JSON(fiber.Map{"message": "PIN harus 6 digit"})
	}
	if strings.TrimSpace(input.Name) == "" {
		return c.Status(400).JSON(fiber.Map{"message": "Nama tidak boleh kosong"})
	}
	if input.CharacterID <= 0 {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{"message": "Karakter tidak valid"})
	}
	var selectedCharacter models.Character
	if err := config.DB.Select("id").First(&selectedCharacter, input.CharacterID).Error; err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{"message": "Karakter tidak ditemukan"})
		}
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{"message": "Gagal memeriksa karakter"})
	}
	var defaultTitle models.Title
	if err := config.DB.Select("id").First(&defaultTitle, 1).Error; err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{"message": "Gelar awal belum tersedia"})
	}

	pinHash, err := bcrypt.GenerateFromPassword([]byte(input.Pin), bcrypt.DefaultCost)
	if err != nil {
		return c.Status(500).JSON(fiber.Map{"message": "Gagal memproses PIN"})
	}

	var player models.Player
	var token string
	err = config.DB.Transaction(func(tx *gorm.DB) error {
		// Serialize registration identity allocation; do not hold lock while hashing PIN.
		if err := tx.Exec("LOCK TABLE players IN SHARE ROW EXCLUSIVE MODE").Error; err != nil {
			return err
		}
		var maxID uint
		if err := tx.Model(&models.Player{}).Select("COALESCE(MAX(id), 0)").Scan(&maxID).Error; err != nil {
			return err
		}
		userCode := ""
		for i := uint(1); i <= 1000; i++ {
			candidate := fmt.Sprintf("USR%06d", maxID+i)
			var count int64
			if err := tx.Model(&models.Player{}).Where("user_code = ?", candidate).Count(&count).Error; err != nil {
				return err
			}
			if count == 0 {
				userCode = candidate
				break
			}
		}
		if userCode == "" {
			return errors.New("kode pemain tidak tersedia")
		}
		cleanName := strings.ToLower(strings.ReplaceAll(strings.TrimSpace(input.Name), " ", ""))
		username := ""
		startSuffix := mathrand.Intn(9000)
		for i := 0; i < 9000; i++ {
			candidate := fmt.Sprintf("%s%d", cleanName, 1000+(startSuffix+i)%9000)
			var count int64
			if err := tx.Model(&models.Player{}).Where("username = ?", candidate).Count(&count).Error; err != nil {
				return err
			}
			if count == 0 {
				username = candidate
				break
			}
		}
		if username == "" {
			return errors.New("username tidak tersedia")
		}
		player = models.Player{
			UserCode: userCode, Username: username, Name: strings.TrimSpace(input.Name),
			PinHash: string(pinHash), CharacterID: input.CharacterID, TitleID: 1,
			Level: 1, XP: 0, Stars: 0, IsActive: true,
		}
		if err := tx.Create(&player).Error; err != nil {
			return err
		}
		var firstLocation models.Location
		if err := tx.Where("level_order = 1 AND is_active = ?", true).First(&firstLocation).Error; err == nil {
			if err := tx.Create(&models.PlayerLocationProgress{PlayerID: player.ID, LocationID: firstLocation.ID, IsUnlocked: true}).Error; err != nil {
				return err
			}
		} else if !errors.Is(err, gorm.ErrRecordNotFound) {
			return err
		}
		token = generateToken(player.ID)
		return tx.Create(&models.PlayerSession{PlayerID: player.ID, Token: token, DeviceID: input.DeviceID, IsActive: true}).Error
	})
	if err != nil {
		return c.Status(500).JSON(fiber.Map{"message": "Gagal membuat akun"})
	}

	return c.Status(201).JSON(fiber.Map{
		"message": "Akun berhasil dibuat!", "id": player.ID, "user_code": player.UserCode,
		"username": player.Username, "name": player.Name, "level": player.Level,
		"stars": player.Stars, "token": token,
	})
}

// ============================================================
// POST /api/login
// ============================================================
func Login(c *fiber.Ctx) error {
	type LoginInput struct {
		Username string `json:"username"`
		Pin      string `json:"pin"`
		DeviceID string `json:"device_id"`
	}

	input := new(LoginInput)
	if err := c.BodyParser(input); err != nil {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "Input tidak valid",
		})
	}

	input.Username = strings.TrimSpace(input.Username)
	input.Pin = strings.TrimSpace(input.Pin)
	input.DeviceID = strings.TrimSpace(input.DeviceID)

	if input.Username == "" {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "Username wajib diisi",
		})
	}

	if len(input.Pin) != 6 {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
			"message": "PIN harus 6 digit",
		})
	}
	for _, digit := range input.Pin {
		if digit < '0' || digit > '9' {
			return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{
				"message": "PIN harus terdiri dari 6 angka",
			})
		}
	}

	var player models.Player
	err := config.DB.Where("username = ?", input.Username).First(&player).Error
	if errors.Is(err, gorm.ErrRecordNotFound) {
		return c.Status(fiber.StatusUnauthorized).JSON(fiber.Map{
			"message": "Username tidak ditemukan",
		})
	}
	if err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal memeriksa akun. Silakan coba lagi.",
		})
	}

	if err := bcrypt.CompareHashAndPassword([]byte(player.PinHash), []byte(input.Pin)); err != nil {
		if errors.Is(err, bcrypt.ErrMismatchedHashAndPassword) {
			return c.Status(fiber.StatusUnauthorized).JSON(fiber.Map{
				"message": "PIN salah",
			})
		}
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Data autentikasi akun bermasalah",
		})
	}

	if !player.IsActive {
		return c.Status(fiber.StatusForbidden).JSON(fiber.Map{
			"message": "Akun tidak aktif",
		})
	}

	now := time.Now()
	token := generateToken(player.ID)
	session := models.PlayerSession{
		PlayerID:  player.ID,
		Token:     token,
		DeviceID:  input.DeviceID,
		IsActive:  true,
		LastLogin: now,
	}

	// Perbarui waktu login, nonaktifkan sesi lama pada perangkat yang sama,
	// dan buat sesi baru dalam satu transaksi agar tidak setengah berhasil.
	tx := config.DB.Begin()
	if tx.Error != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal memulai proses login",
		})
	}

	player.LastLogin = &now
	if err := tx.Save(&player).Error; err != nil {
		tx.Rollback()
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal memperbarui waktu login",
		})
	}

	if input.DeviceID != "" {
		if err := tx.Model(&models.PlayerSession{}).
			Where("player_id = ? AND device_id = ?", player.ID, input.DeviceID).
			Update("is_active", false).Error; err != nil {
			tx.Rollback()
			return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
				"message": "Gagal memperbarui sesi perangkat",
			})
		}
	}

	if err := tx.Create(&session).Error; err != nil {
		tx.Rollback()
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal membuat sesi login",
		})
	}
	if err := tx.Commit().Error; err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{
			"message": "Gagal menyelesaikan proses login",
		})
	}

	var title models.Title
	_ = config.DB.First(&title, player.TitleID).Error

	return c.JSON(fiber.Map{
		"message":    "Login berhasil!",
		"id":         player.ID,
		"user_code":  player.UserCode,
		"username":   player.Username,
		"name":       player.Name,
		"level":      player.Level,
		"xp":         player.XP,
		"stars":      player.Stars,
		"title_name": title.TitleName,
		"token":      token,
	})
}

// ============================================================
// POST /api/admin/login
// ============================================================
func AdminLogin(c *fiber.Ctx) error {
	var req struct {
		Username string `json:"username"`
		Password string `json:"password"`
	}

	if err := c.BodyParser(&req); err != nil {
		return c.Status(fiber.StatusBadRequest).JSON(fiber.Map{"message": "Request tidak valid"})
	}

	var admin models.Admin
	if err := config.DB.Where("username = ?", req.Username).First(&admin).Error; err != nil {
		return c.Status(fiber.StatusUnauthorized).JSON(fiber.Map{"message": "Username atau password salah"})
	}

	if err := bcrypt.CompareHashAndPassword([]byte(admin.PasswordHash), []byte(req.Password)); err != nil {
		return c.Status(fiber.StatusUnauthorized).JSON(fiber.Map{"message": "Username atau password salah"})
	}

	tokenBytes := make([]byte, 32)
	if _, err := rand.Read(tokenBytes); err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{"message": "Gagal membuat session"})
	}

	token := "adm_" + hex.EncodeToString(tokenBytes)
	config.DB.Model(&models.AdminSession{}).Where("admin_id = ?", admin.ID).Update("is_active", false)

	session := models.AdminSession{AdminID: admin.ID, Token: token, IsActive: true, LastLogin: time.Now()}
	if err := config.DB.Create(&session).Error; err != nil {
		return c.Status(fiber.StatusInternalServerError).JSON(fiber.Map{"message": "Gagal membuat session admin"})
	}

	return c.JSON(fiber.Map{
		"message": "Login admin berhasil", "token": token,
		"admin": fiber.Map{"id": admin.ID, "fullname": admin.Fullname, "username": admin.Username, "role": admin.Role},
	})
}

// ============================================================
// POST /api/logout
// ============================================================
func Logout(c *fiber.Ctx) error {
	token := strings.TrimPrefix(c.Get("Authorization"), "Bearer ")
	if token != "" {
		config.DB.Model(&models.PlayerSession{}).Where("token = ?", token).Update("is_active", false)
	}
	return c.JSON(fiber.Map{"message": "Berhasil keluar"})
}

// ============================================================
// HELPER: Generate token aman (crypto/rand)
// ============================================================
func generateToken(playerID uint) string {
	bytes := make([]byte, 24)
	rand.Read(bytes)
	return fmt.Sprintf("tok_%d_%s", playerID, hex.EncodeToString(bytes))
}
