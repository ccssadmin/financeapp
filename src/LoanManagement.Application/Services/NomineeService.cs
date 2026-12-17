using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class NomineeService
{
    private readonly INomineeRepository _repository;

    public NomineeService(INomineeRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<Nominee>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
        => _repository.SearchAsync(searchText, cancellationToken);

    public Task<Nominee?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => _repository.GetByIdAsync(id, cancellationToken);

    public async Task<Nominee> SaveAsync(Nominee nominee, CancellationToken cancellationToken = default)
    {
        Validate(nominee);
        nominee.Name = nominee.Name.Trim();
        nominee.Address = nominee.Address.Trim();
        nominee.FatherHusband = TrimOrNull(nominee.FatherHusband);
        nominee.Mobile = TrimOrNull(nominee.Mobile);
        nominee.Remarks = TrimOrNull(nominee.Remarks);

        return nominee.Id == 0
            ? await _repository.CreateAsync(nominee, cancellationToken)
            : await _repository.UpdateAsync(nominee, cancellationToken);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new AppValidationException("Select a nominee to delete.");
        }

        return _repository.DeleteAsync(id, cancellationToken);
    }

    private static void Validate(Nominee nominee)
    {
        if (string.IsNullOrWhiteSpace(nominee.Name))
        {
            throw new AppValidationException("Nominee Name is mandatory.");
        }

        if (string.IsNullOrWhiteSpace(nominee.Address))
        {
            throw new AppValidationException("Nominee Address is mandatory.");
        }

        ValidationHelper.ValidateOptionalAge(nominee.Age, "Nominee Age");
        ValidationHelper.ValidateOptionalMobile(nominee.Mobile, "Nominee Mobile");
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
