using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF-backed conversation repository (includes messages). Replaces the stub repository behavior for real AI flows.
/// </summary>
public class EfAiConversationRepository : IAiConversationRepository
{
    private readonly FriendPeanutDbContext _db;
    public EfAiConversationRepository(FriendPeanutDbContext db) { _db = db; }

    public async Task<AiConversation?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.Set<AiConversation>()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(AiConversation conv, CancellationToken ct)
        => await _db.Set<AiConversation>().AddAsync(conv, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
        => await _db.SaveChangesAsync(ct);
}
