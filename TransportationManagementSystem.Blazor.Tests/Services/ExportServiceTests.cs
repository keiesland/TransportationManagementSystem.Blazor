using ClosedXML.Excel;
using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Models;
using TransportationManagementSystem.Blazor.Infrastructure.Services;

namespace TransportationManagementSystem.Blazor.Tests.Services
{
    public class ExportServiceTests
    {
        private readonly ExportService _service = new();

        private static DriverDaySummary CreateSummary(
            string driver = "WILSON, TOMIKA",
            DateTime? rideDate = null,
            TimeSpan? start = null,
            TimeSpan? end = null,
            List<(TimeSpan Out, TimeSpan In)>? breaks = null,
            TimeSpan? paidTime = null,
            TimeSpan? weeklyTime = null)
        {
            return new DriverDaySummary
            {
                Driver = driver,
                RideDate = rideDate ?? new DateTime(2024, 9, 23),
                Start = start ?? TimeSpan.FromHours(6),
                End = end ?? TimeSpan.FromHours(14),
                Breaks = breaks ?? new List<(TimeSpan, TimeSpan)>(),
                PaidTime = paidTime ?? TimeSpan.FromHours(8),
                WeeklyTime = weeklyTime
            };
        }

        private static IXLWorksheet ReadBackWorksheet(byte[] bytes)
        {
            var workbook = new XLWorkbook(new MemoryStream(bytes));
            return workbook.Worksheet(1);
        }

        [Fact]
        public void ExportToExcel_HeaderRow_HasCorrectLabelsAndIsBold()
        {
            var summary = new SummaryResult { Summaries = new List<DriverDaySummary>() };

            var bytes = _service.ExportToExcel(summary);
            var ws = ReadBackWorksheet(bytes);

            Assert.Equal("Driver", ws.Cell(1, 1).GetString());
            Assert.Equal("Date", ws.Cell(1, 2).GetString());
            Assert.Equal("Start", ws.Cell(1, 3).GetString());
            Assert.Equal("Out1", ws.Cell(1, 4).GetString());
            Assert.Equal("In1", ws.Cell(1, 5).GetString());
            Assert.Equal("End", ws.Cell(1, 12).GetString());
            Assert.Equal("ActualTime", ws.Cell(1, 13).GetString());
            Assert.Equal("Weekly Time", ws.Cell(1, 14).GetString());
            Assert.True(ws.Row(1).Style.Font.Bold);
        }

        [Fact]
        public void ExportToExcel_SingleSummaryNoBreaks_WritesCorrectRowValues()
        {
            var summary = new SummaryResult
            {
                Summaries = new List<DriverDaySummary>
                {
                    CreateSummary(
                        driver: "WILSON, TOMIKA",
                        rideDate: new DateTime(2024, 9, 23),
                        start: TimeSpan.FromHours(6),
                        end: TimeSpan.FromHours(14),
                        paidTime: TimeSpan.FromHours(8),
                        weeklyTime: TimeSpan.FromHours(8))
                }
            };

            var bytes = _service.ExportToExcel(summary);
            var ws = ReadBackWorksheet(bytes);

            Assert.Equal("WILSON, TOMIKA", ws.Cell(2, 1).GetString());
            Assert.Equal(new DateTime(2024, 9, 23), ws.Cell(2, 2).GetDateTime());
            Assert.Equal("06:00:00", ws.Cell(2, 3).GetString());
            Assert.Equal("14:00:00", ws.Cell(2, 12).GetString());
            Assert.Equal("08:00:00", ws.Cell(2, 13).GetString());
            Assert.Equal("08:00:00", ws.Cell(2, 14).GetString());
        }

        [Fact]
        public void ExportToExcel_NoBreaks_FillsAllFourBreakPairsWithZeroTime()
        {
            var summary = new SummaryResult
            {
                Summaries = new List<DriverDaySummary> { CreateSummary(breaks: new List<(TimeSpan, TimeSpan)>()) }
            };

            var bytes = _service.ExportToExcel(summary);
            var ws = ReadBackWorksheet(bytes);

            // Out1..In4 span columns 4-11
            for (int col = 4; col <= 11; col++)
            {
                Assert.Equal("00:00:00", ws.Cell(2, col).GetString());
            }
        }

        [Fact]
        public void ExportToExcel_TwoBreaks_FillsFirstTwoPairsAndZeroesRemaining()
        {
            var breaks = new List<(TimeSpan Out, TimeSpan In)>
            {
                (TimeSpan.FromHours(8), TimeSpan.FromHours(9.5)),
                (TimeSpan.FromHours(11), TimeSpan.FromHours(11.5))
            };
            var summary = new SummaryResult
            {
                Summaries = new List<DriverDaySummary> { CreateSummary(breaks: breaks) }
            };

            var bytes = _service.ExportToExcel(summary);
            var ws = ReadBackWorksheet(bytes);

            Assert.Equal("08:00:00", ws.Cell(2, 4).GetString()); // Out1
            Assert.Equal("09:30:00", ws.Cell(2, 5).GetString()); // In1
            Assert.Equal("11:00:00", ws.Cell(2, 6).GetString()); // Out2
            Assert.Equal("11:30:00", ws.Cell(2, 7).GetString()); // In2
        }
    }
}