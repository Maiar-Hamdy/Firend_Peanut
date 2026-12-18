using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class CashDocumentRepository : ICashDocumentRepository
{
    private readonly FriendPeanutDbContext _db;
    
    public CashDocumentRepository(FriendPeanutDbContext db) 
    { 
        _db = db; 
    }

    public async Task<CashDocument?> FindByIdempotencyKeyAsync(string key, CancellationToken ct)
    {
        return await _db.CashDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(doc => doc.IdempotencyKey == key, ct);
    }

    public async Task<AccountingPeriod?> GetPeriodAsync(Guid id, CancellationToken ct)
    {
        return await _db.Set<AccountingPeriod>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<Account?> GetAccountAsync(Guid id, CancellationToken ct)
    {
        return await _db.Accounts
            .FirstOrDefaultAsync(acc => acc.Id == id, ct);
    }

    public async Task AddAsync(CashDocument doc, CancellationToken ct)
    {
        await _db.CashDocuments.AddAsync(doc, ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }
}
