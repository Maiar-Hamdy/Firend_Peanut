using System;

namespace FriendPeanut.Application.Features.Agriculture.RecordEquipmentUsage;

public record RecordEquipmentUsageCommand(
    Guid EquipmentId,
    Guid AgriStageId,
    DateOnly UsageDate,
    decimal Hours,
    decimal CostAmount
);
