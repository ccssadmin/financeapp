using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class PlanService
{
    private readonly IPlanRepository _repository;

    public PlanService(IPlanRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<Plan>> GetAllAsync(CancellationToken cancellationToken = default)
        => _repository.GetAllAsync(cancellationToken);

    public async Task<Plan> SaveAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(plan.Name))
        {
            throw new AppValidationException("Plan Name is mandatory.");
        }

        if (plan.Roi is < 0)
        {
            throw new AppValidationException("ROI cannot be negative.");
        }

        if (plan.Duration is <= 0)
        {
            throw new AppValidationException("Duration must be greater than zero.");
        }

        plan.Name = plan.Name.Trim();

        return plan.Id == 0
            ? await _repository.CreateAsync(plan, cancellationToken)
            : await _repository.UpdateAsync(plan, cancellationToken);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new AppValidationException("Select a plan to delete.");
        }

        return _repository.DeleteAsync(id, cancellationToken);
    }
}
