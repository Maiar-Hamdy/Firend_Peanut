using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class JournalRepository : IJournalRepository
{
    private readonly FriendPeanutDbContext _db;
    
    public JournalRepository(FriendPeanutDbContext db) 
    { 
        _db = db; 
    }

    public async Task<JournalEntry?> FindByIdempotencyKeyAsync(string key, CancellationToken ct)
    {
        return await _db.JournalEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.IdempotencyKey == key, ct);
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

    public async Task AddAsync(JournalEntry journal, CancellationToken ct)
    {
        await _db.JournalEntries.AddAsync(journal, ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }
}
