using System;
using System.Collections.Generic;
using System.Text;
using TransportationManagementSystem.Blazor.Core.DTOs;

namespace TransportationManagementSystem.Blazor.Core.Interfaces
{
    public interface IFileProcessingService
    {
        Task<ProcessResult> ProcessFileAsync(Stream fileStream, string fileName);
    }
}
