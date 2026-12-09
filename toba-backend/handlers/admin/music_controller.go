package admin

import (
	"fmt"
	"errors"
	"toba-backend/config"
	"toba-backend/models"
	"os"
	"path/filepath"
	"strings"
	"time"

	"github.com/gofiber/fiber/v2"
)

func AdminGetMusicList(c *fiber.Ctx) error {
	uploadDir := "./uploads/music"

	os.MkdirAll(uploadDir, 0755)

	entries, err := os.ReadDir(uploadDir)
	if err != nil {
		return c.JSON([]fiber.Map{})
	}

	var files []fiber.Map

	for _, entry := range entries {
		if !entry.IsDir() {
			info, _ := entry.Info()

			files = append(files, fiber.Map{
				"filename": entry.Name(),
				"url":      "/uploads/music/" + entry.Name(),
				"size":     info.Size(),
				"type":     strings.ToLower(filepath.Ext(entry.Name())),
			})
		}
	}

	if files == nil {
		files = []fiber.Map{}
	}

	return c.JSON(files)
}

func AdminUploadMusic(c *fiber.Ctx) error {
	file, err := c.FormFile("music")
	if err != nil {
		return c.Status(400).JSON(fiber.Map{
			"message": "File tidak ditemukan",
		})
	}

	const maxMusicSize = 100 * 1024 * 1024

	if file.Size > maxMusicSize {
		return c.Status(400).JSON(fiber.Map{
			"message": "Ukuran audio maksimal 100MB",
		})
	}

	ext := strings.ToLower(filepath.Ext(file.Filename))

	allowed := map[string]bool{
		".mp3": true,
		".ogg": true,
		".wav": true,
	}

	if !allowed[ext] {
		return c.Status(400).JSON(fiber.Map{
			"message": "Format file tidak didukung. Gunakan mp3/ogg/wav",
		})
	}

	uploadDir := "./uploads/music"

	os.MkdirAll(uploadDir, 0755)

	filename := fmt.Sprintf(
		"music_%d%s",
		time.Now().UnixNano(),
		ext,
	)

	savePath := filepath.Join(uploadDir, filename)

	if err := c.SaveFile(file, savePath); err != nil {
		return c.Status(500).JSON(fiber.Map{
			"message": "Gagal menyimpan file",
		})
	}

	return c.JSON(fiber.Map{
		"filename": filename,
		"url":      "/uploads/music/" + filename,
	})
}

func AdminDeleteMusic(c *fiber.Ctx) error {
 filename := c.Params("filename")
 if filename == "" || filepath.Base(filename) != filename || strings.ContainsAny(filename, `/\`) || strings.Contains(filename, "..") {
  return c.Status(400).JSON(fiber.Map{"message": "Nama file tidak valid"})
 }
 switch strings.ToLower(filepath.Ext(filename)) {
 case ".mp3", ".ogg", ".wav":
 default:
  return c.Status(400).JSON(fiber.Map{"message":"Format audio tidak valid"})
 }

 musicMutationMu.Lock()
 defer musicMutationMu.Unlock()
 path := filepath.Join("uploads", "music", filename)
 info, err := os.Lstat(path)
 if errors.Is(err, os.ErrNotExist) {
  return c.Status(404).JSON(fiber.Map{"message":"File tidak ditemukan"})
 }
 if err != nil || !info.Mode().IsRegular() {
  return c.Status(500).JSON(fiber.Map{"message":"File audio tidak dapat diakses"})
 }

 // Jika file merupakan BGM aktif, kosongkan pilihan terlebih dahulu.
 // GetActiveMusic akan mengembalikan pilihan kosong dan Unity memakai BGM bawaan.
 cleared := config.DB.Model(&models.GameSetting{}).
  Where("setting_key = ? AND setting_value = ?", activeMusicKey, filename).
  Update("setting_value", "")
 if cleared.Error != nil {
  return c.Status(500).JSON(fiber.Map{"message":"Gagal melepaskan pilihan BGM; file belum dihapus"})
 }
 if err := os.Remove(path); err != nil {
  if cleared.RowsAffected > 0 {
   restore := config.DB.Model(&models.GameSetting{}).
    Where("setting_key = ? AND setting_value = ?", activeMusicKey, "").
    Update("setting_value", filename)
   if restore.Error != nil {
    return c.Status(500).JSON(fiber.Map{"message":"File gagal dihapus dan pilihan BGM belum dapat dipulihkan. Pilih ulang BGM."})
   }
  }
  return c.Status(500).JSON(fiber.Map{"message":"Gagal menghapus file audio di server"})
 }
 return c.JSON(fiber.Map{"message":"File berhasil dihapus", "active_cleared": cleared.RowsAffected > 0})
}
