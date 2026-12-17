namespace LoanManagement.Wpf.ViewModels;

public interface IModuleViewModel
{
    string Title { get; }
    Task LoadAsync();
}
