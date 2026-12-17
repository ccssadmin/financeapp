using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class ReportService
{
    private readonly IReportRepository _repository;

    public ReportService(IReportRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<CollectionReportRow>> GetCollectionsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string? paymentMode,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new AppValidationException("From Date cannot be later than To Date.");
        }

        var normalizedMode = string.IsNullOrWhiteSpace(paymentMode) ||
                             string.Equals(paymentMode.Trim(), "ALL", StringComparison.OrdinalIgnoreCase)
            ? null
            : paymentMode.Trim();

        return _repository.GetCollectionsAsync(fromDate, toDate, normalizedMode, cancellationToken);
    }

    public Task<IReadOnlyList<LoanDisbursementReportRow>> GetDisbursementsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new AppValidationException("From Date cannot be later than To Date.");
        }

        return _repository.GetDisbursementsAsync(fromDate, toDate, cancellationToken);
    }

    public Task<IReadOnlyList<PendingInstallmentReportRow>> GetPendingInstallmentsAsync(
        DateOnly asOfDate,
        bool overdueOnly,
        CancellationToken cancellationToken = default)
        => _repository.GetPendingInstallmentsAsync(asOfDate, overdueOnly, cancellationToken);

    public Task<IReadOnlyList<CustomerOutstandingReportRow>> GetCustomerOutstandingAsync(
        string? searchText,
        CancellationToken cancellationToken = default)
        => _repository.GetCustomerOutstandingAsync(searchText, cancellationToken);

    public Task<DayBookReportResult> GetDayBookAsync(
        DateOnly fromDate,
        DateOnly toDate,
        long? ledgerGroupId,
        long? ledgerAccountId,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new AppValidationException("From Date cannot be later than To Date.");
        }

        return _repository.GetDayBookAsync(
            fromDate,
            toDate,
            ledgerGroupId is > 0 ? ledgerGroupId : null,
            ledgerAccountId is > 0 ? ledgerAccountId : null,
            cancellationToken);
    }
}
