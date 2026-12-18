using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class Vehicle : AggregateRoot
{
    public string PlateNumber { get; private set; } = null!;
    public string Type { get; private set; } = null!;
    public string DriverName { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private Vehicle() { }

    public Vehicle(Guid id, string plateNumber, string type, string driverName) : base(id)
    {
        PlateNumber = Guard.AgainstNullOrWhiteSpace(plateNumber, nameof(plateNumber));
        Type = Guard.AgainstNullOrWhiteSpace(type, nameof(type));
        DriverName = Guard.AgainstNullOrWhiteSpace(driverName, nameof(driverName));
        IsActive = true;
    }

    public void Deactivate() => IsActive = false;
}
