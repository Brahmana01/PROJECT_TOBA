# Cakupan dan batasan ST-01–ST-73
Satu ID = satu perintah. PASS pada subtes parsial bukan PASS untuk seluruh baris asli. SKIP berarti belum diuji. Semua hasil aktual menunggu eksekusi.

## A. Pengujian Autentikasi dan Akun Pemain

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-01 | Menjalankan aplikasi TOBA | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-02 | Memilih karakter Ucok atau Butet | game | PARSIAL — Pemilihan pada form, bukan penerapan setelah registrasi. |
| ST-03 | Melakukan registrasi pemain baru | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-04 | Melakukan login pemain | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-05 | Melakukan login dengan PIN salah | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-06 | Menjalankan kembali aplikasi dengan sesi aktif | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-07 | Melakukan logout | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-08 | Login akun yang sama pada perangkat berbeda | game | PARSIAL — Dua device_id API, belum dua HP. |

## B. Pengujian Main Menu dan Navigasi

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-09 | Membuka Main Menu | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-10 | Mengakses enam menu utama | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-11 | Memeriksa informasi pemain pada Main Menu | game | PARSIAL — UI dan data profil/XP, karakter via state. |

## C. Pengujian Gameplay Jelajah Budaya

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-12 | Membuka peta Jelajah | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-13 | Memilih lokasi Jelajah | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-14 | Memulai permainan Jelajah | game | PARSIAL — Jumlah dan tampilan awal; pengacakan belum diuji. |
| ST-15 | Menjawab soal Jelajah | game | PARSIAL — Empat opsi dan penilaian terhadap kunci uji independen pada satu soal. |
| ST-16 | Menyelesaikan kuis Jelajah | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-17 | Memperoleh minimal 6 jawaban benar | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-18 | Memperoleh kurang dari 6 jawaban benar | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-19 | Mengulangi permainan Jelajah | game | PARSIAL — Replay lokasi pertama tanpa reward tambahan; akun sudah lulus. |

## D. Pengujian Gameplay Trivia Budaya

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-20 | Membuka menu Trivia | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-21 | Memilih kategori Trivia | game | PARSIAL — Jumlah dan tampilan awal kategori; pengacakan belum diuji. |
| ST-22 | Menjawab soal Trivia | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-23 | Menyelesaikan permainan Trivia | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-24 | Menyelesaikan Trivia berulang kali | game | PARSIAL — XP dan bintang replay; best score belum dicek langsung. |

## E. Pengujian Battle Quiz

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-25 | Membuat room Battle | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-26 | Bergabung menggunakan kode room | game | PARSIAL — API dua akun, bukan UI dua perangkat. |
| ST-27 | Menjalankan matchmaking | game | PARSIAL — API matchmaking dua akun. |
| ST-28 | Memulai pertandingan Battle | game | PARSIAL — API soal kedua akun. |
| ST-29 | Menjawab soal Battle | game | PARSIAL — API penilaian jawaban uji. |
| ST-30 | Menjalankan pertandingan realtime | game | PARSIAL — Kesamaan data skor HTTP, bukan realtime WebSocket dua HP. |
| ST-31 | Menyelesaikan pertandingan | game | PARSIAL — API hasil 10-0. |
| ST-32 | Memutuskan koneksi salah satu pemain | game | PARSIAL — API disconnect, bukan putus jaringan fisik. |
| ST-33 | Menjalankan Battle melawan Bot | game | PARSIAL — API bot. |

## F. Pengujian Player Progression dan Fitur Sosial

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-34 | Mendapatkan XP dari permainan | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-35 | Mengumpulkan XP hingga 500 | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-36 | Mencapai level tertentu | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-37 | Mencapai Level 5 | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-38 | Membuka Profil pemain | game | PARSIAL — Identitas, title, level, XP dan state karakter; bintang/progres UI belum diperiksa lengkap. |
| ST-39 | Menyelesaikan lokasi pertama kali | game | PARSIAL — Kepemilikan kartu via API setelah APK lulus. |
| ST-40 | Memenuhi syarat Achievement | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-41 | Mengklaim Achievement | game | PARSIAL — Klaim melalui API dua kali. |
| ST-42 | Membuka Leaderboard | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |

## G. Pengujian Weekly Challenge

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-43 | Membuka Weekly Challenge | game | PARSIAL — Satu challenge aktif dan tombol (implementasi sumber tidak memiliki daftar). |
| ST-44 | Memulai Weekly Challenge | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-45 | Memainkan mode Matching | game | PARSIAL — Tap sesuai konten uji, cek selesai dan reward; butuh fixture. |
| ST-46 | Memainkan mode Guess Image | game | PARSIAL — Tap sesuai konten uji, cek selesai dan reward; butuh fixture. |
| ST-47 | Memainkan mode Word Arrange | game | PARSIAL — Tap sesuai konten uji, cek selesai dan reward; butuh fixture. |
| ST-48 | Memainkan mode Memory Card | game | PARSIAL — Tap sesuai konten uji, cek selesai dan reward; butuh fixture. |
| ST-49 | Memainkan mode Order | game | PARSIAL — Tap sesuai konten uji, cek selesai dan reward; butuh fixture. |
| ST-50 | Memainkan mode Categorize | game | PARSIAL — Tap sesuai konten uji, cek selesai dan reward; butuh fixture. |
| ST-51 | Menyelesaikan Weekly Challenge | game | PARSIAL — Skor dan reward via API; belum tampilan hasil. |
| ST-52 | Melanjutkan sesi Weekly Challenge | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |

## H. Pengujian Admin Dashboard

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-53 | Login Admin | dashboard | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-54 | Membuka Dashboard | dashboard | PARSIAL — Tiga ringkasan angka dashboard. |
| ST-55 | Mengelola data Locations | dashboard | PARSIAL — UI baca dan CRUD API. |
| ST-56 | Mengelola Location Facts | dashboard | PARSIAL — Tambah dan hapus fakta UI; edit fakta tidak ada di source. |
| ST-57 | Mengelola soal Jelajah | dashboard | PARSIAL — UI baca dan CRUD API. |
| ST-58 | Mengelola kategori dan soal Trivia | dashboard | PARSIAL — UI 5 kategori dan CRUD soal API. |
| ST-59 | Mengelola soal Battle | dashboard | PARSIAL — UI baca dan CRUD API. |
| ST-60 | Mengelola Achievement | dashboard | PARSIAL — UI baca dan CRUD API. |
| ST-61 | Mengelola Gallery | dashboard | PARSIAL — Baca/ubah kartu via API, belum ada halaman Gallery. |
| ST-62 | Mengelola Weekly Challenge | dashboard | PARSIAL — UI baca dan CRUD API. |
| ST-63 | Membuka data Players | dashboard | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-64 | Membuka Statistics | dashboard | PARSIAL — Tampilan panel statistik, bukan semua metrik. |
| ST-65 | Membuka Game Settings | dashboard | PARSIAL — UI read-only/edit serta simpan via API. |
| ST-66 | Mengelola Music | dashboard | PARSIAL — UI daftar, upload dan hapus melalui API; pemutaran belum diuji. |
| ST-67 | Memperbarui konten melalui Admin | game | PARSIAL — Ubah nama lokasi melalui API admin dan cek APK; bukan klik form dashboard. |

## I. Pengujian Keandalan Sistem

| ID | Komponen | Jalur | Cakupan |
|---|---|---|---|
| ST-68 | Menutup dan membuka kembali aplikasi | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-69 | Mengalami gangguan koneksi internet | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-70 | Mengirim ulang penyelesaian permainan | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-71 | Mengakses aplikasi setelah sesi tidak valid | game | Skenario inti melalui aplikasi; hasil aktual menunggu eksekusi. |
| ST-72 | Menjalankan aplikasi pada perangkat Android berbeda | game | PARSIAL — Login dan Main Menu pada dua HP; bukan semua spesifikasi. |
| ST-73 | Menguji cache dan pengiriman ulang data saat offline | game | PARSIAL — Antrean hasil Trivia dan sinkronisasi ulang; cache offline tidak dibuktikan. |
