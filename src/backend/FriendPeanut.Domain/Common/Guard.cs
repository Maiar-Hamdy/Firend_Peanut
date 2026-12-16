using FriendPeanut.Domain.Common.Exceptions;
namespace FriendPeanut.Domain.Common;
public static class Guard {
    public static string AgainstNullOrWhiteSpace(string? input, string paramName) {
        if (string.IsNullOrWhiteSpace(input)) throw new DomainException($@"{paramName} cannot be null or whitespace.");
        return input.Trim();
    }
    public static T AgainstNull<T>(T? input, string paramName) where T : class {
        return input ?? throw new DomainException($@"{paramName} cannot be null.");
    }
    public static decimal AgainstNegative(decimal value, string paramName) {
        if (value < 0) throw new DomainException($@"{paramName} cannot be negative.");
        return value;
    }
    public static decimal AgainstZeroOrNegative(decimal value, string paramName) {
        if (value <= 0) throw new DomainException($@"{paramName} must be greater than zero.");
        return value;
    }
}
