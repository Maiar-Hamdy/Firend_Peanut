using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class CostCenter : AggregateRoot
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CostCenter() { }

    public CostCenter(Guid id, string code, string name)
    {
        Id = id;
        Code = code;
        Name = name;
        Description = string.Empty;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public CostCenter(Guid id, string code, string name, string description)
    {
        Id = id;
        Code = code;
        Name = name;
        Description = description;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }
}
