using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Interfaces;
using TransportationManagementSystem.Blazor.Core.Models;
using TransportationManagementSystem.Blazor.Core.Services;
using Moq;

namespace TransportationManagementSystem.Blazor.Tests.Services
{
    public class FileProcessingServiceTests
    {
        private readonly Mock<IImportService> _importService = new();
        private readonly Mock<IAggregationService> _aggregationService = new();
        private readonly Mock<IValidationService> _validationService = new();
        private readonly Mock<ISummaryService> _summaryService = new();
        private readonly Mock<IExportService> _exportService = new();
        private readonly FileProcessingService _service;

        public FileProcessingServiceTests()
        {
            _service = new FileProcessingService(
                _importService.Object,
                _aggregationService.Object,
                _validationService.Object,
                _summaryService.Object,
                _exportService.Object);
        }

        [Fact]
        public async Task ProcessFileAsync_HappyPath_ReturnsSuccessWithExportBytes()
        {
            var rows = new List<TripImportRow> { new TripImportRow() };
            var driverDays = new List<DriverDay> { new DriverDay() };
            var summary = new SummaryResult();
            var exportBytes = new byte[] { 1, 2, 3 };

            _importService.Setup(s => s.ImportAsync(It.IsAny<Stream>(), It.IsAny<string>()))
                .ReturnsAsync(rows);
            _aggregationService.Setup(s => s.Aggregate(rows)).Returns(driverDays);
            _validationService.Setup(s => s.Validate(driverDays))
                .Returns(new ValidationResult { IsValid = true, Errors = new List<ValidationError>() });
            _summaryService.Setup(s => s.Summarize(driverDays)).Returns(summary);
            _exportService.Setup(s => s.ExportToExcel(summary)).Returns(exportBytes);

            var result = await _service.ProcessFileAsync(Stream.Null, "test.xlsx");

            Assert.True(result.IsSuccess);
            Assert.Equal(exportBytes, result.ExportedFile);
            Assert.Null(result.FileErrorMessage);
            Assert.Null(result.ValidationErrors);
        }

        [Fact]
        public async Task ProcessFileAsync_ImportThrows_ReturnsFileError()
        {
            _importService.Setup(s => s.ImportAsync(It.IsAny<Stream>(), It.IsAny<string>()))
                .ThrowsAsync(new InvalidDataException("bad header row"));

            var result = await _service.ProcessFileAsync(Stream.Null, "test.xlsx");

            Assert.False(result.IsSuccess);
            Assert.Contains("bad header row", result.FileErrorMessage);
            Assert.Null(result.ExportedFile);
            Assert.Null(result.ValidationErrors);

            _aggregationService.Verify(s => s.Aggregate(It.IsAny<List<TripImportRow>>()), Times.Never);
            _validationService.Verify(s => s.Validate(It.IsAny<List<DriverDay>>()), Times.Never);
            _summaryService.Verify(s => s.Summarize(It.IsAny<List<DriverDay>>()), Times.Never);
            _exportService.Verify(s => s.ExportToExcel(It.IsAny<SummaryResult>()), Times.Never);
        }

        [Fact]
        public async Task ProcessFileAsync_ValidationFails_ReturnsValidationFailedWithErrors()
        {
            var rows = new List<TripImportRow> { new TripImportRow() };
            var driverDays = new List<DriverDay> { new DriverDay() };
            var errors = new List<ValidationError>
    {
        new ValidationError { Driver = "WILSON, TOMIKA", Message = "Clock out before pickup." }
    };

            _importService.Setup(s => s.ImportAsync(It.IsAny<Stream>(), It.IsAny<string>()))
                .ReturnsAsync(rows);
            _aggregationService.Setup(s => s.Aggregate(rows)).Returns(driverDays);
            _validationService.Setup(s => s.Validate(driverDays))
                .Returns(new ValidationResult { IsValid = false, Errors = errors });

            var result = await _service.ProcessFileAsync(Stream.Null, "test.xlsx");

            Assert.False(result.IsSuccess);
            Assert.Equal(errors, result.ValidationErrors);
            Assert.Null(result.ExportedFile);

            _summaryService.Verify(s => s.Summarize(It.IsAny<List<DriverDay>>()), Times.Never);
            _exportService.Verify(s => s.ExportToExcel(It.IsAny<SummaryResult>()), Times.Never);
        }

        [Fact]
        public async Task ProcessFileAsync_CallsDependenciesInOrder_WithCorrectData()
        {
            // Confirms each stage's output actually feeds into the next stage's
            // input (not just "everything got called somehow").
            var rows = new List<TripImportRow> { new TripImportRow() };
            var driverDays = new List<DriverDay> { new DriverDay() };
            var summary = new SummaryResult();

            _importService.Setup(s => s.ImportAsync(It.IsAny<Stream>(), "test.xlsx"))
                .ReturnsAsync(rows);
            _aggregationService.Setup(s => s.Aggregate(rows)).Returns(driverDays);
            _validationService.Setup(s => s.Validate(driverDays))
                .Returns(new ValidationResult { IsValid = true, Errors = new List<ValidationError>() });
            _summaryService.Setup(s => s.Summarize(driverDays)).Returns(summary);
            _exportService.Setup(s => s.ExportToExcel(summary)).Returns(Array.Empty<byte>());

            await _service.ProcessFileAsync(Stream.Null, "test.xlsx");

            _aggregationService.Verify(s => s.Aggregate(rows), Times.Once);
            _validationService.Verify(s => s.Validate(driverDays), Times.Once);
            _summaryService.Verify(s => s.Summarize(driverDays), Times.Once);
            _exportService.Verify(s => s.ExportToExcel(summary), Times.Once);
        }
    }
}
