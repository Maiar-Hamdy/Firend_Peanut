using System;
using System.Collections.Generic;

namespace FriendPeanut.Application.Features.Reports.Factory1ProductionReport;

public record Factory1ProductionReportQuery(DateOnly FromDate, DateOnly ToDate, Guid? FactoryId = null);

public record Factory1ProductionReportDto(
    DateOnly ProductionDate,
    string OrderNo,
    string RawMaterialName,
    decimal InputQuantity,
    string FinalProductName,
    decimal OutputQuantity,
    decimal LossQuantity,
    decimal EfficiencyPercentage
);
