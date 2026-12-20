using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace FriendPeanut.Infrastructure.Reports;

public static class SpreadsheetExportGenerator
{
    private const string NsMain = "[http://schemas.openxmlformats.org/spreadsheetml/2006/main](http://schemas.openxmlformats.org/spreadsheetml/2006/main)";
    private const string NsRel = "[http://schemas.openxmlformats.org/officeDocument/2006/relationships](http://schemas.openxmlformats.org/officeDocument/2006/relationships)";
    private const string NsPkgRel = "[http://schemas.openxmlformats.org/package/2006/relationships](http://schemas.openxmlformats.org/package/2006/relationships)";
    private const string NsTypes = "[http://schemas.openxmlformats.org/package/2006/content-types](http://schemas.openxmlformats.org/package/2006/content-types)";

    public static byte[] BuildXlsx(
        string sheetTitle,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var safeTitle = string.IsNullOrWhiteSpace(sheetTitle) ? "Report" : sheetTitle.Trim();
        if (safeTitle.Length > 31) safeTitle = safeTitle[..31];

        XNamespace m = NsMain;
        XNamespace r = NsRel;
        XNamespace pr = NsPkgRel;
        XNamespace ct = NsTypes;

        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXml(archive, "[Content_Types].xml", new XElement(ct + "Types",
                new XElement(ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/xl/styles.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"))));

            WriteXml(archive, "_rels/.rels", new XElement(pr + "Relationships",
                new XElement(pr + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", $"{NsRel}/officeDocument"),
                    new XAttribute("Target", "xl/workbook.xml"))));

            WriteXml(archive, "xl/workbook.xml", new XElement(m + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", NsRel),
                new XElement(m + "sheets",
                    new XElement(m + "sheet",
                        new XAttribute("name", safeTitle),
                        new XAttribute("sheetId", "1"),
                        new XAttribute(r + "id", "rId1")))));

            WriteXml(archive, "xl/_rels/workbook.xml.rels", new XElement(pr + "Relationships",
                new XElement(pr + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", $"{NsRel}/worksheet"), new XAttribute("Target", "worksheets/sheet1.xml")),
                new XElement(pr + "Relationship", new XAttribute("Id", "rId2"), new XAttribute("Type", $"{NsRel}/styles"), new XAttribute("Target", "styles.xml"))));

            WriteXml(archive, "xl/styles.xml", new XElement(m + "styleSheet",
                new XElement(m + "fonts", new XAttribute("count", "2"),
                    new XElement(m + "font", new XElement(m + "sz", new XAttribute("val", "11")), new XElement(m + "name", new XAttribute("val", "Calibri"))),
                    new XElement(m + "font", new XElement(m + "b"), new XElement(m + "sz", new XAttribute("val", "11")), new XElement(m + "color", new XAttribute("rgb", "FFFFFFFF")), new XElement(m + "name", new XAttribute("val", "Calibri")))),
                new XElement(m + "fills", new XAttribute("count", "3"),
                    new XElement(m + "fill", new XElement(m + "patternFill", new XAttribute("patternType", "none"))),
                    new XElement(m + "fill", new XElement(m + "patternFill", new XAttribute("patternType", "gray125"))),
                    new XElement(m + "fill", new XElement(m + "patternFill", new XAttribute("patternType", "solid"), new XElement(m + "fgColor", new XAttribute("rgb", "FF1F4E78"))))),
                new XElement(m + "borders", new XAttribute("count", "1"),
                    new XElement(m + "border", new XElement(m + "left"), new XElement(m + "right"), new XElement(m + "top"), new XElement(m + "bottom"), new XElement(m + "diagonal"))),
                new XElement(m + "cellXfs", new XAttribute("count", "2"),
                    new XElement(m + "xf", new XAttribute("numFmtId", "0"), new XAttribute("fontId", "0"), new XAttribute("fillId", "0"), new XAttribute("borderId", "0")),
                    new XElement(m + "xf", new XAttribute("numFmtId", "0"), new XAttribute("fontId", "1"), new XAttribute("fillId", "2"), new XAttribute("borderId", "0"), new XAttribute("applyFont", "1"), new XAttribute("applyFill", "1")))));

            var sheetData = new XElement(m + "sheetData");
            var headerRow = new XElement(m + "row", new XAttribute("r", "1"));
            for (var c = 0; c < headers.Count; c++)
            {
                headerRow.Add(new XElement(m + "c",
                    new XAttribute("r", $"{ColumnName(c)}1"),
                    new XAttribute("s", "1"),
                    new XAttribute("t", "inlineStr"),
                    new XElement(m + "is", new XElement(m + "t", headers[c] ?? string.Empty))));
            }
            sheetData.Add(headerRow);

            for (var rowIdx = 0; rowIdx < rows.Count; rowIdx++)
            {
                var excelRow = rowIdx + 2;
                var rowEl = new XElement(m + "row", new XAttribute("r", excelRow.ToString(CultureInfo.InvariantCulture)));
                var row = rows[rowIdx];
                for (var c = 0; c < row.Count; c++)
                {
                    var cellRef = $"{ColumnName(c)}{excelRow}";
                    var val = row[c] ?? string.Empty;
                    if (decimal.TryParse(val, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                        rowEl.Add(new XElement(m + "c", new XAttribute("r", cellRef), new XElement(m + "v", val)));
                    else
                        rowEl.Add(new XElement(m + "c", new XAttribute("r", cellRef), new XAttribute("t", "inlineStr"),
                            new XElement(m + "is", new XElement(m + "t", val))));
                }
                sheetData.Add(rowEl);
            }

            WriteXml(archive, "xl/worksheets/sheet1.xml", new XElement(m + "worksheet", sheetData));
        }

        return ms.ToArray();
    }

    private static void WriteXml(ZipArchive archive, string name, XElement root)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), root);
        doc.Save(writer, SaveOptions.DisableFormatting);
    }

    private static string ColumnName(int zeroBasedIndex)
    {
        var name = string.Empty;
        var index = zeroBasedIndex;
        while (index >= 0)
        {
            name = (char)('A' + (index % 26)) + name;
            index = (index / 26) - 1;
        }
        return name;
    }
}
