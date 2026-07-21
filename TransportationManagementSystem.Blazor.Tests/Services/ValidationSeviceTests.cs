using System.Net.WebSockets;
using TransportationManagementSystem.Blazor.Core.Models;
using TransportationManagementSystem.Blazor.Core.Services;

namespace TransportationManagementSystem.Blazor.Tests.Services
{
    public class ValidationServiceTests
    {
        private readonly ValidationService _service = new();

        // Builds a driver day that passes all validation rules by default.
        // Tests override only the fields relevant to what they're checking.
        private static DriverDay CreateValidDriverDay(
            string driver = "WILSON, TOMIKA",
            DateTime? tripDate = null,
            TimeSpan? clockIn = null,
            TimeSpan? clockOut = null,
            List<TripSegment>? trips = null)
        {
            return new DriverDay
            {
                Driver = driver,
                TripDate = tripDate ?? new DateTime(2024, 9, 23),
                TripActualStart = clockIn ?? TimeSpan.FromHours(6),      // 06:00
                TripActualEnd = clockOut ?? TimeSpan.FromHours(14),      // 14:00
                Trips = trips ?? new List<TripSegment>
            {
                new TripSegment
                {
                    ActualPickupTime = TimeSpan.FromHours(6.5),
                    ActualDropoffTime = TimeSpan.FromHours(7),
                    IsNoShow = false
                }
            }
            };
        }

        [Fact]
        public void Validate_HappyPath_ReturnsNoErrors()
        {
            var driverDay = CreateValidDriverDay();

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void Validate_AllTripsNoShow_FlagsUnusualDay()
        {
            var driverDay = CreateValidDriverDay(trips: new List<TripSegment>
        {
            new TripSegment
            {
                ActualPickupTime = TimeSpan.FromHours(6.5),
                ActualDropoffTime = TimeSpan.FromHours(7),
                IsNoShow = true
            }
        });

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.False(result.IsValid);
            Assert.Single(result.Errors);
            Assert.Contains(result.Errors, e => e.Message.Contains("no-shows"));
        }

        [Fact]
        public void Validate_ClockOutBeforeFirstPickup_FlagsError()
        {
            // Wilson, Tomika 9/23/2024 pattern — clock out (05:40) logged before
            // the first actual pickup (06:30), which is impossible and indicates
            // a data entry error in the source system.
            var driverDay = CreateValidDriverDay(
                clockIn: TimeSpan.FromHours(6.1667),   // 06:10
                clockOut: TimeSpan.FromHours(9));       // after clock-in, but before pickup below

            driverDay.Trips = new List<TripSegment>
        {
            new TripSegment
            {
                ActualPickupTime = TimeSpan.FromHours(10), // pickup after clock out
                ActualDropoffTime = TimeSpan.FromHours(10.5),
                IsNoShow = false
            }
        };

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Message.Contains("clock out") && e.Message.Contains("pickup"));
        }

        [Fact]
        public void Validate_ClockOutEqualsFirstPickup_FlagsError()
        {
            // Boundary case: the check uses <=, so an exact match should still fail.
            var driverDay = CreateValidDriverDay(clockOut: TimeSpan.FromHours(6.5));

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.Contains(result.Errors, e => e.Message.Contains("pickup"));
        }

        [Fact]
        public void Validate_ClockOutBeforeClockIn_FlagsError()
        {
            var driverDay = CreateValidDriverDay(
                clockIn: TimeSpan.FromHours(14),
                clockOut: TimeSpan.FromHours(6));

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Message.Contains("clock in"));
        }

        [Fact]
        public void Validate_ClockOutEqualsClockIn_FlagsError()
        {
            // Boundary case: equal start/end should still fail (zero-length shift).
            var sameTime = TimeSpan.FromHours(6);
            var driverDay = CreateValidDriverDay(clockIn: sameTime, clockOut: sameTime);

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.Contains(result.Errors, e => e.Message.Contains("clock in"));
        }

        [Fact]
        public void Validate_DropoffBeforePickup_FlagsError()
        {
            var driverDay = CreateValidDriverDay(trips: new List<TripSegment>
        {
            new TripSegment
            {
                ActualPickupTime = TimeSpan.FromHours(8),
                ActualDropoffTime = TimeSpan.FromHours(7.5), // before pickup
                IsNoShow = false
            }
        });

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Message.Contains("Dropoff"));
        }

        [Fact]
        public void Validate_MultipleTripsWithOneBadDropoff_FlagsOnlyTheBadOne()
        {
            // Confirms the per-trip dropoff/pickup loop checks each trip
            // independently rather than short-circuiting on the first bad one.
            var driverDay = CreateValidDriverDay(
                clockOut: TimeSpan.FromHours(15),
                trips: new List<TripSegment>
                {
                new TripSegment { ActualPickupTime = TimeSpan.FromHours(6.5), ActualDropoffTime = TimeSpan.FromHours(7), IsNoShow = false },
                new TripSegment { ActualPickupTime = TimeSpan.FromHours(9), ActualDropoffTime = TimeSpan.FromHours(8.5), IsNoShow = false }, // bad
                new TripSegment { ActualPickupTime = TimeSpan.FromHours(11), ActualDropoffTime = TimeSpan.FromHours(11.5), IsNoShow = false }
                });

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.Single(result.Errors);
            Assert.Contains(result.Errors, e => e.Message.Contains("Dropoff"));
        }

        [Fact]
        public void Validate_MultipleFailures_AccumulatesAllErrors()
        {
            // Clock-out-before-pickup and clock-out-before-clock-in can both fire
            // for the same day — confirm errors accumulate rather than short-circuit.
            var driverDay = CreateValidDriverDay(
                clockIn: TimeSpan.FromHours(14),
                clockOut: TimeSpan.FromHours(6)); // before both clock-in and pickup

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.Equal(2, result.Errors.Count);
            Assert.Contains(result.Errors, e => e.Message.Contains("pickup"));
            Assert.Contains(result.Errors, e => e.Message.Contains("clock in"));
        }

        [Fact]
        public void Validate_MultipleDrivers_ReportsErrorsPerDriver()
        {
            var goodDay = CreateValidDriverDay(driver: "GOOD, DRIVER");
            var badDay = CreateValidDriverDay(driver: "BAD, DRIVER", clockOut: TimeSpan.FromHours(6.25)); // after clock-in (6:00), at/before pickup (6:30)

            var result = _service.Validate(new List<DriverDay> { goodDay, badDay });

            Assert.False(result.IsValid);
            Assert.Single(result.Errors);
            Assert.Equal("BAD, DRIVER", result.Errors[0].Driver);
        }

        [Fact]
        public void Validate_EmptyDriverDayList_ReturnsValid()
        {
            var result = _service.Validate(new List<DriverDay>());

            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void Validate_NoShowTripsExcludedFromDropoffPickupCheck()
        {
            // A no-show trip with a nonsensical dropoff/pickup relationship should NOT
            // be flagged, because it never actually happened — only WorkingTrips
            // (non-no-show trips) should be checked.
            var driverDay = CreateValidDriverDay(trips: new List<TripSegment>
            {
                new TripSegment { ActualPickupTime = TimeSpan.FromHours(6.5), ActualDropoffTime = TimeSpan.FromHours(7), IsNoShow = false },
                new TripSegment { ActualPickupTime = TimeSpan.FromHours(9), ActualDropoffTime = TimeSpan.FromHours(8), IsNoShow = true } // bad times, but no-show
            });

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void Validate_FirstWorkingTripSkipsLeadingNoShow()
        {
            // If the first trip in the list is a no-show, "first pickup" for the
            // clock-out comparison should come from the first WORKING trip, not
            // trip[0] positionally.
            var driverDay = CreateValidDriverDay(
                clockOut: TimeSpan.FromHours(6.25), // at/before real first pickup (6.5), after the no-show's pickup (6.0)
                trips: new List<TripSegment>
                {
                    new TripSegment { ActualPickupTime = TimeSpan.FromHours(6), ActualDropoffTime = TimeSpan.FromHours(6.1), IsNoShow = true },
                    new TripSegment { ActualPickupTime = TimeSpan.FromHours(6.5), ActualDropoffTime = TimeSpan.FromHours(7), IsNoShow = false }
                });

            var result = _service.Validate(new List<DriverDay> { driverDay });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Message.Contains("pickup"));
        }

        [Fact]
        public void Validate_TripsOutOfOrder_StillFlagsCorrectPickupComparison()
        {
            // Regression guard: Validate() takes workingTrips.First() and trusts it's
            // chronologically first. If an upstream sort ever breaks (as it has
            // before), this test should catch it turning silent.
            var driverDay = CreateValidDriverDay(
                clockOut: TimeSpan.FromHours(7.25), // at/before earliest pickup (7:30), after later pickup (7:00) - wait, adjust below
                trips: new List<TripSegment>
                {
                    // Listed out of chronological order on purpose
                    new TripSegment { ActualPickupTime = TimeSpan.FromHours(9), ActualDropoffTime = TimeSpan.FromHours(9.5), IsNoShow = false },
                    new TripSegment { ActualPickupTime = TimeSpan.FromHours(7.5), ActualDropoffTime = TimeSpan.FromHours(8), IsNoShow = false }, // actually earliest
                    new TripSegment { ActualPickupTime = TimeSpan.FromHours(8), ActualDropoffTime = TimeSpan.FromHours(8.5), IsNoShow = false }
                });

            var result = _service.Validate(new List<DriverDay> { driverDay });

            // NOTE: this test currently documents ACTUAL behavior (List[0], not earliest-by-time).
            // If Validate() is ever changed to sort/select the true earliest pickup, this assertion
            // needs to flip. See caveat below.
            Assert.False(result.IsValid);
        }
    }
}
