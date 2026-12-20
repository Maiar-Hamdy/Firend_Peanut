using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    public interface IUnitConversionAppService
    {
        Task<decimal> ConvertAsync(Guid itemId, decimal quantity, string fromUnit, string toUnit, CancellationToken ct);
    }

    public class UnitConversionAppService : IUnitConversionAppService
    {
        private readonly IMasterDataRepository _repo;

        public UnitConversionAppService(IMasterDataRepository repo)
        {
            _repo = repo;
        }

        // MD-09: Zero-Trust - NO FALLBACK TO 1
        public async Task<decimal> ConvertAsync(Guid itemId, decimal quantity, string fromUnit, string toUnit, CancellationToken ct)
        {
            if (quantity < 0) throw new DomainException("الكمية لا يمكن أن تكون سالبة");
            if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
                throw new DomainException("وحدات القياس غير صالحة");

            if (fromUnit.Equals(toUnit, StringComparison.OrdinalIgnoreCase))
                return quantity;

            // MD-09: STRICT - No default fallback
            var rule = await _repo.GetConversionRuleAsync(fromUnit, toUnit, ct);
            if (rule == null || rule.Factor <= 0)
            {
                throw new DomainException(
                    $"لا توجد قاعدة تحويل معتمدة من {fromUnit} إلى {toUnit}. " +
                    $"لا يمكن استخدام قيمة افتراضية. يجب تسجيل القاعدة أولاً.");
            }

            // MD-09: Preserve decimal precision (0.750 L stays 0.750 L)
            return Math.Round(quantity * rule.Factor, 4, MidpointRounding.AwayFromZero);
        }
    }
}
