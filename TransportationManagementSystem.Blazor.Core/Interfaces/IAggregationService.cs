using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Models;

namespace TransportationManagementSystem.Blazor.Core.Interfaces
{
    public interface IAggregationService
    {
        List<DriverDay> Aggregate(List<TripImportRow> rows);
    }
}
