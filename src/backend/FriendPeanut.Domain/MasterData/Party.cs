using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public enum PartyType { Customer, Supplier, Both }

public class Party : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public PartyType Type { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public bool IsActive { get; private set; }

    private Party() { }

    public Party(Guid id, string code, string name, string nameAr, PartyType type) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Type = type;
        IsActive = true;
    }

    public void Update(string name, string nameAr, PartyType type)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Type = type;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
