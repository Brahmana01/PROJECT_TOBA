# Persiapan skenario ST-02–ST-73

Paket ini berdasarkan source Brahmana01/PROJECT_TOBA main commit f624524. Ini bukan bukti bahwa seluruh skenario telah lulus. Baca CAKUPAN.md untuk bagian parsial dan cakupan aktual. Semua pengujian yang mengubah data wajib memakai database/backend terisolasi; jangan arahkan ke server produksi.

## Android (ST-02 hingga ST-52, ST-67 hingga ST-73)

1. Arahkan BASE_URL dan WS_URL di toba-app\toba\Assets\Scripts\Core\APIManager.cs pada salinan proyek/build pengujian ke server uji. Pastikan versi backend/database sama dengan Vite. Jangan memasukkan token atau PIN asli ke repository.
2. Install AltTester Unity SDK 2.4.1 pada Unity mengikuti dokumentasi resmi, instrument Android Development Build, dan instal di HP uji. Jalankan AltTester Desktop. Untuk USB reverse:
   `adb -s SERIAL_UJI reverse tcp:13000 tcp:13000`
   Di popup AltTester pada build, set server 127.0.0.1, port 13000, lalu restart koneksi. Gunakan nama app yang muncul dan pastikan Connected.
3. Dari root TOBA_System_Testing, install driver lengkap:
   `.\game\.venv\Scripts\python.exe -m pip install -r .\game\requirements.txt`
4. Isi game/.env: serial, nama AltTester, URL API lengkap termasuk /api, user dan PIN 6 digit akun uji. Konfirmasi TOBA_TEST_ENVIRONMENT=1 hanya jika APK dan URL benar-benar mengarah ke backend/database uji. ST-03 membuat dua akun (tidak otomatis dihapus), aktifkan TOBA_ALLOW_ACCOUNT_CREATION=1 hanya pada lingkungan uji.
5. Jalankan per ID: `py -3 .\jalankan.py ST-02`. Setiap kasus dapat dipanggil sendiri; urutan dokumentasi tetap ST-01–73. ST-45–50 memerlukan konten berbeda yang aktif, ST-72 dua HP yang terhubung dan bernama AltTester berbeda. Untuk ST-69/ST-73, pakai USB reverse, perangkat yang hanya menggunakan Wi-Fi (data seluler off), pastikan Wi-Fi awal menyala, dan aktifkan TOBA_ALLOW_NETWORK_TOGGLE=1. Skrip memulihkan Wi-Fi dalam finally.

## Data uji (mulai ST-13)

Salin game/data_uji.example.json menjadi game/data_uji.json. Masukkan data bank soal dari database uji yang disiapkan tim, bukan data produksi. Bentuk jelajah/trivia/battle ialah objek yang memetakan teks pertanyaan persis ke teks jawaban benar persis. Isi semua soal aktif karena soal diacak. location_facts adalah daftar teks fakta lokasi pertama. titles memetakan level target ke nama title. achievement_id adalah ID achievement dengan kondisi lulus lokasi pertama. Challenge actions adalah daftar aksi selector nama objek {"tap":"WordCard_Horas","wait":0.5} atau teks {"tap_text":"Horas","wait":0.5}; konten perlu diatur supaya urutan pilihan sesuai fixture. Untuk mode order/memory/word arrange, indeks bisa berubah akibat shuffle: periksa konfigurasi fixture untuk build uji. Challenge answers adalah payload JSON sesuai DTO di Core/DataModels.cs; bukan sekadar nilai skor. ST-51 menggunakan payload tersebut untuk menguji penilaian backend.

Skenario yang mengonsumsi progres jangan menggunakan satu akun secara membabi buta. Salin database uji/siapkan akun independen:
- ST-16, ST-17, ST-18 dan ST-39/40: akun baru dengan lokasi pertama terbuka, lokasi kedua terkunci. ST-19: akun yang sudah lulus.
- ST-34 dan ST-73: kategori pertama Trivia belum pernah diselesaikan, sehingga 10 benar bernilai 100 XP. ST-35/36: akun mendekati ambang level/title dan kategori pertama belum dimainkan. ST-37: akun level 5.
- ST-41: achievement belum diklaim. ST-43–52: akun dengan challenge yang benar, belum selesai. Sesi challenge aktif berlaku dua jam; gunakan akun baru jika mode sesi lama berbeda.
- ST-26–33: dua akun uji berbeda untuk jalur API (isi TOBA_PLAYER2_USER/PIN); jangan ada pemain lain di matchmaking server uji.
- ST-68: akun dengan progres lokasi yang sudah selesai.
- ST-67: kredensial admin uji di game/.env; mengubah sementara nama lokasi pertama lalu mengembalikannya. Bukan tes klik form admin.

## Dashboard (ST-53–ST-66)

Dari root:
```powershell
Copy-Item .\dashboard\.env.example .\dashboard\.env
notepad .\dashboard\.env
cd dashboard
npm ci
npx playwright install chromium
cd ..
```
Jika .env lama masih valid, salin file itu saja dan tambah variabel dari .env.example yang belum ada. Jalankan Vite, backend, database uji, arahkan proxy /api di toba-admin/vite.config.ts ke backend uji. Isi lokasi, admin, password di .env. TOBA_ALLOW_WRITES=1 hanya untuk server uji; beberapa test membuat/mengubah data dan mencoba memulihkan/menghapusnya. ST-62 memerlukan TOBA_CHALLENGE_PAYLOAD berupa JSON objek sesuai API. ST-66 membutuhkan path file audio uji valid.
```powershell
py -3 .\jalankan.py ST-53
```

## Bukti

Semua perintah menggunakan root paket. Folder bukti/ST-xx/<waktu> terpisah. Untuk membuka laporan HTML dashboard: dari folder dashboard, `npx playwright show-report "..\bukti\ST-53\FOLDER_WAKTU\html"`. Screenshot APK di folder bukti yang sama, dashboard di attachments dan HTML. Bila subtes parsial lulus, beri status sesuai cakupan; jangan tulis PASS seluruh skenario awal. Bila SKIP karena prasyarat atau suite gagal dimuat, catat belum diuji/terblokir dan perbaiki setup. Uji ulang jika data awal tidak cocok.

Dokumentasi: https://alttester.com/docs/sdk/2.4.1/pages/get-started.html dan https://playwright.dev/docs/test-reporters .
