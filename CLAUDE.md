# CLAUDE.md — panduan kerja untuk AI/developer

Baca file ini sebelum mengubah kode. Sumber kebenaran aturan bisnis: `docs/BUSINESS_RULES.md`.
Riwayat perubahan: `CHANGELOG.md`. Daftar test: `docs/TEST_CASES.md`.

## Repo & kustomisasi pengguna
- Sumber kebenaran kode: https://github.com/ezarelz/pos-salon (branch utama). Sesi baru: clone repo ini, jangan pakai salinan lama.
- Nama tampil aplikasi: **POS Salon** (judul window/login/dialog, Product/Company). AssemblyName/exe **`POSSalon`** (sejak v2.0.0),
  folder data tetap `%LOCALAPPDATA%\MSPASalon\`, namespace/proyek tetap `MSPASalon.*`.
- Ikon: `src/MSPASalon.Desktop/Assets/app.ico` (16–256 px) via `<ApplicationIcon>`.
- Judul nota treatment diubah pengguna menjadi "Faktur Penjualan"; kartu dashboard "Kinerja karyawan hari ini".

## Status
- Selesai: M1 (master, user/role, login, import data lama, backup, shell responsif), M2 (registrasi → treatment →
  pembayaran, backflush, nota 58 mm), M3 (penjualan, pembelian, stock adjustment, kartu stok),
  M3.1 (dashboard harian, mode gelap), M3.2 (format nota `Nama x qty  harga` + logo),
  **M4a** (migrasi 003, izin laporan, kerangka laporan + export xlsx/PDF, Rekap Kas Harian, Pendapatan, Komisi Capster),
  **M4b–M4c** (Jasa & Margin, Produk & Laba Kotor, Stok, Pembatalan, Kunjungan Customer + riwayat & penanda registrasi),
  **M4d** (Reset Data Transaksi + Restore Backup, khusus role ADMIN; `Services/AdministrationService.cs`, `ViewModels/AdminPages.cs`).
  **Rilis v2.0.0**: .NET 10 LTS, POSSalon.exe, backup otomatis sebelum upgrade skema, installer Inno Setup, GitHub Actions.
  **v2.0.1** (K38 stok < minimum). **M5a** (cek integritas DB saat dibuka), **M5b** (diskon persen/nominal/total akhir,
  batas kasir + persetujuan ADMIN, edit harga baris `trans.editprice`, diskon header penjualan; migrasi 004, skema v4).
  M5c (DP) **DITUNDA** (K39). Durasi treatment ter-update otomatis (`PageViewModel.OnClockTick`).
  **M6a + M6b** (PR #14, `docs/DESIGN_SYSTEM.md` DS5–DS7): komponen, palet Dusty Mauve, sidebar multi-expand 240/56 dengan
  flyout ringkas & profil (`Presentation/ViewModels/Navigation.cs`, `Desktop/Controls/NavControls.cs`). Navigasi tetap multi-tab (DS2).
- Berikutnya: rilis **v2.1.0** (M5 + M6a/M6b); lalu M6c (workspace & Proses & Bayar) — tanyakan pengguna dulu.
- Diketahui (belum diperbaiki): memilih ulang tab Proses Treatment memanggil `Refresh()` sehingga diskon yang belum disimpan hilang.

## Stack & struktur
- .NET 10 LTS (`global.json` SDK 10.0.x), C# 12, WPF, SQLite (Microsoft.Data.Sqlite 10.0.14), Dapper 2.1.35, CommunityToolkit.Mvvm 8.2.2 (tanpa source generator).
- `src/MSPASalon.Core` — entity, aturan domain murni (Money, Quantity, ReceiptBuilder, TransactionRules), interface service.
- `src/MSPASalon.Infrastructure` — SQLite, migrasi (`Database/Migrations/NNN_*.sql`, embedded), service.
- `src/MSPASalon.Presentation` — ViewModel **tanpa referensi WPF** (bisa dites di Linux).
- `src/MSPASalon.Desktop` — WPF (view, tema, print, dialog). `EnableWindowsTargeting=true` hanya di csproj ini.
- `tests/MSPASalon.Tests` — test runner console: `dotnet run --project tests/MSPASalon.Tests` (filter: `-- DASH-`, `-- M2-`, …).

## Aturan data (jangan dilanggar)
- Uang = INTEGER Rupiah bulat (`Money.ToStored/FromStored`). Qty = INTEGER ×10.000 (4 desimal, `Quantity`).
- Tanggal disimpan TEXT `yyyy-MM-dd HH:mm:ss` (`DbTime`); petakan lewat row class string, jangan Dapper → DateTime langsung.
- Transaksi tulis: `DbConnectionFactory.BeginWrite` (BEGIN IMMEDIATE), satu dokumen = satu transaksi DB, rollback total bila gagal.
- Nomor dokumen dari UPSERT…RETURNING di dalam transaksi pemanggil (tanpa loncat). Format `YYMM/KODE/0001`; nomor treatment = nomor registrasi.
- Stock ledger = sumber kebenaran; `product.stock_on_hand_x` hanya cache. Semua mutasi stok lewat `StockLedger.Post`.
- Batal dokumen = status BATAL + hapus baris ledger & payment dokumen itu (K11); nomor tidak dipakai ulang.
- Komisi: snapshot dari master jasa saat treatment LUNAS, per baris jasa, untuk capster final; batal → 0.
- Perubahan skema: tambah file migrasi baru (`004_...sql`), jangan ubah `001`–`003`. Test INT-01 menguji versi terbaru + jalur upgrade.

## Aturan WPF/XAML
- Warna hanya di `Themes/Palette.Light.xaml` & `Palette.Dark.xaml` (kunci identik) dan dirujuk dengan **DynamicResource**.
  StaticResource ke kunci palet = tidak ikut ganti tema.
- Converter **bukan resource**: pakai `{x:Static conv:Conv.Nama}` (`Converters/Converters.cs`).
- Merged dictionary: Palette → Theme → EditorTemplates → PageTemplates; StaticResource hanya ke kunci di kamus sebelumnya.
  `App.xaml` tidak boleh mendeklarasikan resource langsung.
- Layout responsif: header Auto · konten ScrollViewer * · tombol aksi Auto (selalu terlihat). Target terkecil 853×440 DIP.
- Halaman baru: ViewModel di Presentation + DataTemplate di `PageTemplates.xaml` + daftar di `PageTemplateSelector`.

## Batasan lingkungan AI
- Sandbox AI (Linux) **tidak bisa** mem-build/menjalankan proyek WPF. Yang bisa diverifikasi di sana: build Core/
  Infrastructure/Presentation/Tests + seluruh test + cek statis XAML. Tampilan WPF & printer diuji pengguna di Windows.
- Jangan pernah menyatakan build/test berhasil bila belum benar-benar dijalankan.
- Repo publik: jangan masukkan database lama (`salon.sqlite`), binary, kode hasil dekompilasi, atau data pribadi
  (nama orang, nama salon asli, password lama). Data uji memakai nama generik.

## Konvensi kerja
- Bahasa UI & dokumen: Bahasa Indonesia formal. Kode & komentar: Inggris.
- Asumsi baru dicatat di BUSINESS_RULES (log keputusan K-nomor / asumsi A-nomor), bukan diputuskan diam-diam.
- Setiap fitur: test di `tests/` + baris di `docs/TEST_CASES.md` + skenario singkat di `docs/UAT_RESPONSIVE_CHECKLIST.md`
  (Test Step ringkas, Expected Result satu baris) + entri `CHANGELOG.md`.

## M4 — Laporan (spesifikasi disetujui: `docs/BUSINESS_RULES.md` v0.7 §14–16, aturan L1–L10, D1–D5, K20–K25, R1–R5, T1–T4)
| Tahap | Isi | Status |
|---|---|---|
| M4a | Migrasi 003, izin laporan, kerangka laporan, export xlsx/PDF, Rekap Kas Harian, Pendapatan, Komisi Capster | Selesai |
| M4b | Jasa & Margin (bruto, K21; biaya bahan dari `treatment_line.material_cost`, estimasi resep bila NULL), Produk & Laba Kotor | Selesai |
| M4c | Stok (posisi, mutasi, pemakaian bahan), Pembatalan (dari `audit_log`/`cancelled_by`), Kunjungan Customer + penanda opsional di Registrasi (K22–K24) | Selesai |
| M4d | Reset Data Transaksi (khusus role ADMIN, R1–R5, D1–D5) + Restore Backup | Selesai |

Kerangka laporan (pakai ulang untuk laporan baru):
- Core: `Reports/ReportModels.cs` (ReportDocument/Section/Column, ReportFormat), `ReportPeriods.cs`, `ReportBuilders.cs`, data di `ReportData.cs`.
- Infrastructure: `Services/ReportService.cs` (query), `Export/XlsxWriter.cs` (xlsx tanpa NuGet).
- Presentation: `ViewModels/Reports/ReportPages.cs` — turunkan `ReportPageViewModel`, implement `BuildDocument`, panggil `Activate()`.
- Desktop: satu `ReportTemplate` + `Controls/ReportGrid.cs`; cetak A4/PDF di `Services/ReportPrinting.cs`.
- Laporan baru = data record + builder + query + VM + entri menu (izin sesuai §15) + test. Tidak perlu XAML baru.

## Rilis & installer (v2.0.0, panduan: `docs/RELEASE.md`)
Keputusan: **framework-dependent** (PC kasir butuh .NET 10 Desktop Runtime x64; installer memeriksanya), **per-machine**
(`C:\Program Files\POS Salon`), exe **POSSalon.exe**, build **lokal + GitHub Actions**.
- Publish profile `src/MSPASalon.Desktop/Properties/PublishProfiles/win-x64.pubxml` (single file, IncludeNativeLibrariesForSelfExtract,
  ReadyToRun, JANGAN PublishTrimmed). `build-installer.ps1` = test → publish → ISCC.
- `installer/POSSalon.iss`: `AppId` JANGAN diubah; data di `%LOCALAPPDATA%\MSPASalon\` tidak disentuh; [Run] memakai `runasoriginaluser`.
- Backup sebelum upgrade dilakukan aplikasi (`DatabaseInitializer.BackupBeforeUpgrade`), bukan installer (installer berjalan sebagai admin,
  bukan user kasir).
- `.github/workflows/build.yml`: Windows runner — test, build solution (WPF ikut terverifikasi), installer artifact; tag `v<Version>` → Release.
  Hasil run bisa dicek dengan `gh api repos/ezarelz/pos-salon/actions/runs`.
- Rilis baru: naikkan `<Version>` di `Directory.Build.props` + CHANGELOG → merge → tag `v<Version>` → push tag.
