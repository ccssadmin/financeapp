using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using LoanManagement.Application.Interfaces;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class CustomerViewModel : ObservableObject, IModuleViewModel
{
    private readonly CustomerService _customerService;
    private readonly IAttachmentStorageService _attachmentStorage;
    private readonly IDialogService _dialogService;

    public string Title => "Master — Customer";

    public ObservableCollection<Customer> Customers { get; } = [];

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private long _editingId;

    [ObservableProperty]
    private string _customerId = "CUS01";

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private DateTime? _dateOfBirth;

    [ObservableProperty]
    private string _ageText = string.Empty;

    [ObservableProperty]
    private string _fatherHusband = string.Empty;

    [ObservableProperty]
    private string _mobile1 = string.Empty;

    [ObservableProperty]
    private string _mobile2 = string.Empty;

    [ObservableProperty]
    private string _tempAddress = string.Empty;

    [ObservableProperty]
    private bool _sameAsTempAddress;

    [ObservableProperty]
    private string _permanentAddress = string.Empty;

    [ObservableProperty]
    private string? _photoPath;

    [ObservableProperty]
    private string? _doc1Path;

    [ObservableProperty]
    private string? _doc2Path;

    [ObservableProperty]
    private string? _doc3Path;

    [ObservableProperty]
    private long? _nomineeId;

    [ObservableProperty]
    private string _nomineeDisplay = string.Empty;

    [ObservableProperty]
    private string _remarks = string.Empty;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _totalPersonsLabel = "Total Persons: 0";

    public CustomerViewModel(
        CustomerService customerService,
        IAttachmentStorageService attachmentStorage,
        IDialogService dialogService)
    {
        _customerService = customerService;
        _attachmentStorage = attachmentStorage;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        var items = await _customerService.SearchAsync(SearchText);
        Customers.Clear();
        foreach (var item in items)
        {
            Customers.Add(item);
        }

        var totalCount = await _customerService.GetTotalCountAsync();
        TotalPersonsLabel = string.IsNullOrWhiteSpace(SearchText)
            ? $"Total Persons: {totalCount}"
            : $"Total Persons: {totalCount} (Showing {Customers.Count})";

        if (EditingId == 0)
        {
            CustomerId = await _customerService.GetNextCustomerIdAsync();
        }
    }

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        if (value is null)
        {
            return;
        }

        EditingId = value.Id;
        CustomerId = value.CustomerId;
        Name = value.Name;
        DateOfBirth = value.DateOfBirth?.ToDateTime(TimeOnly.MinValue);
        AgeText = value.Age?.ToString() ?? string.Empty;
        FatherHusband = value.FatherHusband ?? string.Empty;
        Mobile1 = value.Mobile1 ?? string.Empty;
        Mobile2 = value.Mobile2 ?? string.Empty;
        SameAsTempAddress = false;
        TempAddress = value.TempAddress ?? string.Empty;
        PermanentAddress = value.PermanentAddress;
        PhotoPath = value.PhotoPath;
        Doc1Path = value.Doc1Path;
        Doc2Path = value.Doc2Path;
        Doc3Path = value.Doc3Path;
        NomineeId = value.NomineeId;
        NomineeDisplay = value.NomineeName;
        Remarks = value.Remarks ?? string.Empty;
    }

    partial void OnSameAsTempAddressChanged(bool value)
    {
        if (value)
        {
            PermanentAddress = TempAddress;
        }
    }

    partial void OnTempAddressChanged(string value)
    {
        if (SameAsTempAddress)
        {
            PermanentAddress = value;
        }
    }

    [RelayCommand]
    private async Task SearchAsync() => await LoadAsync();

    [RelayCommand]
    private async Task NewRecordAsync()
    {
        SelectedCustomer = null;
        EditingId = 0;
        CustomerId = await _customerService.GetNextCustomerIdAsync();
        Name = string.Empty;
        DateOfBirth = null;
        AgeText = string.Empty;
        FatherHusband = string.Empty;
        Mobile1 = string.Empty;
        Mobile2 = string.Empty;
        SameAsTempAddress = false;
        TempAddress = string.Empty;
        PermanentAddress = string.Empty;
        PhotoPath = null;
        Doc1Path = null;
        Doc2Path = null;
        Doc3Path = null;
        NomineeId = null;
        NomineeDisplay = string.Empty;
        Remarks = string.Empty;
    }

    [RelayCommand]
    private async Task SelectNomineeAsync()
    {
        var picked = await _dialogService.PickNomineeAsync();
        if (picked is null)
        {
            return;
        }

        NomineeId = picked.Id;
        NomineeDisplay = picked.Name;
    }

    [RelayCommand]
    private void OpenNomineeForm()
    {
        WeakReferenceMessenger.Default.Send(new NavigateToModuleMessage("Nominee"));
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

            var customer = new Customer
            {
                Id = EditingId,
                CustomerId = CustomerId,
                Name = Name,
                DateOfBirth = DateOfBirth.HasValue ? DateOnly.FromDateTime(DateOfBirth.Value) : null,
                Age = age,
                FatherHusband = FatherHusband,
                Mobile1 = Mobile1,
                Mobile2 = Mobile2,
                TempAddress = TempAddress,
                PermanentAddress = PermanentAddress,
                PhotoPath = PhotoPath,
                Doc1Path = Doc1Path,
                Doc2Path = Doc2Path,
                Doc3Path = Doc3Path,
                NomineeId = NomineeId,
                NomineeName = NomineeDisplay,
                Remarks = Remarks
            };

            var saved = await _customerService.SaveAsync(customer);
            await NewRecordAsync();
            await LoadAsync();
            _dialogService.ShowInfo($"Customer '{saved.CustomerId}' saved successfully.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to save customer: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingId <= 0)
        {
            _dialogService.ShowError("Please select a customer to delete.");
            return;
        }

        if (!_dialogService.Confirm($"Delete customer '{CustomerId} - {Name}'?"))
        {
            return;
        }

        try
        {
            await _customerService.DeleteAsync(EditingId);
            await NewRecordAsync();
            await LoadAsync();
            _dialogService.ShowInfo("Customer deleted.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to delete customer: {ex.Message}");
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

        PhotoPath = await _attachmentStorage.SaveCapturedImageAsync("Customers", bytes);
    }

    [RelayCommand]
    private async Task BrowsePhotoAsync()
    {
        var file = _dialogService.BrowseImageFile();
        if (string.IsNullOrWhiteSpace(file))
        {
            return;
        }

        PhotoPath = await _attachmentStorage.SaveAttachmentAsync("Customers", file);
    }

    [RelayCommand]
    private void ViewPhoto()
    {
        if (!string.IsNullOrWhiteSpace(PhotoPath))
        {
            _dialogService.ShowDocumentPreview($"Customer Photo - {Name}", PhotoPath);
        }
    }

    [RelayCommand]
    private void ClearPhoto() => PhotoPath = null;

    [RelayCommand]
    private async Task BrowseDoc1Async()
    {
        var file = _dialogService.BrowseDocumentFile();
        if (!string.IsNullOrWhiteSpace(file))
        {
            Doc1Path = await _attachmentStorage.SaveAttachmentAsync("Customers", file);
        }
    }

    [RelayCommand]
    private void ViewDoc1()
    {
        if (!string.IsNullOrWhiteSpace(Doc1Path))
        {
            _dialogService.ShowDocumentPreview($"Customer Doc 1 - {Name}", Doc1Path);
        }
    }

    [RelayCommand]
    private void ClearDoc1() => Doc1Path = null;

    [RelayCommand]
    private async Task BrowseDoc2Async()
    {
        var file = _dialogService.BrowseDocumentFile();
        if (!string.IsNullOrWhiteSpace(file))
        {
            Doc2Path = await _attachmentStorage.SaveAttachmentAsync("Customers", file);
        }
    }

    [RelayCommand]
    private void ViewDoc2()
    {
        if (!string.IsNullOrWhiteSpace(Doc2Path))
        {
            _dialogService.ShowDocumentPreview($"Customer Doc 2 - {Name}", Doc2Path);
        }
    }

    [RelayCommand]
    private void ClearDoc2() => Doc2Path = null;

    [RelayCommand]
    private async Task BrowseDoc3Async()
    {
        var file = _dialogService.BrowseDocumentFile();
        if (!string.IsNullOrWhiteSpace(file))
        {
            Doc3Path = await _attachmentStorage.SaveAttachmentAsync("Customers", file);
        }
    }

    [RelayCommand]
    private void ViewDoc3()
    {
        if (!string.IsNullOrWhiteSpace(Doc3Path))
        {
            _dialogService.ShowDocumentPreview($"Customer Doc 3 - {Name}", Doc3Path);
        }
    }

    [RelayCommand]
    private void ClearDoc3() => Doc3Path = null;
}
