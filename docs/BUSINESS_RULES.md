# POS Salon — Business Rules (v0.8.1)

Dokumen ini adalah **sumber kebenaran** untuk aplikasi baru. Aplikasi lama hanya referensi.
Penanda: **[KEPUTUSAN]** = sudah disepakati pengguna · **[ASUMSI]** = default sementara, perlu konfirmasi, diisolasi agar mudah diubah.

---

## 0. Log Keputusan

| ID | Keputusan | Tanggal |
|---|---|---|
| K1 | Registry dan Process **tetap dua tahap terpisah**, tetapi Process **wajib terhubung** ke Registry: registrasi yang tersimpan langsung tersedia di antrian Process. | 2026-10-31 |
| K2 | Pembayaran **hanya di tahap Process**. Pengecualian: Penjualan Produk langsung memiliki pembayaran sendiri. | 2026-10-31 |
| K3 | Process **tidak memiliki baris produk yang ditagih**. Bahan habis pakai (mis. shampo) dikurangi otomatis dari stok melalui **backflush** berdasarkan resep jasa. | 2026-10-31 |
| K4 | Jasa dan capster **boleh ditambah/diganti** selama treatment berjalan. | 2026-10-31 |
| K5 | Operasional **single PC**, sehingga SQLite lokal cukup. | 2026-10-31 |
| K6 | Prioritas pertama: **seluruh jendela responsif**. Build harus bisa dari Windows maupun WSL (`EnableWindowsTargeting=true`). | 2026-10-31 |
| K7 | Kode dikirim sebagai ZIP, lalu dipindah ke repo GitHub (boleh publik). | 2026-10-31 |
| K8 | Metode pembayaran **hanya pencatatan** (Tunai, QRIS, Transfer, dst.). Tidak ada integrasi atau QR/barcode; QRIS diproses di sistem terpisah. | 2026-10-31 |
| K10 | Aplikasi untuk **pemakaian sendiri**: hapus master **diperbolehkan**, tanpa mekanisme reversal yang kompleks. | 2026-10-31 |
| K11 | **Pembatalan sederhana**: tidak ada dokumen void terpisah. *Batal* = status dokumen menjadi BATAL + baris stok dan pembayarannya dihapus dalam satu transaksi database. Nomor dokumen tetap tercatat dan tidak dipakai ulang. | 2026-10-31 |
| K12 | Hapus produk yang punya riwayat stok **diperbolehkan** dengan peringatan; kartu stok produk itu ikut terhapus, riwayat transaksi tetap terbaca dari snapshot. | 2026-10-31 |
| K13 | Presisi kuantitas **4 desimal** (terkecil 0,0001). | 2026-10-31 |
| K14 | Role bawaan **ADMIN** (= SA lama) dan **KASIR**; role baru bisa ditambah kapan saja dengan hak akses pilihan. | 2026-10-31 |
| K15 | Cetak nota ke **printer thermal 58 mm** (80 mm sebagai opsi), dibutuhkan di M2. | 2026-10-31 |
| K19 | Format nota: logo (opsional) di tengah → nama salon → alamat → telp. Baris item `Nama x qty  harga`; **nama capster tidak dicetak**; jasa yang sama (nama & harga sama) dalam satu nota digabung jadi satu baris dengan qty. Berlaku juga untuk penjualan produk. | 2026-10-31 |
| K16 | **Import master data** dari database lama (bukan transaksi); data awal dianggap sudah benar. | 2026-10-31 |
| K17 | Export laporan Excel/PDF tetap dibutuhkan (M4). | 2026-10-31 |
| K18 | Asumsi A2, A3, A4, A6, A7 disetujui sebagai default (tidak dikoreksi pengguna). | 2026-10-31 |
| K9 | Resep bahan diisi sebagai **pemakaian per 1 customer/jasa dalam satuan stok desimal**, mis. Cuci Rambut memakai Shampo **0,100 BTL**. | 2026-10-31 |
| K20 | Diskon nota **tidak** memotong komisi capster; komisi = komisi master jasa saat treatment LUNAS (§11). | 2026-10-31 |
| K21 | Laporan margin per jasa memakai nilai **bruto**; diskon nota dan neto hanya di baris total. Tidak ada alokasi diskon ke baris jasa. | 2026-10-31 |
| K22 | **Kunjungan customer** = treatment LUNAS saja. Treatment BATAL dan penjualan produk tidak dihitung. | 2026-10-31 |
| K23 | Status kunjungan: **Aktif** < 30 hari · **Perlu diingatkan** 30–60 hari · **Tidak aktif** > 60 hari sejak kunjungan terakhir; batas dapat diubah di Pengaturan Salon. | 2026-10-31 |
| K24 | Penanda "terakhir datang X hari lalu" di layar Registrasi, **opsional** (aktif/nonaktif di Pengaturan Salon). | 2026-10-31 |
| K25 | Pilihan cepat periode laporan komisi: 1–15, 16–akhir bulan, 1 bulan penuh, plus tanggal bebas. | 2026-10-31 |
| K38 | **Stok di bawah minimum** (Dashboard & filter Laporan Stok) = stok **lebih kecil** dari stok minimum. Stok **sama dengan** minimum tidak ditampilkan. Minimum 0 = tidak dipantau (dashboard tetap menampilkan stok minus). Atur minimum per produk sesuai kebiasaan belanja. | 2026-11-22 |
| K39 | **Fitur DP (M5c) DITUNDA.** DP belum diberlakukan di salon; pemilik menghitung DP secara **manual di luar sistem**. Aturan DP (K33–K35, A9, A13, bagian DP di R2/R4, P9, P10, Y6, baris DP §12, rekap uang masuk §13a, bagian DP §17) **belum berlaku** dan tidak ada di aplikasi; disimpan sebagai rancangan untuk scope berikutnya saat bisnis sudah ramai. Yang berlaku sekarang: K2 & R2 versi lama (tidak ada pembayaran/DP di registrasi), rekap pembayaran = Σ tagihan per metode. | 2026-12-05 |
| K26 | **Diskon** di Proses Treatment & Penjualan Produk diisi tiga cara: **persen** (dropdown), **nominal**, atau **total akhir** (diskon = subtotal − total yang diketik). Ketiganya disimpan sebagai **diskon nominal di header** + tipe + persen. | 2026-12-04 |
| K27 | **Total akhir tidak boleh lebih besar dari subtotal**. Biaya tambahan dicatat sebagai jasa tambahan, bukan menaikkan total. | 2026-12-04 |
| K28 | Pilihan persen default **10%, 25%, 50%**, diatur di Pengaturan Salon. Hasil persen dibulatkan ke Rupiah bulat. | 2026-12-04 |
| K29 | Batas diskon **KASIR maks. 50%** dari subtotal (diatur di Pengaturan Salon). Di atas batas → aplikasi meminta **password ADMIN**; nama ADMIN penyetuju tercatat di dokumen. | 2026-12-04 |
| K30 | Alasan diskon **opsional**. | 2026-12-04 |
| K31 | **Harga jasa per baris** boleh diedit saat Proses (naik/turun, ≥ 0) via **hak akses** (default hanya ADMIN, A10). Harga master asli disimpan (`list_price`); perubahan tercatat di `audit_log`. Komisi tetap dari master (K20, A14). | 2026-12-04 |
| K32 | Penjualan Produk mendapat **diskon header** (K26) di samping diskon per baris (S2); batas K29 berlaku untuk total diskon (baris + header). Edit harga baris **tidak** berlaku untuk produk (A11). | 2026-12-04 |
| K33 | **[DITUNDA — next scope, lihat K39]** **DP opsional di Registrasi** (jumlah, metode, referensi opsional). **Hanya dicatat, tanpa cetak** bukti DP. Mengubah K2 & R2 (§3). | 2026-12-04 |
| K34 | **[DITUNDA — next scope, lihat K39]** Saat bayar: **Sisa bayar = Total − DP**. Bila **DP > Total**, kasir memilih kelebihan **dikembalikan via Transfer** (pengembalian dana, referensi opsional) atau **hangus** (pendapatan lain-lain). | 2026-12-04 |
| K35 | **[DITUNDA — next scope, lihat K39]** Registrasi/treatment ber-DP yang **dibatalkan → DP hangus** (pendapatan lain-lain), tidak dikembalikan. Pembatalan registrasi ber-DP & pembatalan treatment LUNAS ber-DP **hanya ADMIN**, alasan wajib (A9). | 2026-12-04 |
| K36 | **Cek integritas DB** (`PRAGMA quick_check`) saat aplikasi dibuka; bila rusak → pesan jelas + tawaran **Restore dari backup terbaru**. | 2026-12-04 |
| K37 | **(DIBATALKAN)** Backup otomatis harian **tidak** dibuat; backup tetap **manual** lewat menu Backup Database. | 2026-12-04 |
| R1 | Reset data transaksi: Admin memilih perlakuan stok setiap kali reset — (a) nolkan semua, atau (b) stok saat ini menjadi saldo awal (OPENING). | 2026-10-31 |
| R2 | Reset **tidak** menghapus customer; customer uji coba dihapus manual lewat Master Customer (disarankan setelah reset). | 2026-10-31 |
| R3 | Pengaman reset: pratinjau jumlah data, password ulang + ketik "RESET", backup otomatis wajib (gagal → batal), satu transaksi atomik, jejak audit permanen. | 2026-10-31 |
| R4 | Ada transaksi lebih tua dari 14 hari → **peringatan keras**, reset tidak diblokir. | 2026-10-31 |
| R5 | Menu **Restore dari Backup** dibuat bersama Reset (khusus ADMIN). | 2026-10-31 |
| T1 | Migrasi 003 (M4a): snapshot biaya bahan per baris jasa, `cancelled_by` pada dokumen, tabel `audit_log`, indeks pendukung laporan. | 2026-10-31 |
| T2 | Satu kerangka halaman laporan: filter periode, kartu ringkasan, tabel, tombol Cetak / Excel / PDF / Muat ulang. | 2026-10-31 |
| T3 | Export **.xlsx** dibuat tanpa library tambahan (penulis xlsx internal). | 2026-10-31 |
| T4 | **PDF lewat dialog cetak** dengan printer *Microsoft Print to PDF* terpilih otomatis bila tersedia (tampilan = cetak A4). | 2026-10-31 |
| T5 | Migrasi **004** (M5, sudah berlaku): kolom diskon (`discount_type`, `discount_percent`, `discount_reason`, `discount_approved_by`) di treatment & sale; `list_price` di `treatment_line`; setting di `app_setting` (daftar persen diskon, batas diskon kasir). Jangan ubah 001–003. | 2026-12-04 |

---

## 1. Aturan Global

| Aturan | Ketentuan |
|---|---|
| Uang | Rupiah bulat (tanpa sen). Disimpan sebagai INTEGER, dihitung dengan `decimal`. Tidak ada PPN/PB1 **[ASUMSI A1]**. |
| Kuantitas | Desimal **4 digit** (mis. 0,1 BTL; terkecil 0,0001) **[K13]**. Disimpan sebagai INTEGER × 10.000, sehingga tidak ada error floating-point. Input menerima koma maupun titik sebagai pemisah desimal, tanpa pemisah ribuan. |
| Pembulatan | Karena semua input harga, diskon, dan komisi berupa Rupiah bulat, tidak ada pembulatan di transaksi. Input qty lebih dari 4 desimal ditolak (tidak dibulatkan diam-diam). Nilai biaya bahan (qty × harga pokok) dibulatkan ke Rupiah terdekat per baris. |
| Siklus dokumen | Setiap dokumen memiliki status eksplisit. Dokumen yang sudah **diposting tidak bisa diedit atau dihapus**, hanya bisa **dibatalkan** dengan alasan (hak akses khusus) **[K11]**: status menjadi BATAL dan efek stok/pembayarannya dihapus dalam satu transaksi. |
| Atomik | Satu aksi bisnis (simpan, posting, batal) = satu transaksi database. Gagal di titik mana pun berarti seluruhnya batal. |
| Penomoran | Format lama dipertahankan: `YYMM/KODE/0001`, reset bulanan per kode. Nomor diambil **di dalam transaksi yang sama** dengan penyimpanan dokumen, sehingga tidak ada gap akibat gagal simpan. Database menjamin UNIQUE. |
| Tanggal | Disimpan lengkap dengan jam (waktu lokal). |
| Hapus master | Diperbolehkan **[K10]**. Transaksi menyimpan snapshot kode, nama, dan harga, sehingga riwayat tetap terbaca setelah master dihapus. |

## 2. Master Data

| Master | Atribut kunci & aturan |
|---|---|
| Customer | Kode, nama, HP, jenis kelamin, member, aktif. Tersedia customer default **"UMUM / Walk-in"**. |
| Produk | Kode, nama, kategori, **satuan stok** (mis. BTL), harga pokok, harga jual, stok min/max, flag *dijual* / *bahan habis pakai* (boleh keduanya). Opsional: **isi per satuan** (mis. 1 BTL = 200 ml), hanya sebagai informasi bantu. |
| Jasa | Kode, nama, harga, **komisi nominal per jasa**, **resep bahan (BOM)**. |
| Resep Jasa (BOM) | Per jasa: daftar bahan + **qty pemakaian per 1 customer dalam satuan stok, desimal hingga 4 digit**. Contoh: Cuci Rambut = Shampo **0,100 BTL**; Creambath = Shampo 0,100 BTL + Masker Rambut 0,150 BTL. Qty > 0; produk harus berflag *bahan habis pakai*; satu produk maksimal sekali per resep. Bila *isi per satuan* diisi, layar menampilkan ekuivalennya (0,100 BTL × 200 ml = 20 ml) sebagai bantuan. |
| Karyawan | Kode, nama, jabatan, flag capster, aktif. |
| User | Username, karyawan terkait, role (**SA / Admin / Kasir**, hak akses sama seperti aplikasi lama), password ter-hash. |
| Supplier, Kategori, Cabang | Seperti aplikasi lama. |

## 3. Registry (Pendaftaran Customer)

**Proses bisnis:** customer datang → resepsionis memilih customer, jasa, dan capster per jasa → Simpan → registrasi masuk **antrian Process**.

| Aturan | Ketentuan |
|---|---|
| R1 | Wajib: customer dan minimal 1 baris jasa. Capster wajib per baris jasa dan harus karyawan aktif berflag capster. |
| R2 | Harga jasa diambil dari master saat dipilih (snapshot). **Tidak ada diskon dan pembayaran** di registrasi. *(Rancangan DP opsional di registrasi — K33 — DITUNDA, lihat K39.)* |
| R3 | Status setelah Simpan: **MENUNGGU**. |
| R4 | Selama MENUNGGU, registrasi masih boleh diedit atau dibatalkan (alasan wajib). *(Rancangan aturan DP pada registrasi — A13, K35 — DITUNDA, lihat K39.)* |
| R5 | Setelah Process dimulai, registrasi **terkunci**. Perubahan jasa/capster dilakukan di layar Process (K4). |
| R6 | Registrasi tidak memengaruhi stok, pendapatan, maupun komisi. |

## 4. Process (Treatment & Pembayaran)

**Proses bisnis:** kasir memilih registrasi dari antrian → **Mulai** (jam masuk tercatat) → treatment berjalan (jasa/capster boleh berubah) → **Selesai & Bayar** → posting.

| Aturan | Ketentuan |
|---|---|
| P1 | Process **hanya bisa dibuat dari registrasi** (relasi wajib) dan **satu registrasi = satu process** (UNIQUE). Nomor process = nomor registrasi. |
| P2 | Saat Mulai: baris jasa + capster disalin dari registrasi, status menjadi **DIKERJAKAN**, `time_in` = saat ini. |
| P3 | Selama DIKERJAKAN: boleh tambah, hapus, atau ganti jasa dan capster. Minimal 1 jasa tersisa saat posting. Jasa yang **sudah ada** mempertahankan harga snapshot-nya; jasa **baru/diganti** memakai harga master saat itu (v0.4). **Harga per baris boleh diedit** (naik/turun, ≥ 0; mis. promo gratis = 0) via hak akses, default hanya ADMIN; harga master asli disimpan `list_price`, perubahan tercatat di `audit_log` (K31). |
| P4 | Total = Σ harga jasa final − diskon. Diskon di level header, diisi via **persen / nominal / total akhir** (K26–K28), tetap tersimpan sebagai **nominal**. 0 ≤ diskon ≤ subtotal (K27). Batas KASIR 50%; di atasnya butuh password ADMIN (K29). Alasan opsional (K30). Menggantikan A2. |
| P5 | Posting (Selesai & Bayar), dalam **satu transaksi database**: `time_out` & durasi; snapshot komisi per baris (capster final); backflush bahan (bagian 5); pencatatan pembayaran (bagian 9); status **LUNAS**; status registrasi **SELESAI**. |
| P6 | Pembayaran wajib lunas saat posting; tidak ada piutang **[ASUMSI A3]**. |
| P7 | Process yang belum diposting boleh dibatalkan (alasan wajib). Registrasi ikut berstatus BATAL. Tidak ada efek stok. |
| P8 | Process yang sudah LUNAS hanya bisa **dibatalkan** oleh user dengan hak *Batalkan Dokumen yang Sudah Diposting* (alasan wajib): status BATAL, baris backflush dan pembayaran dihapus, komisi tidak dihitung **[K11]**. |
| P9 | **[DITUNDA — next scope, lihat K39]** **DP:** bila registrasi ber-DP, **Sisa bayar = Total − DP**. Yang dicatat saat posting = sisa (baris **PELUNASAN**); DP sudah masuk kas saat registrasi (baris **DP**). Bila **DP > Total**, kasir memilih kelebihan **dikembalikan via Transfer** (baris **PENGEMBALIAN**, uang keluar) atau **hangus** (pendapatan lain-lain) (K34). |
| P10 | **[DITUNDA — next scope, lihat K39]** Pembatalan treatment **LUNAS ber-DP** (P8) hanya **ADMIN**: DP **hangus** jadi pendapatan lain-lain, tidak dikembalikan (K35, A9). |

**Status:**
```
Registry : MENUNGGU → DIPROSES → SELESAI
               └→ BATAL           └→ BATAL (bila process dibatalkan sebelum posting)
Process  : DIKERJAKAN → LUNAS → BATAL
               └→ BATAL
```

## 5. Backflush Bahan Habis Pakai

| Aturan | Ketentuan |
|---|---|
| B1 | Dijalankan **otomatis saat posting Process**, berdasarkan jasa **final** (setelah perubahan selama treatment). |
| B2 | Qty backflush = Σ (qty resep per jasa × jumlah baris jasa tersebut) per produk. Contoh: process berisi Cuci Rambut (Shampo 0,100) + Creambath (Shampo 0,100; Masker 0,150), maka stok Shampo berkurang **0,200 BTL** dan Masker **0,150 BTL**. Tanpa konversi satuan, karena resep sudah dalam satuan stok. |
| B3 | Jasa tanpa BOM tidak mengurangi stok (tidak error). |
| B4 | Backflush **tidak boleh menggagalkan** penyelesaian treatment yang sudah dikerjakan. Bila stok tidak cukup, stok boleh negatif dan transaksi diberi tanda peringatan di dashboard **[ASUMSI A4]**. |
| B5 | Qty yang di-backflush adalah **standar**. Selisih pemakaian aktual dikoreksi melalui **Stock Opname/Adjustment** berkala. Qty tidak bisa diubah per transaksi **[ASUMSI A5]**. |
| B6 | Setiap baris backflush tercatat di stock ledger dengan referensi process + jasa + produk, dibatasi UNIQUE agar tidak bisa terposting ganda. |
| B7 | Nilai pemakaian = qty × harga pokok produk saat posting (snapshot) **[ASUMSI A6: standard cost, bukan moving average]**. |

## 6. Penjualan Produk Langsung

| Aturan | Ketentuan |
|---|---|
| S1 | Customer wajib (default "UMUM / Walk-in"). Hanya produk berflag *dijual*. |
| S2 | Per baris: qty > 0, harga ≥ 0, **diskon nominal per baris** 0 ≤ diskon ≤ qty × harga. Total baris = qty × harga − diskon. |
| S3 | Grand total = Σ total baris; header harus sama dengan Σ detail (divalidasi sistem dan database). |
| S4 | Penjualan langsung **diposting saat dibayar** ("Bayar & Simpan"): stok berkurang + pembayaran tercatat + status POSTED, dalam satu transaksi. Tidak ada DRAFT di M3 (penyederhanaan v0.4: penjualan kasir selalu dibayar di tempat). |
| S5 | Stok tidak cukup akan **menolak posting** **[ASUMSI A7]**. |
| S6 | Pembayaran wajib lunas (bagian 9). Pembatalan setelah posting menghapus baris stok dan pembayarannya **[K11]**. |

## 7. Pembelian

Supplier wajib. Posting menambah stok dan mencatat harga beli per baris. Harga pokok master **tidak** diperbarui otomatis **[ASUMSI A8]**. Pembatalan menghapus baris stoknya, dan ditolak bila akan membuat stok negatif.

## 8. Stock Adjustment / Opname

Qty bertanda (+/−), alasan wajib, dinilai dengan **harga pokok** (bukan harga jual seperti aplikasi lama). Posting membuat baris ledger; pembatalan menghapusnya. Adjustment yang membuat stok produk **negatif ditolak** (v0.4); begitu pula pembatalan adjustment (+) bila barangnya sudah terpakai.

## 9. Pembayaran

| Aturan | Ketentuan |
|---|---|
| Y1 | Metode pembayaran adalah **daftar master sederhana**: Tunai, QRIS, Transfer (bisa ditambah, mis. Debit). Fungsinya **pencatatan saja**, tanpa integrasi, QR, atau barcode **[K8]**. |
| Y2 | Satu metode per transaksi. |
| Y3 | **Tunai:** bayar ≥ total, kembalian = bayar − total. Kurang bayar → posting ditolak. |
| Y4 | **Non-tunai:** jumlah otomatis = total (tidak ada kembalian). Nomor referensi **opsional** (mis. 4 digit terakhir atau ID transaksi QRIS) untuk mencocokkan dengan sistem QRIS terpisah. |
| Y5 | Pembayaran disimpan di tabel tersendiri (metode, total, diterima, kembalian, referensi), sehingga laporan harian bisa menampilkan **rekap per metode** (Tunai vs QRIS vs Transfer) untuk pencocokan kas dan mutasi. |
| Y6 | **[DITUNDA — next scope, lihat K39]** Baris pembayaran memiliki **jenis** (M5): **DP** (diterima di registrasi), **PELUNASAN** (sisa saat Process LUNAS), **PENGEMBALIAN** (kelebihan DP dikembalikan, uang keluar). Rekap kas per metode = Σ uang masuk (DP + pelunasan) − pengembalian (§13a). |

## 10. Stock Ledger

Stok on-hand = Σ ledger (masuk − keluar). Sumber: Pembelian (+), Penjualan (−), Backflush Process (−), Adjustment (±), Pembatalan dokumen menghapus baris ledger dokumen itu **[K11]**. Kolom saldo di master hanya **cache** yang diperbarui dalam transaksi yang sama dan dapat direkonsiliasi ulang dari ledger.

## 11. Komisi

Komisi = nominal komisi jasa (snapshot saat posting Process) yang dikreditkan ke **capster final** baris tersebut. Process BATAL tidak menghasilkan komisi. Laporan komisi hanya membaca snapshot, bukan master.
Diskon nota **tidak** mengurangi komisi (K20): capster tidak menentukan diskon.
Komisi juga **tidak terpengaruh edit harga baris** (A14): tetap dari snapshot master jasa, termasuk bila harga baris diedit menjadi 0 (promo gratis).

## 12. Implikasi Akuntansi (referensi; aplikasi ini bukan GL)

| Kejadian | Jurnal ekuivalen |
|---|---|
| Penjualan produk diposting | Dr Kas/Bank · Cr Pendapatan Produk; Dr HPP Produk · Cr Persediaan |
| Process diposting | Dr Kas/Bank · Cr Pendapatan Jasa (neto diskon); Dr **Biaya Bahan Jasa** · Cr Persediaan (backflush) |
| DP diterima di registrasi *(DITUNDA, K39)* | Dr Kas/Bank · Cr **Uang Muka Pelanggan** (bukan pendapatan) |
| Treatment LUNAS dengan DP *(DITUNDA, K39)* | Dr Uang Muka + Dr Kas/Bank (sisa) · Cr Pendapatan Jasa (total) |
| Kelebihan DP dikembalikan *(DITUNDA, K39)* | Dr Uang Muka · Cr Bank (Transfer) |
| DP hangus (batal / kelebihan tak diambil) *(DITUNDA, K39)* | Dr Uang Muka · Cr **Pendapatan Lain-lain** |
| Komisi | Dr Beban Komisi · Cr Utang Komisi Karyawan |
| Pembelian | Dr Persediaan · Cr Kas/Utang Usaha |
| Adjustment | Dr/Cr Selisih Persediaan · Cr/Dr Persediaan |
| Batal | Jurnal dokumen asal dianggap tidak pernah terjadi (dihapus dari laporan) |

Laporan **Total Pendapatan** = Penjualan POSTED + Process LUNAS. Registry **bukan** pendapatan (memperbaiki double-count di aplikasi lama).

## 13a. Dashboard (definisi angka)

| Angka | Definisi |
|---|---|
| Pendapatan hari ini | Σ grand total treatment **LUNAS** + penjualan **POSTED** dengan waktu posting hari ini (setelah diskon). Dokumen BATAL tidak dihitung. |
| Client selesai | Jumlah treatment LUNAS hari ini. Rata-rata = pendapatan jasa ÷ client selesai. |
| Antrian | Kondisi saat ini: registrasi MENUNGGU + treatment DIKERJAKAN (tidak dibatasi tanggal). |
| Rekap pembayaran | Per metode, Σ jumlah tagihan (bukan uang diterima), sehingga total rekap = pendapatan dan baris tunai = uang yang seharusnya ada di laci. *(Rancangan M5c: Σ uang masuk DP + pelunasan − pengembalian — DITUNDA, lihat K39.)* |
| Stok di bawah minimum | Produk aktif dengan stok **<** stok minimum (K38), diurutkan dari selisih terbesar, maks. 50 baris. |
| Kinerja capster | Per capster: jumlah client, jumlah jasa, nilai jasa **sebelum** diskon nota (diskon ada di level header, P4). |

## 13. Asumsi (✔ = disetujui sebagai default, K18)

| ID | Asumsi default | Dampak bila berubah |
|---|---|---|
| A1 | Tanpa pajak | Tambah komponen pajak di total |
| A2 | ~~Diskon Process nominal di header~~ — **digantikan K26–K30** (persen/nominal/total akhir) | — |
| A3 ✔ | Process wajib lunas, tanpa piutang | Tambah status piutang & pelunasan |
| A4 ✔ | Backflush boleh membuat stok negatif (dengan peringatan) | Blokir posting saat stok kurang |
| A5 | Qty backflush standar, tidak bisa diubah per transaksi | Tambah layar koreksi bahan per process |
| A6 ✔ | Biaya = harga pokok master (standard cost) | Moving average dari pembelian |
| A7 ✔ | Penjualan langsung ditolak bila stok kurang | Izinkan negatif |
| A8 | Pembelian tidak mengubah harga pokok master | Update otomatis / moving average |
| A9 ⏸ | **[DITUNDA — next scope, lihat K39]** Treatment ber-DP yang sudah LUNAS lalu dibatalkan → **DP hangus** (pendapatan lain-lain) | Tambah opsi pengembalian DP saat batal |
| A10 ✔ | Edit harga baris jasa = **hak akses**, default hanya ADMIN | Kunci permanen ke role / buka ke role lain |
| A11 ✔ | Edit harga **tidak** berlaku untuk Penjualan Produk (cukup diskon) | Tambah edit harga baris produk |
| A12 | *(Gugur — mengikuti K37; tidak ada backup otomatis harian)* | — |
| A13 ⏸ | **[DITUNDA — next scope, lihat K39]** DP boleh diubah/dihapus **KASIR** selama registrasi MENUNGGU, tercatat di `audit_log` | Batasi ke ADMIN |
| A14 ✔ | Komisi pada baris yang harganya diedit **tetap penuh** dari master (K20) | Komisi ikut nol bila harga 0 |

## 14. Laporan (M4)

**Aturan umum semua laporan**
| Aturan | Ketentuan |
|---|---|
| L1 | Hanya dokumen terposting: treatment **LUNAS**, penjualan/pembelian/adjustment **POSTED**. Dokumen BATAL hanya muncul di Laporan Pembatalan. |
| L2 | Tanggal laporan = **waktu posting** (konsisten dengan dashboard §13a). Periode inklusif: tanggal-dari 00:00 s/d tanggal-sampai 23:59:59. |
| L3 | Nilai uang memakai **snapshot** di dokumen (harga, komisi, HPP, biaya bahan), bukan master saat laporan dibuka. |
| L4 | Pembatalan susulan mengubah laporan periode lama (tidak ada penguncian periode); jejaknya ada di Laporan Pembatalan. |
| L5 | Semua laporan dapat dicetak, diexport **.xlsx**, dan disimpan **.pdf** (T3, T4). |
| L6 | Biaya bahan baris jasa yang diposting **sebelum migrasi 003** (tanpa snapshot) diestimasi dari resep & harga pokok master saat laporan dibuka, dan ditandai (kolom "Estimasi" + catatan). |
| L7 | Laporan Stok: Akhir = Awal + Beli − Jual − Treatment ± Adjustment + Saldo awal (OPENING), dari stock ledger. **Nilai stok** = qty akhir × harga pokok master saat ini (standard cost, A6); nilai pemakaian bahan memakai harga pokok saat treatment. Produk nonaktif hanya tampil bila masih ada stok/mutasi. |
| L8 | Laporan Pembatalan berdasarkan **waktu pembatalan**. Registrasi yang batal karena treatment-nya dibatalkan ditampilkan sekali (sebagai treatment). Dokumen yang dibatalkan sebelum migrasi 003 mengambil nama user dari teks alasan "(oleh …)". |
| L9 | Laporan Kunjungan Customer dihitung **per tanggal** (default hari ini), hanya customer **aktif dan bukan walk-in**. **Total belanja** = treatment LUNAS + penjualan produk POSTED atas nama customer. Rata-rata jarak = (kunjungan terakhir − pertama) ÷ (jumlah kunjungan − 1). |
| L10 | Batas hari status kunjungan (K23) dan penanda Registrasi (K24) disimpan di `app_setting` dan diatur di **Pengaturan Salon**; validasi 1 ≤ Aktif < Tidak aktif ≤ 3650. |

**Daftar laporan**
| No | Laporan | Isi | Izin | Tahap |
|---|---|---|---|---|
| 1 | Rekap Kas Harian | Per metode bayar (jumlah transaksi, nominal tagihan), uang tunai seharusnya di laci, daftar nota (jam, no., customer, metode, total, referensi). Cetak 58 mm. | `report.view` | M4a |
| 2 | Pendapatan | Per hari: client selesai, jasa bruto / diskon / neto, produk, total, rincian per metode bayar; rincian nota per hari. | `report.finance` | M4a |
| 3 | Komisi Capster | Ringkasan per capster (client, jasa, nilai jasa, komisi) + rincian (tanggal, nota, customer, jasa, harga, komisi); slip per capster. Periode K25. | `report.commission` | M4a |
| 4 | Jasa & Margin | Per jasa: frekuensi, nilai bruto, komisi, biaya bahan, margin Rp & %. Total: bruto, diskon nota, neto (K21). | `report.finance` | M4b |
| 5 | Produk & Laba Kotor | Per produk: qty, penjualan bruto, diskon, HPP (snapshot), laba kotor, margin %. | `report.finance` | M4b |
| 6 | Stok | Posisi & nilai stok per tanggal (harga pokok); mutasi per produk (awal, beli, jual, treatment, adjustment, akhir); pemakaian bahan per periode. | `report.view` | M4c |
| 7 | Pembatalan | Dokumen BATAL: jenis, no., tanggal dokumen, waktu batal, user, alasan, nilai. | `report.audit` | M4c |
| 8 | Kunjungan Customer | Per customer: no. HP, kunjungan terakhir, hari sejak, status (K23), total kunjungan, rata-rata jarak, total belanja, jasa & capster terakhir; riwayat per customer dari Master Customer. Customer walk-in tidak termasuk. | `report.customer` | M4c |

**Biaya bahan per jasa (laporan 4).** Sejak migrasi 003: dari snapshot biaya bahan per baris jasa saat posting (resep × harga pokok saat itu). Transaksi sebelum migrasi 003: **estimasi** dari resep master saat laporan dibuka; laporan menandai baris estimasi.

## 15. Hak Akses Laporan & Administrasi

| Izin | Cakupan | ADMIN | KASIR (default) |
|---|---|---|---|
| `report.view` | Rekap Kas Harian, Stok, Kartu Stok | ✔ | ✔ |
| `report.customer` | Kunjungan Customer & riwayat customer | ✔ | ✔ |
| `report.finance` | Pendapatan, Jasa & Margin, Produk & Laba Kotor | ✔ | – |
| `report.commission` | Komisi Capster | ✔ | – |
| `report.audit` | Pembatalan | ✔ | – |
| (khusus role ADMIN) | Reset Data Transaksi, Restore Backup — **tidak dapat diberikan ke role lain** | ✔ | – |

Izin baru otomatis dimiliki role ADMIN; role lain mengikuti centang di menu Role & Hak Akses.

## 16. Reset Data Transaksi & Restore (M4d)

**Tujuan:** membersihkan transaksi uji coba sebelum go-live / toko atau kasir baru. **Bukan** untuk data operasional (catatan keuangan).

| Dihapus | Dipertahankan |
|---|---|
| Registrasi, treatment, penjualan, pembelian, stock adjustment (header & baris), pembayaran, stock ledger, counter penomoran (nota berikutnya `…/0001`) | Semua master (termasuk **customer**, R2), user & role, pengaturan salon & logo, `audit_log` |

Alur: pratinjau jumlah data & rentang tanggal → peringatan bila ada transaksi > 14 hari (R4) → pilih perlakuan stok (R1) → password ulang + ketik "RESET" → backup otomatis → hapus dalam satu transaksi → stok dihitung ulang → catat di `audit_log` → VACUUM.

**Restore:** pilih file backup → validasi (file database aplikasi ini, versi skema ≤ versi aplikasi) → backup otomatis database saat ini → ganti database → aplikasi meminta restart; migrasi yang belum ada diterapkan saat dibuka.

**Implementasi (M4d):**
| Aturan | Ketentuan |
|---|---|
| D1 | Menu **Pengaturan → Restore Backup** dan **Reset Data Transaksi** hanya tampil untuk role **ADMIN** (pseudo-izin `@role:admin`, tidak ada di daftar hak akses sehingga tidak bisa diberikan ke role lain). Layanan memeriksa ulang role dan password ke database pada setiap eksekusi. |
| D2 | Kata konfirmasi harus tepat `RESET` (huruf besar). Setelah itu masih ada dialog konfirmasi akhir yang merangkum jumlah data, perlakuan stok, dan folder backup. |
| D3 | Folder backup otomatis default: `backup` di sebelah file database (`%LOCALAPPDATA%\MSPASalon\backup`), bisa diganti. Nama file berlabel `…_sebelum-reset.db` / `…_sebelum-restore.db` dan tidak pernah menimpa file lain. |
| D4 | Mode "pertahankan stok": saldo awal = saldo **stock ledger** tiap produk (sumber kebenaran), dicatat sebagai mutasi `OPENING` nomor `SALDO-AWAL-yyyyMMdd` dengan harga pokok master saat ini. Saldo minus tetap dibawa dan diberi peringatan. |
| D5 | Restore juga meminta password ADMIN. Isi file backup disalin ke database aktif dengan SQLite backup API (tanpa mengganti file yang sedang dipakai); backup versi lama langsung dimigrasikan. Setelah restore aplikasi kembali ke layar login, karena user & password mengikuti isi backup. |

## 17. Diskon, Edit Harga Baris & DP (M5)

Konsolidasi fitur M5. Detail aturan ada di §4 (P3, P4), §11, dan log K26–K32, K36. **M5a dan M5b sudah berlaku; M5c (DP) DITUNDA (K39).**

**Tahapan (PR terpisah):**
| Tahap | Isi | Keputusan |
|---|---|---|
| M5a | **Cek integritas DB** saat aplikasi dibuka; bila rusak → tawarkan Restore backup terbaru | K36 |
| M5b | **Diskon fleksibel** (persen/nominal/total) di Proses & Penjualan + **edit harga baris** jasa (ADMIN) | K26–K32, A10, A11, A14 |
| M5c | **DITUNDA (K39)** — DP di Registrasi, pelunasan, kelebihan (kembali Transfer/hangus), pembatalan, faktur | K33–K35, A9, A13 |

**Faktur / nota**: baris diskon sudah ada. *(Rancangan M5c — DITUNDA: baris `DP`, `Sisa Bayar`, `Kelebihan DP dikembalikan (Transfer)` / `Kelebihan DP (hangus)`.)*

*(Rancangan M5c — DITUNDA: antrian Proses menampilkan penanda "DP Rp X".)*

**Jasa "DP" lama (Rp20.000)** di data produksi: karena DP dihitung manual di luar sistem, disarankan **dinonaktifkan** di Master Jasa agar tidak tercatat sebagai pendapatan jasa (keputusan pengguna). Jangan dihapus — riwayat transaksi lama merujuknya.
