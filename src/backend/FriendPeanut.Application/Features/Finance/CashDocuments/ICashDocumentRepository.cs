using FriendPeanut.Domain.Finance;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.CashDocuments;

public interface ICashDocumentRepository
{
    Task<CashDocument?> FindByIdempotencyKeyAsync(string key, CancellationToken ct);
    Task<CashDocument?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<AccountingPeriod?> GetPeriodAsync(Guid id, CancellationToken ct);
    Task<Account?> GetAccountAsync(Guid id, CancellationToken ct);
    Task AddAsync(CashDocument doc, CancellationToken ct);
    Task AddBalanceEffectAsync(BalanceEffect effect, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
