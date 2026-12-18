using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Domain.Production
{
    /// <summary>
    /// CAT-06: تعريف التشغيلة (Run Definition) - 21 تشغيلة
    /// </summary>
    public class RunDefinition
    {
        public Guid Id { get; private set; }
        public string RunCode { get; private set; } = null!;
        public string Name { get; private set; } = null!;
        public string FactoryType { get; private set; } = null!;
        public Guid InputItemId { get; private set; }
        public Guid OutputItemId { get; private set; }
        public Guid? WasteItemId { get; private set; }
        public decimal StandardYieldPercentage { get; private set; }
        public bool IsActive { get; private set; }

        private RunDefinition() { }

        public RunDefinition(string code, string name, string factoryType, 
            Guid inputItemId, Guid outputItemId, Guid? wasteItemId, decimal yieldPercentage)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new DomainException("كود التشغيلة مطلوب");
            if (inputItemId == Guid.Empty || outputItemId == Guid.Empty)
                throw new DomainException("معرفات الأصناف غير صالحة");
            if (yieldPercentage <= 0 || yieldPercentage > 100)
                throw new DomainException("نسبة العائد يجب أن تكون بين 0 و 100");
            
            Id = Guid.NewGuid();
            RunCode = code;
            Name = name;
            FactoryType = factoryType;
            InputItemId = inputItemId;
            OutputItemId = outputItemId;
            WasteItemId = wasteItemId;
            StandardYieldPercentage = yieldPercentage;
            IsActive = true;
        }
    }
}
