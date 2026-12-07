# TOBA System Testing — Mulai ST-01

## 1. Folder

1. Tutup PowerShell yang sedang berada di folder paket lama.
2. Ubah nama D:\PROJECT_TOBA\TOBA_System_Testing menjadi TOBA_System_Testing_Lama (jangan hapus .env atau bukti sebelumnya).
3. Ekstrak ZIP baru di D:\PROJECT_TOBA. Pastikan file D:\PROJECT_TOBA\TOBA_System_Testing\jalankan.py ada, bukan folder ganda.
4. Buka PowerShell.

```powershell
cd D:\PROJECT_TOBA\TOBA_System_Testing
py -3 .\jalankan.py --daftar
```

Daftar harus dimulai dari ST-01 dan berakhir ST-73, sesuai urutan dokumen.

## 2. Persiapan APK untuk ST-01

- Salin game\unity\TobaStartupEvidence.cs ke D:\PROJECT_TOBA\toba-app\toba\Assets\Scripts\TobaStartupEvidence.cs.
- Buka Unity Hub, pilih proyek toba-app\toba dan buka Unity Editor. Build Android dengan Development Build aktif. Untuk ST-02 dan seterusnya, SDK AltTester juga diperlukan (lihat PENGATURAN_LANJUTAN.md).
- Pasang APK uji pada HP khusus pengujian, selesaikan onboarding sekali, logout bila ada sesi aktif. Observer mengamati tampilan splash dan Welcome tanpa mengubah logika aplikasi.
- Hubungkan HP dengan USB debugging. Pastikan ADB tersedia di PATH (Android SDK platform-tools).

```powershell
adb devices
Copy-Item .\game\.env.example .\game\.env
notepad .\game\.env
```

Isi TOBA_ANDROID_SERIAL dengan serial yang berstatus device. Jangan ubah package jika memang com.toba.budayabatak. Untuk ST-01 belum perlu akun atau AltTester.

## 3. Pasang Python dan jalankan ST-01

```powershell
py -3 -m venv .\game\.venv
.\game\.venv\Scripts\python.exe -m pip install -r .\game\requirements-startup.txt
py -3 .\jalankan.py ST-01
```

Bukti otomatis tersimpan dalam bukti\ST-01\<waktu>\: terminal.txt, game.xml, ringkasan.json, startup log dan screenshot halaman awal (jika assertion berhasil). Jangan anggap tampilan screenshot saja membuktikan urutan splash; gunakan juga log.

Ambil screenshot hasil terminal dan kirimkan hasilnya. Isi tabel hanya setelah tes berjalan. Setelah ST-01 selesai, lanjutkan ST-02, ST-03, dst. menggunakan perintah yang sama dengan ID berikutnya. Pengaturan lanjutan dan kondisi data ada dalam PENGATURAN_LANJUTAN.md.
