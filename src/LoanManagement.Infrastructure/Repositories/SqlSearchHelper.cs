using System.Text;
using Dapper;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using Npgsql;

namespace LoanManagement.Infrastructure.Repositories;

internal static class SqlSearchHelper
{
    public static (string WhereClause, DynamicParameters Parameters) BuildTokenFilter(
        string? searchText,
        params string[] columns)
    {
        var parameters = new DynamicParameters();
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return (string.Empty, parameters);
        }

        var tokens = searchText
            .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (tokens.Length == 0)
        {
            return (string.Empty, parameters);
        }

        var sb = new StringBuilder();
        for (var i = 0; i < tokens.Length; i++)
        {
            var paramName = $"p{i}";
            parameters.Add(paramName, $"%{tokens[i]}%");

            if (i > 0)
            {
                sb.Append(" AND ");
            }

            sb.Append('(');
            for (var c = 0; c < columns.Length; c++)
            {
                if (c > 0)
                {
                    sb.Append(" OR ");
                }

                sb.Append($"COALESCE({columns[c]}, '') ILIKE @{paramName}");
            }
            sb.Append(')');
        }

        return ($"WHERE {sb}", parameters);
    }

    public static Exception MapPostgresException(PostgresException ex, string entityName)
    {
        return ex.SqlState switch
        {
            PostgresErrorCodes.ForeignKeyViolation => new AppValidationException(
                $"Cannot delete or modify {entityName} because it is referenced by existing records."),
            PostgresErrorCodes.UniqueViolation => new AppValidationException(
                $"{entityName} already exists with the same unique value."),
            _ => ex
        };
    }
}
