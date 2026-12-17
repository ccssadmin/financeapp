using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Domain.Licensing;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public sealed record CompanyUpdatedMessage(string ShopName);
public sealed record PermissionsUpdatedMessage;

public partial class CompanyAndUsersViewModel : ObservableObject, IModuleViewModel
{
    private readonly CompanyService _companyService;
    private readonly AuthService _authService;
    private readonly IDialogService _dialogService;

    public string Title => "Company Profile, Users & Menu Access";

    // Company Profile fields
    [ObservableProperty] private long _companyId;
    [ObservableProperty] private string _shopName = string.Empty;
    [ObservableProperty] private string _tagline = string.Empty;
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private string _city = string.Empty;
    [ObservableProperty] private string _state = string.Empty;
    [ObservableProperty] private string _pincode = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _mobile = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _website = string.Empty;
    [ObservableProperty] private string _tinNumber = string.Empty;
    [ObservableProperty] private string _panNumber = string.Empty;
    [ObservableProperty] private string _gstinNumber = string.Empty;
    [ObservableProperty] private string _registrationNumber = string.Empty;
    [ObservableProperty] private DateTime? _financialYearStart;

    // User Management fields
    public ObservableCollection<AppUser> Users { get; } = [];
    public ObservableCollection<string> AvailableRoles { get; } = ["ADMIN", "USER"];

    [ObservableProperty] private AppUser? _selectedUser;
    [ObservableProperty] private long _editUserId;
    [ObservableProperty] private string _editUsername = string.Empty;
    [ObservableProperty] private string _editFullName = string.Empty;
    [ObservableProperty] private string _editRole = "USER";
    [ObservableProperty] private bool _editIsActive = true;
    [ObservableProperty] private string _editPassword = string.Empty;
    [ObservableProperty] private bool _isNewUser = true;

    // Role Menu Permissions (for USER role)
    public ObservableCollection<RoleMenuPermission> UserMenuPermissions { get; } = [];

    public CompanyAndUsersViewModel(
        CompanyService companyService,
        AuthService authService,
        IDialogService dialogService)
    {
        _companyService = companyService;
        _authService = authService;
        _dialogService = dialogService;
    }

    partial void OnSelectedUserChanged(AppUser? value)
    {
        if (value is null)
        {
            return;
        }

        IsNewUser = false;
        EditUserId = value.Id;
        EditUsername = value.Username;
        EditFullName = value.FullName;
        EditRole = value.Role;
        EditIsActive = value.IsActive;
        EditPassword = string.Empty;
    }

    public async Task LoadAsync()
    {
        await LoadCompanyAsync();
        await LoadUsersAsync();
        await LoadPermissionsAsync();
    }

    private async Task LoadCompanyAsync()
    {
        var company = await _companyService.GetAsync();
        CompanyId = company.Id;
        ShopName = company.ShopName;
        Tagline = company.Tagline ?? string.Empty;
        Address = company.Address ?? string.Empty;
        City = company.City ?? string.Empty;
        State = company.State ?? string.Empty;
        Pincode = company.Pincode ?? string.Empty;
        Phone = company.Phone ?? string.Empty;
        Mobile = company.Mobile ?? string.Empty;
        Email = company.Email ?? string.Empty;
        Website = company.Website ?? string.Empty;
        TinNumber = company.TinNumber ?? string.Empty;
        PanNumber = company.PanNumber ?? string.Empty;
        GstinNumber = company.GstinNumber ?? string.Empty;
        RegistrationNumber = company.RegistrationNumber ?? string.Empty;
        FinancialYearStart = company.FinancialYearStart?.ToDateTime(TimeOnly.MinValue);
    }

    private async Task LoadUsersAsync()
    {
        var list = await _authService.GetAllUsersAsync();
        Users.Clear();
        foreach (var u in list)
        {
            Users.Add(u);
        }
    }

    private async Task LoadPermissionsAsync()
    {
        var perms = await _authService.GetRolePermissionsAsync("USER");
        UserMenuPermissions.Clear();
        foreach (var p in perms.Where(x => !string.Equals(x.ModuleKey, "CompanyUsers", StringComparison.OrdinalIgnoreCase)))
        {
            UserMenuPermissions.Add(p);
        }
    }

    [RelayCommand]
    private async Task SaveCompanyAsync()
    {
        try
        {
            var saved = await _companyService.SaveAsync(new CompanyProfile
            {
                Id = CompanyId,
                ShopName = ShopName,
                Tagline = Tagline,
                Address = Address,
                City = City,
                State = State,
                Pincode = Pincode,
                Phone = Phone,
                Mobile = Mobile,
                Email = Email,
                Website = Website,
                TinNumber = TinNumber,
                PanNumber = PanNumber,
                GstinNumber = GstinNumber,
                RegistrationNumber = RegistrationNumber,
                FinancialYearStart = FinancialYearStart.HasValue
                    ? DateOnly.FromDateTime(FinancialYearStart.Value)
                    : null
            });

            CompanyId = saved.Id;
            WeakReferenceMessenger.Default.Send(new CompanyUpdatedMessage(saved.ShopName));
            _dialogService.ShowInfo("Company profile saved successfully.");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private void NewUser()
    {
        SelectedUser = null;
        IsNewUser = true;
        EditUserId = 0;
        EditUsername = string.Empty;
        EditFullName = string.Empty;
        EditRole = "USER";
        EditIsActive = true;
        EditPassword = string.Empty;
    }

    [RelayCommand]
    private async Task SaveUserAsync()
    {
        try
        {
            await _authService.SaveUserAsync(
                EditUserId,
                EditUsername,
                EditFullName,
                EditRole,
                EditIsActive,
                EditPassword);

            if (!IsNewUser && !string.IsNullOrWhiteSpace(EditPassword))
            {
                await _authService.ResetUserPasswordAsync(EditUserId, EditPassword);
            }

            await LoadUsersAsync();
            NewUser();
            _dialogService.ShowInfo("User saved successfully.");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private async Task SavePermissionsAsync()
    {
        try
        {
            await _authService.SaveRolePermissionsAsync("USER", UserMenuPermissions.ToList());
            WeakReferenceMessenger.Default.Send(new PermissionsUpdatedMessage());
            _dialogService.ShowInfo("USER role menu restrictions saved.");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }
}
