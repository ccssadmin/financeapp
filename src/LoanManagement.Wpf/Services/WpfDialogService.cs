using System.IO;
using System.Windows;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Views.Dialogs;
using Microsoft.Win32;

namespace LoanManagement.Wpf.Services;

public sealed class WpfDialogService : IDialogService
{
    private readonly NomineeService _nomineeService;
    private readonly IAttachmentStorageService _attachmentStorageService;

    public WpfDialogService(NomineeService nomineeService, IAttachmentStorageService attachmentStorageService)
    {
        _nomineeService = nomineeService;
        _attachmentStorageService = attachmentStorageService;
    }

    public string? BrowseImageFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Photo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|All Files (*.*)|*.*"
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true ? dialog.FileName : null;
    }

    public string? BrowseDocumentFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Document",
            Filter = "Documents & Images (*.pdf;*.jpg;*.jpeg;*.png;*.bmp;*.doc;*.docx;*.txt)|*.pdf;*.jpg;*.jpeg;*.png;*.bmp;*.doc;*.docx;*.txt|All Files (*.*)|*.*"
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true ? dialog.FileName : null;
    }

    public string? BrowseFolder(string initialPath)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select Backup Folder",
            InitialDirectory = Directory.Exists(initialPath) ? initialPath : AppContext.BaseDirectory
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true ? dialog.FolderName : null;
    }

    public byte[]? CapturePhotoFromCamera()
    {
        var window = new CameraCaptureWindow
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return window.ShowDialog() == true ? window.CapturedPngBytes : null;
    }

    public Task<Nominee?> PickNomineeAsync()
    {
        var window = new NomineePickerWindow(_nomineeService)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        var result = window.ShowDialog() == true ? window.SelectedNominee : null;
        return Task.FromResult(result);
    }

    public void ShowDocumentPreview(string title, string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            ShowError("Attached file was not found on disk.");
            return;
        }

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif")
        {
            var preview = new DocumentPreviewWindow(title, filePath, _attachmentStorageService)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            preview.ShowDialog();
        }
        else
        {
            _attachmentStorageService.OpenAttachment(filePath);
        }
    }

    public void ShowReceiptPrintPreview(Receipt receipt)
    {
        var preview = new ReceiptPrintPreviewWindow(receipt)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        preview.ShowDialog();
    }

    public void ShowDayBookPrintPreview(
        DateOnly fromDate,
        DateOnly toDate,
        string ledgerGroupName,
        string accountName,
        DayBookReportResult report)
    {
        var preview = new DayBookPrintPreviewWindow(fromDate, toDate, ledgerGroupName, accountName, report)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        preview.ShowDialog();
    }

    public void ShowInfo(string message, string title = "Information")
    {
        MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    public void ShowError(string message, string title = "Validation / Error")
    {
        MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    public bool Confirm(string message, string title = "Confirm")
    {
        return MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
}
