namespace FriendPeanut.Domain.Identity;

/// <summary>
/// The three access profiles (AUTH-04; BACKEND §5). A profile is **not** a
/// hierarchy: TechnicalSupport receives operational capabilities only and
/// never implicit business/financial rights.
/// </summary>
public enum AccessProfile
{
    BusinessAdmin,
    BusinessUser,
    TechnicalSupport,
}
