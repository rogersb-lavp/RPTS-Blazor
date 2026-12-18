using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using RPTS.Core.Domain;

namespace RPTS.Infrastructure.Reports;

/// <summary>
/// "Executive Summary of QPRs" workbook. Same sheet layout as the MVC ExecReportsController.DataExcel:
/// title in B1, run date in A2, QPR date in C2, headers on row 3, one row per project from row 4,
/// column widths and tabloid landscape page setup. Written with the Open XML SDK.
/// </summary>
public static class ExecutiveSummaryWorkbook
{
    private static readonly string[] Headers =
    [
        "Project Number", "Project Name", "PI", "Program", "Start Date", "Scheduled End Date", "Project Status",
        "Actual End Date", "Total Project Budget", "Total Project Expenditures", "Past Compl Date? (Y/N)",
        "How far Beyond Scheduled Completion?", "# of Tasks Behind Schedule?", "% Time", "% Work", "% Funding",
        "%Work vs % Time", "%Work vs % Funding",
    ];

    private static readonly double[] Widths = [9.71, 41.43, 9.14, 8.71, 10, 10, 7, 10, 10, 12.43, 7, 12.29, 9.14, 7, 7, 9.14, 8.0, 8.0];

    // Style indexes (see BuildStyles).
    private const uint SText = 0, STitle = 1, SHeader = 2, SDate = 3, SMoney = 4, SPercent = 5, SCenter = 6, SWrap = 7;

    public static byte[] Build(IReadOnlyList<ExecSummaryRow> rows, DateTime qprDate)
    {
        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook))
        {
            var wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();
            var styles = wbPart.AddNewPart<WorkbookStylesPart>();
            styles.Stylesheet = BuildStyles();
            styles.Stylesheet.Save();

            var wsPart = wbPart.AddNewPart<WorksheetPart>();
            var data = new SheetData();

            var r1 = new Row { RowIndex = 1 };
            r1.Append(Text("B1", "Data for Executive Summary of QPRs", STitle));
            data.Append(r1);

            var r2 = new Row { RowIndex = 2 };
            r2.Append(Date("A2", DateTime.Today), Text("B2", "QPR Date", SText), Date("C2", qprDate));
            data.Append(r2);

            var r3 = new Row { RowIndex = 3, Height = 62, CustomHeight = true };
            for (var i = 0; i < Headers.Length; i++) r3.Append(Text(Col(i) + "3", Headers[i], SHeader));
            data.Append(r3);

            uint n = 4;
            foreach (var x in rows)
            {
                var row = new Row { RowIndex = n };
                string R(int c) => Col(c) + n;
                row.Append(
                    Text(R(0), x.ProjectNumber, SWrap),
                    Text(R(1), x.ProjectName, SWrap),
                    Text(R(2), x.PI, SWrap),
                    Text(R(3), x.Program, SWrap),
                    x.StartDate is { } s ? Date(R(4), s) : Text(R(4), "", SText),
                    x.ScheduledEnd is { } e ? Date(R(5), e) : Text(R(5), "", SText),
                    Text(R(6), x.Status, SWrap),
                    x.ActualEnd is { } a ? Date(R(7), a) : Text(R(7), "", SText),
                    Number(R(8), (double)x.TotalBudget, SMoney),
                    Number(R(9), (double)x.TotalExpended, SMoney),
                    Text(R(10), x.PastCompletion ? "Y" : "N", SCenter),
                    Number(R(11), Math.Round(x.DaysPastSchedule), SCenter),
                    Number(R(12), x.TasksBehind, SCenter),
                    Number(R(13), x.PctTime, SPercent),
                    Number(R(14), x.PctWork, SPercent),
                    Number(R(15), x.PctFunding, SPercent),
                    Number(R(16), x.WorkVsTime, SPercent),
                    Number(R(17), x.WorkVsFunding, SPercent));
                data.Append(row);
                n++;
            }

            var cols = new Columns();
            for (var i = 0; i < Widths.Length; i++)
                cols.Append(new Column { Min = (uint)i + 1, Max = (uint)i + 1, Width = Widths[i], CustomWidth = true });

            var ws = new Worksheet();
            ws.Append(new SheetViews(new SheetView(
                new Pane { VerticalSplit = 3, TopLeftCell = "A4", ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen })
            { WorkbookViewId = 0 }));
            ws.Append(cols);
            ws.Append(data);
            if (rows.Count > 0) ws.Append(new AutoFilter { Reference = $"A3:R{n - 1}" });
            ws.Append(new PageMargins { Left = 0.25, Right = 0.25, Top = 0.75, Bottom = 1.25, Header = 0.30, Footer = 0.15 });
            ws.Append(new PageSetup { Orientation = OrientationValues.Landscape, PaperSize = 3U /* tabloid 11x17 */ });
            wsPart.Worksheet = ws;
            wsPart.Worksheet.Save();

            var sheets = wbPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet { Id = wbPart.GetIdOfPart(wsPart), SheetId = 1, Name = "Data" });
            var names = new DefinedNames(
                new DefinedName("Data!$3:$3") { Name = "_xlnm.Print_Titles", LocalSheetId = 0 });
            if (rows.Count > 0)
                names.Append(new DefinedName($"Data!$A$3:$R${n - 1}") { Name = "_xlnm._FilterDatabase", LocalSheetId = 0, Hidden = true });
            wbPart.Workbook.Append(names);
            wbPart.Workbook.Save();
        }
        return ms.ToArray();
    }

    private static string Col(int i) => i < 26 ? ((char)('A' + i)).ToString() : "A" + (char)('A' + i - 26);

    private static Cell Text(string r, string v, uint style) =>
        new() { CellReference = r, DataType = CellValues.InlineString, StyleIndex = style, InlineString = new InlineString(new Text(v ?? "") { Space = SpaceProcessingModeValues.Preserve }) };

    private static Cell Number(string r, double v, uint style) =>
        new() { CellReference = r, StyleIndex = style, CellValue = new CellValue(v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)) };

    private static Cell Date(string r, DateTime d) => Number(r, d.ToOADate(), SDate);

    private static Stylesheet BuildStyles()
    {
        var fonts = new Fonts(
            new Font(new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" }));
        var fills = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
            new Fill(new PatternFill(new ForegroundColor { Rgb = "FFE8ECEE" }) { PatternType = PatternValues.Solid }));
        var borders = new Borders(new Border());
        var numFmts = new NumberingFormats(
            new NumberingFormat { NumberFormatId = 164, FormatCode = "$  #,##0" });
        Alignment Center(bool wrap = false) => new() { Horizontal = HorizontalAlignmentValues.Center, Vertical = VerticalAlignmentValues.Center, WrapText = wrap };
        var xfs = new CellFormats(
            new CellFormat { FontId = 0, FillId = 0, BorderId = 0, NumberFormatId = 0 },                                                     // 0 text
            new CellFormat { FontId = 1, FillId = 0, BorderId = 0, NumberFormatId = 0, ApplyFont = true },                                   // 1 title
            new CellFormat(Center(true)) { FontId = 1, FillId = 2, BorderId = 0, NumberFormatId = 0, ApplyFont = true, ApplyFill = true, ApplyAlignment = true }, // 2 header
            new CellFormat(Center()) { FontId = 0, FillId = 0, BorderId = 0, NumberFormatId = 14, ApplyNumberFormat = true, ApplyAlignment = true }, // 3 date
            new CellFormat(Center()) { FontId = 0, FillId = 0, BorderId = 0, NumberFormatId = 164, ApplyNumberFormat = true, ApplyAlignment = true }, // 4 money
            new CellFormat(Center()) { FontId = 0, FillId = 0, BorderId = 0, NumberFormatId = 9, ApplyNumberFormat = true, ApplyAlignment = true }, // 5 0%
            new CellFormat(Center()) { FontId = 0, FillId = 0, BorderId = 0, NumberFormatId = 0, ApplyAlignment = true },                    // 6 centered
            new CellFormat(new Alignment { WrapText = true, Vertical = VerticalAlignmentValues.Top }) { FontId = 0, FillId = 0, BorderId = 0, ApplyAlignment = true }); // 7 wrap
        return new Stylesheet(numFmts, fonts, fills, borders, new CellStyleFormats(new CellFormat()), xfs);
    }
}
