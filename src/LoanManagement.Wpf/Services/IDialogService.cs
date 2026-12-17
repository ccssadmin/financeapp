using LoanManagement.Domain.Entities;

namespace LoanManagement.Wpf.Services;

public interface IDialogService
{
    string? BrowseImageFile();
    string? BrowseDocumentFile();
    string? BrowseFolder(string initialPath);
    byte[]? CapturePhotoFromCamera();
    Task<Nominee?> PickNomineeAsync();
    void ShowDocumentPreview(string title, string filePath);
    void ShowReceiptPrintPreview(Receipt receipt);
    void ShowDayBookPrintPreview(
        DateOnly fromDate,
        DateOnly toDate,
        string ledgerGroupName,
        string accountName,
        DayBookReportResult report);
    void ShowInfo(string message, string title = "Information");
    void ShowError(string message, string title = "Validation / Error");
    bool Confirm(string message, string title = "Confirm");
}
