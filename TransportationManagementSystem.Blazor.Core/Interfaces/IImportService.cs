using TransportationManagementSystem.Blazor.Core.DTOs;

namespace TransportationManagementSystem.Blazor.Core.Interfaces
{
    public interface IImportService
    {
        Task<List<TripImportRow>> ImportAsync(Stream fileStream, string fileName);
    }
}
