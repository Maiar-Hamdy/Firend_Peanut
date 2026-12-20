using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using FluentAssertions;
using FriendPeanut.Infrastructure.Reports;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Reports;

public class ReportExportGeneratorTests
{
    [Fact]
    public void GenerateXlsx_ProducesValidOpenXmlWorkbook()
    {
        var generator = new ReportExportGenerator();
        var bytes = generator.GenerateXlsx(
            "Stock Summary",
            new List<string> { "Item", "Qty" },
            new List<IReadOnlyList<string>> { new List<string> { "Peanut Raw", "125.5" } });

        using var ms = new MemoryStream(bytes);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var sheet = zip.GetEntry("xl/worksheets/sheet1.xml");
        sheet.Should().NotBeNull();
        using var reader = new StreamReader(sheet!.Open());
        var xml = reader.ReadToEnd();
        xml.Should().Contain("Peanut Raw");
        xml.Should().Contain("125.5");
    }

        [Fact]
    public void GeneratePdf_ProducesValidPdf14HeaderAndContent()
    {
        // Arrange
        var generator = new ReportExportGenerator();
        var headers = new List<string> { "Account", "Debit", "Credit" };
        var rows = new List<IReadOnlyList<string>> 
        { 
            new List<string> { "Cash", "1000", "0" } 
        };

        // Act
        var pdfBytes = generator.GeneratePdf("Trial Balance", headers, rows);

        // Assert
        pdfBytes.Should().NotBeNull();
        pdfBytes.Length.Should().BeGreaterThan(500, "because a valid PDF should have substantial content");
        
        // Verify it's a valid PDF by checking the standard header
        var header = System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 8);
        header.Should().Be("%PDF-1.4", "because it should be a valid PDF document");
    }
}


