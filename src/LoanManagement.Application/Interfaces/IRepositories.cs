using System.Data;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Licensing;

namespace LoanManagement.Application.Interfaces;

public interface IDbConnectionFactory
{
    Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}

public interface IAttachmentStorageService
{
    Task<string> SaveAttachmentAsync(string category, string sourceFilePath, CancellationToken cancellationToken = default);
    Task<string> SaveCapturedImageAsync(string category, byte[] pngBytes, CancellationToken cancellationToken = default);
    void OpenAttachment(string filePath);
    int DeleteOrphanedAttachments(IReadOnlySet<string> referencedPaths);
}

public interface INomineeRepository
{
    Task<IReadOnlyList<Nominee>> SearchAsync(string? searchText, CancellationToken cancellationToken = default);
    Task<Nominee?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Nominee> CreateAsync(Nominee nominee, CancellationToken cancellationToken = default);
    Task<Nominee> UpdateAsync(Nominee nominee, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
}

public interface ICustomerRepository
{
    Task<IReadOnlyList<Customer>> SearchAsync(string? searchText, CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<string> GetNextCustomerIdAsync(CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
    Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task<Customer> UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
}

public interface IPlanRepository
{
    Task<IReadOnlyList<Plan>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Plan?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Plan> CreateAsync(Plan plan, CancellationToken cancellationToken = default);
    Task<Plan> UpdateAsync(Plan plan, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
}

public interface ILedgerGroupRepository
{
    Task<IReadOnlyList<LedgerGroup>> GetActiveGroupsAsync(CancellationToken cancellationToken = default);
    Task<LedgerGroup?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
}

public interface ILedgerMasterRepository
{
    Task<IReadOnlyList<LedgerMaster>> GetActiveByGroupIdAsync(long ledgerGroupId, CancellationToken cancellationToken = default);
    Task<LedgerMaster?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
}

public interface ILedgerAccountRepository
{
    Task<IReadOnlyList<LedgerAccount>> SearchAsync(string? searchText, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LedgerAccount>> GetHandoverAccountsAsync(CancellationToken cancellationToken = default);
    Task<LedgerAccount?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<LedgerAccount> CreateAsync(LedgerAccount account, CancellationToken cancellationToken = default);
    Task<LedgerAccount> UpdateAsync(LedgerAccount account, CancellationToken cancellationToken = default);
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
}

public interface ILoanRepository
{
    Task<IReadOnlyList<Loan>> SearchAsync(string? searchText, CancellationToken cancellationToken = default);
    Task<Loan?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoanInstallment>> GetInstallmentsByLoanIdAsync(long loanId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoanPaymentSummary>> GetCustomerLoanSummariesAsync(long customerId, CancellationToken cancellationToken = default);
    Task<string> GetNextLoanNoAsync(CancellationToken cancellationToken = default);
    Task<Loan> CreateWithScheduleAsync(Loan loan, IReadOnlyList<LoanInstallment> schedule, CancellationToken cancellationToken = default);
}

public interface IReceiptRepository
{
    Task<IReadOnlyList<Customer>> SearchCustomersForReceiptAsync(string? searchText, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Receipt>> GetByLoanIdAsync(long loanId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Receipt>> SearchReceiptsAsync(string? searchText, CancellationToken cancellationToken = default);
    Task<Receipt?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Receipt> CreatePaymentReceiptTransactionAsync(
        long loanId,
        DateOnly paymentDate,
        string paymentMode,
        decimal cashAmount,
        decimal gpayAmount,
        decimal bankAmount,
        decimal lateFee,
        string? remarks,
        CancellationToken cancellationToken = default);
}

public interface IReportRepository
{
    Task<IReadOnlyList<CollectionReportRow>> GetCollectionsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string? paymentMode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LoanDisbursementReportRow>> GetDisbursementsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PendingInstallmentReportRow>> GetPendingInstallmentsAsync(
        DateOnly asOfDate,
        bool overdueOnly,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerOutstandingReportRow>> GetCustomerOutstandingAsync(
        string? searchText,
        CancellationToken cancellationToken = default);

    Task<DayBookReportResult> GetDayBookAsync(
        DateOnly fromDate,
        DateOnly toDate,
        long? ledgerGroupId,
        long? ledgerAccountId,
        CancellationToken cancellationToken = default);
}

public interface IMaintenanceRepository
{
    Task<CleanupResult> CleanTransactionsAsync(CancellationToken cancellationToken = default);
    Task<CleanupResult> CleanAllOperationalDataAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlySet<string>> GetReferencedAttachmentPathsAsync(CancellationToken cancellationToken = default);
}

public interface IDatabaseBackupService
{
    string DefaultBackupDirectory { get; }
    Task<BackupFileInfo> CreateBackupAsync(string backupDirectory, CancellationToken cancellationToken = default);
    IReadOnlyList<BackupFileInfo> ListBackups(string backupDirectory);
    void DeleteBackup(string filePath);
    void OpenBackupFolder(string backupDirectory);
}

public interface IUserRepository
{
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    Task<AppUser> CreateAsync(AppUser user, CancellationToken cancellationToken = default);
    Task<AppUser> UpdateUserAsync(AppUser user, CancellationToken cancellationToken = default);
    Task UpdateLastLoginAsync(long userId, CancellationToken cancellationToken = default);
    Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoleMenuPermission>> GetRolePermissionsAsync(string role, CancellationToken cancellationToken = default);
    Task SaveRolePermissionsAsync(string role, IReadOnlyList<RoleMenuPermission> permissions, CancellationToken cancellationToken = default);
}

public interface ICompanyRepository
{
    Task<CompanyProfile?> GetAsync(CancellationToken cancellationToken = default);
    Task<CompanyProfile> SaveAsync(CompanyProfile profile, CancellationToken cancellationToken = default);
}

public interface IDashboardRepository
{
    Task<DashboardSummary> GetSummaryAsync(DateOnly asOfDate, CancellationToken cancellationToken = default);
}

public interface ILicenseRepository
{
    Task<DateOnly> GetServerDateAsync(CancellationToken cancellationToken = default);
    Task<AppLicense?> GetByInstallationIdAsync(string installationId, CancellationToken cancellationToken = default);
    Task<AppLicense> CreateAsync(AppLicense license, CancellationToken cancellationToken = default);
    Task<AppLicense> UpdateAsync(AppLicense license, CancellationToken cancellationToken = default);
}
