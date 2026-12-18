using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Features.Reports.ReceiptsIssuesReport;

public record ReceiptsIssuesReportQuery(
    DateOnly FromDate, DateOnly ToDate,
    Guid? ItemId = null, Guid? WarehouseId = null);
