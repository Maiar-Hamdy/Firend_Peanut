using System;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalCosts;

public record GetAgriculturalCostsQuery(Guid? SeasonId = null, DateOnly? FromDate = null, DateOnly? ToDate = null);
