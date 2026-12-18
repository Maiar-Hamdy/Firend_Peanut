using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;

namespace FriendPeanut.Domain.Agriculture;

public class TransportTrip : AggregateRoot
{
    public string TripNo { get; private set; } = null!;
    public Guid VehicleId { get; private set; }
    public Guid? AgriStageId { get; private set; }
    public Guid? SourceDocumentId { get; private set; }
    public DateOnly TripDate { get; private set; }
    public decimal? LoadQuantity { get; private set; }
    public Money CostAmount { get; private set; } = null!;
    public Guid? ExpenseDocumentId { get; private set; }

    private TransportTrip() { }

    public TransportTrip(Guid id, string tripNo, Guid vehicleId, DateOnly tripDate, Money costAmount) : base(id)
    {
        TripNo = Guard.AgainstNullOrWhiteSpace(tripNo, nameof(tripNo));
        VehicleId = vehicleId;
        TripDate = tripDate;
        CostAmount = costAmount ?? throw new Common.Exceptions.DomainException("Cost amount is required.");
    }

    public void SetLoadQuantity(decimal loadQuantity)
    {
        LoadQuantity = Guard.AgainstZeroOrNegative(loadQuantity, nameof(loadQuantity));
    }

    public void LinkExpense(Guid expenseDocumentId)
    {
        ExpenseDocumentId = expenseDocumentId;
    }
}
