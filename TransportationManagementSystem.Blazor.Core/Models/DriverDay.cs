using System;
using System.Collections.Generic;
using System.Text;

namespace TransportationManagementSystem.Blazor.Core.Models
{
    public class DriverDay
    {
        public string Driver { get; set; }
        public DateTime TripDate { get; set; }
        public TimeSpan TripActualStart { get; set; }
        public TimeSpan TripActualEnd { get; set; }
        public int WeekNumber { get; set; }
        public List<TripSegment> Trips { get; set; } = new();
    }
}
