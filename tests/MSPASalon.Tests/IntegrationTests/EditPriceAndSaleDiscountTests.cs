using Dapper;
using MSPASalon.Core.Domain;
using MSPASalon.Core.Entities;
using MSPASalon.Tests.Framework;

namespace MSPASalon.Tests.IntegrationTests;

/// <summary>M5b-2: edit harga baris jasa (K31, A10, A14) dan diskon header penjualan produk (K32).</summary>
public sealed class EditPriceAndSaleDiscountTests : IDisposable
{
    private readonly SalonFixture _f = new();
    private Infrastructure.AppServices A => _f.Db.App;
    public void Dispose() => _f.Dispose();

    private long Scalar(string sql, object? p = null) { using var c = A.Db.Open(); return c.ExecuteScalar<long>(sql, p); }
    private T? Val<T>(string sql, object? p = null) { using var c = A.Db.Open(); return c.ExecuteScalar<T?>(sql, p); }

    private long StartHaircut()
    {
        var reg = A.Registrations.Create(_f.Customer, [new ServiceLineInput(_f.Haircut, _f.Capster1)], null, "admin");
        return A.Treatments.Start(reg.Id, "admin").Id;
    }

    [Test("M5B2-01", "Edit harga jasa oleh ADMIN: harga baris berubah, list_price simpan harga master, audit tercatat, komisi tetap master")]
    public void AdminEditsPrice()
    {
        var t = StartHaircut();
        A.Treatments.UpdateLines(t, [new ServiceLineInput(_f.Haircut, _f.Capster1, 50000)], "admin");
        Assert.Equal(50000L, Scalar("SELECT price FROM treatment_line WHERE treatment_id = @t", new { t }));
        Assert.Equal(70000L, Scalar("SELECT list_price FROM treatment_line WHERE treatment_id = @t", new { t }));
        Assert.Equal(1L, Scalar("SELECT COUNT(*) FROM audit_log WHERE action = 'EDIT_HARGA' AND doc_id = @t", new { t }));

        A.Treatments.Complete(t, 0, new PaymentInput(_f.Cash, 50000, null), "admin");
        Assert.Equal(50000L, Scalar("SELECT grand_total FROM treatment WHERE id = @t", new { t }));
        Assert.Equal(30000L, Scalar("SELECT commission FROM treatment_line WHERE treatment_id = @t", new { t }), "komisi tetap dari master (A14)");
    }

    [Test("M5B2-02", "Promo gratis: harga baris diedit ke 0, grand 0, komisi tetap penuh dari master (A14)")]
    public void FreePromoKeepsCommission()
    {
        var t = StartHaircut();
        A.Treatments.UpdateLines(t, [new ServiceLineInput(_f.Haircut, _f.Capster1, 0)], "admin");
        A.Treatments.Complete(t, 0, new PaymentInput(_f.Cash, 0, null), "admin");
        Assert.Equal(0L, Scalar("SELECT grand_total FROM treatment WHERE id = @t", new { t }));
        Assert.Equal(30000L, Scalar("SELECT commission FROM treatment_line WHERE treatment_id = @t", new { t }));
    }

    [Test("M5B2-03", "Edit harga tanpa izin (bukan ADMIN) ditolak")]
    public void CashierCannotEditPrice()
    {
        var t = StartHaircut();
        Assert.Throws<BusinessException>(() =>
            A.Treatments.UpdateLines(t, [new ServiceLineInput(_f.Haircut, _f.Capster1, 50000)], "kasir1"));
    }

    [Test("M5B2-04", "Harga sama dengan master oleh non-ADMIN bukan edit: diterima, list_price NULL")]
    public void SamePriceIsNotAnEdit()
    {
        var t = StartHaircut();
        A.Treatments.UpdateLines(t, [new ServiceLineInput(_f.Haircut, _f.Capster1, 70000)], "kasir1");
        Assert.Null(Val<long?>("SELECT list_price FROM treatment_line WHERE treatment_id = @t", new { t }));
    }

    [Test("M5B2-05", "Diskon header penjualan 25%: discount_total & grand benar, header_discount & tipe tersimpan")]
    public void SaleHeaderPercentDiscount()
    {
        var res = A.Sales.Post(_f.Customer, [new SaleLineInput(_f.Drink, 2, 5000, 0)], null,
            new PaymentInput(_f.Cash, 10000, null), "admin", new DiscountRequest(DiscountKind.Percent, 25));
        var id = res.Id;
        Assert.Equal(2500L, Scalar("SELECT header_discount FROM sale WHERE id = @id", new { id }));
        Assert.Equal(2500L, Scalar("SELECT discount_total FROM sale WHERE id = @id", new { id }));
        Assert.Equal(7500L, Scalar("SELECT grand_total FROM sale WHERE id = @id", new { id }));
        Assert.Equal("PERSEN", Val<string>("SELECT discount_type FROM sale WHERE id = @id", new { id }));
        Assert.Equal(2500L, Scalar("SELECT change_amount FROM payment WHERE source_type='SALE' AND source_id=@id", new { id }), "kembalian = 10.000 - 7.500");
    }

    [Test("M5B2-06", "Diskon header penjualan di atas batas kasir butuh persetujuan ADMIN")]
    public void SaleOverLimitNeedsApproval()
    {
        // Total akhir 3.000 dari 10.000 → diskon 7.000 (70%) > 50%.
        Assert.Throws<BusinessException>(() => A.Sales.Post(_f.Customer, [new SaleLineInput(_f.Drink, 2, 5000, 0)], null,
            new PaymentInput(_f.Cash, 3000, null), "kasir1", new DiscountRequest(DiscountKind.Total, 3000)));

        var res = A.Sales.Post(_f.Customer, [new SaleLineInput(_f.Drink, 2, 5000, 0)], null,
            new PaymentInput(_f.Cash, 3000, null), "kasir1", new DiscountRequest(DiscountKind.Total, 3000), new AdminApproval("admin", "admin"));
        var id = res.Id;
        Assert.Equal(7000L, Scalar("SELECT discount_total FROM sale WHERE id = @id", new { id }));
        Assert.Equal("admin", Val<string>("SELECT discount_approved_by FROM sale WHERE id = @id", new { id }));
    }
}
