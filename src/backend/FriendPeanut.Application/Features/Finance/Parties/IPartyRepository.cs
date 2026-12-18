using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.MasterData;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Parties;

public interface IPartyRepository
{
    Task<Party?> GetByCodeAsync(string code, CancellationToken ct);
    Task AddAsync(Party party, CancellationToken ct);
    Task AddFinancialProfileAsync(PartyFinancialProfile profile, CancellationToken ct);
    Task<int> SaveChangesAsync(CancellationToken ct);
}
