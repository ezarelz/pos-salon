# POS Salon — Design System (acuan tampilan)

> **Status:** acuan untuk milestone **M6 — Tampilan**. M6a (palet + komponen) dikerjakan 20 Des 2026; M6b–M6c belum.
> Dokumen ini adalah **sumber kebenaran visual**. Perubahan tampilan mengikuti dokumen ini,
> bukan diputuskan diam-diam. Aturan teknis WPF/XAML tetap tunduk pada `CLAUDE.md` dan `TECHNICAL_ARCHITECTURE.md`.
> Aturan bisnis (diskon, DP, dsb.) ada di `BUSINESS_RULES.md`, bukan di sini.

Dokumen ini menggabungkan **Master Design System Prompt** (referensi penuh, lihat §9) dengan
**keputusan diskusi** yang menyesuaikannya ke kondisi aplikasi saat ini (§8). Bila keduanya tampak
berbeda, **§8 (keputusan) yang berlaku**; §9 adalah target jangka panjang.

---

## 1. Filosofi Desain

Pendekatan: **Modern Flat Desktop POS — bersih, profesional, fungsional.**

Karakter: modern, minimalis, terasa seperti software desktop Windows (bukan website); informasi padat
tetapi mudah dibaca; mengutamakan tabel, formulir, toolbar, dan panel kerja; efisien dalam ruang.

Hindari: kartu terlalu besar, ikon dekoratif berlebihan, gradient tak perlu, shadow tebal, ruang kosong
terlalu luas, tipografi terlalu besar, dan kesan landing page / dashboard web generik.

## 2. Platform

- Windows Desktop, WPF (.NET 10), C# + XAML, MVVM.
- Rasio 16:9. Resolusi utama **1280×720**; mendukung 1366×768 dan 1920×1080.
- Layout menyesuaikan ukuran jendela (lihat keputusan responsivitas di §8).

## 3. Sistem Warna

**Primary (Teal) — identitas, menu aktif, tombol utama, informasi penting.**

| Token | Hex |
|---|---|
| Teal | `#0E7C7B` |
| Hover | `#096B6A` |
| Pressed | `#075A59` |
| Light | `#E5F3F2` |
| Selection | `#DDF0EF` |

**Netral (Light Mode)**

| Token | Hex |
|---|---|
| Background | `#F4F6F7` |
| Surface | `#FFFFFF` |
| Secondary Surface | `#F8FAFA` |
| Border | `#E3E8EA` |
| Divider | `#E8EDEF` |
| Primary Text | `#1F2A2E` |
| Secondary Text | `#687980` |
| Muted Text | `#8A9BA0` |

**Semantik**

| Token | Hex | Pemakaian |
|---|---|---|
| Success | `#239B65` | selesai, berhasil |
| Warning | `#D99A32` | peringatan (mis. stok minus) |
| Danger | `#D94B4B` | tindakan destruktif, batal |
| Information | `#3686B7` | info |

**Dark Mode**

| Token | Hex |
|---|---|
| Background | `#171E21` |
| Surface | `#202A2E` |
| Secondary Surface | `#263338` |
| Border | `#354348` |
| Primary Text | `#EDF3F4` |
| Secondary Text | `#A5B4B9` |

Teal dipakai hemat: hanya identitas, menu aktif, tombol utama, dan angka penting (mis. Sisa Bayar).

## 4. Tipografi

Font utama **Segoe UI**, alternatif **Inter**.

| Komponen | Ukuran |
|---|---:|
| Brand "POS SALON" | 16–18 px (compact) |
| Page Title | 20–24 px |
| Section Heading | 16–18 px |
| Body / Table | 13–14 px |
| Secondary | 12–13 px |
| Button | 13–14 px |
| Financial Highlight | 22–28 px |

Angka keuangan harus jelas; format Rupiah tanpa desimal (mis. `Rp85.000`).

## 5. Layout Global

### A. Title Bar
Judul "POS SALON — KASIR SALON", warna teal gelap, tombol minimize/maximize/close standar Windows.

### B. Sidebar (navigasi utama)
Sidebar vertikal permanen, dapat di-scroll. Lebar **250 px** (expanded) / **64 px** (collapsed).
Bagian logo: ikon salon + teks "POS SALON" (16–18 px, compact).

**Struktur grup (target):** Dashboard · Operasional · Master Data · Stok · Keuangan · Laporan · Pengaturan
(Pengaturan selalu paling bawah). Struktur lengkap ada di §9; **yang ditampilkan saat ini diatur di §8.1**.

Ketentuan visual:
- Label grup: font kecil, warna muted.
- Ikon outline konsisten 18–20 px.
- Menu aktif: background `#E5F3F2`, garis teal di tepi kiri, teks teal semibold.
- Menu bersubmenu: chevron (ke bawah saat expanded, ke kanan saat collapsed); submenu ber-indentasi;
  animasi expand/collapse ringan. Submenu **tidak** selalu terbuka.
- Menu/grup tanpa izin akses **tidak ditampilkan** (grup yang seluruh submenunya tak berizin ikut tersembunyi).

### C. Area Kerja (workspace)
Judul halaman + konten modul. Di kanan atas: toggle Dark Mode dan profil pengguna (role).
Navigasi sidebar **tidak** diulang di atas.

## 6. Komponen

- **Cards/Panels:** surface putih, border 1 px `#E3E8EA`, radius 8–10 px, shadow minimal/none, padding 12–16 px.
  Jangan jadikan setiap informasi kartu terpisah.
- **Buttons:** Primary teal `#0E7C7B` teks putih, radius 6 px, tinggi 36–42 px. Secondary putih border abu,
  hover teal muda. Danger merah hanya untuk destruktif. Icon button compact + tooltip.
- **Input/Form:** tinggi 36–40 px, border `#DCE3E6`, radius 5–6 px, focus border teal, validasi pesan singkat.
- **Data Grid:** header netral, tinggi baris 38–44 px, border horizontal tipis, selected row teal muda,
  hover abu muda, nominal rata kanan, kolom aksi ikon kecil; dukung cari/filter/sort/pagination.
- **Status Badge (compact):** Diproses = teal · Menunggu = abu · Selesai = hijau · Dibatalkan = merah · DP = hijau muda.
- **Ikon:** gaya outline konsisten (Lucide / Fluent System), 18–20 px.

## 7. Komposisi per Modul (ringkas)

- **Beranda:** sapaan, tanggal operasional, ringkasan compact (pendapatan hari ini, client selesai, antrean), shortcut.
- **Registrasi:** form customer, pemilihan jasa + qty + harga, diskon/DP, ringkasan, tombol simpan.
- **Proses & Bayar — dua panel:** kiri antrean customer; kanan detail treatment + pembayaran
  (nomor, customer, jasa, status, qty/harga, subtotal, diskon, total, DP, sisa, metode, uang diterima,
  kembalian, tombol **Selesai & Bayar**). Selaras dengan fitur diskon & DP (M5).
- **Penjualan Produk:** cari produk, kategori, stok, daftar + keranjang, qty, diskon, total, metode.
- **Dashboard:** ringkasan performa, grafik pendapatan, statistik customer, performa karyawan, terlaris.
- **Master Data:** pola tabel + formulir CRUD konsisten.
- **Laporan:** filter periode/kategori, tabel, ringkasan nominal, export Excel/PDF, cetak.

## 8. Keputusan yang Berlaku (hasil diskusi, 3 Des 2026)

Menyesuaikan §9 ke kondisi aplikasi sekarang. **Bagian ini mengalahkan §9 bila berbeda.**

| # | Topik | Keputusan |
|---|---|---|
| DS1 | **Menu yang ditampilkan** | Hanya menu untuk **fitur yang sudah jadi**, untuk role **ADMIN & KASIR**. Modul belum dibangun (Stok Masuk/Keluar terpisah, Kas, Pengeluaran, role SUPERVISOR) **tidak ditampilkan**. Struktur grup §9 = target yang diisi bertahap saat fiturnya dibuat. Alasan kontrol: menu yang membuka halaman kosong membingungkan kasir. |
| DS2 | **Workspace tabs** | **Tetap multi-tab** seperti sekarang (beberapa halaman terbuka sebagai tab, bisa ditutup). Perubahan hanya **styling**, bukan arsitektur `ShellViewModel`. *Dikoreksi 20 Des 2026: versi 3 Des keliru menulis "satu halaman aktif"; pengguna mengonfirmasi multi-tab.* |
| DS3 | **Responsivitas** | **Tidak terikat** aturan 1280×720 / 853×440 secara kaku. Sesuaikan praktis; sidebar tetap bisa collapse, tetapi pengujian resolusi terkecil tidak diwajibkan. |
| DS4 | **Grup, chevron & izin** | Tetap seperti aturan sekarang: menu/grup tanpa izin tidak ditampilkan; grup yang seluruh submenunya tak berizin ikut tersembunyi. |
| DS5 | **Pemetaan token (M6a)** | Hex §3 dipakai apa adanya untuk teal, netral, dan dark mode. Penyesuaian agar teks tetap kontras ≥ 4,5:1: (a) warna semantik untuk **teks** memakai varian lebih gelap — Success `#1B7F52`, Warning `#8A5A00`, Danger `#B23A3A`, Info `#2B6F99` — karena hex §3 (mis. Warning `#D99A32` = 2,4:1 di putih) terlalu terang untuk teks; (b) teal **dark mode** `#4DB6B3` dengan teks tombol gelap `#0B1F1F` (§3 tidak menetapkan teal gelap); (c) sidebar memakai **surface** (putih / `#202A2E`) dengan garis batas kanan; indikator menu aktif menyusul di M6b. Asumsi — dapat diganti bila pengguna memilih lain. |

## 9. Referensi Penuh (Master Design System Prompt)

Struktur sidebar **lengkap** (target jangka panjang; ditampilkan bertahap sesuai DS1):

1. **Menu Utama** — Dashboard
2. **Operasional** — Registrasi · Proses & Bayar · Penjualan Produk
3. **Master Data** — Data Customer · Data Jasa · Data Produk · Data Karyawan · Data Lainnya (expandable)
4. **Stok** — Stok Barang (expandable: Stok Adjustment, Stock Card) · Stok Masuk · Stok Keluar · Pembelian
5. **Keuangan** — Kas · Pendapatan · Pengeluaran · Komisi
6. **Laporan** — Laporan
7. **Pengaturan (paling bawah)** — Pengaturan Sistem · Manajemen Pengguna · Hak Akses · Backup & Restore

Prinsip tambahan dari prompt: navigasi mouse + keyboard; tombol utama mudah ditemukan; dialog konfirmasi untuk
tindakan penting; hindari popup berlebihan; notifikasi ringkas; loading state; tabel nyaman untuk data besar.
Seluruh komponen (sidebar, tab, tabel, formulir, dropdown, dialog, context menu, tooltip) wajib mendukung
Light & Dark Mode.

## 10. Pemetaan ke Implementasi WPF

Sifatnya **evolusi styling**, bukan tulis ulang. Arsitektur MVVM/ResourceDictionary tetap.

| Elemen design system | Tempat di kode |
|---|---|
| Seluruh warna (terang & gelap) | `src/MSPASalon.Desktop/Themes/Palette.Light.xaml` & `Palette.Dark.xaml` (kunci identik, dirujuk `DynamicResource`) |
| Style tombol, input, DataGrid, badge, kartu | `src/MSPASalon.Desktop/Themes/Theme.xaml` |
| Sidebar bergrup, indikator aktif, chevron/submenu, filter izin | `src/MSPASalon.Presentation/ViewModels/ShellViewModel.cs` + `MainWindow.xaml` |
| Dua-panel Proses & Bayar | template halaman terkait di `PageTemplates.xaml` + VM transaksi |
| Mode gelap (sudah ada) | `ThemeService` |

## 11. Hubungan dengan Milestone

- **M5 — Diskon & DP** (fungsional, migrasi 004) dikerjakan **lebih dulu**. PR fungsional terpisah dari PR tampilan.
- **M6 — Tampilan** mengikuti dokumen ini. Tahap:
  | Tahap | Isi | Status |
  |---|---|---|
  | M6a | Palet terang/gelap (teal) + komponen: tombol, input, ComboBox, DatePicker, DataGrid, teks | Dikerjakan (20 Des 2026) |
  | M6b | Sidebar bergrup: indikator aktif, chevron/submenu, collapse 64 px | Belum |
  | M6c | Styling workspace & dua panel Proses & Bayar, badge status | Belum |

Jangan mengubah identitas visual (warna, struktur) tanpa persetujuan; perbarui dokumen ini bila ada keputusan baru.
