# UAT — Responsivitas UI & Fungsional (M1–M4a)

Jalankan di Windows. Ubah skala di **Settings → System → Display → Scale**, resolusi di **Display resolution**.
Hasil: ✔ / ✘ + catatan singkat.

## Matriks layar

| # | Resolusi | Skala | Area efektif (DIP) | Hasil |
|---|---|---|---|---|
| R1 | 1920×1080 | 100% | 1920×1040 | |
| R2 | 1920×1080 | 150% | 1280×693 | |
| R3 | 1366×768 | 100% | 1366×728 | |
| R4 | 1366×768 | 125% | 1093×574 | |
| R5 | 1280×720 | 100% | 1280×680 | |
| R6 | 1280×720 | 125% | 1024×536 | |
| R7 | 1280×720 | 150% | 853×440 | |

## Skenario (ulangi untuk setiap baris matriks)

| ID | Test Step | Expected Test Result |
|---|---|---|
| UI-01 | Buka aplikasi → layar login | Login tampil utuh, tombol Masuk terlihat |
| UI-02 | Login → main window | Jendela muat di layar; maximize otomatis di R4–R7 |
| UI-03 | Resize main window ke ukuran minimum | Menu menjadi ikon saja; tidak ada tombol yang hilang |
| UI-04 | Lebarkan kembali ke > 1000 DIP | Menu kembali lengkap |
| UI-05 | Master Produk → Tambah | Editor muat di layar; tombol Simpan/Batal terlihat |
| UI-06 | Editor Produk: perkecil jendela | Form menjadi 1 kolom; konten bisa di-scroll; footer tetap terlihat |
| UI-07 | Editor Jasa: tambah 6 bahan resep | Grid resep bisa di-scroll; margin & tombol Simpan terlihat |
| UI-08 | Simpan dengan input salah (harga "abc") | Pesan error tampil di footer, di samping tombol |
| UI-09 | Daftar master di jendela sempit | Toolbar turun ke baris kedua; grid tetap terbaca |
| UI-10 | Navigasi keyboard: Tab di editor, Enter, Esc | Fokus berurutan; Enter = Simpan; Esc = Batal |
| UI-11 | Daftar: Ctrl+N, Enter, Delete, F5 | Tambah / Ubah / Hapus / Muat ulang |
| UI-12 | Pindah jendela antar monitor beda skala (bila ada) | Teks tetap tajam (Per-Monitor DPI) |

## Fungsional singkat M1

| ID | Test Step | Expected Test Result |
|---|---|---|
| F-01 | Login admin/admin | Diminta ganti password; setelah ganti masuk dashboard |
| F-02 | Pengaturan → Import Data Lama → pilih salon.sqlite lama | Ringkasan import tampil; file lama tidak berubah |
| F-03 | Master Produk → tandai Shampo "Bahan habis pakai" | Tersimpan |
| F-04 | Master Jasa → Cuci Rambut → resep Shampo 0,1 | Tampil "≈ 20 ml" (bila isi 200 ml); margin terhitung |
| F-05 | Dashboard | Jasa tanpa resep & stok di bawah minimum tampil |
| F-06 | Role & Hak Akses → tambah role baru | Role tersimpan; user dengan role itu hanya melihat menu sesuai hak |
| F-07 | Login sebagai kasir | Menu Master Produk/User tidak tampil |
| F-08 | Backup Database → pilih folder | File `mspasalon_yyyyMMdd_HHmmss.db` terbentuk |

## Fungsional M2/M3 (uji di Windows)

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-10 | Registrasi Customer → Tambah: customer, Cuci Rambut + capster → Simpan | Nomor `YYMM/RG/0001`, status MENUNGGU; ditawarkan "Proses treatment sekarang?" | |
| F-11 | Jawab Ya | Tab Proses Treatment terbuka, registrasi terpilih di antrian, pratinjau bahan (Shampo −0,1) tampil | |
| F-12 | Mulai Treatment → + Tambah Jasa (Creambath, capster lain) → Simpan Perubahan Jasa | Subtotal naik; Shampo menjadi −0,2; Masker muncul | |
| F-13 | Diskon 5.000; Tunai; uang diterima kurang dari total → Selesai & Bayar | Pesan "Uang diterima…"; diskon & uang diterima tidak hilang | |
| F-14 | Tombol "Uang pas"/isi cukup → Selesai & Bayar → Cetak nota | Status LUNAS; antrian kosong; nota 58 mm tercetak penuh selebar kertas (32 karakter), tidak terpotong | |
| F-15 | Metode QRIS + referensi | Tidak ada kembalian; referensi tercetak di nota | |
| F-16 | Stok bahan dibuat kurang (adjustment) lalu selesaikan treatment | Pratinjau merah + peringatan; treatment tetap LUNAS; stok minus | |
| F-17 | Riwayat Treatment → pilih LUNAS → Batalkan (admin, isi alasan) | Status BATAL; stok bahan kembali; login kasir: tombol batal nonaktif | |
| F-18 | Penjualan Produk → Tambah: produk sama 2× → Bayar & Simpan | Baris digabung; kembalian tampil; stok berkurang; tawaran cetak | |
| F-19 | Penjualan dengan qty melebihi stok | Ditolak; nomor FJ tidak terpakai | |
| F-20 | Pembelian → supplier, produk, qty, harga → Simpan | Stok bertambah; harga pokok master tidak berubah | |
| F-21 | Stock Adjustment −qty melebihi stok | Ditolak; adjustment wajar tersimpan dengan alasan | |
| F-22 | Kartu Stok → pilih Shampo, periode bulan ini | Saldo awal, mutasi (pembelian/treatment/adjustment), saldo akhir = stok di master | |
| F-23 | Ulangi F-11..F-14 pada R7 (853×440 DIP) | Antrian tetap terlihat; isi detail bisa di-scroll; tombol Selesai & Bayar selalu terlihat | |

## Dashboard & mode gelap (M3.1)

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-24 | Selesaikan 1 treatment + 1 penjualan → buka Dashboard | Pendapatan, client selesai, transaksi terakhir, rekap metode terisi | |
| F-25 | Batalkan penjualan tadi → Dashboard (muat ulang) | Pendapatan turun; "1 batal" tampil | |
| F-26 | Klik tombol cepat "Proses Treatment" | Tab Proses Treatment terbuka | |
| F-27 | Menu bawah → Mode Gelap; buka Produk, editor Jasa, Proses Treatment, Kartu Stok | Semua teks terbaca; ComboBox, tabel, tab, scrollbar ikut gelap | |
| F-28 | Tutup aplikasi → buka lagi | Login & main window langsung mode gelap; Mode Terang mengembalikan | |

## Nota (M3.2)

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-29 | Pengaturan Salon → Pilih Logo (PNG) | Pratinjau tampil; status "Logo nota tersimpan" | |
| F-30 | Treatment Barber + Cuci Rambut ×2 → bayar → cetak 58 mm | Logo di tengah; nama, alamat, telp; `Barber x 1`, `Cuci Rambut x 2`; tanpa nama capster | |
| F-31 | Hapus Logo → cetak ulang dari Riwayat | Nota tanpa logo, header teks tetap | |

## Laporan (M4a)

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-32 | Laporan → Rekap Kas Harian (hari ini) | Total = dashboard; tunai di laci = total metode Tunai | |
| F-33 | Rekap Kas → Cetak Struk Rekap (58 mm) | Struk per metode, total, kolom uang fisik & paraf; tidak terpotong | |
| F-34 | Pendapatan → Bulan ini | Semua tanggal tampil; total = rekap metode bayar | |
| F-35 | Pendapatan → Excel → simpan | File terbuka di Excel; angka bisa dijumlah; tanggal terbaca | |
| F-36 | Pendapatan → PDF | Dialog cetak dengan Microsoft Print to PDF terpilih; PDF A4 bernomor halaman | |
| F-37 | Komisi → Tgl 1–15 → pilih satu capster → Cetak | Slip komisi capster dengan kolom tanda tangan | |
| F-38 | Login KASIR → menu Laporan | Hanya Rekap Kas Harian (+ Laporan Lainnya); dashboard tanpa komisi | |
| F-39 | Batalkan satu penjualan → Rekap Kas | Nota hilang dari rekap; catatan "1 dokumen dibatalkan" | |
| F-40 | Laporan di R7 (853×440) dan mode gelap | Filter, tombol, dan tabel terlihat; teks terbaca | |

## Laporan (M4b–M4c)

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-41 | Jasa & Margin → Bulan ini | Per jasa: bruto, komisi, bahan, margin; rekonsiliasi berakhir di margin setelah diskon | |
| F-42 | Produk & Laba Kotor → Bulan ini | Laba kotor = neto − HPP per produk | |
| F-43 | Laporan Stok → Bulan ini | Akhir = stok di Kartu Stok pada tanggal akhir; tab Pemakaian bahan terisi | |
| F-44 | Laporan Stok → Tampilkan: Di bawah minimum | Hanya produk di bawah minimum | |
| F-45 | Batalkan 1 penjualan → Pembatalan | Tampil dengan waktu, user, alasan | |
| F-46 | Kunjungan Customer (default) | Daftar "Perlu diingatkan" (30–60 hari) beserta No. HP | |
| F-47 | Master Customer → pilih customer → Riwayat Kunjungan | Daftar kunjungan terbaru di atas | |
| F-48 | Registrasi Baru → pilih customer lama | Kotak "Terakhir datang X hari lalu · jasa dengan capster" | |
| F-49 | Pengaturan Salon → Aktif 60, Tidak aktif 30 → Simpan | Ditolak dengan pesan batas hari | |
| F-50 | Login KASIR → menu Laporan | Rekap Kas, Stok, Kunjungan Customer saja | |

## Reset & Restore (M4d) — uji dengan SALINAN database

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-51 | Login KASIR / role lain → menu Pengaturan | Restore Backup & Reset Data Transaksi tidak tampil | |
| F-52 | Login ADMIN → Reset Data Transaksi | Jumlah data & rentang tanggal tampil; tombol nonaktif | |
| F-53 | Isi password + ketik `reset` (huruf kecil) | Tombol tetap nonaktif | |
| F-54 | Ketik `RESET` → Reset → Tidak | Tidak ada perubahan | |
| F-55 | Pilih "pertahankan stok" → Reset → Ya | Pesan selesai + lokasi backup; transaksi 0; stok produk sama | |
| F-56 | Kartu Stok produk mana pun | Satu baris "Saldo awal" | |
| F-57 | Registrasi baru | Nomor `…/RG/0001` | |
| F-58 | Restore Backup → pilih file `…_sebelum-reset.db` → password → Restore | Ringkasan isi tampil; setelah restore kembali ke login; transaksi lama kembali | |
| F-59 | Restore → pilih file bukan backup (mis. .txt diganti .db) | Pesan "bukan database SQLite"/"bukan backup aplikasi" | |

## Installer (v2.0.0) — uji di PC/VM yang bersih bila memungkinkan

| ID | Test Step | Expected Test Result | Hasil |
|---|---|---|---|
| F-60 | Jalankan installer di PC tanpa .NET 10 Desktop Runtime | Pesan runtime belum ada; Yes membuka halaman unduhan | |
| F-61 | Pasang runtime → jalankan installer lagi | Terpasang di `C:\Program Files\POS Salon`; shortcut Start Menu | |
| F-62 | Buka dari Start Menu | Judul & ikon POS Salon; data lama (bila ada) terbaca | |
| F-63 | Mode gelap → tutup → buka lagi | Tetap gelap (palet tema terbaca dengan nama exe baru) | |
| F-64 | Pasang installer yang sama/lebih baru saat aplikasi terbuka | Aplikasi ditutup; tidak terpasang dobel di Apps | |
| F-65 | Uninstall | Program hilang; pesan lokasi data; `%LOCALAPPDATA%\MSPASalon` tetap ada | |

## Perbaikan v2.0.1 — stok di bawah minimum (K38)

| ID | Test Step | Expected Result | Hasil |
|---|---|---|---|
| F-66 | Produk stok 1, minimum 1 → buka Dashboard | Produk **tidak** tampil di "Stok di bawah minimum" | |
| F-67 | Ubah minimum produk itu menjadi 2 → muat ulang Dashboard | Produk tampil: stok 1, minimum 2 | |
| F-68 | Laporan Stok → filter "Di bawah minimum" | Isi sama dengan daftar Dashboard (produk minimum 0 tidak ikut) | |

## M5a — Cek integritas database saat startup (K36) — uji dengan SALINAN database

| ID | Test Step | Expected Result | Hasil |
|---|---|---|---|
| F-69 | Buka aplikasi normal (database sehat) | Langsung ke layar login, tanpa pesan apa pun | |
| F-70 | Tutup aplikasi; rusak file `mspasalon.db` (mis. buka & simpan di Notepad pada **salinan**); pastikan ada backup di folder `backup`; buka aplikasi | Muncul pesan "Database rusak" + tawaran pulihkan backup terbaru (nama & tanggal). Pilih **Ya** → pesan berhasil + lokasi file rusak; aplikasi lanjut ke login; data kembali | |
| F-71 | Ulangi F-70 tetapi kosongkan folder `backup` | Pesan "database rusak, tidak ada backup valid" + lokasi folder; aplikasi ditutup tanpa mengubah file | |

## M5b — Diskon fleksibel & edit harga (uji dengan database uji)

| ID | Test Step | Expected Result | Hasil |
|---|---|---|---|
| F-72 | ADMIN: Proses Treatment → Diskon: Persen 25% | Diskon & Total terhitung otomatis; Selesai & Bayar → LUNAS | |
| F-73 | Diskon: Total akhir → ketik total lebih kecil dari subtotal | Diskon = subtotal − total; total > subtotal ditandai salah dan ditolak | |
| F-74 | Login KASIR → diskon di atas 50% → Selesai & Bayar | Muncul dialog Persetujuan ADMIN; password salah ditolak; benar → LUNAS | |
| F-75 | ADMIN: ubah harga baris jasa (mis. promo 0) → Selesai & Bayar | Total sesuai harga baru; komisi capster tetap penuh (Laporan Komisi) | |
| F-76 | Login KASIR → Proses Treatment | Kolom harga jasa tidak bisa diketik | |
| F-77 | Penjualan Produk → Diskon header 10% | Total & diskon benar; di atas batas kasir minta persetujuan ADMIN | |
| F-78 | Pengaturan Salon → Diskon: pilihan "5, 15, 30", batas 40 → Simpan → buka Proses Treatment | Dropdown persen 5/15/30%; batas persetujuan 40% | |
| F-79 | Mode gelap + layar sempit (1280×720 skala 150%) di Proses Treatment | Panel diskon terbaca; tombol Selesai & Bayar tetap terlihat | |
| F-80 | Proses Treatment → Mulai, biarkan tab terbuka ±2 menit | Durasi "(x menit)" bertambah sendiri tanpa klik Muat ulang | |
| F-81 | Buka aplikasi (mode terang): Dashboard, Registrasi, Proses Treatment, Master Produk | Aksen Dusty Mauve, sidebar terang bergaris batas, tidak ada sisa warna teal | |
| F-82 | Toggle mode gelap di halaman yang sama | Semua teks terbaca, tombol utama mauve dengan teks gelap, input & tabel gelap | |
| F-83 | Klik/Tab ke TextBox, PasswordBox (login), ComboBox, DatePicker; arahkan mouse ke tombol & baris tabel | Fokus garis mauve; hover tombol mauve muda; hover baris abu muda; terpilih mauve muda | |
| F-84 | Layar 1366×768: Proses Treatment & Penjualan Produk (kontrol 36 px) | Tombol Selesai & Bayar / Simpan tetap terlihat (gulir bila perlu) | |
| F-85 | Login ADMIN, tinggi jendela normal | Semua grup tertutup muat tanpa scroll; Pengaturan di bawah dekat profil | |
| F-86 | Buka Operasional, Master Data, Laporan; pilih Proses Treatment → Data Produk → tab lain → Dashboard | Ketiga grup tetap terbuka; satu penanda aktif sesuai tab | |
| F-87 | Klik header Master Data; Tab/Enter/Space pada header; hover menu | Hanya Master Data tertutup; fokus terlihat; hover tidak memindahkan penanda | |
| F-88 | ☰ ringkas → ikon Laporan → pilih anak; buka lagi → Escape; klik luar; lebarkan | Flyout berlabel; tidak melebar; Escape kembalikan fokus; status grup kembali | |
| F-89 | Profil: ganti tema, Ganti Password (batal), Logout | Nama & peran tampil; tema berganti tanpa restart; tindakan berjalan | |
| F-90 | Login KASIR, mode lebar & ringkas | Tanpa Backup/Import/Pembelian/menu admin; grup kosong tidak tampil | |
| F-91 | Jendela pendek (tinggi ±500 DIP) | Sidebar bisa digulir; Pengaturan & anaknya terjangkau; tanpa scroll horizontal | |
