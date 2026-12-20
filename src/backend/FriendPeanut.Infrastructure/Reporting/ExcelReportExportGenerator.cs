using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;

namespace FriendPeanut.Infrastructure.Reporting;

public interface IExcelReportExportGenerator
{
    Task<byte[]> GenerateAsync(ReportData data, CancellationToken ct);
}

public class ExcelReportExportGenerator : IExcelReportExportGenerator
{
    public async Task<byte[]> GenerateAsync(ReportData data, CancellationToken ct)
    {
        return await Task.Run(() =>
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Report");

            ws.Cell("A1").Value = data.Title;
            ws.Cell("A1").Style.Font.Bold = true;
            ws.Cell("A1").Style.Font.FontSize = 14;

            ws.Cell("A3").Value = "Item";
            ws.Cell("B3").Value = "Quantity";
            ws.Cell("C3").Value = "Value";

            var headerRange = ws.Range("A3:C3");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            int row = 4;
            foreach (var r in data.Rows)
            {
                ws.Cell("A" + row).Value = r.Col1;
                ws.Cell("B" + row).Value = r.Col2;
                ws.Cell("C" + row).Value = r.Col3;
                row++;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }, ct);
    }
}
