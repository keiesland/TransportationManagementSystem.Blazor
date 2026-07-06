using System;
using System.Collections.Generic;
using System.Text;

namespace TransportationManagementSystem.Blazor.Core.Utilities
{
    public static class TimeFormatHelper
    {
        /// <summary>
        /// Formats a TimeSpan as HH:MM:SS using total elapsed hours,
        /// rather than .NET's default "d.hh:mm:ss" format — avoids
        /// showing "1.02:53:00" for a 26-hour, 53-minute total.
        /// </summary>
        public static string FormatTimeSpan(TimeSpan value)
        {
            var totalHours = (int)value.TotalHours;
            return $"{totalHours:00}:{value.Minutes:00}:{value.Seconds:00}";
        }
    }
}
