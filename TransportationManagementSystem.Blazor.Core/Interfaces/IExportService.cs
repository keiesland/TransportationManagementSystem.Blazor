using TransportationManagementSystem.Blazor.Core.DTOs;

namespace TransportationManagementSystem.Blazor.Core.Interfaces
{
    public interface IExportService
    {
        byte[] ExportToExcel(SummaryResult summary);
    }
}
