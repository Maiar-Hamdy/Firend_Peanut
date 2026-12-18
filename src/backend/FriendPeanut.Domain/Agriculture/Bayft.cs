using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class Bayft : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public Guid SeasonId { get; private set; }
    public string Location { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private Bayft() { }

    public Bayft(Guid id, string code, string name, Guid seasonId, string location) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        if (seasonId == Guid.Empty) throw new ArgumentException("معرف الموسم غير صالح", nameof(seasonId));
        
        SeasonId = seasonId;
        Location = Guard.AgainstNullOrWhiteSpace(location, nameof(location));
        IsActive = true;
    }

    public void Deactivate() => IsActive = false;
}
