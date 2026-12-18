using System;

namespace FriendPeanut.Domain.Exceptions;

public class PolicyPendingException : DomainException
{
    public PolicyPendingException(string message) : base(message) { }
    public PolicyPendingException(string message, Exception innerException) : base(message, innerException) { }
}
