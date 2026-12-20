using System.Collections.Generic;

namespace FriendPeanut.Application.Features.Reports.Export;

/// <summary>
/// Generates downloadable binary report exports (PDF / XLSX) with zero external NuGet dependencies.
/// </summary>
public interface IReportExportGenerator
{
    byte[] GenerateXlsx(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows);
    byte[] GeneratePdf(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows);
}
