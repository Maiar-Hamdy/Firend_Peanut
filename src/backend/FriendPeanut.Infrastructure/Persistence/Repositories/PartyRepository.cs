using FriendPeanut.Application.Features.Finance.Parties;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.MasterData;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class PartyRepository : IPartyRepository
{
    private readonly FriendPeanutDbContext _db;
    public PartyRepository(FriendPeanutDbContext db) { _db = db; }

    public async Task<Party?> GetByCodeAsync(string code, CancellationToken ct)
        => await _db.Set<Party>().AsNoTracking().FirstOrDefaultAsync(p => p.Code == code, ct);

    public async Task AddAsync(Party party, CancellationToken ct)
        => await _db.Set<Party>().AddAsync(party, ct);

    public async Task AddFinancialProfileAsync(PartyFinancialProfile profile, CancellationToken ct)
        => await _db.Set<PartyFinancialProfile>().AddAsync(profile, ct);

    public async Task<int> SaveChangesAsync(CancellationToken ct)
        => await _db.SaveChangesAsync(ct);
}
