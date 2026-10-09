using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Pricing;

/// <summary>
/// Pure pricing logic (no database access, easy to unit test).
/// The period is split into 30-minute slices; every slice is priced with the best
/// matching rule, and neighbouring slices that use the same rule are merged into one segment.
/// </summary>
public static class RatePriceCalculator {
    public static PriceCalculation Calculate(
        IEnumerable<CourtRate> rules,
        IReadOnlySet<DateOnly> holidays,
        Guid branchId,
        Guid courtId,
        bool isMember,
        DateTime startTime,
        DateTime endTime) {
        var ruleList = rules.ToList();
        var calculation = new PriceCalculation();

        PriceSegment? currentSegment = null;
        UncoveredPeriod? currentGap = null;

        var cursor = startTime;

        while (cursor < endTime) {
            var sliceEnd = cursor.AddMinutes(RateSchedule.SliceMinutes);
            var rule = FindRule(ruleList, holidays, branchId, courtId, isMember, cursor);

            if (rule is null) {
                currentSegment = null;

                if (currentGap is not null && currentGap.EndTime == cursor) {
                    currentGap.EndTime = sliceEnd;
                }
                else {
                    currentGap = new UncoveredPeriod { StartTime = cursor, EndTime = sliceEnd };
                    calculation.UncoveredPeriods.Add(currentGap);
                }
            }
            else {
                currentGap = null;

                if (currentSegment is not null && currentSegment.RateId == rule.Id) {
                    currentSegment.EndTime = sliceEnd;
                }
                else {
                    currentSegment = new PriceSegment {
                        RateId = rule.Id,
                        RateName = rule.Name,
                        HourlyRate = rule.HourlyRate,
                        StartTime = cursor,
                        EndTime = sliceEnd
                    };

                    calculation.Segments.Add(currentSegment);
                }
            }

            cursor = sliceEnd;
        }

        return calculation;
    }

    private static CourtRate? FindRule(
        List<CourtRate> rules,
        IReadOnlySet<DateOnly> holidays,
        Guid branchId,
        Guid courtId,
        bool isMember,
        DateTime sliceStart) {
        var date = DateOnly.FromDateTime(sliceStart);
        var minuteOfDay = sliceStart.Hour * 60 + sliceStart.Minute;
        var isHoliday = holidays.Contains(date);

        return rules
            .Where(rule => Matches(rule, branchId, courtId, isMember, date, minuteOfDay, isHoliday))
            .OrderByDescending(rule => rule.Priority)
            .ThenByDescending(rule => rule.IsHolidayRate)
            .ThenByDescending(rule => rule.CourtId.HasValue)
            .ThenByDescending(rule => rule.Audience != RateAudience.Everyone)
            .ThenBy(rule => rule.Id)
            .FirstOrDefault();
    }

    private static bool Matches(
        CourtRate rule,
        Guid branchId,
        Guid courtId,
        bool isMember,
        DateOnly date,
        int minuteOfDay,
        bool isHoliday) {
        if (!rule.IsActive || rule.BranchId != branchId) {
            return false;
        }

        if (rule.CourtId.HasValue && rule.CourtId.Value != courtId) {
            return false;
        }

        if (rule.Audience == RateAudience.Member && !isMember) {
            return false;
        }

        if (rule.Audience == RateAudience.NonMember && isMember) {
            return false;
        }

        if (rule.EffectiveFrom.HasValue && date < rule.EffectiveFrom.Value) {
            return false;
        }

        if (rule.EffectiveTo.HasValue && date > rule.EffectiveTo.Value) {
            return false;
        }

        if (rule.IsHolidayRate) {
            if (!isHoliday) {
                return false;
            }
        }
        else if (!RateSchedule.IncludesDay(rule.DaysOfWeekMask, date.DayOfWeek)) {
            return false;
        }

        var startMinute = RateSchedule.StartMinutes(rule.StartTime);
        var endMinute = RateSchedule.EndMinutes(rule.EndTime);

        return minuteOfDay >= startMinute && minuteOfDay + RateSchedule.SliceMinutes <= endMinute;
    }
}
