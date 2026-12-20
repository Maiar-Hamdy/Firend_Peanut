using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Accounts;

public record CreateAccountCommand(string Code, string Name, string Type, string CurrencyCode, bool IsPostingAllowed);
public record AccountDto(Guid Id, string Code, string Name, string Type, bool IsActive);

public interface IAccountRepository
{
    Task<Account?> GetByCodeAsync(string code, CancellationToken ct);
    Task AddAsync(Account account, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class CreateAccountHandler
{
    private readonly IAccountRepository _repo;
    public CreateAccountHandler(IAccountRepository repo) { _repo = repo; }

    public async Task<AccountDto> HandleAsync(CreateAccountCommand cmd, CancellationToken ct)
    {
        if (!Enum.TryParse<AccountType>(cmd.Type, true, out var accType))
            throw new DomainException("Invalid account type.");

        var normalizedCode = cmd.Code.Trim().ToUpperInvariant();
        var existing = await _repo.GetByCodeAsync(normalizedCode, ct);
        if (existing != null) throw new DomainException("Account code already exists.");

        // Match the exact constructor signature: (Guid, string, string, string, AccountType, string, Guid?)
        var account = new Account(
            Guid.NewGuid(), 
            normalizedCode, 
            cmd.Name, 
            cmd.Name, 
            accType, 
            cmd.CurrencyCode, 
            null
        );
        
        await _repo.AddAsync(account, ct);
        await _repo.SaveChangesAsync(ct);

        return new AccountDto(account.Id, account.Code, account.Name, account.Type.ToString(), account.IsActive);
    }
}

public record ClosePeriodCommand(Guid PeriodId);

public interface IPeriodRepository
{
    Task<AccountingPeriod?> GetByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class ClosePeriodHandler
{
    private readonly IPeriodRepository _repo;
    public ClosePeriodHandler(IPeriodRepository repo) { _repo = repo; }

    public async Task HandleAsync(ClosePeriodCommand cmd, CancellationToken ct)
    {
        var period = await _repo.GetByIdAsync(cmd.PeriodId, ct) ?? throw new DomainException("Period not found.");
        period.Close(); // Fixed: Close() takes 0 arguments
        await _repo.SaveChangesAsync(ct);
    }
}
