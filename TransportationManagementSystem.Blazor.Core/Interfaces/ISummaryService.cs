using System;
using System.Collections.Generic;
using System.Text;
using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Models;

namespace TransportationManagementSystem.Blazor.Core.Interfaces
{
    public interface ISummaryService
    {
        SummaryResult Summarize(List<DriverDay> driverDays);
    }
}
