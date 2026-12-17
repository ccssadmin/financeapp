using LoanManagement.Domain.Licensing;

namespace LoanManagement.Application.Interfaces;

public interface ICurrentUserService
{
    AppUser? CurrentUser { get; }
    string CurrentUsername { get; }
    bool IsAdmin { get; }
    void SetCurrentUser(AppUser? user);
}

public sealed class CurrentUserService : ICurrentUserService
{
    public AppUser? CurrentUser { get; private set; }

    public string CurrentUsername =>
        string.IsNullOrWhiteSpace(CurrentUser?.Username) ? "SYSTEM" : CurrentUser.Username.Trim();

    public bool IsAdmin =>
        string.Equals(CurrentUser?.Role, "ADMIN", StringComparison.OrdinalIgnoreCase);

    public void SetCurrentUser(AppUser? user)
    {
        CurrentUser = user;
    }
}
