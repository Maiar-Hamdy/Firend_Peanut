using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Trade;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

public record ReviewQuantityDiscrepancyCommand(Guid TradeDocumentId, decimal RequestedQty, decimal ActualQty, string AdjustmentReason) : IRequest<Guid>;

public class ReviewQuantityDiscrepancyHandler : IRequestHandler<ReviewQuantityDiscrepancyCommand, Guid>
{
    private readonly IApplicationDbContext _context;
    public ReviewQuantityDiscrepancyHandler(IApplicationDbContext context) { _context = context; }

    public async Task<Guid> Handle(ReviewQuantityDiscrepancyCommand request, CancellationToken cancellationToken)
    {
        // TRD-04 Acceptance: No invoice value changes silently. Requires explicit review state.
        var discrepancy = new QuantityDiscrepancyReview(Guid.NewGuid(), request.TradeDocumentId, request.RequestedQty, request.ActualQty, request.AdjustmentReason, "PendingApproval");
        _context.QuantityDiscrepancyReviews.Add(discrepancy);
        await _context.SaveChangesAsync(cancellationToken);
        return discrepancy.Id;
    }
}
