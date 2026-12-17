using System.Diagnostics;
using LoanManagement.Application.Interfaces;

namespace LoanManagement.Infrastructure.Services;

public sealed class AttachmentStorageService : IAttachmentStorageService
{
    private readonly string _rootDirectory;

    public AttachmentStorageService(string? rootDirectory = null)
    {
        _rootDirectory = string.IsNullOrWhiteSpace(rootDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "Attachments")
            : rootDirectory;
    }

    public async Task<string> SaveAttachmentAsync(string category, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException("Selected attachment file was not found.", sourceFilePath);
        }

        var folder = EnsureCategoryDirectory(category);
        var ext = Path.GetExtension(sourceFilePath);
        var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}{ext}";
        var destPath = Path.Combine(folder, fileName);

        await using var sourceStream = File.OpenRead(sourceFilePath);
        await using var destStream = File.Create(destPath);
        await sourceStream.CopyToAsync(destStream, cancellationToken);

        return destPath;
    }

    public async Task<string> SaveCapturedImageAsync(string category, byte[] pngBytes, CancellationToken cancellationToken = default)
    {
        var folder = EnsureCategoryDirectory(category);
        var fileName = $"cam_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.png";
        var destPath = Path.Combine(folder, fileName);

        await File.WriteAllBytesAsync(destPath, pngBytes, cancellationToken);
        return destPath;
    }

    public void OpenAttachment(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new FileNotFoundException("Attachment file does not exist.", filePath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }

    public int DeleteOrphanedAttachments(IReadOnlySet<string> referencedPaths)
    {
        if (!Directory.Exists(_rootDirectory))
        {
            return 0;
        }

        var normalizedRefs = new HashSet<string>(
            referencedPaths.Where(p => !string.IsNullOrWhiteSpace(p)).Select(Path.GetFullPath),
            StringComparer.OrdinalIgnoreCase);

        var deletedCount = 0;
        foreach (var file in Directory.EnumerateFiles(_rootDirectory, "*", SearchOption.AllDirectories))
        {
            var fullPath = Path.GetFullPath(file);
            if (!normalizedRefs.Contains(fullPath))
            {
                File.Delete(fullPath);
                deletedCount++;
            }
        }

        return deletedCount;
    }

    private string EnsureCategoryDirectory(string category)
    {
        var safeCategory = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        var folder = Path.Combine(_rootDirectory, safeCategory);
        Directory.CreateDirectory(folder);
        return folder;
    }
}
