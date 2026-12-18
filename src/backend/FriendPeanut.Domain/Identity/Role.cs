using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Identity;

public class Role : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    
    /// <summary>
    /// Alias for NameAr. Has a private setter for EF Core compatibility.
    /// </summary>
    public string Name { get; private set; } = null!;

    private Role() { }

    public Role(Guid id, string code, string nameAr) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Name = NameAr; // Initialize the alias
    }
}
