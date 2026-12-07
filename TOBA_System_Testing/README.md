# TOBA System Testing · Paket awal

Dasar source `Brahmana01/PROJECT_TOBA`, branch `main`, commit `f624524`. Paket ini berisi 13 tes Playwright, 13 tes AltTester/pytest, dan daftar cakupan seluruh 73 skenario. Sebagian skrip menguji satu bagian dari skenario awal dan memakai akhiran A–F. Lihat [CAKUPAN.md](CAKUPAN.md). Hasil aktual diisi setelah pengujian pada lingkungan TOBA.

## 1. Dashboard · PowerShell

1. Ekstrak ZIP, buka PowerShell di folder hasil ekstrak, lalu masuk ke `dashboard`.
2. Nyalakan dashboard, backend, dan database uji. Jika memakai Vite lokal, periksa target proxy `/api` di `toba-admin/vite.config.ts`. Source yang ditinjau memiliki target backend jarak jauh bawaan. Arahkan proxy ke backend uji sebelum menjalankan tes.
3. Siapkan akun admin uji, minimal satu pemain, lokasi uji, serta minimal satu entri untuk bank soal Battle, Achievement, dan Weekly Challenge. Isi `.env` pada komputer penguji. Untuk ST-56A, aktifkan `TOBA_ALLOW_WRITES=1` hanya jika dashboard dan lokasi terhubung ke database khusus pengujian. Kasus tersebut membuat fakta dengan nama unik dan mencoba menghapus fakta yang dibuatnya setelah selesai.
4. Jalankan perintah berikut.

```powershell
cd dashboard
Copy-Item .env.example .env
notepad .env
npm ci
npx playwright install chromium
npm test -- --grep "ST-53"
npm test
```

Untuk melihat nama tes, jalankan `npm test -- --list`. Setelah eksekusi, `npx playwright show-report` membuka laporan HTML. Bukti gambar yang terlampir berada di `test-results/` dan laporan JUnit berada di `evidence/dashboard.xml`.

## 2. Game Android · PowerShell

1. Siapkan build Unity Android khusus pengujian dengan AltTester Unity SDK 2.4.1, lalu instal APK tersebut pada perangkat uji. Arahkan game ke backend/database uji. APK yang pernah dipasang dapat dipakai jika sudah dikemas dengan SDK serta konfigurasi yang sama.
2. Jalankan AltTester Desktop, hubungkan perangkat menggunakan USB debugging, lalu ambil serial dari `adb devices`. Isi nama aplikasi yang tampil di AltTester Desktop pada `TOBA_ALT_APP_NAME`. Untuk koneksi USB dengan server di port 13000, gunakan `adb -s SERIAL_UJI reverse tcp:13000 tcp:13000` dan konfigurasi build agar terhubung ke server melalui port tersebut. Jika instalasi pengujian memakai jaringan, isi host dan port driver sesuai server yang dipakai.
3. Buat akun pemain uji. Beberapa tes merestart aplikasi dan melakukan logout ketika mendapati sesi aktif. Gunakan perangkat dan akun yang memang disiapkan untuk tes.
4. Jalankan perintah berikut dari folder hasil ekstrak.

```powershell
cd game
Copy-Item .env.example .env
notepad .env
py -3 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe -m pytest -k ST_04
.\.venv\Scripts\python.exe -m pytest --junitxml=evidence/game.xml
```

Untuk melihat nama tes, tambahkan `--collect-only` pada perintah pytest. Screenshot PNG dari perangkat berada di `game/evidence/`.

## 3. Bukti dan laporan TA

Gunakan ID kasus yang sama pada nama tes, tabel, dan caption. Screenshot terminal setelah tes selesai menunjukkan status eksekusi. Screenshot dashboard atau APK memperlihatkan keadaan yang diuji. Isi hasil aktual menggunakan observasi pada eksekusi yang sama. `--list` atau `--collect-only` menunjukkan skrip yang ditemukan oleh runner. Status PASS atau FAIL ditetapkan setelah runner benar-benar menjalankan skenario.

| No. | Skenario Pengujian | Hasil yang Diharapkan | Hasil Aktual | Status |
| --- | --- | --- | --- | --- |
| ST-53 | Masuk dengan akun admin uji dari halaman login. | URL mengarah ke halaman dashboard dan judul sambutan tampil. | — | Belum diuji |
| ST-04 | Masuk melalui APK dengan username dan PIN akun pemain uji. | Main Menu terbuka dan menu Profil terlihat. | — | Belum diuji |

Rujukan alat tersedia pada [laporan Playwright](https://playwright.dev/docs/test-reporters) dan [panduan AltTester Unity SDK](https://alttester.com/docs/sdk/latest/home.html).
