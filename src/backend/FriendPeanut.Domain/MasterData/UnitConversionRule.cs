using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Domain.MasterData
{
    /// <summary>
    /// MD-09: قاعدة تحويل الوحدات المعتمدة
    /// </summary>
    public class UnitConversionRule
    {
        public Guid Id { get; private set; }
        public string FromUnit { get; private set; } = null!;
        public string ToUnit { get; private set; } = null!;
        public decimal Factor { get; private set; }
        public bool IsActive { get; private set; }

        private UnitConversionRule() { }

        public UnitConversionRule(string fromUnit, string toUnit, decimal factor)
        {
            if (string.IsNullOrWhiteSpace(fromUnit)) throw new DomainException("الوحدة المصدر مطلوبة");
            if (string.IsNullOrWhiteSpace(toUnit)) throw new DomainException("الوحدة الهدف مطلوبة");
            if (factor <= 0) throw new DomainException("عامل التحويل يجب أن يكون أكبر من صفر");

            Id = Guid.NewGuid();
            FromUnit = fromUnit.Trim().ToUpperInvariant();
            ToUnit = toUnit.Trim().ToUpperInvariant();
            Factor = factor;
            IsActive = true;
        }
    }
}
