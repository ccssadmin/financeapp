using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Services;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ICurrentUserService? _currentUserService;

    public CustomerRepository(IDbConnectionFactory connectionFactory, ICurrentUserService? currentUserService = null)
    {
        _connectionFactory = connectionFactory;
        _currentUserService = currentUserService;
    }

    private string Actor => _currentUserService?.CurrentUsername ?? "SYSTEM";

    public async Task<IReadOnlyList<Customer>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var (whereClause, parameters) = SqlSearchHelper.BuildTokenFilter(
            searchText,
            "c.customer_id",
            "c.name",
            "c.mobile_1",
            "c.mobile_2",
            "c.temp_address",
            "c.permanent_address");

        var sql = $"""
            SELECT c.id, c.customer_id, c.name, c.date_of_birth, c.age, c.father_husband,
                   c.mobile_1, c.mobile_2, c.temp_address, c.permanent_address,
                   c.photo_path, c.doc1_path, c.doc2_path, c.doc3_path,
                   c.nominee_id, COALESCE(NULLIF(c.nominee_name, ''), n.name, '') AS nominee_name,
                   c.remarks, c.created_at, c.updated_at
            FROM customers c
            LEFT JOIN nominees n ON n.id = c.nominee_id
            {whereClause}
            ORDER BY c.id DESC;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await conn.QueryAsync<Customer>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT c.id, c.customer_id, c.name, c.date_of_birth, c.age, c.father_husband,
                   c.mobile_1, c.mobile_2, c.temp_address, c.permanent_address,
                   c.photo_path, c.doc1_path, c.doc2_path, c.doc3_path,
                   c.nominee_id, COALESCE(NULLIF(c.nominee_name, ''), n.name, '') AS nominee_name,
                   c.remarks, c.created_at, c.updated_at
            FROM customers c
            LEFT JOIN nominees n ON n.id = c.nominee_id
            WHERE c.id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Customer>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<string> GetNextCustomerIdAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT customer_id FROM customers;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var existingIds = await conn.QueryAsync<string>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return CustomerIdFormatter.FormatNext(existingIds);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT COUNT(*) FROM customers;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        const string insertCustomerSql = """
            INSERT INTO customers (
                customer_id, name, date_of_birth, age, father_husband,
                mobile_1, mobile_2, temp_address, permanent_address,
                photo_path, doc1_path, doc2_path, doc3_path, nominee_id, nominee_name, remarks,
                created_by, updated_by)
            VALUES (
                @CustomerId, @Name, @DateOfBirth, @Age, @FatherHusband,
                @Mobile1, @Mobile2, @TempAddress, @PermanentAddress,
                @PhotoPath, @Doc1Path, @Doc2Path, @Doc3Path, @NomineeId, @NomineeName, @Remarks,
                @Actor, @Actor)
            RETURNING id;
            """;

        const string insertLedgerAccountSql = """
            INSERT INTO ledger_account (account_name, ledger_group_id, opening_balance, opening_date, is_active, created_by, updated_by)
            SELECT @AccountName, lg.id, 0.00, CURRENT_DATE, TRUE, @Actor, @Actor
            FROM ledger_group lg
            WHERE lg.group_name = 'Customer A/c'
              AND lg.is_active = TRUE
            LIMIT 1
            ON CONFLICT (account_name) DO NOTHING;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var tx = conn.BeginTransaction();
        try
        {
            var actor = Actor;
            var id = await conn.ExecuteScalarAsync<long>(
                new CommandDefinition(insertCustomerSql, new
                {
                    customer.CustomerId,
                    customer.Name,
                    customer.DateOfBirth,
                    customer.Age,
                    customer.FatherHusband,
                    customer.Mobile1,
                    customer.Mobile2,
                    customer.TempAddress,
                    customer.PermanentAddress,
                    customer.PhotoPath,
                    customer.Doc1Path,
                    customer.Doc2Path,
                    customer.Doc3Path,
                    customer.NomineeId,
                    customer.NomineeName,
                    customer.Remarks,
                    Actor = actor
                }, transaction: tx, cancellationToken: cancellationToken));

            var accountName = $"{customer.CustomerId} - {customer.Name}";
            await conn.ExecuteAsync(
                new CommandDefinition(insertLedgerAccountSql, new { AccountName = accountName, Actor = actor }, transaction: tx, cancellationToken: cancellationToken));

            tx.Commit();
            return (await GetByIdAsync(id, cancellationToken))!;
        }
        catch (PostgresException ex)
        {
            tx.Rollback();
            throw SqlSearchHelper.MapPostgresException(ex, "Customer");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<Customer> UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE customers
            SET name = @Name,
                date_of_birth = @DateOfBirth,
                age = @Age,
                father_husband = @FatherHusband,
                mobile_1 = @Mobile1,
                mobile_2 = @Mobile2,
                temp_address = @TempAddress,
                permanent_address = @PermanentAddress,
                photo_path = @PhotoPath,
                doc1_path = @Doc1Path,
                doc2_path = @Doc2Path,
                doc3_path = @Doc3Path,
                nominee_id = @NomineeId,
                nominee_name = @NomineeName,
                remarks = @Remarks,
                updated_by = @Actor
            WHERE id = @Id;
            """;

        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new
            {
                customer.Id,
                customer.Name,
                customer.DateOfBirth,
                customer.Age,
                customer.FatherHusband,
                customer.Mobile1,
                customer.Mobile2,
                customer.TempAddress,
                customer.PermanentAddress,
                customer.PhotoPath,
                customer.Doc1Path,
                customer.Doc2Path,
                customer.Doc3Path,
                customer.NomineeId,
                customer.NomineeName,
                customer.Remarks,
                Actor
            }, cancellationToken: cancellationToken));
            return (await GetByIdAsync(customer.Id, cancellationToken))!;
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Customer");
        }
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM customers WHERE id = @Id;";
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw SqlSearchHelper.MapPostgresException(ex, "Customer");
        }
    }
}
