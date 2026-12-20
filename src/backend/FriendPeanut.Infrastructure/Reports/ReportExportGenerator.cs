using FriendPeanut.Infrastructure.Reporting;
using System.Collections.Generic;
using FriendPeanut.Application.Features.Reports.Export;

namespace FriendPeanut.Infrastructure.Reports;

public sealed class ReportExportGenerator : IReportExportGenerator
{
    public byte[] GenerateXlsx(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
        => SpreadsheetExportGenerator.BuildXlsx(title, headers, rows);

    public byte[] GeneratePdf(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
        => PdfReportExportGenerator.BuildPdf(title, headers, rows);
}

