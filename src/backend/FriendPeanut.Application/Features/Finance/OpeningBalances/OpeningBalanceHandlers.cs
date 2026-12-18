using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.OpeningBalances;

public interface IOpeningBalanceRepository
{
    Task<OpeningBalance?> GetByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class ReviewOpeningBalanceHandler
{
    private readonly IOpeningBalanceRepository _repo;
    public ReviewOpeningBalanceHandler(IOpeningBalanceRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, string reviewedBy, CancellationToken ct)
    {
        var ob = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Opening balance not found.");
        ob.Review(reviewedBy);
        await _repo.SaveChangesAsync(ct);
    }
}

public class ApproveOpeningBalanceHandler
{
    private readonly IOpeningBalanceRepository _repo;
    public ApproveOpeningBalanceHandler(IOpeningBalanceRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, string approvedBy, CancellationToken ct)
    {
        var ob = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Opening balance not found.");
        ob.Approve(approvedBy);
        await _repo.SaveChangesAsync(ct);
    }
}

public class PostOpeningBalanceHandler
{
    private readonly IOpeningBalanceRepository _repo;
    public PostOpeningBalanceHandler(IOpeningBalanceRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var ob = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Opening balance not found.");
        ob.Post();
        await _repo.SaveChangesAsync(ct);
    }
}
