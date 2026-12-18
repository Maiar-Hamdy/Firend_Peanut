using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Application.Services
{
    /// <summary>
    /// CAT-04: خدمة تحويل الوحدات بسياسة Zero-Trust
    /// ممنوع استخدام Fallback لرقم 1 عند فشل التحويل
    /// </summary>
    public interface IUnitConversionService
    {
        decimal Convert(decimal quantity, string fromUnit, string toUnit, decimal? conversionFactor);
    }

    public class UnitConversionService : IUnitConversionService
    {
        public decimal Convert(decimal quantity, string fromUnit, string toUnit, decimal? conversionFactor)
        {
            if (quantity < 0) throw new DomainException("الكمية لا يمكن أن تكون سالبة");
            if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
                throw new DomainException("وحدات القياس غير صالحة");

            // CAT-04: منع الـ Fallback الخطير تماماً
            if (!conversionFactor.HasValue || conversionFactor.Value <= 0)
            {
                throw new DomainException(
                    $"عامل التحويل من {fromUnit} إلى {toUnit} غير معرف أو غير صالح. " +
                    $"لا يمكن المتابعة بدون عامل تحويل صحيح.");
            }

            if (fromUnit.Equals(toUnit, StringComparison.OrdinalIgnoreCase))
            {
                return quantity;
            }

            return quantity * conversionFactor.Value;
        }
    }
}
