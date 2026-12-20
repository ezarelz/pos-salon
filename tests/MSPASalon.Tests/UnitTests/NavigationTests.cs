using MSPASalon.Core.Domain;
using MSPASalon.Core.Entities;
using MSPASalon.Presentation.ViewModels;
using MSPASalon.Presentation.ViewModels.Transactions;
using MSPASalon.Tests.Framework;
using MSPASalon.Tests.IntegrationTests;

namespace MSPASalon.Tests.UnitTests;

/// <summary>M6b sidebar: accordion groups, sync with the active tab, compact flyouts, profile flyout, permissions.</summary>
public sealed class NavigationTests : IDisposable
{
    private readonly SalonFixture _f = new();
    private readonly FakeDialogs _dialogs = new();
    private Infrastructure.AppServices A => _f.Db.App;
    public void Dispose() => _f.Dispose();

    private ShellViewModel Admin() => new(ViewModelTests.Services(A), _dialogs, A.Auth.Login("admin", "admin"));

    private ShellViewModel Cashier()
    {
        var role = A.Roles.GetAll().Single(r => r.Code == RoleCodes.Cashier).Id;
        A.Users.Create(new AppUser { Username = "kasirnav", DisplayName = "Kasir Uji", RoleId = role }, "kasir-uji-99");
        return new ShellViewModel(ViewModelTests.Services(A), _dialogs, A.Auth.Login("kasirnav", "kasir-uji-99"));
    }

    private static NavGroup Group(ShellViewModel s, string id) => s.AllNavGroups.Single(g => g.Id == id);
    private static NavItem Item(ShellViewModel s, string key) => s.NavItems.Single(n => n.Key == key);
    private static string[] Selected(ShellViewModel s) => s.NavItems.Where(n => n.IsSelected).Select(n => n.Key).ToArray();

    [Test("VM-NAV-01", "Sidebar M6b: grup & isi untuk ADMIN dan KASIR; grup kosong disembunyikan; Pengaturan di bawah; tanpa label Beranda")]
    public void GroupsAndPermissions()
    {
        var admin = Admin();
        Assert.Equal("dashboard,operasional,master,inventori,keuangan,laporan",
            string.Join(",", admin.NavGroups.Select(g => g.Id)));
        Assert.Equal("pengaturan", string.Join(",", admin.BottomNavGroups.Select(g => g.Id)));
        Assert.True(Group(admin, "dashboard").IsDirect && !Group(admin, "dashboard").HasChildren, "Dashboard opens directly");
        Assert.True(admin.AllNavGroups.Where(g => g.Id != "dashboard").All(g => g.HasChildren), "every other group has a header");
        Assert.False(admin.AllNavGroups.Any(g => g.Title == "Beranda"), "no Beranda label");
        Assert.Equal("trans:registration,trans:treatment,trans:treatmenthistory,trans:sale",
            string.Join(",", Group(admin, "operasional").Items.Select(i => i.Key)));
        Assert.Equal("report:cash,report:revenue,report:commission", string.Join(",", Group(admin, "keuangan").Items.Select(i => i.Key)));
        Assert.Equal("settings:branch,master:user,master:role,action:backup,admin:restore,admin:reset,action:import",
            string.Join(",", Group(admin, "pengaturan").Items.Select(i => i.Key)));
        // Every destination of the pre-M6b menu is still reachable (keys unchanged), plus backup & import moved in.
        var before = new[]
        {
            "dashboard", "trans:registration", "trans:treatment", "trans:treatmenthistory", "trans:sale", "trans:purchase",
            "trans:adjustment", "trans:stockcard", "master:customer", "master:product", "master:service", "master:employee",
            "master:supplier", "master:category", "master:paymentmethod", "report:cash", "report:revenue", "report:commission",
            "report:servicemargin", "report:productprofit", "report:stock", "report:customervisit", "report:cancellation",
            "settings:branch", "master:user", "master:role", "admin:restore", "admin:reset",
        };
        var adminKeys = admin.AllNavGroups.SelectMany(g => g.Items).Select(i => i.Key).ToHashSet();
        Assert.True(before.All(adminKeys.Contains), "ADMIN keeps every destination");
        Assert.True(adminKeys.SetEquals(admin.NavItems.Select(n => n.Key)), "groups contain exactly the permitted items");

        var kasir = Cashier();
        Assert.Equal("dashboard,operasional,master,inventori,keuangan,laporan", string.Join(",", kasir.NavGroups.Select(g => g.Id)));
        Assert.Equal(0, kasir.BottomNavGroups.Count, "KASIR: Pengaturan hidden (no permitted child)");
        Assert.Equal("master:customer", string.Join(",", Group(kasir, "master").Items.Select(i => i.Key)));
        Assert.Equal("trans:stockcard", string.Join(",", Group(kasir, "inventori").Items.Select(i => i.Key)));
        Assert.Equal("report:cash", string.Join(",", Group(kasir, "keuangan").Items.Select(i => i.Key)));
        Assert.Equal("report:stock,report:customervisit", string.Join(",", Group(kasir, "laporan").Items.Select(i => i.Key)));
        var kasirKeys = kasir.NavItems.Select(n => n.Key).ToHashSet();
        foreach (var forbidden in new[] { "action:backup", "action:import", "admin:reset", "admin:restore", "master:user", "trans:purchase", "report:revenue" })
            Assert.False(kasirKeys.Contains(forbidden), $"KASIR must not see {forbidden}");
        Assert.Equal("Kasir Uji", kasir.UserDisplayName);
        Assert.Equal("K", kasir.UserInitial);
    }

    private static string Expanded(ShellViewModel s) => string.Join(",", s.ExpandedGroupIds);

    [Test("VM-NAV-02", "Multi-expand: beberapa grup terbuka bersamaan; buka grup baru tidak menutup yang lain; hanya klik header grup itu sendiri yang menutupnya; tab aktif tetap")]
    public void MultiExpandKeepsGroupsAndActiveTab()
    {
        var s = Admin();
        Assert.Equal("", Expanded(s), "session starts on Dashboard with every group closed");
        Assert.True(Group(s, "dashboard").ShowActiveMark, "Dashboard marked active");

        s.NavigateCommand.Execute(Item(s, "trans:treatment"));
        var treatment = s.SelectedPage!;
        Assert.Equal("operasional", Expanded(s), "active tab's group expanded");
        Assert.True(Group(s, "operasional").ShowChildren && Group(s, "operasional").IsHeaderExpanded);

        s.GroupHeaderCommand.Execute(Group(s, "master"));
        s.GroupHeaderCommand.Execute(Group(s, "laporan"));
        s.GroupHeaderCommand.Execute(Group(s, "pengaturan"));
        Assert.Equal("operasional,master,laporan,pengaturan", Expanded(s), "opening groups never closes another");
        Assert.True(ReferenceEquals(treatment, s.SelectedPage), "active tab unchanged by opening groups");
        Assert.Equal("trans:treatment", string.Join(",", Selected(s)));

        s.NavigateCommand.Execute(Item(s, "master:product"));       // submenu
        Assert.Equal("operasional,master,laporan,pengaturan", Expanded(s), "choosing a submenu keeps every group");
        Assert.Equal("master:product", string.Join(",", Selected(s)));

        s.SelectedPage = treatment;                                 // tab switch
        Assert.Equal("operasional,master,laporan,pengaturan", Expanded(s), "switching tabs keeps every group");
        Assert.Equal("trans:treatment", string.Join(",", Selected(s)), "only Proses Treatment marked");

        s.GroupHeaderCommand.Execute(Group(s, "dashboard"));        // Dashboard
        Assert.Equal("dashboard", s.SelectedPage!.Key);
        Assert.Equal("operasional,master,laporan,pengaturan", Expanded(s), "Dashboard keeps every group");

        s.GroupHeaderCommand.Execute(Group(s, "master"));           // explicit header click: only that group closes
        Assert.Equal("operasional,laporan,pengaturan", Expanded(s));
        s.GroupHeaderCommand.Execute(Group(s, "master"));
        Assert.Equal("operasional,master,laporan,pengaturan", Expanded(s));

        s.GroupHeaderCommand.Execute(Group(s, "operasional"));      // collapse the active tab's group by hand …
        s.SelectedPage = s.OpenPages.Single(p => p.Key == "master:product");
        Assert.False(Group(s, "operasional").IsExpanded, "… it stays closed while other tabs are used");
        Assert.Equal(3, s.OpenPages.Count, "only the two chosen pages were opened; group headers open no tab");
    }

    [Test("VM-NAV-03", "Sinkron tab: pilih tab aktif lewat menu, tutup tab aktif, buka kembali; state grup tidak direset; isian tidak terusik oleh grup")]
    public void TabSyncAndFormState()
    {
        var s = Admin();
        s.NavigateCommand.Execute(Item(s, "trans:treatment"));
        var treatment = (TreatmentPageViewModel)s.SelectedPage!;
        treatment.DiscountInput.Kind = DiscountKind.Nominal;   // unsaved input

        s.GroupHeaderCommand.Execute(Group(s, "laporan"));       // exploring groups (accordion / flyout) …
        s.GroupHeaderCommand.Execute(Group(s, "master"));
        s.ToggleNavCommand.Execute(null);
        s.GroupHeaderCommand.Execute(Group(s, "keuangan"));
        Group(s, "keuangan").IsFlyoutOpen = false;
        s.ToggleNavCommand.Execute(null);
        Assert.Equal(DiscountKind.Nominal, treatment.DiscountInput.Kind, "… never touches the active tab's input");
        Assert.Equal("operasional,master,laporan", Expanded(s));

        s.NavigateCommand.Execute(Item(s, "trans:treatment"));   // already active: same tab
        Assert.True(ReferenceEquals(treatment, s.SelectedPage));
        Assert.Equal(DiscountKind.Nominal, treatment.DiscountInput.Kind, "choosing the active tab again keeps its input");

        s.NavigateCommand.Execute(Item(s, "report:stock"));
        s.NavigateCommand.Execute(Item(s, "trans:treatment"));
        Assert.True(ReferenceEquals(treatment, s.SelectedPage), "existing tab re-activated, not recreated");
        // Note: re-activating Proses Treatment runs its Refresh() (queue reload, pre-M6b behaviour), which resets an
        // unsaved discount; that is page behaviour outside M6b and is not asserted here.

        // tabs: Dashboard · Proses Treatment · Laporan Stok
        s.SelectedPage = s.OpenPages.Single(p => p.Key == "report:stock");
        s.ClosePageCommand.Execute(s.SelectedPage);              // close active tab → left neighbour (Proses Treatment)
        Assert.True(ReferenceEquals(treatment, s.SelectedPage));
        Assert.Equal("trans:treatment", string.Join(",", Selected(s)));
        Assert.Equal("operasional,master,laporan", Expanded(s), "closing a tab keeps group states");

        s.ClosePageCommand.Execute(s.SelectedPage);              // → Dashboard
        Assert.Equal("dashboard", string.Join(",", Selected(s)));
        Assert.Equal("operasional,master,laporan", Expanded(s));

        s.NavigateCommand.Execute(Item(s, "trans:treatment"));   // reopen
        Assert.False(ReferenceEquals(treatment, s.SelectedPage), "closed tab reopens fresh");
        Assert.Equal("trans:treatment", string.Join(",", Selected(s)));
    }

    [Test("VM-NAV-04", "Mode ringkas: klik grup membuka flyout (Dashboard langsung), pilih anak menutup flyout tanpa melebarkan; kembali lebar state grup dipertahankan")]
    public void CompactFlyouts()
    {
        var s = Admin();
        s.NavigateCommand.Execute(Item(s, "trans:sale"));
        s.GroupHeaderCommand.Execute(Group(s, "keuangan"));
        Assert.Equal("operasional,keuangan", Expanded(s));
        s.ToggleNavCommand.Execute(null);
        Assert.True(s.IsNavCollapsed);
        Assert.True(s.AllNavGroups.All(g => g.IsCompact && !g.ShowChildren), "no child lists in compact mode");
        Assert.True(Group(s, "operasional").ShowActiveMark, "active group icon marked in compact mode");

        s.GroupHeaderCommand.Execute(Group(s, "master"));
        Assert.True(Group(s, "master").IsFlyoutOpen && Group(s, "master").IsHeaderExpanded);
        Assert.Equal("trans:sale", s.SelectedPage!.Key, "opening a flyout does not change the tab");

        s.GroupHeaderCommand.Execute(Group(s, "inventori"));
        Assert.False(Group(s, "master").IsFlyoutOpen, "one flyout at a time");
        Assert.True(Group(s, "inventori").IsFlyoutOpen);

        Group(s, "inventori").IsFlyoutOpen = false;               // view: Escape / outside click
        Assert.Equal("trans:sale", s.SelectedPage!.Key, "cancelling changes nothing");

        s.GroupHeaderCommand.Execute(Group(s, "master"));
        s.NavigateCommand.Execute(Item(s, "master:customer"));
        Assert.False(Group(s, "master").IsFlyoutOpen, "choosing a child closes the flyout");
        Assert.True(s.IsNavCollapsed, "sidebar stays compact");
        Assert.Equal("master:customer", s.SelectedPage!.Key);
        Assert.True(Group(s, "master").ShowActiveMark);

        s.GroupHeaderCommand.Execute(Group(s, "dashboard"));
        Assert.Equal("dashboard", s.SelectedPage!.Key, "Dashboard is direct in compact mode too");

        s.NavigateCommand.Execute(Item(s, "master:customer"));
        s.GroupHeaderCommand.Execute(Group(s, "laporan"));
        s.ToggleNavCommand.Execute(null);
        Assert.False(s.IsNavCollapsed);
        Assert.False(s.AllNavGroups.Any(g => g.IsFlyoutOpen), "widening closes flyouts");
        Assert.Equal("operasional,master,keuangan", Expanded(s), "wide again: previous group states kept (+ active tab's group)");
        Assert.True(Group(s, "keuangan").ShowChildren && Group(s, "master").ShowChildren);

        s.OnAvailableWidthChanged(853);
        Assert.True(s.IsNavCollapsed, "auto-compact on narrow window");
        s.OnAvailableWidthChanged(1366);
        Assert.False(s.IsNavCollapsed);
    }

    [Test("VM-NAV-05", "Profil & utilitas: flyout profil (tema, ganti password, logout); backup/import pindah ke Pengaturan dan izin dicek saat dijalankan")]
    public void ProfileAndSettingsActions()
    {
        var s = Admin();
        s.ToggleProfileCommand.Execute(null);
        Assert.True(s.IsProfileOpen);
        s.GroupHeaderCommand.Execute(Group(s, "master"));
        Assert.False(s.IsProfileOpen, "opening a group closes the profile flyout");

        s.ToggleProfileCommand.Execute(null);
        Assert.Equal("Mode Gelap", s.ThemeLabel);
        s.ToggleThemeCommand.Execute(null);
        Assert.True(s.IsDarkMode && !s.IsProfileOpen, "theme switched, flyout closed");

        var logout = 0;
        s.LogoutRequested += (_, _) => logout++;
        s.ToggleProfileCommand.Execute(null);
        s.LogoutCommand.Execute(null);
        Assert.Equal(1, logout);
        Assert.False(s.IsProfileOpen);

        var pagesBefore = s.OpenPages.Count;
        s.NavigateCommand.Execute(Item(s, "action:backup"));     // FakeDialogs.PickFolder → null = cancelled
        Assert.Equal(pagesBefore, s.OpenPages.Count, "an action never opens a tab");
        Assert.False(s.NavItems.Any(n => n.IsSelected && n.IsAction), "an action is never the active destination");

        var kasir = Cashier();
        var foreignBackup = new NavItem("Pengaturan", "Backup Database", "action:backup", "", Permissions.AdminBackup);
        kasir.Navigate(foreignBackup);
        Assert.Contains("tidak memiliki hak akses Backup Database", _dialogs.Messages.Last());
        Assert.False(kasir.BackupCommand.CanExecute(null));
    }
}
