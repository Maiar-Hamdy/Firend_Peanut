using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class CashDocumentRepository : ICashDocumentRepository, ICashDocumentSettlementRepository
{
    private readonly FriendPeanutDbContext _db;
    
    public CashDocumentRepository(FriendPeanutDbContext db) 
    { 
        _db = db; 
    }

    public async Task<CashDocument?> FindByIdempotencyKeyAsync(string key, CancellationToken ct)
        => await _db.CashDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.IdempotencyKey == key, ct);

    public async Task<CashDocument?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.CashDocuments.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<CashDocument?> GetCashDocumentByIdAsync(Guid id, CancellationToken ct)
        => await GetByIdAsync(id, ct);

    public async Task<AccountingPeriod?> GetPeriodAsync(Guid id, CancellationToken ct)
        => await _db.Set<AccountingPeriod>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Account?> GetAccountAsync(Guid id, CancellationToken ct)
        => await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(acc => acc.Id == id, ct);

    public async Task AddAsync(CashDocument doc, CancellationToken ct)
        => await _db.CashDocuments.AddAsync(doc, ct);

    public async Task AddBalanceEffectAsync(BalanceEffect effect, CancellationToken ct)
        => await _db.Set<BalanceEffect>().AddAsync(effect, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
        => await _db.SaveChangesAsync(ct);
}
