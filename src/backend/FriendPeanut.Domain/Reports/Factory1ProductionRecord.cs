using System;

namespace FriendPeanut.Domain.Reports;

/// <summary>
/// Domain record representing a single row in the Factory 1 Production Report.
/// This is a pure Domain type - NOT a DTO.
/// The Application layer will map this to its own DTO.
/// </summary>
public record Factory1ProductionRecord(
    DateOnly ProductionDate,
    string OrderNo,
    string RawMaterialName,
    decimal InputQuantity,
    string FinalProductName,
    decimal OutputQuantity,
    decimal LossQuantity,
    decimal EfficiencyPercentage
);
