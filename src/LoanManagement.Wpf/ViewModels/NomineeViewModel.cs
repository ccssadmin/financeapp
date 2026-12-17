using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class NomineeViewModel : ObservableObject, IModuleViewModel
{
    private readonly NomineeService _nomineeService;
    private readonly IAttachmentStorageService _attachmentStorage;
    private readonly IDialogService _dialogService;

    public string Title => "Master — Nominee";

    public ObservableCollection<Nominee> Nominees { get; } = [];

    [ObservableProperty]
    private Nominee? _selectedNominee;

    [ObservableProperty]
    private long _editingId;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _ageText = string.Empty;

    [ObservableProperty]
    private string _fatherHusband = string.Empty;

    [ObservableProperty]
    private string _mobile = string.Empty;

    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private string? _photoPath;

    [ObservableProperty]
    private string? _doc1Path;

    [ObservableProperty]
    private string _remarks = string.Empty;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public NomineeViewModel(
        NomineeService nomineeService,
        IAttachmentStorageService attachmentStorage,
        IDialogService dialogService)
    {
        _nomineeService = nomineeService;
        _attachmentStorage = attachmentStorage;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        var items = await _nomineeService.SearchAsync(SearchText);
        Nominees.Clear();
        foreach (var item in items)
        {
            Nominees.Add(item);
        }
    }

    partial void OnSelectedNomineeChanged(Nominee? value)
    {
        if (value is null)
        {
            return;
        }

        EditingId = value.Id;
        Name = value.Name;
        AgeText = value.Age?.ToString() ?? string.Empty;
        FatherHusband = value.FatherHusband ?? string.Empty;
        Mobile = value.Mobile ?? string.Empty;
        Address = value.Address;
        PhotoPath = value.PhotoPath;
        Doc1Path = value.Doc1Path;
        Remarks = value.Remarks ?? string.Empty;
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        await LoadAsync();
    }

    [RelayCommand]
    private void NewRecord()
    {
        SelectedNominee = null;
        EditingId = 0;
        Name = string.Empty;
        AgeText = string.Empty;
        FatherHusband = string.Empty;
        Mobile = string.Empty;
        Address = string.Empty;
        PhotoPath = null;
        Doc1Path = null;
        Remarks = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            int? age = null;
            if (!string.IsNullOrWhiteSpace(AgeText))
            {
                if (!int.TryParse(AgeText.Trim(), out var parsedAge))
                {
                    _dialogService.ShowError("Age must be a valid whole number.");
                    return;
                }
                age = parsedAge;
            }

            var nominee = new Nominee
            {
                Id = EditingId,
                Name = Name,
                Age = age,
                FatherHusband = FatherHusband,
                Mobile = Mobile,
                Address = Address,
                PhotoPath = PhotoPath,
                Doc1Path = Doc1Path,
                Remarks = Remarks
            };

            var saved = await _nomineeService.SaveAsync(nominee);
            NewRecord();
            await LoadAsync();
            _dialogService.ShowInfo($"Nominee '{saved.Name}' saved successfully.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to save nominee: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingId <= 0)
        {
            _dialogService.ShowError("Please select a nominee to delete.");
            return;
        }

        if (!_dialogService.Confirm($"Delete nominee '{Name}'?"))
        {
            return;
        }

        try
        {
            await _nomineeService.DeleteAsync(EditingId);
            NewRecord();
            await LoadAsync();
            _dialogService.ShowInfo("Nominee deleted.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to delete nominee: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task CapturePhotoAsync()
    {
        var bytes = _dialogService.CapturePhotoFromCamera();
        if (bytes is null)
        {
            return;
        }

        PhotoPath = await _attachmentStorage.SaveCapturedImageAsync("Nominees", bytes);
    }

    [RelayCommand]
    private async Task BrowsePhotoAsync()
    {
        var file = _dialogService.BrowseImageFile();
        if (string.IsNullOrWhiteSpace(file))
        {
            return;
        }

        PhotoPath = await _attachmentStorage.SaveAttachmentAsync("Nominees", file);
    }

    [RelayCommand]
    private void ClearPhoto() => PhotoPath = null;

    [RelayCommand]
    private void ViewPhoto()
    {
        if (!string.IsNullOrWhiteSpace(PhotoPath))
        {
            _dialogService.ShowDocumentPreview($"Nominee Photo - {Name}", PhotoPath);
        }
    }

    [RelayCommand]
    private async Task BrowseDoc1Async()
    {
        var file = _dialogService.BrowseDocumentFile();
        if (string.IsNullOrWhiteSpace(file))
        {
            return;
        }

        Doc1Path = await _attachmentStorage.SaveAttachmentAsync("Nominees", file);
    }

    [RelayCommand]
    private void ViewDoc1()
    {
        if (!string.IsNullOrWhiteSpace(Doc1Path))
        {
            _dialogService.ShowDocumentPreview($"Nominee Doc 1 - {Name}", Doc1Path);
        }
    }

    [RelayCommand]
    private void ClearDoc1() => Doc1Path = null;
}
