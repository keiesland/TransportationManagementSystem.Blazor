using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Interfaces;

namespace TransportationManagementSystem.Blazor.Core.Services
{
    public class FileProcessingService : IFileProcessingService
    {
        private readonly IImportService _importService;
        private readonly IAggregationService _aggregationService;
        private readonly IValidationService _validationService;
        private readonly ISummaryService _summaryService;
        private readonly IExportService _exportService;

        public FileProcessingService(
            IImportService importService,
            IAggregationService aggregationService,
            IValidationService validationService,
            ISummaryService summaryService,
            IExportService exportService)
        {
            _importService = importService;
            _aggregationService = aggregationService;
            _validationService = validationService;
            _summaryService = summaryService;
            _exportService = exportService;
        }

        public async Task<ProcessResult> ProcessFileAsync(Stream fileStream, string fileName)
        {
            List<TripImportRow> rows;

            try
            {
                rows = await _importService.ImportAsync(fileStream, fileName);
            }
            catch (Exception ex)
            {
                return ProcessResult.FileError($"Unable to read file: {ex.Message}");
            }

            var driverDays = _aggregationService.Aggregate(rows);
            var validationResult = _validationService.Validate(driverDays);

            if (!validationResult.IsValid)
            {
                return ProcessResult.ValidationFailed(validationResult.Errors);
            }

            var summary = _summaryService.Summarize(driverDays);
            var exportBytes = _exportService.ExportToExcel(summary);
            return ProcessResult.Success(exportBytes);
        }
    }
}