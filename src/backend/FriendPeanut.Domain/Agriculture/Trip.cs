using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class Trip : AggregateRoot
{
    public Guid VehicleId { get; private set; }
    public Guid BayftId { get; private set; }
    public string Destination { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public DateTime TripDateUtc { get; private set; }

    private Trip() { }

    public Trip(Guid id, Guid vehicleId, Guid bayftId, string destination, decimal quantity, DateTime tripDate) : base(id)
    {
        if (vehicleId == Guid.Empty) throw new ArgumentException("معرف المركبة غير صالح", nameof(vehicleId));
        if (bayftId == Guid.Empty) throw new ArgumentException("معرف وحدة العمل غير صالح", nameof(bayftId));
        
        VehicleId = vehicleId;
        BayftId = bayftId;
        Destination = Guard.AgainstNullOrWhiteSpace(destination, nameof(destination));
        
        if (quantity <= 0) throw new ArgumentException("الكمية يجب أن تكون أكبر من صفر", nameof(quantity));
        Quantity = quantity;
        TripDateUtc = tripDate;
    }
}
