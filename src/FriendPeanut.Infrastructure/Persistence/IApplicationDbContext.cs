using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence
{
    public interface IApplicationDbContext
    {
        DbSet<StockDocument> StockDocuments { get; }
        DbSet<StockDocumentLine> StockDocumentLines { get; }
        DbSet<ProductionOrder> ProductionOrders { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
