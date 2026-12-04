using Dapper;
using MSPASalon.Core.Domain;
using MSPASalon.Core.Entities;
using MSPASalon.Presentation.ViewModels;
using MSPASalon.Presentation.ViewModels.Masters;
using MSPASalon.Presentation.ViewModels.Transactions;
using MSPASalon.Tests.Framework;
using MSPASalon.Tests.IntegrationTests;

namespace MSPASalon.Tests.UnitTests;

/// <summary>M5b UI: discount input, ADMIN approval dialog, price edit, sale header discount, discount settings.</summary>
public sealed class DiscountUiTests : IDisposable
{
    private readonly SalonFixture _f = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakePrint _print = new();
    private Infrastructure.AppServices A => _f.Db.App;
    public void Dispose() => _f.Dispose();

    private UserSession Cashier()
    {
        var role = A.Roles.GetAll().Single(r => r.Code == RoleCodes.Cashier).Id;
        A.Users.Create(new AppUser { Username = "kasir9", DisplayName = "Kasir", RoleId = role }, "kasir999");
        return A.Auth.Login("kasir9", "kasir999");
    }

    private (TreatmentPageViewModel Page, long TreatmentId) HaircutInProcess(UserSession session)
    {
        var reg = A.Registrations.Create(_f.Customer, [new ServiceLineInput(_f.Haircut, _f.Capster1)], null, "admin");
        var t = A.Treatments.Start(reg.Id, "admin").Id;
        var page = new TreatmentPageViewModel(ViewModelTests.Services(A, _print), _dialogs, session, _ => { });
        page.Select(reg.Id);
        return (page, t);
    }

    private T? Val<T>(string sql, object p) { using var c = A.Db.Open(); return c.ExecuteScalar<T?>(sql, p); }

    [Test("VM-M5-01", "Proses Treatment: diskon 25% dari dropdown → pratinjau & total benar, tersimpan PERSEN")]
    public void TreatmentPercentDiscount()
    {
        var (page, t) = HaircutInProcess(A.Auth.Login("admin", "admin"));
        page.DiscountInput.Kind = DiscountKind.Percent;
        page.DiscountInput.Percent = 25;
        Assert.Equal(17500m, page.Discount);
        Assert.Equal("52.500", page.TotalText);
        Assert.Equal(52500m, page.Payment.AmountDue);
        page.Payment.ReceivedText = "60.000";
        page.CompleteCommand.Execute(null);
        Assert.Equal("PERSEN", Val<string>("SELECT discount_type FROM treatment WHERE id = @t", new { t }));
        Assert.Equal(17500L, Val<long>("SELECT discount FROM treatment WHERE id = @t", new { t }));
    }

    [Test("VM-M5-02", "Kasir: diskon di atas batas → dialog persetujuan ADMIN; batal = tidak tersimpan; disetujui = LUNAS + penyetuju")]
    public void CashierOverLimitAsksAdmin()
    {
        var (page, t) = HaircutInProcess(Cashier());
        page.DiscountInput.Kind = DiscountKind.Total;
        page.DiscountInput.ValueText = "20.000";
        Assert.True(page.DiscountInput.NeedsApproval, "71% > 50%");
        page.Payment.ReceivedText = "20.000";

        _dialogs.OnEditor = _ => false;                    // cashier closes the approval dialog
        page.CompleteCommand.Execute(null);
        Assert.Equal(TreatmentStatus.InProgress, Val<string>("SELECT status FROM treatment WHERE id = @t", new { t }));

        _dialogs.OnEditor = ed =>
        {
            var a = (AdminApprovalEditorViewModel)ed;
            a.Username = "admin"; a.Password = "salah";
            Assert.False(a.TrySave(), "wrong password stays in the dialog");
            a.Password = "admin";
            return a.TrySave();
        };
        page.CompleteCommand.Execute(null);
        Assert.Equal(TreatmentStatus.Paid, Val<string>("SELECT status FROM treatment WHERE id = @t", new { t }));
        Assert.Equal("admin", Val<string>("SELECT discount_approved_by FROM treatment WHERE id = @t", new { t }));
    }

    [Test("VM-M5-03", "Edit harga baris: ADMIN bisa ketik harga (50.000) dan tersimpan; kasir tidak bisa")]
    public void PriceEditOnlyWithPermission()
    {
        var (cashierPage, _) = HaircutInProcess(Cashier());
        Assert.False(cashierPage.CanEditPrice);
        Assert.False(cashierPage.Lines.Single().IsPriceEditable);

        var (page, t) = HaircutInProcess(A.Auth.Login("admin", "admin"));
        Assert.True(page.Lines.Single().IsPriceEditable);
        page.Lines.Single().PriceInput = "50.000";
        Assert.Equal("50.000", page.SubtotalText);
        page.Payment.ReceivedText = "50.000";
        page.CompleteCommand.Execute(null);
        Assert.Equal(50000L, Val<long>("SELECT grand_total FROM treatment WHERE id = @t", new { t }));
        Assert.Equal(70000L, Val<long>("SELECT list_price FROM treatment_line WHERE treatment_id = @t", new { t }));
    }

    [Test("VM-M5-04", "Penjualan: diskon header 10% di atas diskon baris → total & diskon benar, tersimpan")]
    public void SaleHeaderDiscount()
    {
        var shell = new ShellViewModel(ViewModelTests.Services(A, _print), _dialogs, A.Auth.Login("admin", "admin"));
        var salePage = (ListPageViewModel<Sale>)shell.CreatePage(shell.NavItems.Single(n => n.Key == "trans:sale"));
        _dialogs.OnEditor = ed =>
        {
            var vm = (SaleEditorViewModel)ed;
            vm.Picker.Product = vm.Picker.Products.Single(p => p.Id == _f.Drink);
            vm.Picker.QtyText = "2";
            vm.AddLineCommand.Execute(null);           // 2 × 5.000 = 10.000
            vm.HeaderDiscount.Kind = DiscountKind.Percent;
            vm.HeaderDiscount.Percent = 10;
            Assert.Equal("9.000", vm.TotalText);
            Assert.Equal("1.000", vm.DiscountTotalText);
            vm.Payment.ReceivedText = "10.000";
            return vm.TrySave();
        };
        salePage.AddCommand.Execute(null);
        var id = salePage.Items.Single().Id;
        Assert.Equal(1000L, Val<long>("SELECT header_discount FROM sale WHERE id = @id", new { id }));
        Assert.Equal(9000L, Val<long>("SELECT grand_total FROM sale WHERE id = @id", new { id }));
    }

    [Test("VM-M5-05", "Pengaturan Salon: simpan pilihan persen & batas kasir; input salah ditolak")]
    public void DiscountSettingsPage()
    {
        var page = new BranchSettingsViewModel(A.Branch, _dialogs);
        Assert.Equal("10, 25, 50", page.DiscountPercentsText);
        Assert.Equal("50", page.CashierMaxText);
        page.DiscountPercentsText = "5, 15%, 30";
        page.CashierMaxText = "40";
        page.SaveCommand.Execute(null);
        var saved = A.Branch.GetDiscountSettings();
        Assert.Equal("5,15,30", string.Join(",", saved.PercentOptions));
        Assert.Equal(40, saved.CashierMaxPercent);

        page.DiscountPercentsText = "sepuluh";
        page.SaveCommand.Execute(null);
        Assert.Contains("ERROR: Pilihan persen", _dialogs.Messages.Last());
    }
}
