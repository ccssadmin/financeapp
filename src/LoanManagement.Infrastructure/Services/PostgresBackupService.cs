using System.Diagnostics;
using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;
using Npgsql;

namespace LoanManagement.Infrastructure.Services;

public sealed class PostgresBackupService : IDatabaseBackupService
{
    private readonly string _connectionString;

    public string DefaultBackupDirectory { get; }

    public PostgresBackupService(string connectionString, string? defaultBackupDirectory = null)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        DefaultBackupDirectory = string.IsNullOrWhiteSpace(defaultBackupDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "Backups")
            : defaultBackupDirectory;
    }

    public async Task<BackupFileInfo> CreateBackupAsync(string backupDirectory, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(backupDirectory);

        var csb = new NpgsqlConnectionStringBuilder(_connectionString);
        var host = string.IsNullOrWhiteSpace(csb.Host) ? "localhost" : csb.Host;
        var port = csb.Port > 0 ? csb.Port : 5432;
        var database = string.IsNullOrWhiteSpace(csb.Database) ? "loan_management_db" : csb.Database;
        var username = string.IsNullOrWhiteSpace(csb.Username) ? "postgres" : csb.Username;
        var pgDumpPath = ResolvePgDumpPath();

        var fileName = $"{database}_{DateTime.Now:yyyyMMdd_HHmmss}.sql";
        var outputPath = Path.Combine(backupDirectory, fileName);

        var psi = new ProcessStartInfo
        {
            FileName = pgDumpPath,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        psi.ArgumentList.Add("--host");
        psi.ArgumentList.Add(host);
        psi.ArgumentList.Add("--port");
        psi.ArgumentList.Add(port.ToString());
        psi.ArgumentList.Add("--username");
        psi.ArgumentList.Add(username);
        psi.ArgumentList.Add("--dbname");
        psi.ArgumentList.Add(database);
        psi.ArgumentList.Add("--format=plain");
        psi.ArgumentList.Add("--no-owner");
        psi.ArgumentList.Add("--no-privileges");
        psi.ArgumentList.Add("--file");
        psi.ArgumentList.Add(outputPath);

        if (!string.IsNullOrEmpty(csb.Password))
        {
            psi.Environment["PGPASSWORD"] = csb.Password;
        }

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start pg_dump process.");

        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
            throw new InvalidOperationException($"pg_dump failed (exit code {process.ExitCode}): {stderr}");
        }

        var fi = new FileInfo(outputPath);
        return new BackupFileInfo
        {
            FileName = fi.Name,
            FullPath = fi.FullName,
            SizeBytes = fi.Exists ? fi.Length : 0,
            CreatedAt = fi.CreationTime
        };
    }

    public IReadOnlyList<BackupFileInfo> ListBackups(string backupDirectory)
    {
        if (string.IsNullOrWhiteSpace(backupDirectory) || !Directory.Exists(backupDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(backupDirectory, "*.sql")
            .Select(p => new FileInfo(p))
            .OrderByDescending(f => f.CreationTimeUtc)
            .Select(f => new BackupFileInfo
            {
                FileName = f.Name,
                FullPath = f.FullName,
                SizeBytes = f.Length,
                CreatedAt = f.CreationTime
            })
            .ToList();
    }

    public void DeleteBackup(string filePath)
    {
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }

    public void OpenBackupFolder(string backupDirectory)
    {
        Directory.CreateDirectory(backupDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = backupDirectory,
            UseShellExecute = true
        });
    }

    private static string ResolvePgDumpPath()
    {
        var candidates = new[]
        {
            @"C:\Program Files\PostgreSQL\16\bin\pg_dump.exe",
            @"C:\Program Files\PostgreSQL\17\bin\pg_dump.exe",
            @"C:\Program Files\PostgreSQL\15\bin\pg_dump.exe",
            @"C:\Program Files\PostgreSQL\14\bin\pg_dump.exe"
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return "pg_dump.exe";
    }
}
