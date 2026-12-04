using Dapper;
using MSPASalon.Core.Domain;
using MSPASalon.Core.Entities;
using MSPASalon.Tests.Framework;

namespace MSPASalon.Tests.IntegrationTests;

/// <summary>M5b-1 (K26–K30): flexible treatment discount (percent / nominal / total), cashier limit + ADMIN approval.</summary>
public sealed class TreatmentDiscountTests : IDisposable
{
    private readonly SalonFixture _f = new();
    private Infrastructure.AppServices A => _f.Db.App;
    public void Dispose() => _f.Dispose();

    // Haircut = 70.000, no recipe, so subtotal is a clean 70.000 for one line.
    private long StartHaircut()
    {
        var reg = A.Registrations.Create(_f.Customer, [new ServiceLineInput(_f.Haircut, _f.Capster1)], null, "admin");
        return A.Treatments.Start(reg.Id, "admin").Id;
    }

    private (string Type, int? Percent, string? ApprovedBy, long Discount, long Grand) Head(long id)
    {
        using var c = A.Db.Open();
        return c.QuerySingle<(string, int?, string?, long, long)>(
            "SELECT discount_type, discount_percent, discount_approved_by, discount, grand_total FROM treatment WHERE id = @id", new { id });
    }

    [Test("M5B-01", "Diskon persen 25%: diskon = round(subtotal×25%), tipe PERSEN, persen tersimpan, komisi tidak terpengaruh")]
    public void PercentDiscount()
    {
        var t = StartHaircut();
        A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Percent, 25), new PaymentInput(_f.Cash, 60000, null), "admin");
        var h = Head(t);
        Assert.Equal("PERSEN", h.Type);
        Assert.Equal(25, h.Percent);
        Assert.Equal(17500L, h.Discount);
        Assert.Equal(52500L, h.Grand);
        // Commission stays the master value (K20), not reduced by the discount.
        using var c = A.Db.Open();
        Assert.Equal(30000L, c.ExecuteScalar<long>("SELECT commission FROM treatment_line WHERE treatment_id = @t", new { t }));
    }

    [Test("M5B-02", "Diskon total akhir: diketik total 50.000 dari 70.000 → diskon 20.000, tipe TOTAL")]
    public void TotalDiscount()
    {
        var t = StartHaircut();
        A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Total, 50000, "promo"), new PaymentInput(_f.Cash, 50000, null), "admin");
        var h = Head(t);
        Assert.Equal("TOTAL", h.Type);
        Assert.Equal(20000L, h.Discount);
        Assert.Equal(50000L, h.Grand);
        using var c = A.Db.Open();
        Assert.Equal("promo", c.ExecuteScalar<string?>("SELECT discount_reason FROM treatment WHERE id = @t", new { t }));
    }

    [Test("M5B-03", "Total akhir melebihi subtotal ditolak (K27)")]
    public void TotalAboveSubtotalRejected()
    {
        var t = StartHaircut();
        Assert.Throws<BusinessException>(() =>
            A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Total, 80000), new PaymentInput(_f.Cash, 80000, null), "admin"));
    }

    [Test("M5B-04", "Diskon kasir di atas 50% tanpa persetujuan ADMIN ditolak")]
    public void OverLimitWithoutApprovalRejected()
    {
        var t = StartHaircut();
        // Total 20.000 dari 70.000 = diskon 50.000 (71%) > batas 50%.
        var ex = Assert.Throws<BusinessException>(() =>
            A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Total, 20000), new PaymentInput(_f.Cash, 20000, null), "kasir1"));
        Assert.Contains("persetujuan ADMIN", ex.Message);
    }

    [Test("M5B-05", "Diskon kasir di atas batas dengan persetujuan ADMIN valid: lunas, penyetuju tercatat")]
    public void OverLimitWithAdminApproval()
    {
        var t = StartHaircut();
        A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Total, 20000), new PaymentInput(_f.Cash, 20000, null),
            "kasir1", new AdminApproval("admin", "admin"));
        var h = Head(t);
        Assert.Equal(50000L, h.Discount);
        Assert.Equal("admin", h.ApprovedBy);
    }

    [Test("M5B-06", "Password ADMIN salah saat persetujuan ditolak")]
    public void WrongApprovalPasswordRejected()
    {
        var t = StartHaircut();
        Assert.Throws<BusinessException>(() =>
            A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Total, 20000), new PaymentInput(_f.Cash, 20000, null),
                "kasir1", new AdminApproval("admin", "salah")));
    }

    [Test("M5B-07", "ADMIN sebagai kasir: diskon di atas batas tidak perlu persetujuan, penyetuju kosong")]
    public void AdminActorNeedsNoApproval()
    {
        var t = StartHaircut();
        A.Treatments.Complete(t, new DiscountRequest(DiscountKind.Total, 20000), new PaymentInput(_f.Cash, 20000, null), "admin");
        Assert.Null(Head(t).ApprovedBy);
    }

    [Test("M5B-08", "Pengaturan diskon: default 10/25/50 & batas 50; simpan & baca ulang; nilai salah ditolak")]
    public void DiscountSettingsRoundTrip()
    {
        var def = A.Branch.GetDiscountSettings();
        Assert.Equal("10,25,50", string.Join(",", def.PercentOptions));
        Assert.Equal(50, def.CashierMaxPercent);

        A.Branch.SaveDiscountSettings(new DiscountSettings([5, 15, 30], 40));
        var saved = A.Branch.GetDiscountSettings();
        Assert.Equal("5,15,30", string.Join(",", saved.PercentOptions));
        Assert.Equal(40, saved.CashierMaxPercent);

        Assert.Throws<BusinessException>(() => A.Branch.SaveDiscountSettings(new DiscountSettings([], 50)));
        Assert.Throws<BusinessException>(() => A.Branch.SaveDiscountSettings(new DiscountSettings([10], 150)));
    }
}
