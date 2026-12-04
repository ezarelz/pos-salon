-- M5 (BUSINESS_RULES v0.8, T5): diskon fleksibel, metadata edit harga baris, dasar DP.
-- Menambah kolom saja; tidak mengubah 001-003. Semua kolom aman untuk database lama (default/NULL).

-- Header diskon treatment: cara diskon diisi (K26) dan siapa ADMIN yang menyetujui di atas batas kasir (K29).
ALTER TABLE treatment ADD COLUMN discount_type        TEXT NOT NULL DEFAULT 'NONE'
    CHECK (discount_type IN ('NONE', 'PERSEN', 'NOMINAL', 'TOTAL'));
ALTER TABLE treatment ADD COLUMN discount_percent      INTEGER
    CHECK (discount_percent IS NULL OR (discount_percent BETWEEN 0 AND 100));
ALTER TABLE treatment ADD COLUMN discount_reason       TEXT;
ALTER TABLE treatment ADD COLUMN discount_approved_by  TEXT;

-- Header diskon penjualan produk (K32): header_discount ikut dihitung dalam discount_total yang sudah ada,
-- sehingga invariant grand_total = subtotal - discount_total tetap berlaku. header_discount disimpan terpisah
-- untuk pelaporan. Diisi oleh M5b berikutnya; default 0 untuk data lama.
ALTER TABLE sale ADD COLUMN discount_type        TEXT NOT NULL DEFAULT 'NONE'
    CHECK (discount_type IN ('NONE', 'PERSEN', 'NOMINAL', 'TOTAL'));
ALTER TABLE sale ADD COLUMN discount_percent      INTEGER
    CHECK (discount_percent IS NULL OR (discount_percent BETWEEN 0 AND 100));
ALTER TABLE sale ADD COLUMN discount_reason       TEXT;
ALTER TABLE sale ADD COLUMN discount_approved_by  TEXT;
ALTER TABLE sale ADD COLUMN header_discount       INTEGER NOT NULL DEFAULT 0 CHECK (header_discount >= 0);

-- Harga master asli sebuah baris jasa sebelum diedit ADMIN (K31); NULL = tidak diedit / data lama.
ALTER TABLE treatment_line ADD COLUMN list_price INTEGER CHECK (list_price IS NULL OR list_price >= 0);
