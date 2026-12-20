using System;

namespace FriendPeanut.Domain.Exceptions
{
    /// <summary>
    /// استثناء قاعدة الأعمال - يُستخدم لانتهاكات القيود التشغيلية
    /// </summary>
    public class DomainException : Exception
    {
        public DomainException(string message) : base(message) { }
        public DomainException(string message, Exception inner) : base(message, inner) { }
    }
    
    public class NotFoundException : DomainException
    {
        public NotFoundException(string message) : base(message) { }
    }
    
    public class ConcurrencyException : DomainException
    {
        public ConcurrencyException(string message) : base(message) { }
    }
}
