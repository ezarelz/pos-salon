using Dapper;
using Microsoft.Data.Sqlite;
using MSPASalon.Core.Domain;
using MSPASalon.Core.Entities;
using MSPASalon.Core.Security;
using MSPASalon.Infrastructure.Database;

namespace MSPASalon.Infrastructure.Services;

/// <summary>Master-data lookups and shared writers used inside transaction services (always on the caller's transaction).</summary>
internal static class Tx
{
    internal sealed class CustomerRow { public long Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public bool IsActive { get; set; } }
    internal sealed class ServiceRow { public long Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public long Price { get; set; } public long Commission { get; set; } public bool IsActive { get; set; } }
    internal sealed class EmployeeRow { public long Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public bool IsCapster { get; set; } public bool IsActive { get; set; } }
    internal sealed class ProductRow
    {
        public long Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public string Unit { get; set; } = "";
        public long CostPrice { get; set; } public long SellPrice { get; set; } public bool IsSellable { get; set; } public bool IsActive { get; set; }
        public long StockOnHandX { get; set; }
        public decimal Stock => Quantity.FromStored(StockOnHandX);
    }

    public static CustomerRow Customer(SqliteConnection c, SqliteTransaction tx, long id) =>
        c.QuerySingleOrDefault<CustomerRow>("SELECT id, code, name, is_active FROM customer WHERE id = @id", new { id }, tx)
        ?? throw new BusinessException("Customer tidak ditemukan.");

    public static ServiceRow Service(SqliteConnection c, SqliteTransaction tx, long id) =>
        c.QuerySingleOrDefault<ServiceRow>("SELECT id, code, name, price, commission, is_active FROM service WHERE id = @id", new { id }, tx)
        ?? throw new BusinessException($"Jasa (id {id}) tidak ditemukan.");

    public static EmployeeRow Employee(SqliteConnection c, SqliteTransaction tx, long id) =>
        c.QuerySingleOrDefault<EmployeeRow>("SELECT id, code, name, is_capster, is_active FROM employee WHERE id = @id", new { id }, tx)
        ?? throw new BusinessException($"Karyawan (id {id}) tidak ditemukan.");

    public static ProductRow Product(SqliteConnection c, SqliteTransaction tx, long id) =>
        c.QuerySingleOrDefault<ProductRow>("""
            SELECT id, code, name, unit, cost_price, sell_price, is_sellable, is_active, stock_on_hand_x FROM product WHERE id = @id
            """, new { id }, tx)
        ?? throw new BusinessException($"Produk (id {id}) tidak ditemukan.");

    /// <summary>Validates service + capster lines (R1) and returns master snapshots in input order.</summary>
    public static List<(ServiceRow Service, EmployeeRow Employee)> ResolveServiceLines(
        SqliteConnection c, SqliteTransaction tx, IReadOnlyList<ServiceLineInput> lines, List<string> errors)
    {
        var result = new List<(ServiceRow, EmployeeRow)>();
        if (lines.Count == 0) errors.Add("Minimal satu jasa harus dipilih.");
        for (var i = 0; i < lines.Count; i++)
        {
            var n = i + 1;
            ServiceRow s; EmployeeRow e;
            try { s = Service(c, tx, lines[i].ServiceId); }
            catch (BusinessException ex) { errors.Add($"Baris {n}: {ex.Message}"); continue; }
            if (!s.IsActive) errors.Add($"Baris {n}: jasa '{s.Name}' tidak aktif.");
            try { e = Employee(c, tx, lines[i].EmployeeId); }
            catch (BusinessException) { errors.Add($"Baris {n}: capster untuk '{s.Name}' wajib dipilih."); continue; }
            if (!e.IsActive || !e.IsCapster) errors.Add($"Baris {n}: '{e.Name}' bukan capster aktif.");
            result.Add((s, e));
        }
        return result;
    }

    /// <summary>Writes the single payment row of a document (Y1–Y5) and returns it.</summary>
    public static Payment WritePayment(SqliteConnection c, SqliteTransaction tx, string sourceType, long sourceId,
        decimal amountDue, PaymentInput input, string user, DateTime at)
    {
        var method = c.QuerySingleOrDefault<PaymentMethod>(
                "SELECT id, code, name, is_cash, is_active, sort_order FROM payment_method WHERE id = @id", new { id = input.PaymentMethodId }, tx)
            ?? throw new BusinessException("Metode bayar wajib dipilih.");
        var (received, change) = TransactionRules.ResolvePayment(method, amountDue, input.AmountReceived);
        var reference = string.IsNullOrWhiteSpace(input.Reference) ? null : input.Reference.Trim();
        c.Execute("""
            INSERT INTO payment(source_type, source_id, payment_method_id, method_code, method_name, is_cash,
                                amount_due, amount_received, change_amount, reference, paid_at, created_by)
            VALUES (@sourceType, @sourceId, @mid, @code, @name, @cash, @due, @received, @change, @reference, @at, @user)
            """, new
        {
            sourceType, sourceId, mid = method.Id, code = method.Code, name = method.Name, cash = method.IsCash,
            due = Money.ToStored(amountDue), received = Money.ToStored(received), change = Money.ToStored(change),
            reference, at = DbTime.ToDb(at), user,
        }, tx);
        return new Payment
        {
            PaymentMethodId = method.Id, MethodCode = method.Code, MethodName = method.Name, IsCash = method.IsCash,
            AmountDue = amountDue, AmountReceived = received, ChangeAmount = change, Reference = reference, PaidAt = at,
        };
    }

    private sealed class PaymentRow
    {
        public long? PaymentMethodId { get; set; } public string MethodCode { get; set; } = ""; public string MethodName { get; set; } = "";
        public bool IsCash { get; set; } public long AmountDue { get; set; } public long AmountReceived { get; set; }
        public long ChangeAmount { get; set; } public string? Reference { get; set; } public string PaidAt { get; set; } = "";
    }

    public static Payment? LoadPayment(SqliteConnection c, string sourceType, long sourceId)
    {
        var r = c.QuerySingleOrDefault<PaymentRow>("""
            SELECT payment_method_id, method_code, method_name, is_cash, amount_due, amount_received, change_amount, reference, paid_at
            FROM payment WHERE source_type = @sourceType AND source_id = @sourceId
            """, new { sourceType, sourceId });
        return r is null ? null : new Payment
        {
            PaymentMethodId = r.PaymentMethodId, MethodCode = r.MethodCode, MethodName = r.MethodName, IsCash = r.IsCash,
            AmountDue = r.AmountDue, AmountReceived = r.AmountReceived, ChangeAmount = r.ChangeAmount, Reference = r.Reference,
            PaidAt = DbTime.FromDb(r.PaidAt),
        };
    }

    /// <summary>
    /// Removes every ledger row of a document and reverses its effect on the cached stock (cancellation, K11).
    /// Returns the resulting on-hand quantity per affected product.
    /// </summary>
    public static Dictionary<long, decimal> RemoveLedger(SqliteConnection c, SqliteTransaction tx, string sourceType, long sourceId)
    {
        var rows = c.Query<(long ProductId, long Delta)>("""
            SELECT product_id, SUM(qty_in_x - qty_out_x) FROM stock_ledger
            WHERE source_type = @sourceType AND source_id = @sourceId GROUP BY product_id
            """, new { sourceType, sourceId }, tx).ToList();
        foreach (var (productId, delta) in rows)
            c.Execute("UPDATE product SET stock_on_hand_x = stock_on_hand_x - @delta WHERE id = @productId", new { delta, productId }, tx);
        c.Execute("DELETE FROM stock_ledger WHERE source_type = @sourceType AND source_id = @sourceId", new { sourceType, sourceId }, tx);
        return rows.ToDictionary(r => r.ProductId,
            r => Quantity.FromStored(c.ExecuteScalar<long>("SELECT stock_on_hand_x FROM product WHERE id = @id", new { id = r.ProductId }, tx)));
    }

    public static (string From, string ToExclusive) Range(DateTime from, DateTime to) =>
        (DbTime.ToDb(from.Date), DbTime.ToDb(to.Date.AddDays(1)));

    /// <summary>Row of a product line with scaled quantity; mapped explicitly to avoid any floating-point conversion.</summary>
    internal sealed class ProductLineRow
    {
        public long Id { get; set; } public int LineNo { get; set; } public long? ProductId { get; set; }
        public string ProductCode { get; set; } = ""; public string ProductName { get; set; } = ""; public string Unit { get; set; } = "";
        public long QtyX { get; set; } public long Price { get; set; } public long Gross { get; set; } public long Discount { get; set; }
        public long LineTotal { get; set; } public long CostPrice { get; set; }

        public ProductLine ToEntity() => new()
        {
            Id = Id, LineNo = LineNo, ProductId = ProductId, ProductCode = ProductCode, ProductName = ProductName, Unit = Unit,
            Qty = Quantity.FromStored(QtyX), Price = Price, Gross = Gross, Discount = Discount, LineTotal = LineTotal, CostPrice = CostPrice,
        };
    }

    /// <summary>Writes one permanent audit_log row (cancel, reset, restore) inside the caller's transaction.</summary>
    public static void Audit(SqliteConnection c, SqliteTransaction tx, DateTime at, string user, string action,
        string? docType = null, long? docId = null, string? docNo = null, string? details = null) =>
        c.Execute("""
            INSERT INTO audit_log(at, user_name, action, doc_type, doc_id, doc_no, details)
            VALUES (@at, @user, @action, @docType, @docId, @docNo, @details)
            """, new { at = DbTime.ToDb(at), user, action, docType, docId, docNo, details }, tx);

    // ------------------------------------------------------------------ discount approval & permissions (M5)

    private sealed class AdminCred
    {
        public string RoleCode { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string PasswordSalt { get; set; } = "";
        public int PasswordIterations { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>Cashier discount limit percent from settings (K29); default 50 when unset.</summary>
    public static int CashierMaxPercent(SqliteConnection c, SqliteTransaction tx) =>
        int.TryParse(c.ExecuteScalar<string?>("SELECT value FROM app_setting WHERE key = 'discount.cashier_max_percent'", transaction: tx),
            out var mp) ? mp : DiscountSettings.Default.CashierMaxPercent;

    /// <summary>True when the active user maps to the built-in ADMIN role.</summary>
    public static bool IsAdmin(SqliteConnection c, SqliteTransaction tx, string username) =>
        string.Equals(
            c.ExecuteScalar<string?>(
                "SELECT r.code FROM app_user u JOIN role r ON r.id = u.role_id WHERE u.username = @username AND u.is_active = 1",
                new { username }, tx),
            RoleCodes.Admin, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the active user is ADMIN or whose role holds <paramref name="permissionCode"/> (A10).</summary>
    public static bool UserCan(SqliteConnection c, SqliteTransaction tx, string username, string permissionCode) =>
        c.ExecuteScalar<long?>("""
            SELECT CASE WHEN r.code = @admin THEN 1
                        WHEN EXISTS (SELECT 1 FROM role_permission rp WHERE rp.role_id = u.role_id AND rp.permission_code = @perm) THEN 1
                        ELSE 0 END
            FROM app_user u JOIN role r ON r.id = u.role_id WHERE u.username = @username AND u.is_active = 1
            """, new { admin = RoleCodes.Admin, perm = permissionCode, username }, tx) == 1;

    /// <summary>Verifies the supplied credentials belong to an active ADMIN user (approval of an over-limit discount, K29).</summary>
    public static void RequireAdminCredential(SqliteConnection c, SqliteTransaction tx, string username, string password)
    {
        var row = c.QuerySingleOrDefault<AdminCred>("""
            SELECT r.code AS RoleCode, u.password_hash AS PasswordHash, u.password_salt AS PasswordSalt,
                   u.password_iterations AS PasswordIterations, u.is_active AS IsActive
            FROM app_user u JOIN role r ON r.id = u.role_id WHERE u.username = @username
            """, new { username }, tx);
        if (row is null || !row.IsActive || !string.Equals(row.RoleCode, RoleCodes.Admin, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Persetujuan diskon harus dari user ADMIN yang aktif.");
        if (!PasswordHasher.Verify(password ?? "", row.PasswordHash, row.PasswordSalt, row.PasswordIterations))
            throw new BusinessException("Password ADMIN salah.");
    }
}
