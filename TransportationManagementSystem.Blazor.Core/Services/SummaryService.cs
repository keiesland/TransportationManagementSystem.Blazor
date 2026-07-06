using TransportationManagementSystem.Blazor.Core.DTOs;
using TransportationManagementSystem.Blazor.Core.Interfaces;
using TransportationManagementSystem.Blazor.Core.Models;

namespace TransportationManagementSystem.Blazor.Core.Services
{
    public class SummaryService : ISummaryService
    {
        public SummaryResult Summarize(List<DriverDay> driverDays)
        {
            var weeklyTotals = new Dictionary<(string Driver, int Week), TimeSpan>();
            var summaries = new List<DriverDaySummary>();

            // Assumes driverDays is already sorted by Driver, then RideDate —
            // AggregationService's ordering guarantees this.
            foreach (var day in driverDays)
            {
                // Guaranteed non-empty by ValidationService's all-no-show guard
                var workingTrips = day.Trips.Where(t => !t.IsNoShow).ToList();

                var start = CalculateStart(day, workingTrips);
                start = RoundToMinute(start);
                var end = CalculateEnd(day, workingTrips);
                end = RoundToMinute(end);
                var (paidTime, breaks) = CalculatePaidTime(start, end, workingTrips);
                paidTime = RoundToMinute(paidTime);

                var key = (day.Driver, day.WeekNumber);
                var runningWeekly = weeklyTotals.GetValueOrDefault(key) + paidTime;
                runningWeekly = RoundToMinute(runningWeekly);
                weeklyTotals[key] = runningWeekly;

                summaries.Add(new DriverDaySummary
                {
                    Driver = day.Driver,
                    RideDate = day.TripDate,
                    WeekNumber = day.WeekNumber,
                    Start = start,
                    End = end,
                    PaidTime = paidTime,
                    Breaks = breaks,
                    WeeklyTime = runningWeekly
                });
            }

            return new SummaryResult { Summaries = summaries };
        }

        private static TimeSpan CalculateStart(DriverDay day, List<TripSegment> workingTrips)
        {
            var firstScheduledPickup = workingTrips.Min(t => t.ScheduledPickupTime);
            var scheduledMinusBuffer = firstScheduledPickup - TimeSpan.FromMinutes(30);

            // Later of the two
            return day.TripActualStart > scheduledMinusBuffer ? day.TripActualStart : scheduledMinusBuffer;
        }

        private static TimeSpan CalculateEnd(DriverDay day, List<TripSegment> workingTrips)
        {
            var lastDropoff = workingTrips.Max(t => t.ActualDropoffTime);
            var dropoffPlusBuffer = lastDropoff + TimeSpan.FromMinutes(30);

            // Earlier of the two
            return day.TripActualEnd < dropoffPlusBuffer ? day.TripActualEnd : dropoffPlusBuffer;
        }

        private static (TimeSpan PaidTime, List<(TimeSpan Out, TimeSpan In)> Breaks) CalculatePaidTime(
            TimeSpan start, TimeSpan end, List<TripSegment> workingTrips)
        {
            var intervals = workingTrips
                .Select(t => (Arrival: t.PickupArrivalTime, Scheduled: t.ScheduledPickupTime, Dropoff: t.ActualDropoffTime))
                .OrderBy(i => i.Arrival)
                .ToList();

            var blocks = new List<(TimeSpan FirstArrival, TimeSpan FirstScheduled, TimeSpan LastDropoff)>();
            foreach (var trip in intervals)
            {
                if (blocks.Count > 0 && trip.Arrival <= blocks[^1].LastDropoff)
                {
                    if (trip.Dropoff > blocks[^1].LastDropoff)
                    {
                        blocks[^1] = (blocks[^1].FirstArrival, blocks[^1].FirstScheduled, trip.Dropoff);
                    }
                }
                else
                {
                    blocks.Add((trip.Arrival, trip.Scheduled, trip.Dropoff));
                }
            }

            var paidTime = TimeSpan.Zero;
            var breaks = new List<(TimeSpan Out, TimeSpan In)>();
            var segmentStart = start;

            for (int i = 0; i < blocks.Count; i++)
            {
                paidTime += blocks[i].LastDropoff - segmentStart;

                if (i < blocks.Count - 1)
                {
                    var next = blocks[i + 1];
                    var inPoint = (next.FirstScheduled > next.FirstArrival ? next.FirstScheduled : next.FirstArrival) - TimeSpan.FromMinutes(30);

                    if (inPoint < blocks[i].LastDropoff)
                    {
                        segmentStart = blocks[i].LastDropoff; // no real gap, no break recorded
                    }
                    else
                    {
                        breaks.Add((blocks[i].LastDropoff, inPoint));
                        segmentStart = inPoint;
                    }
                }
            }

            paidTime += end - segmentStart;
            return (paidTime, breaks);
        }

        private static TimeSpan RoundToMinute(TimeSpan value) =>
            TimeSpan.FromMinutes(Math.Round(value.TotalMinutes));
    }
}