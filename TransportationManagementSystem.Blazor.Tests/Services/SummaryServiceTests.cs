using System;
using System.Collections.Generic;
using System.Text;
using TransportationManagementSystem.Blazor.Core.Models;
using TransportationManagementSystem.Blazor.Core.Services;

namespace TransportationManagementSystem.Blazor.Tests.Services
{
    public class SummaryServiceTests
    {
        private readonly SummaryService _service = new();

        private static DriverDay CreateDay(
            string driver = "WILSON, TOMIKA",
            DateTime? tripDate = null,
            int weekNumber = 39,
            TimeSpan? start = null,
            TimeSpan? end = null,
            List<TripSegment>? trips = null)
        {
            return new DriverDay
            {
                Driver = driver,
                TripDate = tripDate ?? new DateTime(2024, 9, 23),
                WeekNumber = weekNumber,
                TripActualStart = start ?? TimeSpan.FromHours(6),
                TripActualEnd = end ?? TimeSpan.FromHours(14),
                Trips = trips ?? new List<TripSegment>()
            };
        }

        [Fact]
        public void Summarize_SingleDayNoBreaks_PaidTimeEqualsEndMinusStart()
        {
            var day = CreateDay(start: TimeSpan.FromHours(6), end: TimeSpan.FromHours(14));

            var result = _service.Summarize(new List<DriverDay> { day });

            Assert.Equal(TimeSpan.FromHours(8), result.Summaries[0].PaidTime);
        }

        //[Fact]
        //public void Summarize_MultipleBreaks_SumsAllBreakTimeCorrectly()
        //{
        //    var day = CreateDay(
        //        start: TimeSpan.FromHours(6),
        //        end: TimeSpan.FromHours(14),
        //        trips: new List<(TimeSpan, TimeSpan)>
        //        {
        //            (TimeSpan.FromHours(8), TimeSpan.FromHours(8.25)), // 15 min
        //            (TimeSpan.FromHours(11), TimeSpan.FromHours(11.5)) // 30 min
        //        });

        //    var result = _service.Summarize(new List<DriverDay> { day });

        //    // 8 hours minus 45 minutes of breaks = 7h 15m
        //    Assert.Equal(TimeSpan.FromMinutes(435), result.Summaries[0].PaidTime);
        //}

        [Fact]
        public void Summarize_TimesRoundToNearestMinute()
        {
            // 6:00:29 should round down to 6:00; 14:00:31 should round up to 14:01
            var day = CreateDay(
                start: TimeSpan.FromHours(6) + TimeSpan.FromSeconds(29),
                end: TimeSpan.FromHours(14) + TimeSpan.FromSeconds(31));

            var result = _service.Summarize(new List<DriverDay> { day });

            Assert.Equal(TimeSpan.FromHours(6), result.Summaries[0].Start);
            Assert.Equal(TimeSpan.FromHours(14) + TimeSpan.FromMinutes(1), result.Summaries[0].End);
        }

        [Fact]
        public void Summarize_SingleDayWeek_StampsWeeklyTimeOnThatDay()
        {
            var day = CreateDay(start: TimeSpan.FromHours(6), end: TimeSpan.FromHours(14));

            var result = _service.Summarize(new List<DriverDay> { day });

            Assert.Equal(TimeSpan.FromHours(8), result.Summaries[0].WeeklyTime);
        }

        [Fact]
        public void Summarize_MultipleDaysSameWeek_OnlyLastDayGetsWeeklyTime()
        {
            var days = new List<DriverDay>
            {
                CreateDay(tripDate: new DateTime(2024, 9, 23), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(14)), // 8h
                CreateDay(tripDate: new DateTime(2024, 9, 24), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(15)) // 9h
            };

            var result = _service.Summarize(days);

            var day1 = result.Summaries.Single(s => s.RideDate == new DateTime(2024, 9, 23));
            var day2 = result.Summaries.Single(s => s.RideDate == new DateTime(2024, 9, 24));

            Assert.Null(day1.WeeklyTime);
            Assert.Equal(TimeSpan.FromHours(17), day2.WeeklyTime); // running total: 8 + 9
        }

        [Fact]
        public void Summarize_DifferentDrivers_WeeklyTotalsDoNotBleedBetweenDrivers()
        {
            var days = new List<DriverDay>
            {
                CreateDay(driver: "WILSON, TOMIKA", tripDate: new DateTime(2024, 9, 23), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(14)), // 8h
                CreateDay(driver: "SMITH, JOHN", tripDate: new DateTime(2024, 9, 23), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(12)) // 6h
            };

            var result = _service.Summarize(days);

            var wilson = result.Summaries.Single(s => s.Driver == "WILSON, TOMIKA");
            var smith = result.Summaries.Single(s => s.Driver == "SMITH, JOHN");

            // Each driver is the last day of their own (single-day) week -- neither
            // should pick up the other driver's hours.
            Assert.Equal(TimeSpan.FromHours(8), wilson.WeeklyTime);
            Assert.Equal(TimeSpan.FromHours(6), smith.WeeklyTime);
        }

        [Fact]
        public void Summarize_SameDriverDifferentWeeks_WeeklyTotalsResetPerWeek()
        {
            var days = new List<DriverDay>
            {
                CreateDay(weekNumber: 39, tripDate: new DateTime(2024, 9, 23), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(14)), // week 39, 8h
                CreateDay(weekNumber: 40, tripDate: new DateTime(2024, 9, 30), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(12)) // week 40, 6h
            };

            var result = _service.Summarize(days);

            var week39 = result.Summaries.Single(s => s.WeekNumber == 39);
            var week40 = result.Summaries.Single(s => s.WeekNumber == 40);

            // Week 39 is a single day -> stamped with its own 8h, not carried into week 40.
            Assert.Equal(TimeSpan.FromHours(8), week39.WeeklyTime);
            Assert.Equal(TimeSpan.FromHours(6), week40.WeeklyTime);
        }

        [Fact]
        public void Summarize_InputOutOfOrder_StillOrdersByDriverThenDateBeforeProcessing()
        {
            // Regression guard tied to the comment in Summarize itself: running
            // totals and last-day detection both depend on correct ordering,
            // and the method must not trust caller-supplied order.
            var days = new List<DriverDay>
            {
                CreateDay(tripDate: new DateTime(2024, 9, 24), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(15)), // later date first, 9h
                CreateDay(tripDate: new DateTime(2024, 9, 23), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(14)) // earlier date second, 8h
            };

            var result = _service.Summarize(days);

            var day23 = result.Summaries.Single(s => s.RideDate == new DateTime(2024, 9, 23));
            var day24 = result.Summaries.Single(s => s.RideDate == new DateTime(2024, 9, 24));

            // Chronologically, 9/23 (8h) comes first, then 9/24 (9h) is last-of-week
            // with a running total of 17h -- regardless of input order.
            Assert.Null(day23.WeeklyTime);
            Assert.Equal(TimeSpan.FromHours(17), day24.WeeklyTime);
        }

        [Fact]
        public void Summarize_EmptyDriverDayList_ReturnsEmptySummaries()
        {
            var result = _service.Summarize(new List<DriverDay>());

            Assert.Empty(result.Summaries);
        }

        [Fact]
        public void Summarize_ThreeDayWeek_RunningTotalAccumulatesAcrossAllThreeDays()
        {
            var days = new List<DriverDay>
            {
                CreateDay(tripDate: new DateTime(2024, 9, 23), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(14)), // 8h
                CreateDay(tripDate: new DateTime(2024, 9, 24), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(13)), // 7h
                CreateDay(tripDate: new DateTime(2024, 9, 25), start: TimeSpan.FromHours(6),
                    end: TimeSpan.FromHours(12)) // 6h
            };

            var result = _service.Summarize(days);

            var last = result.Summaries.Single(s => s.RideDate == new DateTime(2024, 9, 25));
            Assert.Equal(TimeSpan.FromHours(21), last.WeeklyTime); // 8 + 7 + 6
        }

        [Fact]
        public void Summarize_TripsWithGapOverAnHour_DetectsBreakAndSubtractsFromPaidTime()
        {
            // Trip1 ends 8:00, Trip2 starts 10:00 -> 2hr gap triggers DriverDay's
            // break detection. Buffer = Trip2's scheduled/arrival pickup (10:00) minus
            // 30 min = 9:30, which is earlier than the actual pickup (10:00), so the
            // break is recorded as (8:00, 9:30) = 90 minutes.
            var trips = new List<TripSegment>
            {
                new TripSegment
                {
                    ScheduledPickupTime = TimeSpan.FromHours(6), PickupArrivalTime = TimeSpan.FromHours(6),
                    ActualPickupTime = TimeSpan.FromHours(6), ActualDropoffTime = TimeSpan.FromHours(8),
                    ScheduledDropoffTime = TimeSpan.FromHours(8), IsNoShow = false
                },
                new TripSegment
                {
                    ScheduledPickupTime = TimeSpan.FromHours(10), PickupArrivalTime = TimeSpan.FromHours(10),
                    ActualPickupTime = TimeSpan.FromHours(10), ActualDropoffTime = TimeSpan.FromHours(12),
                    ScheduledDropoffTime = TimeSpan.FromHours(12), IsNoShow = false
                }
            };

            var day = CreateDay(start: TimeSpan.FromHours(6), end: TimeSpan.FromHours(14), trips: trips);

            var result = _service.Summarize(new List<DriverDay> { day });
            var summary = result.Summaries[0];

            // Start = TripActualStart (6:00), since it's later than firstScheduledPickup - 30min (5:30)
            Assert.Equal(TimeSpan.FromHours(6), summary.Start);
            // End = lastDropoff (12:00) + 30min buffer, since TripActualEnd (14:00) exceeds that window
            Assert.Equal(TimeSpan.FromHours(12.5), summary.End);
            Assert.Single(summary.Breaks);
            Assert.Equal((TimeSpan.FromHours(8), TimeSpan.FromHours(9.5)), summary.Breaks[0]);
            // PaidTime = (12:30 - 6:00) - 1:30 break = 5:00
            Assert.Equal(TimeSpan.FromHours(5), summary.PaidTime);
        }
    }
}
