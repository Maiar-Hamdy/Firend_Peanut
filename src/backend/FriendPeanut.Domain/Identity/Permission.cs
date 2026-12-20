using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Identity;

public class Permission : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string DescriptionAr { get; private set; } = null!;
    
    /// <summary>
    /// Alias for DescriptionAr. Has a private setter for EF Core compatibility.
    /// </summary>
    public string Name { get; private set; } = null!;

    private Permission() { }

    public Permission(Guid id, string code, string descriptionAr) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        DescriptionAr = Guard.AgainstNullOrWhiteSpace(descriptionAr, nameof(descriptionAr));
        Name = DescriptionAr; // Initialize the alias
    }
}
