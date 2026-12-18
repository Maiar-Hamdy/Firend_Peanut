using System;

namespace FriendPeanut.Domain.Reports;

public record WorkUnitRecord(
    string WorkUnitCode,
    string WorkUnitName,
    string SeasonName,
    int TotalStages,
    int CompletedStages,
    decimal TotalLaborCost,
    decimal TotalMaterialCost,
    decimal TotalCost,
    decimal HarvestQuantity,
    decimal CostPerUnit
);
