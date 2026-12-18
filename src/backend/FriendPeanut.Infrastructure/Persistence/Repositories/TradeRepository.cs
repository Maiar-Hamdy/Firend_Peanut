using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Trade;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class TradeDocumentRepository : ITradeDocumentRepository
{
    private readonly FriendPeanutDbContext _db;
    public TradeDocumentRepository(FriendPeanutDbContext db) { _db = db; }

    public async Task<TradeDocument?> GetByNumberAsync(string number, CancellationToken ct)
        => await _db.TradeDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.DocumentNumber == number, ct);

    public async Task<TradeDocument?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.TradeDocuments.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task AddAsync(TradeDocument doc, CancellationToken ct)
        => await _db.TradeDocuments.AddAsync(doc, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
        => await _db.SaveChangesAsync(ct);
}

public class SettlementRepository : ISettlementRepository
{
    private readonly FriendPeanutDbContext _db;
    public SettlementRepository(FriendPeanutDbContext db) { _db = db; }

    public async Task AddAsync(Settlement settlement, CancellationToken ct)
        => await _db.Set<Settlement>().AddAsync(settlement, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
        => await _db.SaveChangesAsync(ct);
}
