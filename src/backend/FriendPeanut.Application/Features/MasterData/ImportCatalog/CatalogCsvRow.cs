namespace FriendPeanut.Application.Features.MasterData.ImportCatalog;

public sealed record CatalogCsvRow(
    string Code,
    string NameAr,
    string Name,
    string CategoryCode,
    string BaseUnitCode,
    decimal ConversionFactor);
