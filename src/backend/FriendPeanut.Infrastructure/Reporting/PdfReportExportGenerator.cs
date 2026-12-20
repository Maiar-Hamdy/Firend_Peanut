using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FriendPeanut.Infrastructure.Reporting;

public class ReportRow
{
    public required string Col1 { get; init; }
    public required string Col2 { get; init; }
    public required string Col3 { get; init; }
}

public class ReportData
{
    public required string Title { get; init; }
    public required List<ReportRow> Rows { get; init; }
}

public interface IPdfReportExportGenerator
{
    Task<byte[]> GenerateAsync(ReportData data, CancellationToken ct);
}

public class PdfReportExportGenerator : IPdfReportExportGenerator
{
    public PdfReportExportGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true; // Enable system fonts for local/test environments
    }

    public async Task<byte[]> GenerateAsync(ReportData data, CancellationToken ct)
    {
        return await Task.Run(() =>
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial"));

                    page.Header().Element(c =>
                    {
                        c.Column(col =>
                        {
                            col.Item().Text(data.Title).FontSize(20).SemiBold().FontColor(Colors.Blue.Darken2);
                            col.Item().Text("Generated: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC").FontSize(10);
                        });
                    });

                    page.Content().PaddingVertical(1, Unit.Centimetre).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black).Padding(5).Text("Item").SemiBold();
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black).Padding(5).Text("Quantity").SemiBold();
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black).Padding(5).Text("Value").SemiBold();
                        });

                        foreach (var row in data.Rows)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(row.Col1);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(row.Col2);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(row.Col3);
                        }
                    });
                });
            }).GeneratePdf();
        }, ct);
    }

    // Static method for backward compatibility with ReportExportGenerator
    public static byte[] BuildPdf(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var reportData = new ReportData
        {
            Title = title,
            Rows = rows.Select(r => new ReportRow
            {
                Col1 = r.Count > 0 ? r[0] : "",
                Col2 = r.Count > 1 ? r[1] : "",
                Col3 = r.Count > 2 ? r[2] : ""
            }).ToList()
        };

        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true; // Enable system fonts for local/test environments

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial"));

                page.Header().Element(c =>
                {
                    c.Column(col =>
                    {
                        col.Item().Text(reportData.Title).FontSize(20).SemiBold().FontColor(Colors.Blue.Darken2);
                        col.Item().Text("Generated: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC").FontSize(10);
                    });
                });

                page.Content().PaddingVertical(1, Unit.Centimetre).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        for (int i = 0; i < headers.Count && i < 3; i++)
                        {
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black).Padding(5).Text(headers[i]).SemiBold();
                        }
                    });

                    foreach (var row in reportData.Rows)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(row.Col1);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(row.Col2);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(row.Col3);
                    }
                });
            });
        }).GeneratePdf();
    }
}

