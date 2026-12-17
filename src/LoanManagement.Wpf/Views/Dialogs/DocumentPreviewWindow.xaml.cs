using System.Windows;
using System.Windows.Media.Imaging;
using LoanManagement.Application.Interfaces;

namespace LoanManagement.Wpf.Views.Dialogs;

public partial class DocumentPreviewWindow : Window
{
    private readonly string _filePath;
    private readonly IAttachmentStorageService _attachmentStorageService;

    public DocumentPreviewWindow(string title, string filePath, IAttachmentStorageService attachmentStorageService)
    {
        InitializeComponent();
        _filePath = filePath;
        _attachmentStorageService = attachmentStorageService;
        HeaderText.Text = title;

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();
        DocImage.Source = bitmap;
    }

    private void OpenExternal_Click(object sender, RoutedEventArgs e)
    {
        _attachmentStorageService.OpenAttachment(_filePath);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
