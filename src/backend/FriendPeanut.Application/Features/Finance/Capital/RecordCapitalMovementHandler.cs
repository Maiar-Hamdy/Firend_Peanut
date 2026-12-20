using FriendPeanut.Domain.Finance.Advanced;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Capital;

public record RecordCapitalMovementCommand(
    Guid PartnerId, string Type, decimal Amount, DateTime MovementDateUtc, string EvidenceReference
);

public interface ICapitalMovementRepository
{
    Task AddAsync(PartnerCapitalMovement movement, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class RecordCapitalMovementHandler
{
    private readonly ICapitalMovementRepository _repo;
    public RecordCapitalMovementHandler(ICapitalMovementRepository repo) { _repo = repo; }

    public async Task HandleAsync(RecordCapitalMovementCommand cmd, CancellationToken ct)
    {
        // FIN-11: Validate movement type (existing entity uses string, we enforce valid values here)
        var normalizedType = cmd.Type.Trim();
        if (normalizedType != "Contribution" && normalizedType != "Withdrawal")
            throw new DomainException("Invalid movement type. Must be Contribution or Withdrawal.");

        // Fixed: Match actual entity constructor signature (amount comes before type)
        var movement = new PartnerCapitalMovement(
            Guid.NewGuid(),
            cmd.PartnerId,
            cmd.Amount,              // decimal amount (arg 3)
            normalizedType,          // string type (arg 4)
            cmd.MovementDateUtc,
            cmd.EvidenceReference
        );

        await _repo.AddAsync(movement, ct);
        await _repo.SaveChangesAsync(ct);
    }
}
