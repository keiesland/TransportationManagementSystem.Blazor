// .Infrastructure/Services/ExportService.cs
using ClosedXML.Excel;
using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Interfaces;
using TransportationManagementSystem.Blazor.Core.Utilities;

namespace TransportationManagementSystem.Blazor.Infrastructure.Services
{
    public class ExportService : IExportService
    {
        public byte[] ExportToExcel(SummaryResult summary)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Summary");

            // Header row - fixed format matching the original system
            var headers = new[]
            {
                "Driver", "Date", /*"Week", */"Start",
                "Out1", "In1", "Out2", "In2", "Out3", "In3", "Out4", "In4",
                "End", "ActualTime", "Weekly Time"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
            }

            var headerRow = worksheet.Row(1);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;

            // Data rows
            var row = 2;
            foreach (var s in summary.Summaries)
            {
                var col = 1;
                worksheet.Cell(row, col++).Value = s.Driver;
                worksheet.Cell(row, col).Value = s.RideDate;
                worksheet.Cell(row, col++).Style.DateFormat.Format = "M/d/yyyy";
                //worksheet.Cell(row, col++).Value = s.WeekNumber;
                worksheet.Cell(row, col++).Value = TimeFormatHelper.FormatTimeSpan(s.Start);

                // Fixed 4 break pairs — extra breaks beyond 4 are silently dropped,
                // matching the old system's ceiling (flagged below as worth watching)
                for (int i = 0; i < 4; i++)
                {
                    if (i < s.Breaks.Count)
                    {
                        worksheet.Cell(row, col++).Value = TimeFormatHelper.FormatTimeSpan(s.Breaks[i].Out);
                        worksheet.Cell(row, col++).Value = TimeFormatHelper.FormatTimeSpan(s.Breaks[i].In);
                    }
                    else
                    {
                        worksheet.Cell(row, col++).Value = "00:00:00";
                        worksheet.Cell(row, col++).Value = "00:00:00";
                    }
                }

                worksheet.Cell(row, col++).Value = TimeFormatHelper.FormatTimeSpan(s.End);
                worksheet.Cell(row, col++).Value = TimeFormatHelper.FormatTimeSpan(s.PaidTime);
                worksheet.Cell(row, col++).Value = TimeFormatHelper.FormatTimeSpan(s.WeeklyTime);

                row++;
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}
