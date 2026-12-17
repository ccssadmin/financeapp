using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Licensing;
using LoanManagement.Domain.Services;

namespace LoanManagement.Tests.Fakes;

internal sealed class FakeNomineeRepository : INomineeRepository
{
    private long _nextId = 1;
    public List<Nominee> Items { get; } = [];

    public Task<IReadOnlyList<Nominee>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return Task.FromResult<IReadOnlyList<Nominee>>(Items.ToList());
        }

        var term = searchText.Trim();
        var filtered = Items.Where(n =>
            n.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (n.Mobile?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
            n.Address.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IReadOnlyList<Nominee>>(filtered);
    }

    public Task<Nominee?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(n => n.Id == id));

    public Task<Nominee> CreateAsync(Nominee nominee, CancellationToken cancellationToken = default)
    {
        nominee.Id = _nextId++;
        Items.Add(nominee);
        return Task.FromResult(nominee);
    }

    public Task<Nominee> UpdateAsync(Nominee nominee, CancellationToken cancellationToken = default)
    {
        var idx = Items.FindIndex(n => n.Id == nominee.Id);
        if (idx >= 0) Items[idx] = nominee;
        return Task.FromResult(nominee);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        Items.RemoveAll(n => n.Id == id);
        return Task.CompletedTask;
    }
}

internal sealed class FakeCustomerRepository : ICustomerRepository
{
    private long _nextId = 1;
    public List<Customer> Items { get; } = [];

    public Task<IReadOnlyList<Customer>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return Task.FromResult<IReadOnlyList<Customer>>(Items.ToList());
        }

        var term = searchText.Trim();
        var filtered = Items.Where(c =>
            c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (c.Mobile1?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (c.Mobile2?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (c.TempAddress?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
            c.PermanentAddress.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IReadOnlyList<Customer>>(filtered);
    }

    public Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(c => c.Id == id));

    public Task<string> GetNextCustomerIdAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CustomerIdFormatter.FormatNext(Items.Select(c => c.CustomerId)));

    public Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Items.Count);

    public Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        customer.Id = _nextId++;
        Items.Add(customer);
        return Task.FromResult(customer);
    }

    public Task<Customer> UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        var idx = Items.FindIndex(c => c.Id == customer.Id);
        if (idx >= 0) Items[idx] = customer;
        return Task.FromResult(customer);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        Items.RemoveAll(c => c.Id == id);
        return Task.CompletedTask;
    }
}

internal sealed class FakePlanRepository : IPlanRepository
{
    private long _nextId = 1;
    public List<Plan> Items { get; } = [];

    public Task<IReadOnlyList<Plan>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Plan>>(Items.ToList());

    public Task<Plan?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(p => p.Id == id));

    public Task<Plan> CreateAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        plan.Id = _nextId++;
        Items.Add(plan);
        return Task.FromResult(plan);
    }

    public Task<Plan> UpdateAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        var idx = Items.FindIndex(p => p.Id == plan.Id);
        if (idx >= 0) Items[idx] = plan;
        return Task.FromResult(plan);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        Items.RemoveAll(p => p.Id == id);
        return Task.CompletedTask;
    }
}

internal sealed class FakeLedgerGroupRepository : ILedgerGroupRepository
{
    public List<LedgerGroup> Items { get; } = [];

    public Task<IReadOnlyList<LedgerGroup>> GetActiveGroupsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LedgerGroup>>(Items.Where(g => g.IsActive).ToList());

    public Task<LedgerGroup?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(g => g.Id == id));
}

internal sealed class FakeLedgerMasterRepository : ILedgerMasterRepository
{
    public List<LedgerMaster> Items { get; } = [];

    public Task<IReadOnlyList<LedgerMaster>> GetActiveByGroupIdAsync(long ledgerGroupId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LedgerMaster>>(
            Items.Where(m => m.LedgerGroupId == ledgerGroupId && m.IsActive).ToList());

    public Task<LedgerMaster?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(m => m.Id == id));
}

internal sealed class FakeLedgerAccountRepository : ILedgerAccountRepository
{
    private long _nextId = 1;
    public List<LedgerAccount> Items { get; } = [];

    public Task<IReadOnlyList<LedgerAccount>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return Task.FromResult<IReadOnlyList<LedgerAccount>>(Items.ToList());
        }

        var term = searchText.Trim();
        var filtered = Items.Where(a =>
            a.AccountName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            a.LedgerMasterName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            a.LedgerGroupName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IReadOnlyList<LedgerAccount>>(filtered);
    }

    public Task<IReadOnlyList<LedgerAccount>> GetHandoverAccountsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LedgerAccount>>(
            Items.Where(a => a.IsActive && (a.LedgerGroupName == "Cash-in-Hand" || a.LedgerGroupName == "Bank Accounts")).ToList());

    public Task<LedgerAccount?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(a => a.Id == id));

    public Task<LedgerAccount> CreateAsync(LedgerAccount account, CancellationToken cancellationToken = default)
    {
        account.Id = _nextId++;
        Items.Add(account);
        return Task.FromResult(account);
    }

    public Task<LedgerAccount> UpdateAsync(LedgerAccount account, CancellationToken cancellationToken = default)
    {
        var idx = Items.FindIndex(a => a.Id == account.Id);
        if (idx >= 0) Items[idx] = account;
        return Task.FromResult(account);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        Items.RemoveAll(a => a.Id == id);
        return Task.CompletedTask;
    }
}

internal sealed class FakeLoanRepository : ILoanRepository
{
    private long _nextId = 1;
    public List<Loan> Loans { get; } = [];
    public List<LoanInstallment> Installments { get; } = [];
    public List<LoanPaymentSummary> Summaries { get; } = [];

    public Task<IReadOnlyList<Loan>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Loan>>(Loans.ToList());

    public Task<Loan?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Loans.FirstOrDefault(l => l.Id == id));

    public Task<IReadOnlyList<LoanInstallment>> GetInstallmentsByLoanIdAsync(long loanId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LoanInstallment>>(Installments.Where(i => i.LoanId == loanId).ToList());

    public Task<IReadOnlyList<LoanPaymentSummary>> GetCustomerLoanSummariesAsync(long customerId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LoanPaymentSummary>>(Summaries.Where(s => s.CustomerId == customerId).ToList());

    public Task<string> GetNextLoanNoAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CustomerIdFormatter.FormatNextLoanNo(Loans.Select(l => l.LoanNo)));

    public Task<Loan> CreateWithScheduleAsync(Loan loan, IReadOnlyList<LoanInstallment> schedule, CancellationToken cancellationToken = default)
    {
        loan.Id = _nextId++;
        Loans.Add(loan);
        foreach (var inst in schedule)
        {
            inst.LoanId = loan.Id;
            Installments.Add(inst);
        }
        return Task.FromResult(loan);
    }
}

internal sealed class FakeReceiptRepository : IReceiptRepository
{
    private long _nextId = 1;
    public List<Customer> Customers { get; } = [];
    public List<Receipt> Receipts { get; } = [];

    public (long LoanId, DateOnly PaymentDate, string PaymentMode, decimal CashAmount, decimal GpayAmount, decimal LateFee, string? Remarks)? LastRecordedCall { get; private set; }

    public Task<IReadOnlyList<Customer>> SearchCustomersForReceiptAsync(string? searchText, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Customer>>(Customers.ToList());

    public Task<IReadOnlyList<Receipt>> GetByLoanIdAsync(long loanId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Receipt>>(Receipts.Where(r => r.LoanId == loanId).ToList());

    public Task<IReadOnlyList<Receipt>> SearchReceiptsAsync(string? searchText, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Receipt>>(Receipts.ToList());

    public Task<Receipt?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Task.FromResult(Receipts.FirstOrDefault(r => r.Id == id));

    public Task<Receipt> CreatePaymentReceiptTransactionAsync(
        long loanId,
        DateOnly paymentDate,
        string paymentMode,
        decimal cashAmount,
        decimal gpayAmount,
        decimal bankAmount,
        decimal lateFee,
        string? remarks,
        CancellationToken cancellationToken = default)
    {
        LastRecordedCall = (loanId, paymentDate, paymentMode, cashAmount, gpayAmount, lateFee, remarks);
        var total = cashAmount + gpayAmount + bankAmount;
        var receipt = new Receipt
        {
            Id = _nextId++,
            ReceiptNo = $"REC{_nextId - 1:D4}",
            LoanId = loanId,
            PaymentDate = paymentDate,
            PaymentMode = paymentMode,
            CashAmount = cashAmount,
            GpayAmount = gpayAmount,
            BankAmount = bankAmount,
            LateFee = lateFee,
            InstallmentPaidAmount = total - lateFee,
            TotalAmount = total,
            Remarks = remarks
        };
        Receipts.Add(receipt);
        return Task.FromResult(receipt);
    }
}

internal sealed class FakeReportRepository : IReportRepository
{
    public List<CollectionReportRow> Collections { get; } = [];
    public List<LoanDisbursementReportRow> Disbursements { get; } = [];
    public List<PendingInstallmentReportRow> PendingInstallments { get; } = [];
    public List<CustomerOutstandingReportRow> Outstanding { get; } = [];

    public string? LastPaymentModeFilter { get; private set; }

    public Task<IReadOnlyList<CollectionReportRow>> GetCollectionsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string? paymentMode,
        CancellationToken cancellationToken = default)
    {
        LastPaymentModeFilter = paymentMode;
        var rows = Collections.Where(c =>
            c.PaymentDate >= fromDate &&
            c.PaymentDate <= toDate &&
            (paymentMode is null || c.PaymentMode == paymentMode)).ToList();
        return Task.FromResult<IReadOnlyList<CollectionReportRow>>(rows);
    }

    public Task<IReadOnlyList<LoanDisbursementReportRow>> GetDisbursementsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LoanDisbursementReportRow>>(
            Disbursements.Where(d => d.LoanDate >= fromDate && d.LoanDate <= toDate).ToList());

    public Task<IReadOnlyList<PendingInstallmentReportRow>> GetPendingInstallmentsAsync(
        DateOnly asOfDate,
        bool overdueOnly,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PendingInstallmentReportRow>>(
            PendingInstallments.Where(p => !overdueOnly || p.DueDate < asOfDate).ToList());

    public Task<IReadOnlyList<CustomerOutstandingReportRow>> GetCustomerOutstandingAsync(
        string? searchText,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CustomerOutstandingReportRow>>(Outstanding.ToList());

    public Task<DayBookReportResult> GetDayBookAsync(
        DateOnly fromDate,
        DateOnly toDate,
        long? ledgerGroupId,
        long? ledgerAccountId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new DayBookReportResult());
}

internal sealed class FakeMaintenanceRepository : IMaintenanceRepository
{
    public bool CleanedTransactions { get; private set; }
    public bool CleanedAllOperational { get; private set; }
    public HashSet<string> ReferencedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task<CleanupResult> CleanTransactionsAsync(CancellationToken cancellationToken = default)
    {
        CleanedTransactions = true;
        return Task.FromResult(new CleanupResult { DeletedReceipts = 4, DeletedLoans = 2 });
    }

    public Task<CleanupResult> CleanAllOperationalDataAsync(CancellationToken cancellationToken = default)
    {
        CleanedAllOperational = true;
        return Task.FromResult(new CleanupResult
        {
            DeletedReceipts = 4,
            DeletedLoans = 2,
            DeletedCustomers = 1,
            DeletedNominees = 1,
            DeletedLedgerAccounts = 3
        });
    }

    public Task<IReadOnlySet<string>> GetReferencedAttachmentPathsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlySet<string>>(ReferencedPaths);
}

internal sealed class FakeDatabaseBackupService : IDatabaseBackupService
{
    public string DefaultBackupDirectory => "C:\\Backups";
    public int BackupCallCount { get; private set; }
    public List<BackupFileInfo> Backups { get; } = [];

    public Task<BackupFileInfo> CreateBackupAsync(string backupDirectory, CancellationToken cancellationToken = default)
    {
        BackupCallCount++;
        var info = new BackupFileInfo
        {
            FileName = $"loan_management_db_{BackupCallCount}.sql",
            FullPath = Path.Combine(backupDirectory, $"loan_management_db_{BackupCallCount}.sql"),
            SizeBytes = 2048,
            CreatedAt = DateTime.Now
        };
        Backups.Add(info);
        return Task.FromResult(info);
    }

    public IReadOnlyList<BackupFileInfo> ListBackups(string backupDirectory) => Backups.ToList();
    public void DeleteBackup(string filePath) => Backups.RemoveAll(b => b.FullPath == filePath);
    public void OpenBackupFolder(string backupDirectory) { }
}

internal sealed class FakeAttachmentStorageService : IAttachmentStorageService
{
    public int DeletedOrphanedCount { get; set; } = 3;

    public Task<string> SaveAttachmentAsync(string category, string sourceFilePath, CancellationToken cancellationToken = default)
        => Task.FromResult(sourceFilePath);

    public Task<string> SaveCapturedImageAsync(string category, byte[] pngBytes, CancellationToken cancellationToken = default)
        => Task.FromResult("captured.png");

    public void OpenAttachment(string filePath) { }

    public int DeleteOrphanedAttachments(IReadOnlySet<string> referencedPaths) => DeletedOrphanedCount;
}

internal sealed class FakeUserRepository : IUserRepository
{
    private long _nextId = 1;
    public List<AppUser> Users { get; } = [];
    public Dictionary<string, List<RoleMenuPermission>> PermissionsByRole { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USER"] =
        [
            new() { Role = "USER", ModuleKey = "Dashboard", ModuleLabel = "0. Dashboard", IsAllowed = true },
            new() { Role = "USER", ModuleKey = "Customer", ModuleLabel = "1. Customer", IsAllowed = true },
            new() { Role = "USER", ModuleKey = "Nominee", ModuleLabel = "2. Nominee", IsAllowed = true },
            new() { Role = "USER", ModuleKey = "Plans", ModuleLabel = "3. Plans", IsAllowed = true },
            new() { Role = "USER", ModuleKey = "Ledger", ModuleLabel = "4. Ledger", IsAllowed = false },
            new() { Role = "USER", ModuleKey = "Loans", ModuleLabel = "5. Loans", IsAllowed = true },
            new() { Role = "USER", ModuleKey = "Receipts", ModuleLabel = "6. Receipts", IsAllowed = true },
            new() { Role = "USER", ModuleKey = "Reports", ModuleLabel = "7. Reports", IsAllowed = false },
            new() { Role = "USER", ModuleKey = "Maintenance", ModuleLabel = "8. Backup & Cleanup", IsAllowed = false },
            new() { Role = "USER", ModuleKey = "CompanyUsers", ModuleLabel = "9. Company & Users", IsAllowed = false }
        ]
    };

    public Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AppUser>>(Users.ToList());

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Users.Count);

    public Task<AppUser> CreateAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        user.Id = _nextId++;
        Users.Add(user);
        return Task.FromResult(user);
    }

    public Task<AppUser> UpdateUserAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        var existing = Users.First(u => u.Id == user.Id);
        existing.FullName = user.FullName;
        existing.Role = user.Role;
        existing.IsActive = user.IsActive;
        return Task.FromResult(existing);
    }

    public Task UpdateLastLoginAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = Users.FirstOrDefault(u => u.Id == userId);
        if (user is not null) user.LastLoginAt = DateTimeOffset.UtcNow;
        return Task.CompletedTask;
    }

    public Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken cancellationToken = default)
    {
        var user = Users.FirstOrDefault(u => u.Id == userId);
        if (user is not null) user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<RoleMenuPermission>> GetRolePermissionsAsync(string role, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<RoleMenuPermission>>(
            PermissionsByRole.TryGetValue(role, out var list) ? list.ToList() : []);

    public Task SaveRolePermissionsAsync(string role, IReadOnlyList<RoleMenuPermission> permissions, CancellationToken cancellationToken = default)
    {
        PermissionsByRole[role] = permissions.ToList();
        return Task.CompletedTask;
    }
}

internal sealed class FakeCompanyRepository : ICompanyRepository
{
    public CompanyProfile? Profile { get; set; }

    public Task<CompanyProfile?> GetAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Profile);

    public Task<CompanyProfile> SaveAsync(CompanyProfile profile, CancellationToken cancellationToken = default)
    {
        profile.Id = profile.Id == 0 ? 1 : profile.Id;
        Profile = profile;
        return Task.FromResult(profile);
    }
}

internal sealed class FakeDashboardRepository : IDashboardRepository
{
    public DashboardSummary Summary { get; set; } = new();

    public Task<DashboardSummary> GetSummaryAsync(DateOnly asOfDate, CancellationToken cancellationToken = default)
        => Task.FromResult(Summary);
}

internal sealed class FakeLicenseRepository : ILicenseRepository
{
    public DateOnly ServerDate { get; set; } = new(2026, 12, 13);
    public AppLicense? License { get; set; }

    public Task<DateOnly> GetServerDateAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(ServerDate);

    public Task<AppLicense?> GetByInstallationIdAsync(string installationId, CancellationToken cancellationToken = default)
        => Task.FromResult(License);

    public Task<AppLicense> CreateAsync(AppLicense license, CancellationToken cancellationToken = default)
    {
        license.Id = 1;
        License = license;
        return Task.FromResult(license);
    }

    public Task<AppLicense> UpdateAsync(AppLicense license, CancellationToken cancellationToken = default)
    {
        License = license;
        return Task.FromResult(license);
    }
}
