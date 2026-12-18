using FriendPeanut.Application.Features.Reports;
using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class ExportJobRepository : IExportJobRepository
{
    private readonly FriendPeanutDbContext _db;
    public ExportJobRepository(FriendPeanutDbContext db) { _db = db; }
    public async Task AddAsync(ExportJob job, CancellationToken ct) => await _db.Set<ExportJob>().AddAsync(job, ct);
    public async Task SaveChangesAsync(CancellationToken ct) => await _db.SaveChangesAsync(ct);
    public async Task<ExportJob?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Set<ExportJob>().FirstOrDefaultAsync(e => e.Id == id, ct);
    }
}

public class AiConversationRepository : IAiConversationRepository
{
    private readonly FriendPeanutDbContext _db;
    public AiConversationRepository(FriendPeanutDbContext db) { _db = db; }
    
    public async Task<AiConversation?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.Set<AiConversation>().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(AiConversation conv, CancellationToken ct)
        => await _db.Set<AiConversation>().AddAsync(conv, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
        => await _db.SaveChangesAsync(ct);
}

