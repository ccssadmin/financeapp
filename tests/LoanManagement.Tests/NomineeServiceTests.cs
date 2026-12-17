using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Tests.Fakes;
using Xunit;

namespace LoanManagement.Tests;

public sealed class NomineeServiceTests
{
    [Fact]
    public async Task SaveAsync_CreatesAndTrimsValidNominee()
    {
        var repo = new FakeNomineeRepository();
        var service = new NomineeService(repo);

        var saved = await service.SaveAsync(new Nominee
        {
            Name = "  Saravanan  ",
            Age = 45,
            FatherHusband = " Manoharan ",
            Mobile = " 9885622014 ",
            Address = " 61, Bazare Street, Saidapet -600010 ",
            Remarks = "   "
        });

        Assert.True(saved.Id > 0);
        Assert.Equal("Saravanan", saved.Name);
        Assert.Equal("Manoharan", saved.FatherHusband);
        Assert.Equal("9885622014", saved.Mobile);
        Assert.Equal("61, Bazare Street, Saidapet -600010", saved.Address);
        Assert.Null(saved.Remarks);
    }

    [Fact]
    public async Task SaveAsync_UpdatesExistingNominee_WhenIdGreaterThanZero()
    {
        var repo = new FakeNomineeRepository();
        var service = new NomineeService(repo);

        var created = await service.SaveAsync(new Nominee
        {
            Name = "Saravanan",
            Address = "Saidapet"
        });

        created.Mobile = "9885622014";
        var updated = await service.SaveAsync(created);

        Assert.Single(repo.Items);
        Assert.Equal("9885622014", updated.Mobile);
    }

    [Theory]
    [InlineData("", "61 Bazare Street", null, "Nominee Name is mandatory.")]
    [InlineData("Saravanan", "", null, "Nominee Address is mandatory.")]
    [InlineData("Saravanan", "61 Bazare Street", -1, "Nominee Age must be between 0 and 150.")]
    [InlineData("Saravanan", "61 Bazare Street", 151, "Nominee Age must be between 0 and 150.")]
    public async Task SaveAsync_RejectsInvalidInputs(string name, string address, int? age, string expectedMessage)
    {
        var service = new NomineeService(new FakeNomineeRepository());

        var ex = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Nominee
        {
            Name = name,
            Address = address,
            Age = age
        }));

        Assert.Equal(expectedMessage, ex.Message);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("12345678901")]
    public async Task SaveAsync_RejectsNonTenDigitMobile(string badMobile)
    {
        var service = new NomineeService(new FakeNomineeRepository());

        var ex = await Assert.ThrowsAsync<AppValidationException>(() => service.SaveAsync(new Nominee
        {
            Name = "Saravanan",
            Address = "61 Bazare Street",
            Mobile = badMobile
        }));

        Assert.Equal("Nominee Mobile must be exactly 10 digits.", ex.Message);
    }

    [Fact]
    public async Task DeleteAsync_RequiresValidId_AndDeletesRecord()
    {
        var repo = new FakeNomineeRepository();
        var service = new NomineeService(repo);

        await Assert.ThrowsAsync<AppValidationException>(() => service.DeleteAsync(0));

        var created = await service.SaveAsync(new Nominee { Name = "Saravanan", Address = "Saidapet" });
        await service.DeleteAsync(created.Id);
        Assert.Empty(repo.Items);
    }
}
