using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public CompanyRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<CompanyProfile?> GetAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, shop_name, tagline, address, city, state, pincode, phone, mobile,
                   email, website, tin_number, pan_number, gstin_number, registration_number,
                   financial_year_start, logo_path, created_by, updated_by, created_at, updated_at
            FROM company_profile
            ORDER BY id
            LIMIT 1;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<CompanyProfile>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task<CompanyProfile> SaveAsync(CompanyProfile profile, CancellationToken cancellationToken = default)
    {
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var existingId = await conn.ExecuteScalarAsync<long?>(
            new CommandDefinition("SELECT id FROM company_profile ORDER BY id LIMIT 1;", cancellationToken: cancellationToken));

        var actor = Actor;

        if (existingId is null)
        {
            const string insertSql = """
                INSERT INTO company_profile
                    (shop_name, tagline, address, city, state, pincode, phone, mobile, email, website,
                     tin_number, pan_number, gstin_number, registration_number, financial_year_start, logo_path,
                     created_by, updated_by)
                VALUES
                    (@ShopName, @Tagline, @Address, @City, @State, @Pincode, @Phone, @Mobile, @Email, @Website,
                     @TinNumber, @PanNumber, @GstinNumber, @RegistrationNumber, @FinancialYearStart, @LogoPath,
                     @Actor, @Actor)
                RETURNING id, shop_name, tagline, address, city, state, pincode, phone, mobile,
                          email, website, tin_number, pan_number, gstin_number, registration_number,
                          financial_year_start, logo_path, created_by, updated_by, created_at, updated_at;
                """;

            return await conn.QuerySingleAsync<CompanyProfile>(
                new CommandDefinition(insertSql, new
                {
                    profile.ShopName,
                    profile.Tagline,
                    profile.Address,
                    profile.City,
                    profile.State,
                    profile.Pincode,
                    profile.Phone,
                    profile.Mobile,
                    profile.Email,
                    profile.Website,
                    profile.TinNumber,
                    profile.PanNumber,
                    profile.GstinNumber,
                    profile.RegistrationNumber,
                    profile.FinancialYearStart,
                    profile.LogoPath,
                    Actor = actor
                }, cancellationToken: cancellationToken));
        }

        const string updateSql = """
            UPDATE company_profile
            SET shop_name = @ShopName,
                tagline = @Tagline,
                address = @Address,
                city = @City,
                state = @State,
                pincode = @Pincode,
                phone = @Phone,
                mobile = @Mobile,
                email = @Email,
                website = @Website,
                tin_number = @TinNumber,
                pan_number = @PanNumber,
                gstin_number = @GstinNumber,
                registration_number = @RegistrationNumber,
                financial_year_start = @FinancialYearStart,
                logo_path = @LogoPath,
                updated_by = @Actor
            WHERE id = @Id
            RETURNING id, shop_name, tagline, address, city, state, pincode, phone, mobile,
                      email, website, tin_number, pan_number, gstin_number, registration_number,
                      financial_year_start, logo_path, created_by, updated_by, created_at, updated_at;
            """;

        return await conn.QuerySingleAsync<CompanyProfile>(
            new CommandDefinition(updateSql, new
            {
                Id = existingId.Value,
                profile.ShopName,
                profile.Tagline,
                profile.Address,
                profile.City,
                profile.State,
                profile.Pincode,
                profile.Phone,
                profile.Mobile,
                profile.Email,
                profile.Website,
                profile.TinNumber,
                profile.PanNumber,
                profile.GstinNumber,
                profile.RegistrationNumber,
                profile.FinancialYearStart,
                profile.LogoPath,
                Actor = actor
            }, cancellationToken: cancellationToken));
    }
}
