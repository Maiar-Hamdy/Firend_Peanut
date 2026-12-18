using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Features.Reports.WorkUnitReport;

public record WorkUnitReportQuery(Guid? SeasonId = null);
