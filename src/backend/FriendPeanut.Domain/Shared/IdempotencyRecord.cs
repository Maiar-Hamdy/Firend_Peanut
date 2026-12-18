using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Domain.Shared
{
    /// <summary>
    /// INV-08: سجل Idempotency لمنع تنفيذ نفس العملية مرتين
    /// يُستخدم لضمان أن نفس الطلب (نفس الـ Idempotency-Key) لا يُنفّذ أكثر من مرة
    /// </summary>
    public class IdempotencyRecord
    {
        public Guid Id { get; private set; }
        public string IdempotencyKey { get; private set; } = null!;
        public string Endpoint { get; private set; } = null!;
        public string ResponsePayload { get; private set; } = null!;
        public int HttpStatusCode { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public DateTime ExpiresAtUtc { get; private set; }

        private IdempotencyRecord() { }

        public IdempotencyRecord(string key, string endpoint, string response, int statusCode, TimeSpan ttl)
        {
            if (string.IsNullOrWhiteSpace(key)) 
                throw new DomainException("Idempotency key مطلوب");
            if (string.IsNullOrWhiteSpace(endpoint)) 
                throw new DomainException("Endpoint مطلوب");
            if (ttl <= TimeSpan.Zero) 
                throw new DomainException("TTL يجب أن يكون أكبر من صفر");
            
            Id = Guid.NewGuid();
            IdempotencyKey = key;
            Endpoint = endpoint;
            ResponsePayload = response;
            HttpStatusCode = statusCode;
            CreatedAtUtc = DateTime.UtcNow;
            ExpiresAtUtc = CreatedAtUtc.Add(ttl);
        }

        public bool IsExpired() => DateTime.UtcNow > ExpiresAtUtc;
    }
}
