namespace FriendPeanut.Domain.Common.Exceptions;
public class DomainException : Exception {
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}
public class BusinessRuleViolationException : DomainException {
    public BusinessRuleViolationException(string rule) : base($@"Business rule violated: {rule}") { }
}
