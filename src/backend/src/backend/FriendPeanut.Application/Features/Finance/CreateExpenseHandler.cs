using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Finance;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Application.Features.Finance;

public record CreateExpenseCommand(decimal Amount, Guid CostCenterId, Guid PartyId, bool IsAccrued, Guid? LinkedAgriculturalPayoutId) : IRequest<Guid>;

public class CreateExpenseHandler : IRequestHandler<CreateExpenseCommand, Guid>
{
    private readonly IApplicationDbContext _context;
    public CreateExpenseHandler(IApplicationDbContext context) { _context = context; }

    public async Task<Guid> Handle(CreateExpenseCommand request, CancellationToken cancellationToken)
    {
        // FIN-06 Acceptance: Paid expense is not recognized again through linked agricultural payout.
        if (request.LinkedAgriculturalPayoutId.HasValue)
        {
            var existing = await _context.Expenses.FirstOrDefaultAsync(e => e.LinkedAgriculturalPayoutId == request.LinkedAgriculturalPayoutId.Value, cancellationToken);
            if (existing != null) return existing.Id; // Idempotent return
        }

        var expense = new Expense(Guid.NewGuid(), request.Amount, request.CostCenterId, request.PartyId, request.IsAccrued, request.LinkedAgriculturalPayoutId);
        _context.Expenses.Add(expense);
        await _context.SaveChangesAsync(cancellationToken);
        return expense.Id;
    }
}
