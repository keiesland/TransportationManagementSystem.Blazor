using ClosedXML.Excel;
using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Interfaces;


namespace TransportationManagementSystem.Blazor.Core.Services
{
   public class ImportService : IImportService
    {
        public async Task<List<TripImportRow>> ImportAsync(Stream fileStream, string fileName)
        {
            var rows = new List<TripImportRow>();

            using var memoryStream = new MemoryStream();
            await fileStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0; // reset to the beginning before reading

            await Task.Run(() =>
            {
                using var workbook = new XLWorkbook(memoryStream);
                var worksheet = workbook.Worksheet(1);
                var usedRange = worksheet.RangeUsed();
                if (usedRange is null)
                {
                    throw new InvalidOperationException($"The uploaded file '{fileName}' appears to have no data in the first worksheet.");
                }

                var dataRows = usedRange.RowsUsed().Skip(1);

                foreach (var row in dataRows)
                {
                    var importRow = new TripImportRow
                    {
                        Driver = row.Cell(1).GetString(),
                        TripDate = row.Cell(2).GetDateTime(),
                        TripActualStartTime = ParseTime(row.Cell(3)),
                        ScheduledPickupTime = ParseTime(row.Cell(4)),
                        PickupArrivalTime = ParseTime(row.Cell(5)),
                        ActualPickupTime = ParseTime(row.Cell(6)),
                        ActualDropoffTime = ParseTime(row.Cell(7)),
                        ScheduledDropoffTime = ParseTime(row.Cell(8)),
                        TripActualEndTime = ParseTime(row.Cell(9)),
                        WeekNumber = row.Cell(10).GetValue<int>()
                    };

                    rows.Add(importRow);
                }
            });

            return rows;
        }

        private static TimeSpan ParseTime(IXLCell cell)
        {
            // Excel time values come through as a fraction of a day (a double)
            // ClosedXML can also hand back a DateTime depending on cell formatting
            if (cell.DataType == XLDataType.DateTime)
            {
                return cell.GetDateTime().TimeOfDay;
            }

            var value = cell.GetValue<double>();
            return TimeSpan.FromDays(value);
        }

        
    }
}
