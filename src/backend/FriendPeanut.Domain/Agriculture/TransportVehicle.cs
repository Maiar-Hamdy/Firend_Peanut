using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class TransportVehicle : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string? PlateNumber { get; private set; }
    public bool IsActive { get; private set; }

    private TransportVehicle() { }

    public TransportVehicle(Guid id, string code, string? plateNumber = null) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        PlateNumber = plateNumber;
        IsActive = true;
    }
}
