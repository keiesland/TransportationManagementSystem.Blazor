using System.Net.WebSockets;
using TransportationManagementSystem.Blazor.Core.Models;
using TransportationManagementSystem.Blazor.Core.Services;

namespace TransportationManagementSystem.Tests
{
    public class ValidationServiceTests
    {
        [Fact]
        public void Validate_FlagsClockOutBeforeFirstPickup()
        {
            // Arrange - Wilson, Tomika 9/23/2024 pattern
            var driverDay = new DriverDay
            {
                Driver = "WILSON, TOMIKA",
                TripDate = new DateTime(2024, 9, 23),
                TripActualStart = TimeSpan.FromHours(6.1667), // 06:10
                TripActualEnd = TimeSpan.FromHours(5.6667),   // 05:40 - before start!
                Trips = new List<TripSegment>
                {
                    new TripSegment { ActualPickupTime = TimeSpan.FromHours(6.5), ActualDropoffTime = TimeSpan.FromHours(7), IsNoShow = false }
                }
            };

            var driverDayList = new List<DriverDay> { driverDay };
            var service = new ValidationService();
            var result = service.Validate(driverDayList);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Message.Contains("clock out"));
        }
    }
}
