namespace FriendPeanut.Domain.Identity;

/// <summary>
/// Defines the dimension of a resource scope as per user_scopes table constraints.
/// </summary>
public enum ResourceDimension
{
    Warehouse,
    Factory,
    Department,
    Global,
    FinanceAccount
}
