using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class LedgerViewModel : ObservableObject, IModuleViewModel
{
    private readonly LedgerAccountService _ledgerAccountService;
    private readonly IDialogService _dialogService;

    public string Title => "Master — Ledger Account";

    public ObservableCollection<LedgerGroup> LedgerGroups { get; } = [];
    public ObservableCollection<LedgerAccount> Accounts { get; } = [];

    [ObservableProperty]
    private LedgerAccount? _selectedAccount;

    [ObservableProperty]
    private long _editingId;

    [ObservableProperty]
    private string _accountName = string.Empty;

    [ObservableProperty]
    private LedgerGroup? _selectedLedgerGroup;

    [ObservableProperty]
    private string _openingBalanceText = "0.00";

    [ObservableProperty]
    private DateTime? _openingDate;

    [ObservableProperty]
    private bool _isActive = true;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public LedgerViewModel(LedgerAccountService ledgerAccountService, IDialogService dialogService)
    {
        _ledgerAccountService = ledgerAccountService;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        var groups = (await _ledgerAccountService.GetActiveGroupsAsync())
            .OrderBy(g => g.GroupName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var prevGroupId = SelectedLedgerGroup?.Id;

        LedgerGroups.Clear();
        foreach (var group in groups)
        {
            LedgerGroups.Add(group);
        }

        if (prevGroupId.HasValue && LedgerGroups.Any(g => g.Id == prevGroupId.Value))
        {
            SelectedLedgerGroup = LedgerGroups.First(g => g.Id == prevGroupId.Value);
        }
        else if (LedgerGroups.Count > 0)
        {
            SelectedLedgerGroup = LedgerGroups[0];
        }

        await RefreshAccountsAsync();
    }

    private async Task RefreshAccountsAsync()
    {
        var items = await _ledgerAccountService.SearchAsync(SearchText);
        Accounts.Clear();
        foreach (var item in items)
        {
            Accounts.Add(item);
        }
    }

    partial void OnSelectedAccountChanged(LedgerAccount? value)
    {
        if (value is null)
        {
            return;
        }

        EditingId = value.Id;
        AccountName = value.AccountName;
        SelectedLedgerGroup = LedgerGroups.FirstOrDefault(g => g.Id == value.LedgerGroupId);
        OpeningBalanceText = value.OpeningBalance.ToString("0.00", CultureInfo.InvariantCulture);
        OpeningDate = value.OpeningDate?.ToDateTime(TimeOnly.MinValue);
        IsActive = value.IsActive;
    }

    [RelayCommand]
    private async Task SearchAsync() => await RefreshAccountsAsync();

    [RelayCommand]
    private void NewRecord()
    {
        SelectedAccount = null;
        EditingId = 0;
        AccountName = string.Empty;
        SelectedLedgerGroup = LedgerGroups.FirstOrDefault();
        OpeningBalanceText = "0.00";
        OpeningDate = null;
        IsActive = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (SelectedLedgerGroup is null)
            {
                _dialogService.ShowError("Please select a Ledger Group.");
                return;
            }

            if (!decimal.TryParse(OpeningBalanceText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var openingBalance))
            {
                _dialogService.ShowError("Opening Balance must be a valid number with up to 2 decimal places.");
                return;
            }

            if (decimal.Round(openingBalance, 2) != openingBalance)
            {
                _dialogService.ShowError("Opening Balance accepts up to 2 decimal places only.");
                return;
            }

            var account = new LedgerAccount
            {
                Id = EditingId,
                AccountName = AccountName,
                LedgerGroupId = SelectedLedgerGroup.Id,
                LedgerGroupName = SelectedLedgerGroup.GroupName,
                LedgerMasterId = null,
                OpeningBalance = openingBalance,
                OpeningDate = OpeningDate.HasValue ? DateOnly.FromDateTime(OpeningDate.Value) : null,
                IsActive = IsActive
            };

            var saved = await _ledgerAccountService.SaveAsync(account);
            NewRecord();
            await RefreshAccountsAsync();
            _dialogService.ShowInfo($"Ledger Account '{saved.AccountName}' saved successfully.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to save ledger account: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingId <= 0)
        {
            _dialogService.ShowError("Please select a ledger account to delete.");
            return;
        }

        if (!_dialogService.Confirm($"Delete ledger account '{AccountName}'?"))
        {
            return;
        }

        try
        {
            await _ledgerAccountService.DeleteAsync(EditingId);
            NewRecord();
            await RefreshAccountsAsync();
            _dialogService.ShowInfo("Ledger Account deleted.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to delete ledger account: {ex.Message}");
        }
    }
}
