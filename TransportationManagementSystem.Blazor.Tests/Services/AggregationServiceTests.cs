using System;
using System.Collections.Generic;
using System.Text;
using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Infrastructure.Services;

namespace TransportationManagementSystem.Blazor.Tests.Services
{
    public class AggregationServiceTests
    {
        private readonly AggregationService _service = new();

        // Builds a row with sensible defaults; override only what a test cares about.
        private static TripImportRow CreateRow(
            string driver = "WILSON, TOMIKA",
            DateTime? tripDate = null,
            TimeSpan? clockIn = null,
            TimeSpan? clockOut = null,
            int weekNumber = 39,
            TimeSpan? actualPickup = null,
            TimeSpan? actualDropoff = null)
        {
            return new TripImportRow
            {
                Driver = driver,
                TripDate = tripDate ?? new DateTime(2024, 9, 23),
                TripActualStartTime = clockIn ?? TimeSpan.FromHours(6),
                TripActualEndTime = clockOut ?? TimeSpan.FromHours(14),
                WeekNumber = weekNumber,
                ScheduledPickupTime = TimeSpan.FromHours(6.5),
                PickupArrivalTime = TimeSpan.FromHours(6.5),
                ActualPickupTime = actualPickup ?? TimeSpan.FromHours(6.5),
                ActualDropoffTime = actualDropoff ?? TimeSpan.FromHours(7),
                ScheduledDropoffTime = TimeSpan.FromHours(7)
            };
        }

        [Fact]
        public void Aggregate_SingleRow_ProducesOneDriverDayWithOneTrip()
        {
            var rows = new List<TripImportRow> { CreateRow() };

            var result = _service.Aggregate(rows);

            Assert.Single(result);
            Assert.Single(result[0].Trips);
            Assert.Equal("WILSON, TOMIKA", result[0].Driver);
            Assert.Equal(new DateTime(2024, 9, 23), result[0].TripDate);
        }

        [Fact]
        public void Aggregate_MultipleRowsSameDriverAndDate_GroupsIntoOneDriverDayWithMultipleTrips()
        {
            var rows = new List<TripImportRow>
        {
            CreateRow(actualPickup: TimeSpan.FromHours(6.5), actualDropoff: TimeSpan.FromHours(7)),
            CreateRow(actualPickup: TimeSpan.FromHours(8), actualDropoff: TimeSpan.FromHours(8.5)),
            CreateRow(actualPickup: TimeSpan.FromHours(10), actualDropoff: TimeSpan.FromHours(10.5))
        };

            var result = _service.Aggregate(rows);

            Assert.Single(result);
            Assert.Equal(3, result[0].Trips.Count);
        }

        [Fact]
        public void Aggregate_DifferentDrivers_ProducesSeparateDriverDays()
        {
            var rows = new List<TripImportRow>
        {
            CreateRow(driver: "WILSON, TOMIKA"),
            CreateRow(driver: "SMITH, JOHN")
        };

            var result = _service.Aggregate(rows);

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void Aggregate_SameDriverDifferentDates_ProducesSeparateDriverDays()
        {
            var rows = new List<TripImportRow>
        {
            CreateRow(tripDate: new DateTime(2024, 9, 23)),
            CreateRow(tripDate: new DateTime(2024, 9, 24))
        };

            var result = _service.Aggregate(rows);

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void Aggregate_ResultsOrderedByDriverThenDate()
        {
            var rows = new List<TripImportRow>
        {
            CreateRow(driver: "SMITH, JOHN", tripDate: new DateTime(2024, 9, 24)),
            CreateRow(driver: "WILSON, TOMIKA", tripDate: new DateTime(2024, 9, 22)),
            CreateRow(driver: "SMITH, JOHN", tripDate: new DateTime(2024, 9, 23))
        };

            var result = _service.Aggregate(rows);

            Assert.Equal("SMITH, JOHN", result[0].Driver);
            Assert.Equal(new DateTime(2024, 9, 23), result[0].TripDate);
            Assert.Equal("SMITH, JOHN", result[1].Driver);
            Assert.Equal(new DateTime(2024, 9, 24), result[1].TripDate);
            Assert.Equal("WILSON, TOMIKA", result[2].Driver);
        }

        [Fact]
        public void Aggregate_TakesClockInClockOutAndWeekFromRowGroup()
        {
            // Clock-in/out and week number are guaranteed identical across all rows
            // for a given driver/day in the source spreadsheet, so BuildDriverDay
            // reads them from the first row. This just confirms the value flows
            // through correctly.
            var rows = new List<TripImportRow>
            {
                CreateRow(clockIn: TimeSpan.FromHours(6), clockOut: TimeSpan.FromHours(14), weekNumber: 39),
                CreateRow(clockIn: TimeSpan.FromHours(6), clockOut: TimeSpan.FromHours(14), weekNumber: 39)
            };

            var result = _service.Aggregate(rows);

            Assert.Equal(TimeSpan.FromHours(6), result[0].TripActualStart);
            Assert.Equal(TimeSpan.FromHours(14), result[0].TripActualEnd);
            Assert.Equal(39, result[0].WeekNumber);
        }

        [Fact]
        public void Aggregate_ZeroPickupAndZeroDropoff_MarkedAsNoShow()
        {
            var rows = new List<TripImportRow>
        {
            CreateRow(actualPickup: TimeSpan.Zero, actualDropoff: TimeSpan.Zero)
        };

            var result = _service.Aggregate(rows);

            Assert.True(result[0].Trips[0].IsNoShow);
        }

        [Fact]
        public void Aggregate_ZeroPickupOnly_NotMarkedAsNoShow()
        {
            // IsNoShowPattern requires BOTH pickup and dropoff to be zero.
            // A zero pickup with a real dropoff is a different (bad-data) case,
            // not a no-show, and shouldn't be silently reclassified as one.
            var rows = new List<TripImportRow>
        {
            CreateRow(actualPickup: TimeSpan.Zero, actualDropoff: TimeSpan.FromHours(7))
        };

            var result = _service.Aggregate(rows);

            Assert.False(result[0].Trips[0].IsNoShow);
        }

        [Fact]
        public void Aggregate_ZeroDropoffOnly_NotMarkedAsNoShow()
        {
            var rows = new List<TripImportRow>
        {
            CreateRow(actualPickup: TimeSpan.FromHours(6.5), actualDropoff: TimeSpan.Zero)
        };

            var result = _service.Aggregate(rows);

            Assert.False(result[0].Trips[0].IsNoShow);
        }

        [Fact]
        public void Aggregate_EmptyRowList_ReturnsEmptyList()
        {
            var result = _service.Aggregate(new List<TripImportRow>());

            Assert.Empty(result);
        }

        [Fact]
        public void Aggregate_TripSegmentFieldsMapCorrectlyFromRow()
        {
            // Guards against field-swap typos in BuildDriverDay's TripSegment
            // construction (e.g. ScheduledPickupTime accidentally mapped from
            // ScheduledDropoffTime) — easy mistake with this many similarly
            // named TimeSpan fields side by side.
            var row = CreateRow();
            row.ScheduledPickupTime = TimeSpan.FromHours(1);
            row.PickupArrivalTime = TimeSpan.FromHours(2);
            row.ActualPickupTime = TimeSpan.FromHours(3);
            row.ActualDropoffTime = TimeSpan.FromHours(4);
            row.ScheduledDropoffTime = TimeSpan.FromHours(5);

            var result = _service.Aggregate(new List<TripImportRow> { row });
            var trip = result[0].Trips[0];

            Assert.Equal(TimeSpan.FromHours(1), trip.ScheduledPickupTime);
            Assert.Equal(TimeSpan.FromHours(2), trip.PickupArrivalTime);
            Assert.Equal(TimeSpan.FromHours(3), trip.ActualPickupTime);
            Assert.Equal(TimeSpan.FromHours(4), trip.ActualDropoffTime);
            Assert.Equal(TimeSpan.FromHours(5), trip.ScheduledDropoffTime);
        }
    }
}
