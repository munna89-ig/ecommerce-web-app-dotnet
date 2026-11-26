namespace Pearl_Poetry.Helpers
{
    /// <summary>
    /// Times are SAVED in UTC and SHOWN in Bangladesh time (UTC+6),
    /// no matter which time zone the hosting server runs in.
    /// (DateTime.ToLocalTime() uses the SERVER's zone, which is usually UTC on hosting.)
    /// </summary>
    public static class BdTime
    {
        public static readonly TimeZoneInfo Zone = FindZone();

        private static TimeZoneInfo FindZone()
        {
            // IANA id (Linux / newer Windows), then Windows id, then a fixed +6 fallback
            foreach (var id in new[] { "Asia/Dhaka", "Bangladesh Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }

            return TimeZoneInfo.CreateCustomTimeZone(
                "BDT", TimeSpan.FromHours(6), "Bangladesh Time", "Bangladesh Time");
        }

        /// <summary>Current date/time in Bangladesh.</summary>
        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

        /// <summary>Today's date in Bangladesh.</summary>
        public static DateTime Today => Now.Date;

        /// <summary>UTC (as stored in the database) → Bangladesh time.</summary>
        public static DateTime ToBdTime(this DateTime utc)
        {
            // values read from SQL Server come back as Kind=Unspecified; they ARE utc
            if (utc.Kind == DateTimeKind.Local)
                utc = utc.ToUniversalTime();

            return TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
        }

        public static DateTime? ToBdTime(this DateTime? utc)
            => utc.HasValue ? utc.Value.ToBdTime() : null;

        /// <summary>Bangladesh time (e.g. start of a BD day) → UTC, for database queries.</summary>
        public static DateTime ToUtcFromBd(DateTime bdTime)
            => TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(bdTime, DateTimeKind.Unspecified), Zone);
    }
}