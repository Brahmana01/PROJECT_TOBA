package admin

import (
 "errors"
 "os"
 "path/filepath"
 "strings"
 "sync"
 "toba-backend/config"
 "toba-backend/models"
 "github.com/gofiber/fiber/v2"
 "gorm.io/gorm"
 "gorm.io/gorm/clause"
)

const activeMusicKey = "bgm_main"

var musicMutationMu sync.Mutex

func validMusicFile(name string) bool {
 if name == "" || filepath.Base(name) != name || strings.ContainsAny(name, `/\`) || strings.Contains(name, "..") { return false }
 switch strings.ToLower(filepath.Ext(name)) { case ".mp3", ".ogg", ".wav": default: return false }
 info, err := os.Stat(filepath.Join("uploads", "music", name))
 return err == nil && info.Mode().IsRegular()
}

func GetActiveMusic(c *fiber.Ctx) error {
 c.Set("Cache-Control", "no-store")
 var setting models.GameSetting
 err := config.DB.Where("setting_key = ?", activeMusicKey).First(&setting).Error
 if errors.Is(err, gorm.ErrRecordNotFound) { return c.JSON(fiber.Map{"filename":"", "url":""}) }
 if err != nil { return c.Status(500).JSON(fiber.Map{"message":"Gagal membaca BGM"}) }
 if !validMusicFile(setting.SettingValue) { return c.JSON(fiber.Map{"filename":"", "url":""}) }
 return c.JSON(fiber.Map{"filename":setting.SettingValue, "url":"/uploads/music/"+setting.SettingValue})
}

func AdminSetActiveMusic(c *fiber.Ctx) error {
 musicMutationMu.Lock()
 defer musicMutationMu.Unlock()
 var input struct { Filename string `json:"filename"` }
 if err := c.BodyParser(&input); err != nil || !validMusicFile(input.Filename) { return c.Status(400).JSON(fiber.Map{"message":"File audio tidak valid atau tidak ditemukan"}) }
 setting := models.GameSetting{SettingKey:activeMusicKey, SettingValue:input.Filename, Description:"Backsound utama game", UpdatedBy:auditAdminID(c)}
 if err := config.DB.Clauses(clause.OnConflict{Columns:[]clause.Column{{Name:"setting_key"}}, DoUpdates:clause.AssignmentColumns([]string{"setting_value","updated_by","updated_at"})}).Create(&setting).Error; err != nil { return c.Status(500).JSON(fiber.Map{"message":"Gagal menyimpan BGM"}) }
 return GetActiveMusic(c)
}
