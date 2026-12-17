using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using AForge.Video;
using AForge.Video.DirectShow;

namespace LoanManagement.Wpf.Views.Dialogs;

public partial class CameraCaptureWindow : Window
{
    private FilterInfoCollection? _videoDevices;
    private VideoCaptureDevice? _videoSource;
    private readonly object _frameLock = new();
    private Bitmap? _latestFrame;

    public byte[]? CapturedPngBytes { get; private set; }

    public CameraCaptureWindow()
    {
        InitializeComponent();
        Loaded += CameraCaptureWindow_Loaded;
        Closing += CameraCaptureWindow_Closing;
    }

    private void CameraCaptureWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            if (_videoDevices.Count == 0)
            {
                StatusText.Text = "No webcam/camera device detected on this computer. Please connect a camera or use Browse.";
                CaptureButton.IsEnabled = false;
                return;
            }

            CameraComboBox.ItemsSource = _videoDevices.Cast<FilterInfo>().ToList();
            CameraComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Unable to initialize camera: {ex.Message}";
            CaptureButton.IsEnabled = false;
        }
    }

    private void CameraComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CameraComboBox.SelectedItem is FilterInfo selected)
        {
            StartCamera(selected.MonikerString);
        }
    }

    private void StartCamera(string monikerString)
    {
        StopCamera();

        _videoSource = new VideoCaptureDevice(monikerString);
        _videoSource.NewFrame += VideoSource_NewFrame;
        _videoSource.Start();
        StatusText.Visibility = Visibility.Collapsed;
        CaptureButton.IsEnabled = true;
    }

    private void VideoSource_NewFrame(object sender, NewFrameEventArgs eventArgs)
    {
        try
        {
            var cloned = (Bitmap)eventArgs.Frame.Clone();
            lock (_frameLock)
            {
                _latestFrame?.Dispose();
                _latestFrame = (Bitmap)cloned.Clone();
            }

            using var ms = new MemoryStream();
            cloned.Save(ms, ImageFormat.Bmp);
            cloned.Dispose();
            ms.Position = 0;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = ms;
            bitmap.EndInit();
            bitmap.Freeze();

            Dispatcher.BeginInvoke(() => PreviewImage.Source = bitmap);
        }
        catch
        {
            // Ignore transient frame rendering errors during shutdown.
        }
    }

    private void CaptureButton_Click(object sender, RoutedEventArgs e)
    {
        lock (_frameLock)
        {
            if (_latestFrame is null)
            {
                MessageBox.Show(this, "No camera frame available yet.", "Camera", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var ms = new MemoryStream();
            _latestFrame.Save(ms, ImageFormat.Png);
            CapturedPngBytes = ms.ToArray();
        }

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void StopCamera()
    {
        if (_videoSource is not null)
        {
            _videoSource.NewFrame -= VideoSource_NewFrame;
            if (_videoSource.IsRunning)
            {
                _videoSource.SignalToStop();
                _videoSource.WaitForStop();
            }
            _videoSource = null;
        }
    }

    private void CameraCaptureWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        StopCamera();
        lock (_frameLock)
        {
            _latestFrame?.Dispose();
            _latestFrame = null;
        }
    }
}
