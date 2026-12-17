using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class CustomerService
{
    private readonly ICustomerRepository _repository;

    public CustomerService(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<Customer>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
        => _repository.SearchAsync(searchText, cancellationToken);

    public Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => _repository.GetByIdAsync(id, cancellationToken);

    public Task<string> GetNextCustomerIdAsync(CancellationToken cancellationToken = default)
        => _repository.GetNextCustomerIdAsync(cancellationToken);

    public Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
        => _repository.GetTotalCountAsync(cancellationToken);

    public async Task<Customer> SaveAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        Validate(customer);

        customer.Name = customer.Name.Trim();
        customer.PermanentAddress = customer.PermanentAddress.Trim();
        customer.NomineeName = customer.NomineeName.Trim();
        customer.FatherHusband = TrimOrNull(customer.FatherHusband);
        customer.Mobile1 = TrimOrNull(customer.Mobile1);
        customer.Mobile2 = TrimOrNull(customer.Mobile2);
        customer.TempAddress = TrimOrNull(customer.TempAddress);
        customer.Remarks = TrimOrNull(customer.Remarks);

        if (customer.Id == 0)
        {
            if (string.IsNullOrWhiteSpace(customer.CustomerId))
            {
                customer.CustomerId = await _repository.GetNextCustomerIdAsync(cancellationToken);
            }
            else
            {
                customer.CustomerId = customer.CustomerId.Trim().ToUpperInvariant();
            }

            return await _repository.CreateAsync(customer, cancellationToken);
        }

        return await _repository.UpdateAsync(customer, cancellationToken);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new AppValidationException("Select a customer to delete.");
        }

        return _repository.DeleteAsync(id, cancellationToken);
    }

    private static void Validate(Customer customer)
    {
        if (string.IsNullOrWhiteSpace(customer.Name))
        {
            throw new AppValidationException("Customer Name is mandatory.");
        }

        if (string.IsNullOrWhiteSpace(customer.PermanentAddress))
        {
            throw new AppValidationException("Permanent Address is mandatory.");
        }

        if (customer.NomineeId is null or <= 0 || string.IsNullOrWhiteSpace(customer.NomineeName))
        {
            throw new AppValidationException("Nominee selection is mandatory.");
        }

        ValidationHelper.ValidateOptionalDateOfBirth(customer.DateOfBirth);
        ValidationHelper.ValidateOptionalAge(customer.Age, "Age");
        ValidationHelper.ValidateOptionalMobile(customer.Mobile1, "Mobile 1");
        ValidationHelper.ValidateOptionalMobile(customer.Mobile2, "Mobile 2");
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
