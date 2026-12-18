using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Domain.MasterData
{
    public class ItemAlias
    {
        public Guid Id { get; private set; }
        public Guid ItemId { get; private set; }
        public string AliasName { get; private set; } = null!;
        public string Language { get; private set; } = null!; // "AR", "EN", "OTHER"
        public bool IsPrimary { get; private set; }

        private ItemAlias() { }

        public ItemAlias(Guid itemId, string aliasName, string language, bool isPrimary = false)
        {
            if (itemId == Guid.Empty) throw new DomainException("معرف الصنف غير صالح");
            if (string.IsNullOrWhiteSpace(aliasName)) throw new DomainException("الاسم البديل مطلوب");
            if (string.IsNullOrWhiteSpace(language)) throw new DomainException("اللغة مطلوبة");

            Id = Guid.NewGuid();
            ItemId = itemId;
            AliasName = aliasName.Trim();
            Language = language.ToUpperInvariant();
            IsPrimary = isPrimary;
        }
    }
}
