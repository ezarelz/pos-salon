using System.ComponentModel;
using MSPASalon.Core.Entities;
using MSPASalon.Presentation.ViewModels;
using MSPASalon.Presentation.ViewModels.Transactions;
using MSPASalon.Tests.Framework;
using MSPASalon.Tests.IntegrationTests;

namespace MSPASalon.Tests.UnitTests;

/// <summary>Proses Treatment: the elapsed duration in the status line follows the clock while the tab is open.</summary>
public sealed class TreatmentDurationTests : IDisposable
{
    private readonly SalonFixture _f = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakePrint _print = new();
    private Infrastructure.AppServices A => _f.Db.App;
    public void Dispose() => _f.Dispose();

    [Test("VM-DUR-01", "Proses Treatment: durasi di status ikut bertambah tiap tick jam (0 → 12 menit → 1 jam 5 menit) tanpa memuat ulang")]
    public void DurationUpdatesOnClockTick()
    {
        var reg = A.Registrations.Create(_f.Customer, [new ServiceLineInput(_f.Haircut, _f.Capster1)], null, "admin");
        A.Treatments.Start(reg.Id, "admin");
        var shell = new ShellViewModel(ViewModelTests.Services(A, _print), _dialogs, A.Auth.Login("admin", "admin"));
        shell.OpenTreatment(reg.Id);
        var page = (TreatmentPageViewModel)shell.SelectedPage!;
        Assert.Contains("(0 menit)", page.StatusText);

        var raised = 0;
        ((INotifyPropertyChanged)page).PropertyChanged += (_, e) => { if (e.PropertyName == nameof(page.StatusText)) raised++; };
        page.DiscountInput.Kind = DiscountKind.Percent;           // input in progress must survive the tick

        _f.Db.Clock.Now = _f.Db.Clock.Now.AddMinutes(12);
        shell.OnClockTick();
        Assert.Equal(1, raised);
        Assert.Contains("(12 menit)", page.StatusText);
        Assert.Equal(DiscountKind.Percent, page.DiscountInput.Kind);

        _f.Db.Clock.Now = _f.Db.Clock.Now.AddMinutes(53);
        shell.OnClockTick();
        Assert.Contains("(1 jam 5 menit)", page.StatusText);
        Assert.Equal("0 menit", TreatmentPageViewModel.FormatElapsed(TimeSpan.FromMinutes(-3)));
    }
}
