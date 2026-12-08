using System;
using System.Collections.Generic;

namespace BattleGame.Core.Generals
{
    /// <summary>The "general of the week" rule: an explicit ordered list and a start day, so no server is needed (generals.md 6.3).</summary>
    public sealed class WeeklyRule
    {
        /// <summary>Days since 1970-01-01 (UTC) of the first day of the first period.</summary>
        public int StartDay;
        /// <summary>Length of one period in days (7 = weekly).</summary>
        public int PeriodDays = 7;
        /// <summary>General ids in rotation order; the list repeats.</summary>
        public List<string> List = new List<string>();
    }

    /// <summary>The weekly general of one period.</summary>
    public sealed class WeeklyPick
    {
        public string Id;
        /// <summary>1 for the first period, 2 for the next and so on. 0 is reserved for "no weekly general" (ScoreSubmission.WeekId).</summary>
        public int WeekId;
        /// <summary>First day of the period and the first day after it (days since 1970-01-01 UTC).</summary>
        public int FirstDay, EndDay;
    }

    /// <summary>
    /// Which generals cost nothing: a permanent free set plus an optional rotating "general of the week". Loaded from
    /// offers.json, separate from generals.json, so changing it never touches a general's numbers, the roster revision or
    /// a replay. Every method is a pure function of the data and a UTC day number: Core never reads the clock.
    /// </summary>
    public sealed class GeneralOffers
    {
        /// <summary>The permanently free general ids, in file order.</summary>
        public readonly List<string> Free = new List<string>();
        /// <summary>The weekly rotation, or null when the file has none.</summary>
        public WeeklyRule Weekly;

        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>The day number of a UTC date (the time of day is ignored; the calendar date is taken as UTC).</summary>
        public static int DayOf(DateTime utc) => DayOf(utc.Year, utc.Month, utc.Day);

        public static int DayOf(int year, int month, int day) => (int)(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc) - Epoch).TotalDays;

        public bool IsPermanentlyFree(string id) => id != null && Free.Contains(id);

        /// <summary>The weekly general on this day, or null when there is no rule or the day is before its start.</summary>
        public WeeklyPick WeeklyAt(int utcDay)
        {
            if (Weekly == null || Weekly.List.Count == 0 || Weekly.PeriodDays < 1 || utcDay < Weekly.StartDay) return null;
            int index = (utcDay - Weekly.StartDay) / Weekly.PeriodDays;
            int first = Weekly.StartDay + index * Weekly.PeriodDays;
            return new WeeklyPick { Id = Weekly.List[index % Weekly.List.Count], WeekId = index + 1, FirstDay = first, EndDay = first + Weekly.PeriodDays };
        }

        /// <summary>The week id for ScoreSubmission.WeekId and ReplayVerifier.Matches(expectedWeekId): 0 when no weekly general is running.</summary>
        public int WeekIdAt(int utcDay) => WeeklyAt(utcDay)?.WeekId ?? 0;

        /// <summary>Free for everybody on this day: permanently free, or this period's weekly general.</summary>
        public bool IsFreeOn(string id, int utcDay) => IsPermanentlyFree(id) || (id != null && WeeklyAt(utcDay)?.Id == id);
    }
}
