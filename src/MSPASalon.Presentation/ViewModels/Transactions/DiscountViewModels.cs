using MSPASalon.Core.Domain;
using MSPASalon.Core.Entities;
using MSPASalon.Core.Interfaces;
using MSPASalon.Presentation.Services;

namespace MSPASalon.Presentation.ViewModels.Transactions;

/// <summary>
/// Header discount entry shared by Proses Treatment and Penjualan (K26–K30): none / percent (dropdown from
/// settings) / nominal / final total. <see cref="BaseAmount"/> is set by the host (treatment subtotal, or sale net
/// after line discounts); <see cref="Amount"/> is the live preview. The service re-validates on posting.
/// </summary>
public sealed class DiscountInputViewModel : ViewModelBase
{
    private readonly Action _changed;
    private readonly bool _actorIsAdmin;
    private DiscountKind _kind = DiscountKind.None;
    private int _percent;
    private string _valueText = "";
    private string? _reason;
    private decimal _base;

    public DiscountInputViewModel(DiscountSettings settings, bool actorIsAdmin, Action changed)
    {
        Settings = settings;
        _actorIsAdmin = actorIsAdmin;
        _changed = changed;
        Percents = settings.PercentOptions.Select(p => new Option<int>(p, $"{p}%")).ToList();
        _percent = Percents.FirstOrDefault()?.Value ?? 0;
    }

    public DiscountSettings Settings { get; }

    public IReadOnlyList<Option<DiscountKind>> Kinds { get; } =
    [
        new(DiscountKind.None, "Tanpa diskon"),
        new(DiscountKind.Percent, "Persen (%)"),
        new(DiscountKind.Nominal, "Nominal (Rp)"),
        new(DiscountKind.Total, "Total akhir (Rp)"),
    ];

    public IReadOnlyList<Option<int>> Percents { get; }

    public DiscountKind Kind
    {
        get => _kind;
        set { if (SetProperty(ref _kind, value)) Changed(); }
    }

    public int Percent
    {
        get => _percent;
        set { if (SetProperty(ref _percent, value)) Changed(); }
    }

    /// <summary>Nominal discount (Rp) or the final total (Rp), depending on <see cref="Kind"/>.</summary>
    public string ValueText
    {
        get => _valueText;
        set { if (SetProperty(ref _valueText, value)) Changed(); }
    }

    public string? Reason { get => _reason; set => SetProperty(ref _reason, value); }

    /// <summary>Amount the discount applies to; set by the host page. Does not call back into the host.</summary>
    public decimal BaseAmount
    {
        get => _base;
        set { if (SetProperty(ref _base, value)) RaisePreview(); }
    }

    public bool HasDiscount => _kind != DiscountKind.None;
    public bool IsPercent => _kind == DiscountKind.Percent;
    public bool IsAmount => _kind is DiscountKind.Nominal or DiscountKind.Total;
    public string ValueLabel => _kind == DiscountKind.Total ? "Total akhir (Rp)" : "Diskon (Rp)";

    /// <summary>Preview of the nominal discount; 0 while the input is empty or invalid.</summary>
    public decimal Amount
    {
        get
        {
            if (PreviewRequest() is not { } request) return 0;
            var errors = new List<string>();
            var resolved = TransactionRules.ResolveDiscount(_base, request, errors);
            return errors.Count > 0 ? 0 : resolved.Discount;
        }
    }

    public string AmountText => Money.Format(Amount);

    /// <summary>K29: true when this discount must be approved by an ADMIN (the acting user is not one).</summary>
    public bool NeedsApproval => !_actorIsAdmin && TransactionRules.NeedsAdminApproval(Amount, _base, Settings.CashierMaxPercent);

    /// <summary>Same rule for a combined discount (sale: line discounts + header) against its own base.</summary>
    public bool NeedsApprovalFor(decimal totalDiscount, decimal baseAmount) =>
        !_actorIsAdmin && TransactionRules.NeedsAdminApproval(totalDiscount, baseAmount, Settings.CashierMaxPercent);

    public string SummaryText
    {
        get
        {
            if (!HasDiscount) return "";
            if (PreviewRequest() is null) return _kind == DiscountKind.Total ? "Isi total akhir." : "Isi nominal diskon.";
            var errors = new List<string>();
            TransactionRules.ResolveDiscount(_base, PreviewRequest()!, errors);
            if (errors.Count > 0) return errors[0];
            var pct = _base > 0 ? Math.Round(Amount * 100m / _base, 1) : 0;
            var text = $"Potongan Rp {Money.Format(Amount)} ({pct:0.#}% dari Rp {Money.Format(_base)})";
            return NeedsApproval ? $"{text} — melebihi batas kasir {Settings.CashierMaxPercent}%, perlu persetujuan ADMIN." : text;
        }
    }

    public bool IsWarning => HasDiscount && (NeedsApproval || SummaryHasError);

    private bool SummaryHasError
    {
        get
        {
            if (PreviewRequest() is not { } r) return false;
            var errors = new List<string>();
            TransactionRules.ResolveDiscount(_base, r, errors);
            return errors.Count > 0;
        }
    }

    public void Reset()
    {
        _kind = DiscountKind.None;
        _valueText = "";
        _reason = null;
        _percent = Percents.FirstOrDefault()?.Value ?? 0;
        foreach (var p in new[] { nameof(Kind), nameof(ValueText), nameof(Reason), nameof(Percent) }) OnPropertyChanged(p);
        RaisePreview();
    }

    /// <summary>The request to post; input errors (e.g. text that is not a Rupiah amount) go to <paramref name="errors"/>.</summary>
    public DiscountRequest Build(InputErrors errors)
    {
        var reason = string.IsNullOrWhiteSpace(_reason) ? null : _reason.Trim();
        return _kind switch
        {
            DiscountKind.None => DiscountRequest.None,
            DiscountKind.Percent => new DiscountRequest(DiscountKind.Percent, _percent, reason),
            _ => new DiscountRequest(_kind, errors.Money(_valueText, ValueLabel), reason),
        };
    }

    private DiscountRequest? PreviewRequest() => _kind switch
    {
        DiscountKind.None => DiscountRequest.None,
        DiscountKind.Percent => new DiscountRequest(DiscountKind.Percent, _percent),
        _ => Money.TryParse(_valueText, out var v) ? new DiscountRequest(_kind, v) : null,
    };

    private void Changed()
    {
        foreach (var p in new[] { nameof(HasDiscount), nameof(IsPercent), nameof(IsAmount), nameof(ValueLabel) }) OnPropertyChanged(p);
        RaisePreview();
        _changed();
    }

    private void RaisePreview()
    {
        foreach (var p in new[] { nameof(Amount), nameof(AmountText), nameof(NeedsApproval), nameof(SummaryText), nameof(IsWarning) })
            OnPropertyChanged(p);
    }
}

/// <summary>
/// ADMIN approval for a discount above the cashier limit (K29). The credentials are checked here (login, ADMIN
/// role) so a mistake is shown in this dialog; the service verifies them again when posting.
/// </summary>
public sealed class AdminApprovalEditorViewModel(IAuthService auth, string info) : EditorViewModel
{
    private string _username = "";
    private string _password = "";

    public override string Title => "Persetujuan ADMIN";
    public override string SaveLabel => "Setujui";
    public override double PreferredWidth => 500;
    public override double PreferredHeight => 360;
    public string Info => info;
    public string Username { get => _username; set => SetProperty(ref _username, value); }
    public string Password { get => _password; set => SetProperty(ref _password, value); }
    public AdminApproval? Approval { get; private set; }

    protected override void Save()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
            throw new BusinessException("Username dan password ADMIN wajib diisi.");
        var session = auth.Login(Username, Password);
        if (!session.IsAdmin) throw new BusinessException($"User '{session.User.Username}' bukan ADMIN.");
        Approval = new AdminApproval(session.User.Username, Password);
    }

    /// <summary>Shows the dialog; returns the approval, or null when the user cancelled.</summary>
    public static AdminApproval? Request(IDialogService dialogs, IAuthService auth, string info)
    {
        var editor = new AdminApprovalEditorViewModel(auth, info);
        return dialogs.ShowEditor(editor) ? editor.Approval : null;
    }
}
