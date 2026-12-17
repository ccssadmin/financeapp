using LoanManagement.Application.Interfaces;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Application.Services;

public sealed class LedgerAccountService
{
    private readonly ILedgerAccountRepository _accountRepository;
    private readonly ILedgerGroupRepository _groupRepository;
    private readonly ILedgerMasterRepository _masterRepository;

    public LedgerAccountService(
        ILedgerAccountRepository accountRepository,
        ILedgerGroupRepository groupRepository,
        ILedgerMasterRepository masterRepository)
    {
        _accountRepository = accountRepository;
        _groupRepository = groupRepository;
        _masterRepository = masterRepository;
    }

    public Task<IReadOnlyList<LedgerGroup>> GetActiveGroupsAsync(CancellationToken cancellationToken = default)
        => _groupRepository.GetActiveGroupsAsync(cancellationToken);

    public Task<IReadOnlyList<LedgerMaster>> GetActiveMastersByGroupAsync(long ledgerGroupId, CancellationToken cancellationToken = default)
    {
        if (ledgerGroupId <= 0)
        {
            return Task.FromResult<IReadOnlyList<LedgerMaster>>([]);
        }

        return _masterRepository.GetActiveByGroupIdAsync(ledgerGroupId, cancellationToken);
    }

    public Task<IReadOnlyList<LedgerAccount>> SearchAsync(string? searchText, CancellationToken cancellationToken = default)
        => _accountRepository.SearchAsync(searchText, cancellationToken);

    public Task<IReadOnlyList<LedgerAccount>> GetHandoverAccountsAsync(CancellationToken cancellationToken = default)
        => _accountRepository.GetHandoverAccountsAsync(cancellationToken);

    public async Task<LedgerAccount> SaveAsync(LedgerAccount account, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(account.AccountName))
        {
            throw new AppValidationException("Account Name is mandatory.");
        }

        if (account.LedgerGroupId <= 0)
        {
            throw new AppValidationException("Ledger Group selection is mandatory.");
        }

        var group = await _groupRepository.GetByIdAsync(account.LedgerGroupId, cancellationToken);
        if (group is null || !group.IsActive)
        {
            throw new AppValidationException("Selected Ledger Group is invalid or inactive.");
        }

        if (account.LedgerMasterId is > 0)
        {
            var master = await _masterRepository.GetByIdAsync(account.LedgerMasterId.Value, cancellationToken);
            if (master is null || !master.IsActive)
            {
                throw new AppValidationException("Selected Ledger Master is invalid or inactive.");
            }
        }

        if (account.OpeningBalance < 0)
        {
            throw new AppValidationException("Opening Balance cannot be negative.");
        }

        ValidationHelper.ValidateMaxTwoDecimals(account.OpeningBalance, "Opening Balance");

        account.AccountName = account.AccountName.Trim();
        account.OpeningBalance = decimal.Round(account.OpeningBalance, 2, MidpointRounding.AwayFromZero);

        return account.Id == 0
            ? await _accountRepository.CreateAsync(account, cancellationToken)
            : await _accountRepository.UpdateAsync(account, cancellationToken);
    }

    public Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new AppValidationException("Select a ledger account to delete.");
        }

        return _accountRepository.DeleteAsync(id, cancellationToken);
    }
}
