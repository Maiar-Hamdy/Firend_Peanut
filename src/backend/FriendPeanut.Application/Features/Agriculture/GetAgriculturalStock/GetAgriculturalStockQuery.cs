using System;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalStock;

public record GetAgriculturalStockQuery(Guid? SeasonId = null, int Page = 1, int PageSize = 25);
