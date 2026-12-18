using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;

namespace FriendPeanut.Domain.Production;

public class ProductionCost : Entity
{
    public Guid OrderId { get; private set; }
    public Guid? StageId { get; private set; }
    public string CostKind { get; private set; } = null!;
    public Money Amount { get; private set; } = null!;
    public Guid? ExpenseDocumentId { get; private set; }

    private ProductionCost() { }

    public ProductionCost(Guid id, Guid orderId, string costKind, Money amount) : base(id)
    {
        OrderId = orderId;
        CostKind = costKind == "LABOR" || costKind == "ENERGY" || costKind == "MAINTENANCE" || costKind == "TRANSPORT" || costKind == "OTHER"
            ? costKind
            : throw new Common.Exceptions.DomainException("Cost kind must be LABOR, ENERGY, MAINTENANCE, TRANSPORT, or OTHER.");
        Amount = amount ?? throw new Common.Exceptions.DomainException("Amount is required.");
    }

    public void LinkExpense(Guid expenseDocumentId)
    {
        ExpenseDocumentId = expenseDocumentId;
    }
}
