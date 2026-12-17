using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class DashboardService
{
    private readonly IDashboardRepository _repository;

    public DashboardService(IDashboardRepository repository)
    {
        _repository = repository;
    }

    public async Task<DashboardSummary> GetSummaryAsync(DateOnly? asOfDate = null, CancellationToken cancellationToken = default)
    {
        var date = asOfDate ?? DateOnly.FromDateTime(DateTime.Today);
        var summary = await _repository.GetSummaryAsync(date, cancellationToken);

        // Compute normalized bar widths / heights for WPF chart bindings
        if (summary.DailyCollections.Count > 0)
        {
            var maxDaily = summary.DailyCollections.Max(x => x.Amount);
            foreach (var pt in summary.DailyCollections)
            {
                pt.BarHeight = maxDaily > 0 ? Math.Max(4, (double)(pt.Amount / maxDaily) * 120.0) : 4;
            }
        }

        if (summary.ModeBreakdowns.Count > 0)
        {
            var totalMode = summary.ModeBreakdowns.Sum(x => x.Amount);
            var maxMode = summary.ModeBreakdowns.Max(x => x.Amount);
            foreach (var m in summary.ModeBreakdowns)
            {
                m.Percentage = totalMode > 0 ? Math.Round((double)(m.Amount / totalMode) * 100.0, 1) : 0;
                m.BarWidth = maxMode > 0 ? Math.Max(8, (double)(m.Amount / maxMode) * 220.0) : 8;
            }
        }

        if (summary.PlanBreakdowns.Count > 0)
        {
            var maxPlan = summary.PlanBreakdowns.Max(x => x.TotalLoanAmount);
            foreach (var p in summary.PlanBreakdowns)
            {
                p.BarWidth = maxPlan > 0 ? Math.Max(8, (double)(p.TotalLoanAmount / maxPlan) * 220.0) : 8;
            }
        }

        return summary;
    }
}
