using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Domain.Repositories
{
    public interface IProductionRepository
    {
        Task<RunDefinition?> GetRunDefinitionAsync(Guid id, CancellationToken ct);
    }
}
