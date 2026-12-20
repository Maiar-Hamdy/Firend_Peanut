using System;
using System.Collections.Generic;
using System.Globalization;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application.Features.MasterData.ImportCatalog;

/// <summary>
/// Appendix A: Parses and validates official item catalog CSV rows:
/// Code,NameAr,Name,CategoryCode,BaseUnitCode,ConversionFactor
/// </summary>
public static class CatalogCsvParser
{
    public static Result<IReadOnlyList<CatalogCsvRow>> Parse(string csvContent)
    {
        if (string.IsNullOrWhiteSpace(csvContent))
            return Result<IReadOnlyList<CatalogCsvRow>>.Failure("CSV content is empty.");

        var lines = csvContent.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        var rows = new List<CatalogCsvRow>();
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (i == 0 && line.StartsWith("Code,", StringComparison.OrdinalIgnoreCase)) continue;

            var parts = line.Split(',');
            if (parts.Length < 6)
                return Result<IReadOnlyList<CatalogCsvRow>>.Failure($"Line {i + 1}: expected 6 columns.");

            var code = parts[0].Trim();
            var nameAr = parts[1].Trim();
            var name = parts[2].Trim();
            var categoryCode = parts[3].Trim();
            var baseUnitCode = parts[4].Trim();

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(nameAr))
                return Result<IReadOnlyList<CatalogCsvRow>>.Failure($"Line {i + 1}: Code and NameAr are required.");
            if (!seenCodes.Add(code))
                return Result<IReadOnlyList<CatalogCsvRow>>.Failure($"Line {i + 1}: duplicate item code '{code}'.");
            if (!decimal.TryParse(parts[5].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var factor) || factor <= 0)
                return Result<IReadOnlyList<CatalogCsvRow>>.Failure($"Line {i + 1}: ConversionFactor must be a positive number.");

            rows.Add(new CatalogCsvRow(code, nameAr, name, categoryCode, baseUnitCode, factor));
        }

        return Result<IReadOnlyList<CatalogCsvRow>>.Success(rows);
    }
}
