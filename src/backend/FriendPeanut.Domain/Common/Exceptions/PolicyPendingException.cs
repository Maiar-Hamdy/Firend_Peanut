using System;

namespace FriendPeanut.Domain.Common.Exceptions
{
    public class PolicyPendingException : DomainException
    {
        public PolicyPendingException(string taskCode, string reason) 
            : base($"[{taskCode}] التنفيذ معلق بانتظار اعتماد السياسة الرسمية: {reason}")
        {
        }
    }
}
