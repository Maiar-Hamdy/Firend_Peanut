using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Expenses;

public record RecordExpenseCommand(
    string ReferenceNumber, Guid CostCenterId, decimal Amount, DateTime ExpenseDateUtc, string Description, Guid? AgriculturalPayoutId
);

public interface IExpenseRepository
{
    Task<bool> ExistsByAgriculturalPayoutIdAsync(Guid payoutId, CancellationToken ct);
    Task AddAsync(Expense expense, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class RecordExpenseHandler
{
    private readonly IExpenseRepository _repo;
    public RecordExpenseHandler(IExpenseRepository repo) { _repo = repo; }

    public async Task HandleAsync(RecordExpenseCommand cmd, CancellationToken ct)
    {
        // FIN-06: Ensure paid expense is not recognized again through linked agricultural payout
        if (cmd.AgriculturalPayoutId.HasValue)
        {
            var alreadyLinked = await _repo.ExistsByAgriculturalPayoutIdAsync(cmd.AgriculturalPayoutId.Value, ct);
            if (alreadyLinked)
                throw new DomainException("This agricultural payout has already been recorded as an expense.");
        }

        var expense = new Expense(
            Guid.NewGuid(),
            cmd.ReferenceNumber,
            cmd.CostCenterId,
            cmd.Amount,
            cmd.ExpenseDateUtc,
            cmd.Description,
            cmd.AgriculturalPayoutId
        );

        await _repo.AddAsync(expense, ct);
        await _repo.SaveChangesAsync(ct);
    }
}
