using System.Collections.Generic;

namespace FriendPeanut.Application.Features.MasterData.SearchItemsByAlias;

public record SearchItemsByAliasQuery(string SearchTerm, int Page = 1, int PageSize = 20);
public record ItemSearchDto(Guid Id, string Code, string NameAr, string CategoryName, string BaseUnitName);
