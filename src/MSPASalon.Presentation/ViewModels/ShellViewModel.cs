using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using MSPASalon.Core.Domain;
using MSPASalon.Core.Reports;
using MSPASalon.Core.Entities;
using MSPASalon.Presentation.Layout;
using MSPASalon.Presentation.Services;
using MSPASalon.Presentation.ViewModels.Editors;
using MSPASalon.Presentation.ViewModels.Masters;
using MSPASalon.Presentation.ViewModels.Transactions;

namespace MSPASalon.Presentation.ViewModels;

/// <summary>
/// Main window state: permission-filtered navigation (M6b accordion sidebar + profile flyout), open tabs, and
/// global actions (backup, legacy import, theme, change password, logout).
/// </summary>
public sealed class ShellViewModel : ViewModelBase
{
    public const string DashboardKey = "dashboard";
    public const string SettingsGroupId = "pengaturan";
    private const string BackupKey = "action:backup";
    private const string ImportKey = "action:import";

    private readonly PresentationServices _s;
    private readonly IDialogService _dialogs;
    private UserSession _session;
    private PageViewModel? _selectedPage;
    private bool _isNavCollapsed;
    private bool _userCollapsedNav;
    private string _salonName;
    private bool _isProfileOpen;

    public ShellViewModel(PresentationServices services, IDialogService dialogs, UserSession session)
    {
        _s = services;
        _dialogs = dialogs;
        _session = session;
        _salonName = services.Branch.Get().Name;

        NavigateCommand = new RelayCommand<NavItem>(NavigateFromMenu);
        GroupHeaderCommand = new RelayCommand<NavGroup>(ActivateGroupHeader);
        ClosePageCommand = new RelayCommand<PageViewModel>(ClosePage);
        ToggleNavCommand = new RelayCommand(() => { _userCollapsedNav = !IsNavCollapsed; IsNavCollapsed = !IsNavCollapsed; });
        ToggleProfileCommand = new RelayCommand(() => { var open = !IsProfileOpen; CloseFlyouts(); IsProfileOpen = open; });
        BackupCommand = new RelayCommand(Backup, () => Session.Can(Permissions.AdminBackup));
        ImportCommand = new RelayCommand(Import, () => Session.Can(Permissions.AdminImport));
        ChangePasswordCommand = new RelayCommand(() =>
        {
            CloseFlyouts();
            _dialogs.ShowEditor(new ChangePasswordViewModel(_s.Auth, Session.User.Id, forced: false));
        });
        LogoutCommand = new RelayCommand(() => { CloseFlyouts(); LogoutRequested?.Invoke(this, EventArgs.Empty); });
        ToggleThemeCommand = new RelayCommand(() =>
        {
            CloseFlyouts();
            _s.Theme.SetDark(!_s.Theme.IsDark);
            OnPropertyChanged(nameof(IsDarkMode));
            OnPropertyChanged(nameof(ThemeLabel));
            OnPropertyChanged(nameof(ThemeGlyph));
        });

        BuildNavigation();
        Navigate(NavItems.First(n => n.Key == DashboardKey));
    }

    public UserSession Session
    {
        get => _session;
        private set
        {
            if (!SetProperty(ref _session, value)) return;
            foreach (var name in new[] { nameof(UserLabel), nameof(UserDisplayName), nameof(UserRoleName), nameof(UserInitial) })
                OnPropertyChanged(name);
        }
    }
    public string SalonName { get => _salonName; private set => SetProperty(ref _salonName, value); }
    public string UserLabel => $"{Session.User.DisplayName} · {Session.User.RoleName}";
    public string UserDisplayName => Session.User.DisplayName;
    public string UserRoleName => Session.User.RoleName;
    /// <summary>Avatar letter of the profile row.</summary>
    public string UserInitial => string.IsNullOrWhiteSpace(Session.User.DisplayName)
        ? "?" : Session.User.DisplayName.Trim()[..1].ToUpperInvariant();
    public string WindowTitle => $"{SalonName} — POS Salon";

    /// <summary>Every destination the user may open or run (flat, permission-filtered).</summary>
    public ObservableCollection<NavItem> NavItems { get; } = [];
    /// <summary>Sidebar groups in the scrolling area, top to bottom (Dashboard first). Empty groups are omitted.</summary>
    public IReadOnlyList<NavGroup> NavGroups { get; private set; } = [];
    /// <summary>Groups placed at the bottom of the scrolling area, next to the profile (Pengaturan); may be empty.</summary>
    public IReadOnlyList<NavGroup> BottomNavGroups { get; private set; } = [];
    public IEnumerable<NavGroup> AllNavGroups => NavGroups.Concat(BottomNavGroups);
    public ObservableCollection<PageViewModel> OpenPages { get; } = [];

    public PageViewModel? SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (!SetProperty(ref _selectedPage, value)) return;
            value?.Refresh();
            SyncNavigationToActivePage();
        }
    }

    /// <summary>
    /// Ids of the expanded groups (multi-expand, M6b revision). Every group keeps its own state: opening one never
    /// closes another, and a group collapses only when the user clicks its own header again. Choosing a destination,
    /// switching tabs, going to Dashboard and collapsing/expanding the sidebar never collapse a group.
    /// </summary>
    public IReadOnlyList<string> ExpandedGroupIds => AllNavGroups.Where(g => g.IsExpanded).Select(g => g.Id).ToList();

    public bool IsNavCollapsed
    {
        get => _isNavCollapsed;
        set
        {
            if (!SetProperty(ref _isNavCollapsed, value)) return;
            CloseFlyouts();
            foreach (var g in AllNavGroups) g.IsCompact = value;   // expanded states are kept as they are
        }
    }

    /// <summary>Profile flyout (account actions). Two-way: the view closes it on an outside click.</summary>
    public bool IsProfileOpen { get => _isProfileOpen; set => SetProperty(ref _isProfileOpen, value); }

    /// <summary>Called by the main window's timer; forwards to the visible tab (see <see cref="PageViewModel.OnClockTick"/>).</summary>
    public void OnClockTick() => SelectedPage?.OnClockTick();

    /// <summary>Child of a group (or flyout) clicked: opens/activates its tab, or runs its action.</summary>
    public RelayCommand<NavItem> NavigateCommand { get; }
    /// <summary>Group header clicked / Enter / Space: Dashboard opens; other groups toggle their own expanded state (wide) or open a flyout (compact).</summary>
    public RelayCommand<NavGroup> GroupHeaderCommand { get; }
    public RelayCommand<PageViewModel> ClosePageCommand { get; }
    public RelayCommand ToggleNavCommand { get; }
    public RelayCommand ToggleProfileCommand { get; }
    public RelayCommand BackupCommand { get; }
    public RelayCommand ImportCommand { get; }
    public RelayCommand ChangePasswordCommand { get; }
    public RelayCommand LogoutCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }
    public bool IsDarkMode => _s.Theme.IsDark;
    /// <summary>Label of the action (what clicking does), not of the current state.</summary>
    public string ThemeLabel => IsDarkMode ? "Mode Terang" : "Mode Gelap";
    public string ThemeGlyph => IsDarkMode ? "\uE706" : "\uE708";   // Segoe MDL2: Brightness (sun) / QuietHours (moon)
    public bool CanBackup => Session.Can(Permissions.AdminBackup);
    public bool CanImport => Session.Can(Permissions.AdminImport);

    public event EventHandler? LogoutRequested;

    /// <summary>Called by the view on resize: collapse the navigation on narrow windows unless the user chose otherwise.</summary>
    public void OnAvailableWidthChanged(double width)
    {
        if (WindowSizing.IsCompact(width)) IsNavCollapsed = true;
        else if (!_userCollapsedNav) IsNavCollapsed = false;
    }

    private sealed record GroupDef(string Id, string Title, string Glyph);

    // Segoe MDL2 Assets outline glyphs: Home, Cut (scissors), Library, Package, Money, AreaChart, Setting.
    private static readonly GroupDef[] Groups =
    [
        new(DashboardKey, "Dashboard", "\uE80F"),
        new("operasional", "Operasional", "\uE8C6"),
        new("master", "Master Data", "\uE8F1"),
        new("inventori", "Inventori", "\uE7B8"),
        new("keuangan", "Keuangan", "\uE8C7"),
        new("laporan", "Laporan", "\uE9D2"),
        new(SettingsGroupId, "Pengaturan", "\uE713"),
    ];

    private void BuildNavigation()
    {
        // Section = group title (Groups). Two levels only: the former "Data Lainnya" entries are flat children.
        var all = new List<NavItem>
        {
            new("Dashboard", "Dashboard", DashboardKey, "\uE80F", null),

            new("Operasional", "Registrasi Customer", "trans:registration", "\uE8FA", Permissions.TransRegistration),
            new("Operasional", "Proses Treatment", "trans:treatment", "\uE916", Permissions.TransTreatment),
            new("Operasional", "Riwayat Treatment", "trans:treatmenthistory", "\uE81C", Permissions.TransTreatment),
            new("Operasional", "Penjualan Produk", "trans:sale", "\uE7BF", Permissions.TransSale),

            new("Master Data", "Data Customer", "master:customer", "", Permissions.MasterCustomer),
            new("Master Data", "Data Jasa & Resep Bahan", "master:service", "", Permissions.MasterService),
            new("Master Data", "Data Produk", "master:product", "", Permissions.MasterProduct),
            new("Master Data", "Data Karyawan / Capster", "master:employee", "", Permissions.MasterEmployee),
            new("Master Data", "Data Supplier", "master:supplier", "", Permissions.MasterSupplier),
            new("Master Data", "Kategori Produk", "master:category", "", Permissions.MasterCategory),
            new("Master Data", "Metode Bayar", "master:paymentmethod", "", Permissions.MasterPaymentMethod),

            new("Inventori", "Pembelian", "trans:purchase", "\uE719", Permissions.TransPurchase),
            new("Inventori", "Penyesuaian Stok", "trans:adjustment", "\uE9D5", Permissions.TransAdjustment),
            new("Inventori", "Kartu Stok", "trans:stockcard", "\uE8A5", Permissions.ReportView),

            new("Keuangan", "Rekap Kas Harian", "report:cash", "\uE8C7", Permissions.ReportView),
            new("Keuangan", "Pendapatan", "report:revenue", "\uE9D2", Permissions.ReportFinance),
            new("Keuangan", "Komisi Capster", "report:commission", "\uE716", Permissions.ReportCommission),

            new("Laporan", "Jasa & Margin", "report:servicemargin", "\uE8EF", Permissions.ReportFinance),
            new("Laporan", "Produk & Laba Kotor", "report:productprofit", "\uE7B8", Permissions.ReportFinance),
            new("Laporan", "Laporan Stok", "report:stock", "\uE7C3", Permissions.ReportView),
            new("Laporan", "Kunjungan Customer", "report:customervisit", "\uE77B", Permissions.ReportCustomer),
            new("Laporan", "Pembatalan", "report:cancellation", "\uE711", Permissions.ReportAudit),

            new("Pengaturan", "Pengaturan Salon", "settings:branch", "", Permissions.SettingsBranch),
            new("Pengaturan", "Manajemen Pengguna", "master:user", "", Permissions.MasterUser),
            new("Pengaturan", "Role & Hak Akses", "master:role", "", Permissions.MasterRole),
            new("Pengaturan", "Backup Database", BackupKey, "\uE896", Permissions.AdminBackup),
            new("Pengaturan", "Restore Backup", "admin:restore", "\uE777", Permissions.AdminRoleOnly),
            new("Pengaturan", "Reset Data Transaksi", "admin:reset", "\uE74D", Permissions.AdminRoleOnly),
            new("Pengaturan", "Import Data Lama", ImportKey, "\uE8B5", Permissions.AdminImport),
        };
        NavItems.Clear();
        foreach (var item in all.Where(i => i.Permission is null || Session.Can(i.Permission))) NavItems.Add(item);

        // Children are filtered first; a group without any permitted child is not shown at all.
        var groups = Groups
            .Select(d => (Def: d, Items: NavItems.Where(i => i.Section == d.Title).ToList()))
            .Where(x => x.Items.Count > 0)
            .Select(x => new NavGroup(x.Def.Id, x.Def.Title, x.Def.Glyph, x.Items, isDirect: x.Def.Id == DashboardKey)
            { IsCompact = IsNavCollapsed })
            .ToList();
        NavGroups = groups.Where(g => g.Id != SettingsGroupId).ToList();
        BottomNavGroups = groups.Where(g => g.Id == SettingsGroupId).ToList();
        OnPropertyChanged(nameof(NavGroups));
        OnPropertyChanged(nameof(BottomNavGroups));
    }

    /// <summary>Group that contains the destination with <paramref name="key"/>, if visible.</summary>
    public NavGroup? GroupOf(string key) => AllNavGroups.FirstOrDefault(g => g.Items.Any(i => i.Key == key));

    /// <summary>
    /// Marks the active tab's destination and makes sure its group is expanded so the marker is visible. Only ever
    /// expands (never collapses) and runs only when the active tab changes or a destination is chosen.
    /// </summary>
    private void SyncNavigationToActivePage()
    {
        var key = SelectedPage?.Key;
        foreach (var item in NavItems) item.IsSelected = item.Key == key;
        foreach (var g in AllNavGroups) g.IsActive = g.Items.Any(i => i.IsSelected);
        var active = AllNavGroups.FirstOrDefault(g => g.HasChildren && g.IsActive);
        if (active is not null) SetExpanded(active, true);
    }

    private void SetExpanded(NavGroup group, bool expanded)
    {
        if (group.IsExpanded == expanded || !group.HasChildren) return;
        group.IsExpanded = expanded;
        OnPropertyChanged(nameof(ExpandedGroupIds));
    }

    private void CloseFlyouts()
    {
        foreach (var g in AllNavGroups) g.IsFlyoutOpen = false;
        IsProfileOpen = false;
    }

    private void ActivateGroupHeader(NavGroup? group)
    {
        if (group is null) return;
        if (group.Direct is { } direct) { NavigateFromMenu(direct); return; }
        if (IsNavCollapsed)
        {
            var open = !group.IsFlyoutOpen;
            CloseFlyouts();
            group.IsFlyoutOpen = open;
            return;
        }
        IsProfileOpen = false;
        SetExpanded(group, !group.IsExpanded);   // explicit header click: the only way a group collapses
    }

    private void NavigateFromMenu(NavItem? item)
    {
        if (item is null) return;
        CloseFlyouts();   // a choice in a flyout closes it without widening the sidebar
        Navigate(item);
    }

    public void Navigate(NavItem? item)
    {
        if (item is null) return;
        if (item.IsAction) { RunAction(item); return; }
        var existing = OpenPages.FirstOrDefault(p => p.Key == item.Key);
        if (existing is not null)
        {
            SelectedPage = existing;
            SyncNavigationToActivePage();   // same tab chosen again: still show its group
            return;
        }
        var page = CreatePage(item);
        OpenPages.Add(page);
        SelectedPage = page;
    }

    private void RunAction(NavItem item)
    {
        // Permission is checked again when the command runs (the menu filter alone is not the guard).
        var command = item.Key switch { BackupKey => BackupCommand, ImportKey => ImportCommand, _ => null };
        if (command is null) throw new InvalidOperationException($"Unknown action '{item.Key}'.");
        if (command.CanExecute(null)) command.Execute(null);
        else _dialogs.Error($"Anda tidak memiliki hak akses {item.Title}.");
    }

    private void ClosePage(PageViewModel? page)
    {
        if (page is null || page.Key == DashboardKey) return;   // dashboard always stays open
        var index = OpenPages.IndexOf(page);
        OpenPages.Remove(page);
        if (SelectedPage == page || SelectedPage is null)
            SelectedPage = OpenPages.Count == 0 ? null : OpenPages[Math.Clamp(index - 1, 0, OpenPages.Count - 1)];
    }

    public PageViewModel CreatePage(NavItem item)
    {
        if (item.IsComingSoon)
            return new ComingSoonViewModel(item.Key, item.Title, item.Milestone!,
                "Modul ini dijadwalkan pada milestone berikutnya. Aturan bisnisnya sudah ditetapkan di BUSINESS_RULES.md dan struktur databasenya sudah tersedia.");

        bool Can(string p) => Session.Can(p);
        var d = _dialogs;
        return item.Key switch
        {
            "dashboard" => new DashboardViewModel(_s.Dashboard, _s.Clock, SalonName, Session.User.DisplayName,
                NavItems.Where(n => n.Key is "trans:registration" or "trans:treatment" or "trans:sale").ToList(), Navigate,
                showCommission: Can(Permissions.ReportCommission)),
            "admin:reset" => new ResetDataPageViewModel(_s, d, Session),
            "admin:restore" => new RestorePageViewModel(_s, d, Session, () => LogoutRequested?.Invoke(this, EventArgs.Empty)),
            "report:cash" => new Reports.CashDailyReportViewModel(_s, d, Session),
            "report:revenue" => new Reports.RevenueReportViewModel(_s, d, Session),
            "report:commission" => new Reports.CommissionReportViewModel(_s, d, Session),
            "report:servicemargin" => new Reports.ServiceMarginReportViewModel(_s, d, Session),
            "report:productprofit" => new Reports.ProductProfitReportViewModel(_s, d, Session),
            "report:stock" => new Reports.StockReportViewModel(_s, d, Session),
            "report:cancellation" => new Reports.CancellationReportViewModel(_s, d, Session),
            "report:customervisit" => new Reports.CustomerVisitReportViewModel(_s, d, Session),

            "master:customer" => WithVisitHistory(new ListPageViewModel<Customer>(item.Key, item.Title,
                [
                    new("Kode", nameof(Customer.Code), MinWidth: 90), new("Nama", nameof(Customer.Name), Star: true, MinWidth: 160),
                    new("No. HP", nameof(Customer.Phone), MinWidth: 110), new("Member", nameof(Customer.IsMember), ColumnKind.Bool, 70),
                    new("Walk-in", nameof(Customer.IsWalkIn), ColumnKind.Bool, 70), new("Aktif", nameof(Customer.IsActive), ColumnKind.Bool, 60),
                ], d, _s.Customers.GetAll, x => new CustomerEditorViewModel(_s.Customers, x),
                x => _s.Customers.Delete(x.Id), x => $"{x.Code} {x.Name} {x.Phone}", x => x.Name,
                Can(Permissions.MasterCustomer))),

            "master:product" => new ListPageViewModel<Product>(item.Key, item.Title,
                [
                    new("Kode", nameof(Product.Code), MinWidth: 90), new("Nama", nameof(Product.Name), Star: true, MinWidth: 180),
                    new("Kategori", nameof(Product.CategoryName), MinWidth: 110), new("Satuan", nameof(Product.Unit), MinWidth: 60),
                    new("Stok", nameof(Product.StockOnHand), ColumnKind.Qty, 70), new("Harga Pokok", nameof(Product.CostPrice), ColumnKind.Money, 100),
                    new("Harga Jual", nameof(Product.SellPrice), ColumnKind.Money, 100), new("Dijual", nameof(Product.IsSellable), ColumnKind.Bool, 60),
                    new("Bahan", nameof(Product.IsConsumable), ColumnKind.Bool, 60), new("Aktif", nameof(Product.IsActive), ColumnKind.Bool, 55),
                ], d, _s.Products.GetAll, x => new ProductEditorViewModel(_s.Products, _s.Categories, x),
                x => _s.Products.Delete(x.Id), x => $"{x.Code} {x.Name} {x.CategoryName}", x => x.Name,
                Can(Permissions.MasterProduct), x => _s.Products.DeleteWarning(x.Id)),

            "master:service" => new ListPageViewModel<Service>(item.Key, item.Title,
                [
                    new("Kode", nameof(Service.Code), MinWidth: 90), new("Nama Jasa", nameof(Service.Name), Star: true, MinWidth: 180),
                    new("Harga", nameof(Service.Price), ColumnKind.Money, 100), new("Komisi", nameof(Service.Commission), ColumnKind.Money, 100),
                    new("Jml Bahan", nameof(Service.MaterialCount), MinWidth: 80), new("Aktif", nameof(Service.IsActive), ColumnKind.Bool, 55),
                ], d, _s.Services.GetAll, x => new ServiceEditorViewModel(_s.Services, _s.Products, x),
                x => _s.Services.Delete(x.Id), x => $"{x.Code} {x.Name}", x => x.Name, Can(Permissions.MasterService)),

            "master:employee" => new ListPageViewModel<Employee>(item.Key, item.Title,
                [
                    new("Kode", nameof(Employee.Code), MinWidth: 90), new("Nama", nameof(Employee.Name), Star: true, MinWidth: 160),
                    new("Jabatan", nameof(Employee.Position), MinWidth: 130), new("No. Telp", nameof(Employee.Phone), MinWidth: 110),
                    new("Capster", nameof(Employee.IsCapster), ColumnKind.Bool, 70), new("Aktif", nameof(Employee.IsActive), ColumnKind.Bool, 55),
                ], d, _s.Employees.GetAll, x => new EmployeeEditorViewModel(_s.Employees, x),
                x => _s.Employees.Delete(x.Id), x => $"{x.Code} {x.Name} {x.Position}", x => x.Name,
                Can(Permissions.MasterEmployee), x => _s.Employees.DeleteWarning(x.Id)),

            "master:supplier" => new ListPageViewModel<Supplier>(item.Key, item.Title,
                [
                    new("Kode", nameof(Supplier.Code), MinWidth: 90), new("Nama", nameof(Supplier.Name), Star: true, MinWidth: 160),
                    new("Kontak", nameof(Supplier.ContactPerson), MinWidth: 120), new("No. Telp", nameof(Supplier.Phone), MinWidth: 110),
                    new("Aktif", nameof(Supplier.IsActive), ColumnKind.Bool, 55),
                ], d, _s.Suppliers.GetAll, x => new SupplierEditorViewModel(_s.Suppliers, x),
                x => _s.Suppliers.Delete(x.Id), x => $"{x.Code} {x.Name} {x.ContactPerson}", x => x.Name, Can(Permissions.MasterSupplier)),

            "master:category" => new ListPageViewModel<Category>(item.Key, item.Title,
                [new("Kode", nameof(Category.Code), MinWidth: 90), new("Nama Kategori", nameof(Category.Name), Star: true, MinWidth: 160)],
                d, _s.Categories.GetAll, x => new CategoryEditorViewModel(_s.Categories, x),
                x => _s.Categories.Delete(x.Id), x => $"{x.Code} {x.Name}", x => x.Name,
                Can(Permissions.MasterCategory), x => _s.Categories.DeleteWarning(x.Id)),

            "master:paymentmethod" => new ListPageViewModel<PaymentMethod>(item.Key, item.Title,
                [
                    new("Kode", nameof(PaymentMethod.Code), MinWidth: 90), new("Nama", nameof(PaymentMethod.Name), Star: true, MinWidth: 160),
                    new("Tunai", nameof(PaymentMethod.IsCash), ColumnKind.Bool, 60), new("Urutan", nameof(PaymentMethod.SortOrder), MinWidth: 60),
                    new("Aktif", nameof(PaymentMethod.IsActive), ColumnKind.Bool, 55),
                ], d, _s.PaymentMethods.GetAll, x => new PaymentMethodEditorViewModel(_s.PaymentMethods, x),
                x => _s.PaymentMethods.Delete(x.Id), x => $"{x.Code} {x.Name}", x => x.Name, Can(Permissions.MasterPaymentMethod)),

            "master:role" => new ListPageViewModel<Role>(item.Key, item.Title,
                [
                    new("Kode", nameof(Role.Code), MinWidth: 90), new("Nama Role", nameof(Role.Name), Star: true, MinWidth: 160),
                    new("Bawaan", nameof(Role.IsSystem), ColumnKind.Bool, 70), new("Jml User", nameof(Role.UserCount), MinWidth: 70),
                ], d, _s.Roles.GetAll, x => new RoleEditorViewModel(_s.Roles, x),
                x => _s.Roles.Delete(x.Id), x => $"{x.Code} {x.Name}", x => x.Name, Can(Permissions.MasterRole)),

            "master:user" => CreateUsersPage(item),

            "settings:branch" => CreateBranchPage(),

            "trans:registration" => CreateRegistrationPage(item),
            "trans:treatment" => new TreatmentPageViewModel(_s, _dialogs, Session, PrintTreatment),
            "trans:treatmenthistory" => CreateTreatmentHistoryPage(item),
            "trans:sale" => CreateSalePage(item),
            "trans:purchase" => CreatePurchasePage(item),
            "trans:adjustment" => CreateAdjustmentPage(item),
            "trans:stockcard" => new StockCardPageViewModel(_s),

            _ => throw new InvalidOperationException($"Unknown page '{item.Key}'."),
        };
    }

    // ================================================================== transactions (M2 / M3)

    private string UserName => Session.User.Username;
    private DateTime Today => _s.Clock.Now.Date;

    private void PrintLines(IReadOnlyList<string> lines, string jobName)
    {
        try
        {
            _s.Print.PrintReceipt(lines, _s.Branch.Get().PaperWidthMm, jobName, _s.Branch.GetLogo());
        }
        catch (Exception ex) when (ex is not BusinessException)
        {
            _dialogs.Error($"Gagal mencetak: {ex.Message}");
        }
    }

    private IReadOnlyList<string> ReceiptLines(ReceiptData data) =>
        ReceiptBuilder.Build(data, ReceiptBuilder.CharsPerLine(data.Branch.PaperWidthMm));

    public void PrintTreatment(Treatment t) => PrintLines(ReceiptLines(ReceiptBuilder.ForTreatment(t, _s.Branch.Get())), $"Nota {t.DocNo}");

    public void PrintSale(Sale s) => PrintLines(ReceiptLines(ReceiptBuilder.ForSale(s, _s.Branch.Get())), $"Nota {s.DocNo}");

    /// <summary>Opens the treatment screen with the given registration selected ("Proses Treatment").</summary>
    public void OpenTreatment(long registrationId)
    {
        var nav = NavItems.FirstOrDefault(n => n.Key == "trans:treatment");
        if (nav is null) { _dialogs.Error("Anda tidak memiliki hak akses Proses Treatment."); return; }
        Navigate(nav);
        (SelectedPage as TreatmentPageViewModel)?.Select(registrationId);
    }

    private bool CancelDocument(string title, string info, Action<string> action) =>
        _dialogs.ShowEditor(new CancelReasonEditorViewModel(title, info, action));

    private PageViewModel CreateRegistrationPage(NavItem item)
    {
        ListPageViewModel<Registration>? page = null;
        page = new ListPageViewModel<Registration>(item.Key, item.Title,
            [
                new("No. Reg", nameof(Registration.RegNo), MinWidth: 110), new("Waktu", nameof(Registration.RegAt), ColumnKind.DateTime, 120),
                new("Customer", nameof(Registration.CustomerName), MinWidth: 140),
                new("Jasa (Capster)", nameof(Registration.ServiceSummary), Star: true, MinWidth: 200),
                new("Total", nameof(Registration.Total), ColumnKind.Money, 90), new("Status", nameof(Registration.Status), MinWidth: 90),
            ], _dialogs, () => [], x => new RegistrationEditorViewModel(_s, UserName, x),
            _ => null, x => $"{x.RegNo} {x.CustomerName} {x.ServiceSummary} {x.Status}", x => x.RegNo,
            Session.Can(Permissions.TransRegistration), options: new ListPageOptions<Registration>
            {
                AddLabel = "Registrasi Baru", DeleteLabel = "Batalkan",
                LoadRange = _s.Registrations.GetList,
                CanDeleteItem = x => x.Status == RegistrationStatus.Waiting,
                CustomDelete = x => CancelDocument($"Batalkan Registrasi {x.RegNo}", "Registrasi keluar dari antrian proses.",
                    reason => _s.Registrations.Cancel(x.Id, reason, UserName)),
                AfterAdd = editor =>
                {
                    if (editor is RegistrationEditorViewModel { Result: { } r } &&
                        _dialogs.Confirm($"Registrasi {r.DocNo} tersimpan dan masuk antrian.{Environment.NewLine}Proses treatment sekarang?", "Registrasi"))
                        OpenTreatment(r.Id);
                },
            }, today: Today);
        var process = new RelayCommand(() => { if (page.Selected is { } r) OpenTreatment(r.Id); },
            () => page.Selected is { Status: RegistrationStatus.Waiting or RegistrationStatus.InProcess } && Session.Can(Permissions.TransTreatment));
        page.Extra.Add(new ActionItem("Proses Treatment", process));
        return page;
    }

    /// <summary>Master Customer → "Riwayat Kunjungan" (report.customer, §14 no. 8).</summary>
    private ListPageViewModel<Customer> WithVisitHistory(ListPageViewModel<Customer> page)
    {
        if (!Session.Can(Permissions.ReportCustomer)) return page;
        var history = new RelayCommand(() =>
        {
            if (page.Selected is not { } c) return;
            var lines = ReportBuilders.VisitHistoryText(c, _s.Reports.GetVisitHistory(c.Id), _s.Branch.GetVisitSettings(), _s.Clock.Now);
            _dialogs.ShowEditor(new DocumentDetailViewModel($"Riwayat Kunjungan — {c.Name}", lines, null));
        }, () => page.Selected is { IsWalkIn: false });
        page.Extra.Add(new ActionItem("Riwayat Kunjungan", history));
        return page;
    }

    private PageViewModel CreateTreatmentHistoryPage(NavItem item) =>
        new ListPageViewModel<Treatment>(item.Key, item.Title,
            [
                new("No.", nameof(Treatment.DocNo), MinWidth: 110), new("Mulai", nameof(Treatment.TimeIn), ColumnKind.DateTime, 120),
                new("Customer", nameof(Treatment.CustomerName), MinWidth: 140),
                new("Jasa (Capster)", nameof(Treatment.ServiceSummary), Star: true, MinWidth: 200),
                new("Total", nameof(Treatment.GrandTotal), ColumnKind.Money, 90), new("Bayar", nameof(Treatment.PaymentMethodName), MinWidth: 70),
                new("Status", nameof(Treatment.Status), MinWidth: 90),
            ], _dialogs, () => [],
            x =>
            {
                var t = _s.Treatments.Get(x!.Id) ?? throw new BusinessException("Treatment tidak ditemukan.");
                var lines = ReceiptLines(ReceiptBuilder.ForTreatment(t, _s.Branch.Get()));
                return new DocumentDetailViewModel($"Treatment {t.DocNo}", lines,
                    t.Status == TreatmentStatus.Paid ? () => PrintTreatment(t) : null);
            },
            _ => null, x => $"{x.DocNo} {x.CustomerName} {x.ServiceSummary} {x.Status}", x => x.DocNo,
            Session.Can(Permissions.TransTreatment), options: new ListPageOptions<Treatment>
            {
                AllowAdd = false, EditLabel = "Lihat / Cetak", EditIsView = true, DeleteLabel = "Batalkan",
                LoadRange = _s.Treatments.GetList,
                CanDeleteItem = x => x.Status == TreatmentStatus.InProgress ||
                                     (x.Status == TreatmentStatus.Paid && Session.Can(Permissions.TransCancelPosted)),
                CustomDelete = x => CancelDocument($"Batalkan Treatment {x.DocNo}",
                    x.Status == TreatmentStatus.Paid
                        ? "Treatment LUNAS dibatalkan: pemakaian bahan dikembalikan ke stok, pembayaran dihapus, komisi tidak dihitung."
                        : "Treatment yang sedang dikerjakan dibatalkan.",
                    reason => _s.Treatments.Cancel(x.Id, reason, Session.Can(Permissions.TransCancelPosted), UserName)),
            }, today: Today);

    private PageViewModel CreateSalePage(NavItem item) =>
        new ListPageViewModel<Sale>(item.Key, item.Title,
            [
                new("No. Faktur", nameof(Sale.DocNo), MinWidth: 110), new("Waktu", nameof(Sale.DocAt), ColumnKind.DateTime, 120),
                new("Customer", nameof(Sale.CustomerName), MinWidth: 140), new("Produk", nameof(Sale.LineSummary), Star: true, MinWidth: 180),
                new("Total", nameof(Sale.GrandTotal), ColumnKind.Money, 90), new("Bayar", nameof(Sale.PaymentMethodName), MinWidth: 70),
                new("Status", nameof(Sale.Status), MinWidth: 80),
            ], _dialogs, () => [],
            x =>
            {
                if (x is null)
                    return new SaleEditorViewModel(_s, UserName, Session.IsAdmin,
                        info => AdminApprovalEditorViewModel.Request(_dialogs, _s.Auth, info));
                var s = _s.Sales.Get(x.Id) ?? throw new BusinessException("Penjualan tidak ditemukan.");
                return new DocumentDetailViewModel($"Penjualan {s.DocNo}", ReceiptLines(ReceiptBuilder.ForSale(s, _s.Branch.Get())),
                    s.Status == DocStatus.Posted ? () => PrintSale(s) : null);
            },
            _ => null, x => $"{x.DocNo} {x.CustomerName} {x.LineSummary} {x.Status}", x => x.DocNo,
            Session.Can(Permissions.TransSale), options: new ListPageOptions<Sale>
            {
                AddLabel = "Penjualan Baru", EditLabel = "Lihat / Cetak", EditIsView = true, DeleteLabel = "Batalkan",
                LoadRange = _s.Sales.GetList,
                CanDeleteItem = x => x.Status == DocStatus.Posted && Session.Can(Permissions.TransCancelPosted),
                CustomDelete = x => CancelDocument($"Batalkan Penjualan {x.DocNo}", "Stok produk dikembalikan dan pembayaran dihapus.",
                    reason => _s.Sales.Cancel(x.Id, reason, UserName)),
                AfterAdd = editor =>
                {
                    if (editor is not SaleEditorViewModel { Result: { } r }) return;
                    var sale = _s.Sales.Get(r.Id)!;
                    var msg = $"Penjualan {r.DocNo} tersimpan.";
                    if (sale.Payment is { IsCash: true } p) msg += $"{Environment.NewLine}Kembalian: Rp {Money.Format(p.ChangeAmount)}";
                    if (_dialogs.Confirm($"{msg}{Environment.NewLine}{Environment.NewLine}Cetak nota sekarang?", "Penjualan")) PrintSale(sale);
                },
            }, today: Today);

    private PageViewModel CreatePurchasePage(NavItem item) =>
        new ListPageViewModel<Purchase>(item.Key, item.Title,
            [
                new("No. Beli", nameof(Purchase.DocNo), MinWidth: 110), new("Waktu", nameof(Purchase.DocAt), ColumnKind.DateTime, 120),
                new("Supplier", nameof(Purchase.SupplierName), MinWidth: 140), new("No. Nota Supplier", nameof(Purchase.SupplierRef), MinWidth: 110),
                new("Produk", nameof(Purchase.LineSummary), Star: true, MinWidth: 180),
                new("Total", nameof(Purchase.GrandTotal), ColumnKind.Money, 90), new("Status", nameof(Purchase.Status), MinWidth: 80),
            ], _dialogs, () => [],
            x =>
            {
                if (x is null) return new PurchaseEditorViewModel(_s, UserName);
                var p = _s.Purchases.Get(x.Id) ?? throw new BusinessException("Pembelian tidak ditemukan.");
                return new DocumentDetailViewModel($"Pembelian {p.DocNo}", DocumentText.Purchase(p), null);
            },
            _ => null, x => $"{x.DocNo} {x.SupplierName} {x.SupplierRef} {x.LineSummary} {x.Status}", x => x.DocNo,
            Session.Can(Permissions.TransPurchase), options: new ListPageOptions<Purchase>
            {
                AddLabel = "Pembelian Baru", EditLabel = "Lihat", EditIsView = true, DeleteLabel = "Batalkan",
                LoadRange = _s.Purchases.GetList, DefaultDays = 30,
                CanDeleteItem = x => x.Status == DocStatus.Posted && Session.Can(Permissions.TransCancelPosted),
                CustomDelete = x => CancelDocument($"Batalkan Pembelian {x.DocNo}",
                    "Stok yang diterima dikeluarkan kembali. Ditolak bila barang sudah terpakai/terjual sehingga stok menjadi minus.",
                    reason => _s.Purchases.Cancel(x.Id, reason, UserName)),
                AfterAdd = editor => { if (editor is PurchaseEditorViewModel { Result: { } r }) _dialogs.Info($"Pembelian {r.DocNo} tersimpan. Stok sudah bertambah."); },
            }, today: Today);

    private PageViewModel CreateAdjustmentPage(NavItem item) =>
        new ListPageViewModel<StockAdjustment>(item.Key, item.Title,
            [
                new("No. Adjust", nameof(StockAdjustment.DocNo), MinWidth: 110), new("Waktu", nameof(StockAdjustment.DocAt), ColumnKind.DateTime, 120),
                new("Alasan", nameof(StockAdjustment.Reason), MinWidth: 160), new("Produk", nameof(StockAdjustment.LineSummary), Star: true, MinWidth: 180),
                new("Nilai", nameof(StockAdjustment.TotalValue), ColumnKind.Money, 90), new("Status", nameof(StockAdjustment.Status), MinWidth: 80),
            ], _dialogs, () => [],
            x =>
            {
                if (x is null) return new AdjustmentEditorViewModel(_s, UserName);
                var a = _s.Adjustments.Get(x.Id) ?? throw new BusinessException("Adjustment tidak ditemukan.");
                return new DocumentDetailViewModel($"Adjustment {a.DocNo}", DocumentText.Adjustment(a), null);
            },
            _ => null, x => $"{x.DocNo} {x.Reason} {x.LineSummary} {x.Status}", x => x.DocNo,
            Session.Can(Permissions.TransAdjustment), options: new ListPageOptions<StockAdjustment>
            {
                AddLabel = "Adjustment Baru", EditLabel = "Lihat", EditIsView = true, DeleteLabel = "Batalkan",
                LoadRange = _s.Adjustments.GetList, DefaultDays = 30,
                CanDeleteItem = x => x.Status == DocStatus.Posted && Session.Can(Permissions.TransCancelPosted),
                CustomDelete = x => CancelDocument($"Batalkan Adjustment {x.DocNo}", "Koreksi stok dari dokumen ini dibatalkan.",
                    reason => _s.Adjustments.Cancel(x.Id, reason, UserName)),
            }, today: Today);

    private PageViewModel CreateUsersPage(NavItem item)
    {
        var page = new ListPageViewModel<AppUser>(item.Key, item.Title,
            [
                new("Username", nameof(AppUser.Username), MinWidth: 110), new("Nama", nameof(AppUser.DisplayName), Star: true, MinWidth: 150),
                new("Role", nameof(AppUser.RoleName), MinWidth: 110), new("Karyawan", nameof(AppUser.EmployeeName), MinWidth: 120),
                new("Aktif", nameof(AppUser.IsActive), ColumnKind.Bool, 55), new("Wajib Ganti Pwd", nameof(AppUser.MustChangePassword), ColumnKind.Bool, 110),
            ], _dialogs, _s.Users.GetAll, x => new UserEditorViewModel(_s.Users, _s.Roles, _s.Employees, x),
            x => { _s.Users.Delete(x.Id, Session.User.Id); return null; },
            x => $"{x.Username} {x.DisplayName} {x.RoleName}", x => x.Username, Session.Can(Permissions.MasterUser));

        var reset = new RelayCommand(() =>
        {
            if (page.Selected is { } u && _dialogs.ShowEditor(new ResetPasswordEditorViewModel(_s.Users, u))) page.Refresh();
        }, () => page.CanModify && page.Selected is not null);
        page.Extra.Add(new ActionItem("Reset Password", reset));
        return page;
    }

    private PageViewModel CreateBranchPage()
    {
        var page = new BranchSettingsViewModel(_s.Branch, _dialogs);
        page.Saved += (_, _) =>
        {
            SalonName = _s.Branch.Get().Name;
            OnPropertyChanged(nameof(WindowTitle));
        };
        return page;
    }

    private void Backup()
    {
        if (!Session.Can(Permissions.AdminBackup)) { _dialogs.Error("Anda tidak memiliki hak akses Backup Database."); return; }
        var folder = _dialogs.PickFolder("Pilih folder tujuan backup");
        if (folder is null) return;
        try
        {
            var file = _s.Backup.Backup(folder);
            _dialogs.Info($"Backup berhasil dibuat:{Environment.NewLine}{file}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BusinessException)
        {
            _dialogs.Error($"Backup gagal: {ex.Message}");
        }
    }

    private void Import()
    {
        if (!Session.Can(Permissions.AdminImport)) { _dialogs.Error("Anda tidak memiliki hak akses Import Data Lama."); return; }
        if (_s.LegacyImport.TargetHasMasterData())
        {
            _dialogs.Error("Database sudah berisi master data. Import hanya bisa dilakukan sekali, ke database yang masih kosong.");
            return;
        }
        var file = _dialogs.PickOpenFile("Pilih salon.sqlite dari aplikasi lama", "Database MSPA lama (*.sqlite;*.db)|*.sqlite;*.db|Semua file (*.*)|*.*");
        if (file is null) return;
        if (!_dialogs.Confirm($"Import master data dari:{Environment.NewLine}{file}{Environment.NewLine}{Environment.NewLine}File lama hanya dibaca dan tidak akan diubah. Lanjutkan?"))
            return;
        try
        {
            var result = _s.LegacyImport.Import(file);
            _dialogs.Info(FormatImportResult(result), "Import Selesai");
            SalonName = _s.Branch.Get().Name;
            OnPropertyChanged(nameof(WindowTitle));
            Session = _s.Auth.Refresh(Session);
            foreach (var p in OpenPages) p.Refresh();
        }
        catch (BusinessException ex)
        {
            _dialogs.Error(ex.Message, "Import Gagal");
        }
    }

    public static string FormatImportResult(Core.Interfaces.ImportResult r)
    {
        var lines = new List<string> { "Data yang diimpor:" };
        lines.AddRange(r.Counts.Select(kv => $"  • {kv.Key}: {kv.Value}"));
        if (r.Warnings.Count > 0) { lines.Add(""); lines.Add("Peringatan:"); lines.AddRange(r.Warnings.Select(w => $"  • {w}")); }
        if (r.Notes.Count > 0) { lines.Add(""); lines.Add("Catatan:"); lines.AddRange(r.Notes.Select(n => $"  • {n}")); }
        return string.Join(Environment.NewLine, lines);
    }
}
