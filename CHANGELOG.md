# Changelog

## v2.1.0 — 2026-12-20

Rilis gabungan sejak v2.0.1: **M5** (integritas database & diskon fleksibel), perbaikan durasi treatment, dan **M6a + M6b**
(tampilan baru). Database otomatis di-upgrade ke **skema v4** (migrasi 004) saat aplikasi pertama kali dibuka; backup dibuat
lebih dulu di `%LOCALAPPDATA%\MSPASalon\backup`.

- **Integritas database (M5a)**: dicek saat aplikasi dibuka; bila rusak, aplikasi menawarkan pemulihan dari backup terbaru.
- **Diskon fleksibel (M5b)**: persen (pilihan di Pengaturan Salon), nominal, atau total akhir, di Proses Treatment dan
  Penjualan Produk; diskon kasir di atas batas (default 50%) perlu persetujuan ADMIN; harga jasa per baris bisa diedit oleh
  user ber-izin *Edit Harga Jasa saat Proses* (default ADMIN).
- **Durasi treatment** di Proses Treatment bertambah sendiri tanpa memuat ulang.
- **Tampilan baru (M6a + M6b)**: palet Dusty Mauve terang/gelap, tombol & input baru, sidebar berkelompok multi-expand
  (240/56 DIP) dengan flyout di mode ringkas, flyout profil (tema, ganti password, logout); Backup & Import di grup Pengaturan.
- DP (M5c) **belum** termasuk (ditunda, K39).

Rincian per tahap ada di entri-entri di bawah.

**Verifikasi:** GitHub Actions (windows-latest) pada `main` sebelum rilis: 123/123 test lolos, build seluruh solution termasuk
WPF 0 warning/0 error. UAT Windows: F-69..F-79 lulus (konfirmasi pengguna); M6b sudah smoke test (multi-expand, pindah
tab, ciut–lebar); F-80..F-91 belum seluruhnya dijalankan.

## M6b — navigasi sidebar + palet Dusty Mauve (tampilan) — 2026-12-20

Tahap kedua **M6 — Tampilan** (`docs/DESIGN_SYSTEM.md` DS6–DS7), masuk bersama M6a lewat PR #14. Tidak ada perubahan
database, aturan bisnis, izin, atau arsitektur multi-tab.

- **Sidebar baru** (240 ↔ 56 DIP): Dashboard langsung; grup **Operasional · Master Data · Inventori · Keuangan ·
  Laporan · Pengaturan** dengan header yang bisa diklik (ikon kiri, chevron kanan). Pengaturan di bawah dekat profil,
  ikut tergulir saat jendela pendek.
- **Multi-expand** (DS7): beberapa grup boleh terbuka; grup hanya tertutup lewat klik header-nya sendiri. Pindah
  tab/menu/Dashboard tidak menutup grup; grup milik tab aktif dibuka bila tertutup. Status grup tetap setelah sidebar
  diciutkan lalu dilebarkan.
- **Mode ringkas**: ikon + tooltip, flyout berlabel per grup (Escape / klik luar menutup, fokus kembali).
- **Flyout profil**: nama & peran, Mode Terang/Gelap, Ganti Password, Logout. **Backup Database** dan **Import Data
  Lama** pindah ke grup Pengaturan. Lima baris utilitas permanen dihapus.
- Pengelompokan & label: Rekap Kas Harian, Pendapatan, Komisi Capster → **Keuangan**; label "Data Customer",
  "Data Jasa & Resep Bahan", "Data Produk", "Data Karyawan / Capster", "Data Supplier", "Penyesuaian Stok",
  "Manajemen Pengguna". Kunci tujuan dan izin tidak berubah.
- **Palet Dusty Mauve** menggantikan teal M6a (terang & gelap plum charcoal) lewat token bersama; status dokumen memakai
  `StatusTextBrush`; token sidebar baru (`NavChildTextBrush`, `NavIconBrush`, `NavSelected*`, `NavIndicatorBrush`,
  `NavPressedBrush`, `FocusBrush`).
- Registrasi: label catatan menjadi "Catatan (cth. sudah dp/belum/lain-nya)".
- Teknis: `Presentation/ViewModels/Navigation.cs` (`NavItem`, `NavGroup`), `Desktop/Controls/NavControls.cs`
  (`NavRowButton` + automation peer expand/collapse, `NavBehaviors`), `ShellViewModel`, `MainWindow.xaml`, `Theme.xaml`.
  `.gitignore` mengabaikan `.claude/`.
- Test VM-NAV-01..05; UAT F-85..F-91.

**Verifikasi:** GitHub Actions (windows-latest) pada PR #14: **123/123 test lolos**, build seluruh solution termasuk WPF
0 warning. Smoke test di Windows lewat UI Automation (multi-expand, pindah tab/Dashboard, ciut–lebar, tutup grup lewat
header). Belum diuji di aplikasi: flyout Escape/klik luar, navigasi keyboard, login KASIR, ganti tema, jendela pendek
(UAT F-87..F-91).

## M6a — palet teal + komponen (tampilan) — 2026-12-20

Tahap pertama **M6 — Tampilan** (`docs/DESIGN_SYSTEM.md`). Hanya tampilan; tidak ada perubahan data, aturan bisnis,
atau ViewModel.

- **Palet** terang & gelap diganti ke identitas **teal `#0E7C7B`** (sebelumnya ungu) dengan netral §3. Sidebar kini
  memakai warna surface (putih / gelap) dengan garis batas; indikator menu aktif menyusul di M6b.
- **Tombol**: tinggi minimal 36 px; hover tombol biasa = teal muda, tombol utama = teal lebih gelap, tombol bahaya =
  merah muda.
- **Input** (TextBox, PasswordBox, ComboBox, DatePicker): tinggi 36 px, sudut 6 px, garis fokus teal (template
  TextBox/PasswordBox sendiri, karena template Windows memaksa garis fokus biru).
- **Tabel**: tinggi baris 38 px, header netral, hover abu muda, baris terpilih teal muda.
- Teks: judul bagian 16 px, angka total 22 px. Satu warna yang tertanam di XAML (placeholder logo) dipindah ke palet.
- Keputusan **DS2 dikoreksi** (tetap multi-tab) dan **DS5** (pemetaan token, varian warna semantik untuk kontras) di
  DESIGN_SYSTEM.
- UAT F-81..F-84.
- *Catatan:* palet teal tahap ini diganti Dusty Mauve di M6b sebelum dirilis; M6a dan M6b masuk bersama (PR #14).

## Perbaikan — durasi treatment ter-update otomatis — 2026-12-20

- **Proses Treatment**: durasi di baris status ("DIKERJAKAN · mulai 10.58 (x menit)") kini bertambah sendiri setiap
  ±30 detik selama tab terbuka; sebelumnya tetap "0 menit" sampai layar dimuat ulang. Di atas 60 menit tampil
  "1 jam 5 menit". Hanya teks status yang diperbarui: data tidak dimuat ulang dan input (diskon, bayar) tidak hilang.
- Teknis: `PageViewModel.OnClockTick()` (default kosong) dipanggil `ShellViewModel.OnClockTick()` untuk tab aktif,
  dari `DispatcherTimer` 30 detik di `MainWindow`.
- Test VM-DUR-01; UAT F-80.

**Verifikasi:** GitHub Actions (windows-latest): **118/118 test lolos**, build seluruh solution termasuk WPF berhasil. Tampilan dicek di Windows (UAT F-80).

## Docs — BUSINESS_RULES v0.8.1: DP (M5c) ditunda — 2026-12-05

DP belum diberlakukan di salon; pemilik menghitung DP manual di luar sistem. Keputusan **K39**: seluruh aturan DP
(K33–K35, A9, A13, bagian DP di R2/R4, P9, P10, Y6, jurnal DP §12, rekap uang masuk §13a, bagian DP §17) ditandai
**DITUNDA — next scope**. Aturan yang berlaku kembali ke versi sebelumnya (tanpa pembayaran/DP di registrasi; rekap
pembayaran = Σ tagihan per metode). Catatan T5 dikoreksi: migrasi 004 tidak berisi kolom DP. Tanpa perubahan kode.

## M5b-UI — tampilan diskon & edit harga — 2026-12-04

Fitur diskon M5 kini **terlihat dan bisa dipakai** di aplikasi.

- **Proses Treatment**: panel **Diskon** (Tanpa diskon / Persen dari dropdown / Nominal / **Total akhir**) dengan pratinjau potongan dan alasan opsional. Diskon di atas batas kasir memunculkan dialog **Persetujuan ADMIN** (username + password, dicek langsung di dialog). Kolom **harga jasa bisa diketik** oleh user ber-izin *Edit Harga Jasa saat Proses* (default ADMIN), mis. promo gratis = 0.
- **Penjualan Produk**: diskon header di atas diskon per baris; total diskon di atas batas kasir minta persetujuan ADMIN.
- **Pengaturan Salon**: bagian **Diskon** — pilihan persen dropdown dan batas diskon kasir.
- Hak akses *Edit Harga Jasa saat Proses* muncul di Role & Hak Akses.
- Test baru VM-M5-01..05; UAT F-72..F-79.

**Verifikasi:** GitHub Actions (windows-latest): **117/117 test lolos** (termasuk VM-M5-01..05), build seluruh solution termasuk WPF 0 error. Tampilan harus dicek di Windows (UAT F-72..F-79).

## M5b-2 — edit harga baris & diskon header penjualan (backend) — 2026-12-04

Melengkapi backend diskon M5; UI menyusul.

- **Edit harga baris jasa** saat Proses (K31): `UpdateLines` menerima harga override per baris. Hanya user dengan izin baru **`trans.editprice`** (default hanya ADMIN, A10); harga master asli disimpan di `list_price` dan perubahan dicatat di `audit_log` (`EDIT_HARGA`). **Komisi tetap dari master** termasuk saat harga diedit ke 0 / promo gratis (A14).
- **Diskon header Penjualan Produk** (K32): overload `Post` baru dengan diskon header (persen/nominal/total) di atas diskon per baris; `header_discount` disimpan dan ikut `discount_total` (invariant `grand = subtotal − discount_total` tetap). Batas kasir (K29) berlaku untuk **total diskon** (baris + header), di atasnya perlu persetujuan ADMIN.
- Helper admin/izin dipindah ke `Tx` (dipakai treatment & penjualan). Overload lama kedua service tetap ada.
- Test baru M5B2-01..06.

**Verifikasi:** GitHub Actions (windows-latest): **112/112 test lolos** (termasuk M5B2-01..06), build seluruh solution termasuk WPF 0 error. UI diskon & edit harga belum ada; belum diuji di Windows.

## M5b-1 — diskon fleksibel treatment (backend) — 2026-12-04

Dasar fitur diskon M5 (K26–K30) di sisi backend; UI menyusul di M5b-2.

- **Migrasi 004** (skema v4): kolom diskon (`discount_type`, `discount_percent`, `discount_reason`, `discount_approved_by`) di `treatment` & `sale`; `header_discount` di `sale`; `list_price` di `treatment_line`. Menambah kolom saja, aman untuk database lama.
- **Diskon fleksibel di Proses Treatment**: persen (dropdown), nominal, atau **total akhir** (diskon = subtotal − total). Disimpan sebagai nominal + tipe + persen.
- **Batas diskon kasir** (default 50%): di atasnya perlu **persetujuan ADMIN** (password diverifikasi); ADMIN sebagai kasir tidak perlu persetujuan. Komisi tetap dari master (K20).
- **Pengaturan diskon** (persen & batas kasir) di `app_setting`, dengan default 10/25/50% dan 50%.
- Overload `Complete` baru dipakai UI; overload lama tetap ada (test & pemanggil lama tak berubah).
- Test baru M5B-01..08; INT-01 diperbarui ke skema v4.

**Verifikasi:** GitHub Actions (windows-latest): **106/106 test lolos** (termasuk M5B-01..08, INT-01 v4), build seluruh solution termasuk WPF 0 error. Belum ada UI diskon (M5b-2) dan belum diuji di Windows.

## M5a — cek integritas database saat startup (K36) — 2026-12-04

Pencegahan dari kejadian database rusak (mis. file `.db` sempat dibuka & disimpan di editor teks). Saat aplikasi dibuka,
dijalankan `PRAGMA quick_check`. Bila database rusak, aplikasi menampilkan pesan jelas dan menawarkan **pulihkan dari
backup terbaru** (file rusak disimpan sebagai cadangan lebih dulu, bukan dihapus). **Tidak ada migrasi database.**

- **Infrastructure** `DatabaseHealth`: cek integritas, cari backup valid terbaru, dan pemulihan — tanpa referensi WPF, dapat dites.
- **Desktop** `App.xaml.cs`: cek dijalankan sebelum database dibuka; dialog pulihkan/keluar. Tidak memerlukan login (kredensial ada di DB yang rusak).
- Test baru M5A-01..05; UAT F-69..F-71.

**Verifikasi:** GitHub Actions (windows-latest): **98/98 test lolos** (termasuk M5A-01..05), build seluruh solution termasuk WPF 0 error. Belum: UAT F-69..F-71 di Windows.

## v2.0.1 — 2026-11-22

Perbaikan dari pemakaian awal: daftar "Stok di bawah minimum" terlalu penuh karena produk dengan stok **sama dengan**
minimum ikut ditampilkan.

- **Dashboard & Laporan Stok**: "di bawah minimum" kini berarti stok **lebih kecil** dari minimum (K38). Produk dengan stok
  = minimum tidak lagi tampil. Stok minus tetap tampil di dashboard. Tidak ada migrasi database.
- Test baru DASH-04; UAT F-66..F-68.

**Verifikasi:** sandbox tidak dapat menjalankan test (akses nuget.org diblokir). GitHub Actions (windows-latest): 93/93 test lolos,
build seluruh solution termasuk WPF 0 warning/0 error, installer `POSSalon-Setup-2.0.1.exe` terbentuk. Belum: UAT F-66..F-68 di Windows.

## v2.0.0 (rilis) — 2026-10-31 (.NET 10 LTS)

Persiapan rilis pertama. Fungsi aplikasi tidak berubah dari M4d.

- **.NET 10 LTS** (didukung sampai Nov 2028; .NET 8 berakhir 10 Nov 2026). Microsoft.Data.Sqlite 10.0.14. `global.json` mengunci SDK 10.0.x.
- File aplikasi kini **POSSalon.exe** (folder data tetap `%LOCALAPPDATA%\MSPASalon`, database lama langsung terbaca).
- **Backup otomatis sebelum upgrade**: bila versi baru mengubah struktur database, database lama dibackup dulu
  (`backup\…_sebelum-upgrade-vN.db`); bila backup gagal, pembaruan dibatalkan dan database tidak diubah.
- Semua backup kini **satu file mandiri** (tanpa file pendamping `-wal`/`-shm`).
- **Installer** Inno Setup (`POSSalon-Setup-<versi>.exe`): per-machine di Program Files, memeriksa .NET 10 Desktop Runtime,
  upgrade di tempat, tidak menyentuh data. Skrip `build-installer.ps1`. Panduan: `docs/RELEASE.md`.
- **GitHub Actions**: setiap PR/push ke `main` mem-build seluruh solution termasuk WPF di Windows + membuat installer;
  tag `v<versi>` membuat GitHub Release.

**Verifikasi:**
- Sandbox (Linux, SDK 10.0.114): 92/92 test lolos di runtime .NET 10, 0 warning; tool import ikut terbangun.
- GitHub Actions (windows-latest): 92/92 test lolos di Windows, **build seluruh solution termasuk WPF tanpa warning**, publish, dan
  installer `POSSalon-Setup-2.0.0.exe` berhasil dibuat (artifact). Run pertama menemukan satu masalah khusus Windows (file backup
  terkunci saat dicek → restore gagal bila file terbuka di program lain); sudah diperbaiki.
- Belum: uji pasang/upgrade/uninstall di PC Windows (UAT F-60..F-65).

## M4d — 2026-10-31 (.NET 8)

Alat go-live sesuai BUSINESS_RULES v0.7 §16 (R1–R5, D1–D5). Khusus role **ADMIN**. Tidak ada migrasi database baru.

- **Pengaturan → Reset Data Transaksi**: pratinjau jumlah data & rentang tanggal; peringatan keras bila ada transaksi > 14 hari;
  pilihan stok **nol** atau **stok saat ini jadi saldo awal**; password + ketik `RESET` + konfirmasi akhir; **backup otomatis wajib**
  (gagal = tidak ada yang dihapus); satu transaksi database; nomor nota kembali ke 0001; master, customer, user, pengaturan, logo, dan
  jejak audit tetap; dicatat di `audit_log`; file database dirapikan (VACUUM).
- **Pengaturan → Restore Backup**: pilih file → ringkasan isi (salon, versi, jumlah transaksi, transaksi terakhir) → password → restore.
  File divalidasi (SQLite, backup aplikasi ini, tidak dari versi lebih baru, tidak rusak). Database aktif dibackup dulu; backup versi lama
  dimigrasikan otomatis; dicatat di `audit_log`; aplikasi kembali ke layar login.
- Backup kini bisa berlabel (`…_sebelum-reset.db`, `…_sebelum-restore.db`) dan tidak pernah menimpa file lain.

**Verifikasi:** 92/92 test lolos (baru: M4-11..14, VM-17), termasuk reset & restore nyata pada database SQLite dan restore backup v1.
Tampilan WPF **belum diuji** di Windows.

## M4b + M4c — 2026-10-31 (.NET 8)

Sisa laporan BUSINESS_RULES v0.6 §14 (aturan tambahan L6–L10). Tidak ada migrasi database baru.

**Laporan baru** (menu Laporan; semua bisa Cetak / PDF / Excel)
- **Jasa & Margin** (`report.finance`): per jasa — dikerjakan, nilai bruto, komisi, biaya bahan, margin Rp & %; rekonsiliasi bruto → diskon nota → neto → margin setelah diskon. Baris lama tanpa snapshot biaya bahan diestimasi dan ditandai.
- **Produk & Laba Kotor** (`report.finance`): per produk — qty, bruto, diskon, neto, HPP (snapshot), laba kotor, margin %.
- **Laporan Stok** (`report.view`, termasuk KASIR): awal / beli / jual / treatment / adjustment / akhir per produk, nilai stok, pemakaian bahan treatment (pembanding opname); filter bahan, produk dijual, di bawah minimum.
- **Pembatalan** (`report.audit`): semua dokumen BATAL dengan waktu, user pembatal, alasan, nilai.
- **Kunjungan Customer** (`report.customer`, termasuk KASIR): status Perlu diingatkan / Tidak aktif / Aktif / Belum ada kunjungan, hari sejak kunjungan terakhir, rata-rata jarak, total belanja, jasa & capster terakhir. Default menampilkan "Perlu diingatkan".

**Fitur pendukung**
- Master Customer → tombol **Riwayat Kunjungan** (tanggal, nota, jasa, capster, total).
- Registrasi: penanda **"Terakhir datang X hari lalu · jasa dengan capster"** saat memilih customer (bisa dimatikan).
- Pengaturan Salon: batas hari Aktif / Tidak aktif (default 30 / 60) dan tombol penanda registrasi.
- Menu "Laporan Lainnya" (segera) dihapus; semua 8 laporan sudah tersedia.

**Verifikasi:** 87/87 test lolos (baru: M4-06..10, VM-16). File .xlsx (persen & nilai negatif) diverifikasi dengan openpyxl.
Tampilan WPF **belum diuji** di Windows.

## M4a — 2026-10-31 (.NET 8)

Laporan tahap pertama sesuai BUSINESS_RULES v0.5 §14–15 (keputusan K20–K25, T1–T4).

**Menu Laporan baru**
- **Rekap Kas Harian** (izin `report.view`, termasuk KASIR): per metode bayar, uang tunai yang seharusnya di laci, daftar nota + referensi QRIS; tombol **Cetak Struk Rekap** ke printer thermal (dengan kolom uang fisik & paraf).
- **Pendapatan** (`report.finance`): per hari (termasuk hari tanpa transaksi), jasa bruto/diskon/neto, produk, per metode bayar, rincian nota.
- **Komisi Capster** (`report.commission`): ringkasan & rincian per nota; pilihan cepat 1–15 / 16–akhir bulan ini & bulan lalu; memilih satu capster = **slip komisi** dengan kolom tanda tangan.
- Semua laporan: **Cetak** A4 (nomor halaman), **PDF** (dialog cetak dengan *Microsoft Print to PDF* terpilih), **Excel** (.xlsx, angka & tanggal bertipe).
- "Laporan Lainnya" (M4b/M4c) tampil sebagai "segera".

**Dashboard**: kartu capster menampilkan komisi hari ini, hanya untuk user dengan izin laporan komisi.

**Hak akses**: izin baru `report.customer`, `report.finance`, `report.commission`, `report.audit`. ADMIN otomatis memiliki semuanya.
Role KASIR yang sudah ada otomatis mendapat `report.customer` (default baru) satu kali; izin yang pernah dicabut admin tidak dikembalikan.

**Database — migrasi 003** (otomatis saat aplikasi dibuka): snapshot biaya bahan per baris jasa, `cancelled_by/cancelled_at`
di semua dokumen, tabel `audit_log` (setiap pembatalan tercatat), indeks laporan. Data lama tidak berubah.

**Verifikasi:** 81/81 test lolos (baru: M4-01..05, UNIT-17..19, VM-15, DASH-03; INT-01 kini menguji upgrade database v1 → v3).
File .xlsx diverifikasi juga dengan pembaca independen (openpyxl). Layar laporan, cetak A4/PDF, dan struk rekap **belum diuji** di Windows.

## M3.2 — 2026-10-31 (.NET 8)

**Format nota baru (K19)**
- Header: **logo** (opsional, di tengah) → nama salon → alamat → no. telp.
- Baris item: `Barber x 1            60.000`; nama capster tidak lagi dicetak; jasa yang sama digabung (`Cuci Rambut x 2`).
  Nama yang terlalu panjang dibungkus, harga tetap rata kanan di baris terakhirnya. Format yang sama untuk nota penjualan (diskon baris tetap di bawah item).
- Logo diatur di **Pengaturan → Pengaturan Salon → Pilih Logo…** (PNG/JPG/BMP, maks. 1 MB), dengan pratinjau; langsung tersimpan.

**Database**: migrasi `002_branch_logo.sql` (kolom `branch.logo`). Diterapkan otomatis saat aplikasi dibuka; data lama tidak berubah.
Logo disimpan di database sehingga ikut ter-backup.

**Verifikasi:** 71/71 test lolos (baru: UNIT-16, INT-LOGO-01, VM-14; INT-01 kini juga menguji upgrade v1 → v2).
Cetak logo ke printer thermal **belum diuji** di Windows.

## M3.1 — 2026-10-31 (.NET 8)

**Dashboard harian** (menggantikan jumlah master data & daftar "jasa tanpa resep"):
- Kartu KPI hari ini: Pendapatan (jasa + produk, dibanding kemarin), Client selesai (rata-rata per client), Antrian saat ini (menunggu · dikerjakan), Transaksi (treatment · penjualan · batal).
- Transaksi terakhir hari ini, Rekap pembayaran per metode (termasuk uang tunai yang seharusnya ada di laci), Kinerja capster, Stok di bawah minimum.
- Tombol cepat ke Registrasi Customer, Proses Treatment, Penjualan Produk; tombol muat ulang.

**Mode gelap**: tombol "Mode Gelap / Mode Terang" di bagian bawah menu. Pilihan tersimpan di
`%LOCALAPPDATA%\MSPASalon\ui-settings.json` (per komputer, bukan di database) dan dipakai lagi saat aplikasi dibuka, termasuk di layar login.
Title bar Windows 10/11 ikut gelap.

**Teknis**: warna dipindah ke `Themes/Palette.Light.xaml` / `Palette.Dark.xaml` (kunci identik, kontras teks ≥ 4,5:1) dan
dirujuk dengan `DynamicResource`. Template baru untuk ComboBox, TabItem, ListBoxItem, ScrollBar (template bawaan Windows
memakai warna terang yang tidak bisa diubah). Popup kalender DatePicker tetap bergaya terang di kedua mode.

**Verifikasi:** 68/68 test lolos (2 baru: DASH-01, DASH-02). Tampilan WPF **belum diuji** di Windows.

## M3 — 2026-10-31 (.NET 8)

M2 (Registrasi → Treatment → Pembayaran) dan M3 (Penjualan, Pembelian, Stock Adjustment, Kartu Stok).
Database M1/M1.1 tetap dipakai; tidak ada perubahan skema.

**Menu baru**
- Transaksi → **Registrasi Customer**: customer, jasa + capster per baris, total; setelah simpan ditawarkan "Proses treatment sekarang?". Ubah/batal hanya saat MENUNGGU.
- Transaksi → **Proses Treatment**: antrian di kiri; Mulai Treatment; tambah/ganti/hapus jasa & capster; pratinjau bahan backflush beserta stok sebelum → sesudah (merah bila kurang); diskon header; pembayaran Tunai/QRIS/Transfer dengan kembalian langsung; Selesai & Bayar → tawaran cetak nota 58 mm; Batalkan.
- Transaksi → **Riwayat Treatment** (filter tanggal, lihat/cetak ulang, batalkan LUNAS dengan hak akses) dan **Penjualan Produk** (Bayar & Simpan, cetak nota, batal).
- Inventori → **Pembelian**, **Stock Adjustment**, **Kartu Stok** (saldo awal, masuk, keluar, saldo akhir per periode).

**Aturan** (BUSINESS_RULES v0.4): penjualan langsung diposting saat dibayar (tanpa draft); jasa lama di treatment tetap harga snapshot, jasa baru harga master; adjustment yang membuat stok negatif ditolak.

**Verifikasi:** 66/66 test lolos (SDK 8.0.133, Linux) termasuk rollback atomik treatment & penjualan.
Layar WPF baru **belum diuji** di Windows; cek statis XAML (resource, converter `Conv.*`, binding ke properti ViewModel) lolos.

## M1.1 — 2026-10-31 (.NET 8)

Perbaikan dari uji pertama di Windows. Tidak ada perubahan business logic maupun struktur database;
database yang sudah ada di `%LOCALAPPDATA%\MSPASalon\mspasalon.db` tetap dipakai apa adanya.

| # | Gejala | Penyebab | File |
|---|---|---|---|
| 1 | Login `admin/admin` selalu "Username atau password salah"; layar Ganti Password juga terdampak | Attached property `BoundPassword` ber-default `""` sama dengan nilai awal ViewModel, sehingga handler `PasswordChanged` tidak pernah terpasang dan password yang diketik tidak sampai ke ViewModel | `src/MSPASalon.Desktop/Controls/PasswordBoxAssistant.cs` |
| 2 | Setelah login: `XamlParseException: Cannot find resource named 'ZeroToVisible'` (dashboard); form editor juga berisiko | Converter dideklarasikan sebagai resource di `App.xaml` dan tidak terjangkau dari DataTemplate di merged dictionary. **Perbaikan final:** converter tidak lagi berupa resource; XAML merujuk instance statis `Conv.*` lewat `{x:Static}` (di-resolve per tipe, tidak bisa gagal 'Cannot find resource') | `Converters/Converters.cs` (kelas `Conv`), `App.xaml`, `Views/MainWindow.xaml`, `Views/LoginWindow.xaml`, `Views/EditorWindow.xaml`, `Views/PageTemplates.xaml`, `Views/Editors/EditorTemplates.xaml` |
| 3 | (Pencegahan) potensi `InvalidOperationException` saat menekan Batal/Esc di editor | `DialogResult` bisa di-set dua kali bila WPF juga menangani `IsCancel` | `src/MSPASalon.Desktop/Views/EditorWindow.xaml.cs` |

Verifikasi: build non-WPF + 38/38 test lolos di SDK 8.0.133; pengecekan statis XAML kini memeriksa
bahwa setiap `StaticResource` terjangkau sesuai urutan merged dictionary. Tampilan WPF diuji di Windows oleh pengguna.

## M1 — 2026-10-31 (.NET 8)

Rilis awal: master data + resep jasa, user & role, login, backup, import data lama, shell responsif.
