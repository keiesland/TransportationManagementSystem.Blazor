using TransportationManagementSystem.Blazor.Core.Models;

namespace TransportationManagementSystem.Blazor.Core.DTOs
{
    public class SummaryResult
    {
        public List<DriverDaySummary> Summaries { get; set; } = new();
    }
}
