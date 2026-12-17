using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class CustomerServiceTests
{
    [Fact]
    public async Task SaveAsync_GeneratesSequentialCustomerId_AndSavesAllFieldsWithSelectedNominee()
    {
        var repo = new FakeCustomerRepository();
        var service = new CustomerService(repo);

        var first = await service.SaveAsync(new Customer
        {
            Name = "  Ramesh ",
            DateOfBirth = new DateOnly(1990, 10, 2),
            Age = 36,
            FatherHusband = "Balaji",
            Mobile1 = "9840012345",
            Mobile2 = "9840012365",
            TempAddress = "65/32, Pillayar Kovil Street, Saidapet -600010",
            PermanentAddress = "90, North mada Street, Madurai -625001",
            NomineeId = 1,
            NomineeName = "Saravanan",
            Remarks = "He is capable to pay the Loan"
        });

        var second = await service.SaveAsync(new Customer
        {
            Name = "Suresh",
            PermanentAddress = "Chennai",
            NomineeId = 1,
            NomineeName = "Saravanan"
        });

        Assert.Equal("CUS01", first.CustomerId);
        Assert.Equal("Ramesh", first.Name);
        Assert.Equal(1, first.NomineeId);
        Assert.Equal("Saravanan", first.NomineeName);
        Assert.Equal("CUS02", second.CustomerId);
        Assert.Equal(2, await service.GetTotalCountAsync());
    }

    [Fact]
    public async Task SaveAsync_UpdatesExistingCustomer_WhenIdIsSet()
    {
        var repo = new FakeCustomerRepository();
        var service = new CustomerService(repo);

        var created = await service.SaveAsync(new Customer
        {
            Name = "Ramesh",
            PermanentAddress = "Madurai",
            NomineeId = 1,
            NomineeName = "Saravanan"
        });

        created.Mobile1 = "9840012345";
        var updated = await service.SaveAsync(created);

        Assert.Single(repo.Items);
        Assert.Equal("9840012345", updated.Mobile1);
    }

    [Theory]
    [InlineData("", "Madurai", 1L, "Saravanan", null, "Customer Name is mandatory.")]
    [InlineData("Ramesh", "", 1L, "Saravanan", null, "Permanent Address is mandatory.")]
    [InlineData("Ramesh", "Madurai", null, "", null, "Nominee selection is mandatory.")]
    [InlineData("Ramesh", "Madurai", 0L, "Saravanan", null, "Nominee selection is mandatory.")]
    [InlineData("Ramesh", "Madurai", 1L, "Saravanan", -5, "Age must be between 0 and 150.")]
    [InlineData("Ramesh", "Madurai", 1L, "Saravanan", 200, "Age must be between 0 and 150.")]
    public async Task SaveAsync_RejectsInvalidCustomer(
        string name,
        string permanentAddress,
        long? nomineeId,
        string nomineeName,
        int? age,
        string expectedMessage)
    {
        var service = new CustomerService(new FakeCustomerRepository());

        var ex = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Customer
        {
            Name = name,
            PermanentAddress = permanentAddress,
            NomineeId = nomineeId,
            NomineeName = nomineeName,
            Age = age
        }));

        Assert.Equal(expectedMessage, ex.Message);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("123456789012345")]
    public async Task SaveAsync_RejectsNonTenDigitMobile_AndFutureDateOfBirth(string badMobile)
    {
        var service = new CustomerService(new FakeCustomerRepository());

        var mobile1Ex = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Customer
        {
            Name = "Ramesh",
            PermanentAddress = "Madurai",
            NomineeId = 1,
            NomineeName = "Saravanan",
            Mobile1 = badMobile
        }));
        Assert.Equal("Mobile 1 must be exactly 10 digits.", mobile1Ex.Message);

        var mobile2Ex = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Customer
        {
            Name = "Ramesh",
            PermanentAddress = "Madurai",
            NomineeId = 1,
            NomineeName = "Saravanan",
            Mobile2 = badMobile
        }));
        Assert.Equal("Mobile 2 must be exactly 10 digits.", mobile2Ex.Message);

        var dobEx = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Customer
        {
            Name = "Ramesh",
            PermanentAddress = "Madurai",
            NomineeId = 1,
            NomineeName = "Saravanan",
            DateOfBirth = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        }));
        Assert.Equal("Date of Birth cannot be in the future.", dobEx.Message);
    }

    [Fact]
    public async Task DeleteAsync_RejectsZeroId_AndDeletesValidCustomer()
    {
        var repo = new FakeCustomerRepository();
        var service = new CustomerService(repo);

        await Assert.ThrowsAsync<AppValidationException>(() => service.DeleteAsync(0));

        var created = await service.SaveAsync(new Customer
        {
            Name = "Ramesh",
            PermanentAddress = "Madurai",
            NomineeId = 1,
            NomineeName = "Saravanan"
        });

        await service.DeleteAsync(created.Id);
        Assert.Equal(0, await service.GetTotalCountAsync());
    }
}
