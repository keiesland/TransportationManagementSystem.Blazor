using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Text;
using TransportationManagementSystem.Blazor.Core.Services;

namespace TransportationManagementSystem.Blazor.Tests.Services
{
    public class ImportServiceTests
    {
        private readonly ImportService _service = new();

        // Builds an in-memory .xlsx with a header row plus the given data rows,
        // and returns it as a stream ready to hand to ImportAsync.
        private static MemoryStream BuildWorkbook(Action<IXLWorksheet> populateRows)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Sheet1");

            // Header row — content doesn't matter, ImportAsync skips it via Skip(1)
            worksheet.Cell(1, 1).Value = "Driver";
            worksheet.Cell(1, 2).Value = "TripDate";
            worksheet.Cell(1, 3).Value = "ActualStart";
            worksheet.Cell(1, 4).Value = "SchedPickup";
            worksheet.Cell(1, 5).Value = "PickupArrival";
            worksheet.Cell(1, 6).Value = "ActualPickup";
            worksheet.Cell(1, 7).Value = "ActualDropoff";
            worksheet.Cell(1, 8).Value = "SchedDropoff";
            worksheet.Cell(1, 9).Value = "ActualEnd";
            worksheet.Cell(1, 10).Value = "WeekNumber";

            populateRows(worksheet);

            var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;
            return stream;
        }

        private static void WriteDataRow(IXLWorksheet ws, int rowNum, string driver, DateTime tripDate,
            TimeSpan start, TimeSpan schedPickup, TimeSpan pickupArrival, TimeSpan actualPickup,
            TimeSpan actualDropoff, TimeSpan schedDropoff, TimeSpan end, int weekNumber)
        {
            ws.Cell(rowNum, 1).Value = driver;
            ws.Cell(rowNum, 2).Value = tripDate;
            ws.Cell(rowNum, 2).Style.DateFormat.Format = "MM/dd/yyyy";
            ws.Cell(rowNum, 3).Value = start;
            ws.Cell(rowNum, 4).Value = schedPickup;
            ws.Cell(rowNum, 5).Value = pickupArrival;
            ws.Cell(rowNum, 6).Value = actualPickup;
            ws.Cell(rowNum, 7).Value = actualDropoff;
            ws.Cell(rowNum, 8).Value = schedDropoff;
            ws.Cell(rowNum, 9).Value = end;
            ws.Cell(rowNum, 10).Value = weekNumber;
        }

        [Fact]
        public async Task ImportAsync_SingleDataRow_ParsesAllFieldsCorrectly()
        {
            using var stream = BuildWorkbook(ws => WriteDataRow(
                ws, 2, "WILSON, TOMIKA", new DateTime(2024, 9, 23),
                TimeSpan.FromHours(6), TimeSpan.FromHours(6.5), TimeSpan.FromHours(6.5),
                TimeSpan.FromHours(6.5), TimeSpan.FromHours(7), TimeSpan.FromHours(7),
                TimeSpan.FromHours(14), 39));

            var result = await _service.ImportAsync(stream, "test.xlsx");

            Assert.Single(result);
            var row = result[0];
            Assert.Equal("WILSON, TOMIKA", row.Driver);
            Assert.Equal(new DateTime(2024, 9, 23), row.TripDate);

            var tolerance = TimeSpan.FromMilliseconds(1);
            Assert.True((row.TripActualStartTime - TimeSpan.FromHours(6)).Duration() < tolerance);
            Assert.True((row.ScheduledPickupTime - TimeSpan.FromHours(6.5)).Duration() < tolerance);
            Assert.True((row.ActualDropoffTime - TimeSpan.FromHours(7)).Duration() < tolerance);
            Assert.True((row.TripActualEndTime - TimeSpan.FromHours(14)).Duration() < tolerance);

            Assert.Equal(39, row.WeekNumber);
        }

        [Fact]
        public async Task ImportAsync_MultipleDataRows_ReturnsOneRowPerDataRow_SkippingHeader()
        {
            using var stream = BuildWorkbook(ws =>
            {
                WriteDataRow(ws, 2, "WILSON, TOMIKA", new DateTime(2024, 9, 23),
                    TimeSpan.FromHours(6), TimeSpan.FromHours(6.5), TimeSpan.FromHours(6.5),
                    TimeSpan.FromHours(6.5), TimeSpan.FromHours(7), TimeSpan.FromHours(7),
                    TimeSpan.FromHours(14), 39);
                WriteDataRow(ws, 3, "SMITH, JOHN", new DateTime(2024, 9, 23),
                    TimeSpan.FromHours(7), TimeSpan.FromHours(7.5), TimeSpan.FromHours(7.5),
                    TimeSpan.FromHours(7.5), TimeSpan.FromHours(8), TimeSpan.FromHours(8),
                    TimeSpan.FromHours(15), 39);
            });

            var result = await _service.ImportAsync(stream, "test.xlsx");

            Assert.Equal(2, result.Count);
            Assert.Equal("WILSON, TOMIKA", result[0].Driver);
            Assert.Equal("SMITH, JOHN", result[1].Driver);
        }

        [Fact]
        public async Task ImportAsync_EmptyWorksheet_ThrowsInvalidOperationException()
        {
            using var stream = BuildWorkbook(_ => { }); // header only, no data rows added,
                                                        // but RangeUsed() still picks up the header — so force a truly empty sheet:
            using var workbook = new XLWorkbook();
            workbook.Worksheets.Add("Sheet1"); // completely blank, no cells written at all
            var emptyStream = new MemoryStream();
            workbook.SaveAs(emptyStream);
            emptyStream.Position = 0;

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.ImportAsync(emptyStream, "empty.xlsx"));
        }

        [Fact]
        public async Task ImportAsync_HeaderRowOnly_ReturnsEmptyList()
        {
            // Worksheet has a used range (the header), but Skip(1) leaves nothing.
            using var stream = BuildWorkbook(_ => { });

            var result = await _service.ImportAsync(stream, "headeronly.xlsx");

            Assert.Empty(result);
        }

        [Fact]
        public async Task ImportAsync_TimeStoredAsDateTimeCell_ParsesTimeOfDayOnly()
        {
            // Exercises the ParseTime branch where the cell's DataType is DateTime
            // rather than a raw double fraction-of-a-day.
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Sheet1");
            for (int c = 1; c <= 10; c++) ws.Cell(1, c).Value = "header";

            ws.Cell(2, 1).Value = "WILSON, TOMIKA";
            ws.Cell(2, 2).Value = new DateTime(2024, 9, 23);
            // Full DateTime (not just a time fraction) forces XLDataType.DateTime
            ws.Cell(2, 3).Value = new DateTime(2024, 9, 23, 6, 30, 0);
            ws.Cell(2, 3).Style.DateFormat.Format = "MM/dd/yyyy HH:mm";
            for (int c = 4; c <= 9; c++) ws.Cell(2, c).Value = TimeSpan.FromHours(7);
            ws.Cell(2, 10).Value = 39;

            var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            var result = await _service.ImportAsync(stream, "test.xlsx");

            var tolerance = TimeSpan.FromMilliseconds(1);
            Assert.True((result[0].TripActualStartTime - TimeSpan.FromHours(6.5)).Duration() < tolerance);
        }

        [Fact]
        public async Task ImportAsync_WeekNumberAsInteger_ParsesCorrectly()
        {
            using var stream = BuildWorkbook(ws => WriteDataRow(
                ws, 2, "WILSON, TOMIKA", new DateTime(2024, 9, 23),
                TimeSpan.FromHours(6), TimeSpan.FromHours(6.5), TimeSpan.FromHours(6.5),
                TimeSpan.FromHours(6.5), TimeSpan.FromHours(7), TimeSpan.FromHours(7),
                TimeSpan.FromHours(14), 52));

            var result = await _service.ImportAsync(stream, "test.xlsx");

            Assert.Equal(52, result[0].WeekNumber);
        }
    }
}
