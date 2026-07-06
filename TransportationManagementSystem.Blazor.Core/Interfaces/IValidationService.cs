
using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Models;

namespace TransportationManagementSystem.Blazor.Core.Interfaces
{
    public interface IValidationService
    {
        ValidationResult Validate(List<DriverDay> driverDays);
    }
}
