using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LoanManagement.Application.Services;
using LoanManagement.Domain.Entities;
using LoanManagement.Wpf.Services;

namespace LoanManagement.Wpf.ViewModels;

public partial class PlansViewModel : ObservableObject, IModuleViewModel
{
    private readonly PlanService _planService;
    private readonly IDialogService _dialogService;

    public string Title => "Master — Plans";

    public ObservableCollection<Plan> Plans { get; } = [];

    [ObservableProperty]
    private Plan? _selectedPlan;

    [ObservableProperty]
    private long _editingId;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _roiText = string.Empty;

    [ObservableProperty]
    private string _durationText = string.Empty;

    public PlansViewModel(PlanService planService, IDialogService dialogService)
    {
        _planService = planService;
        _dialogService = dialogService;
    }

    public async Task LoadAsync()
    {
        var items = await _planService.GetAllAsync();
        Plans.Clear();
        foreach (var item in items)
        {
            Plans.Add(item);
        }
    }

    partial void OnSelectedPlanChanged(Plan? value)
    {
        if (value is null)
        {
            return;
        }

        EditingId = value.Id;
        Name = value.Name;
        RoiText = value.Roi?.ToString("0.####", CultureInfo.InvariantCulture) ?? string.Empty;
        DurationText = value.Duration?.ToString() ?? string.Empty;
    }

    [RelayCommand]
    private void NewRecord()
    {
        SelectedPlan = null;
        EditingId = 0;
        Name = string.Empty;
        RoiText = string.Empty;
        DurationText = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            decimal? roi = null;
            if (!string.IsNullOrWhiteSpace(RoiText))
            {
                if (!decimal.TryParse(RoiText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedRoi))
                {
                    _dialogService.ShowError("ROI must be a valid decimal number (e.g. 0.02).");
                    return;
                }
                roi = parsedRoi;
            }

            int? duration = null;
            if (!string.IsNullOrWhiteSpace(DurationText))
            {
                if (!int.TryParse(DurationText.Trim(), out var parsedDuration))
                {
                    _dialogService.ShowError("Duration must be a valid whole number (e.g. 100).");
                    return;
                }
                duration = parsedDuration;
            }

            var plan = new Plan
            {
                Id = EditingId,
                Name = Name,
                Roi = roi,
                Duration = duration
            };

            var saved = await _planService.SaveAsync(plan);
            NewRecord();
            await LoadAsync();
            _dialogService.ShowInfo($"Plan '{saved.Name}' saved successfully.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to save plan: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingId <= 0)
        {
            _dialogService.ShowError("Please select a plan to delete.");
            return;
        }

        if (!_dialogService.Confirm($"Delete plan '{Name}'?"))
        {
            return;
        }

        try
        {
            await _planService.DeleteAsync(EditingId);
            NewRecord();
            await LoadAsync();
            _dialogService.ShowInfo("Plan deleted.");
        }
        catch (AppValidationException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Unable to delete plan: {ex.Message}");
        }
    }
}
