using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class CompanyService
{
    private readonly ICompanyRepository _repository;

    public CompanyService(ICompanyRepository repository)
    {
        _repository = repository;
    }

    public async Task<CompanyProfile> GetAsync(CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetAsync(cancellationToken);
        return existing ?? new CompanyProfile
        {
            ShopName = "Loan Management Finance"
        };
    }

    public async Task<CompanyProfile> SaveAsync(CompanyProfile profile, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(profile.ShopName))
        {
            throw new AppValidationException("Shop / Company Name is mandatory.");
        }

        profile.ShopName = profile.ShopName.Trim();
        profile.Tagline = NullIfEmpty(profile.Tagline);
        profile.Address = NullIfEmpty(profile.Address);
        profile.City = NullIfEmpty(profile.City);
        profile.State = NullIfEmpty(profile.State);
        profile.Pincode = NullIfEmpty(profile.Pincode);
        profile.Phone = NullIfEmpty(profile.Phone);
        profile.Mobile = NullIfEmpty(profile.Mobile);
        profile.Email = NullIfEmpty(profile.Email);
        profile.Website = NullIfEmpty(profile.Website);
        profile.TinNumber = NullIfEmpty(profile.TinNumber)?.ToUpperInvariant();
        profile.PanNumber = NullIfEmpty(profile.PanNumber)?.ToUpperInvariant();
        profile.GstinNumber = NullIfEmpty(profile.GstinNumber)?.ToUpperInvariant();
        profile.RegistrationNumber = NullIfEmpty(profile.RegistrationNumber);
        profile.LogoPath = NullIfEmpty(profile.LogoPath);

        return await _repository.SaveAsync(profile, cancellationToken);
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
