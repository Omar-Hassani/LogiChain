namespace LogiChain.Helpers
{
    // Dates are stored in UTC and shown in the server's local time zone.
    public static class TimeHelper
    {
        public static DateTime? LocalInputToUtc(DateTime? local) =>
            local is null ? null : DateTime.SpecifyKind(local.Value, DateTimeKind.Local).ToUniversalTime();

        public static DateTime? UtcToLocalInput(DateTime? utc) =>
            utc is null ? null : DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime();

        public static string ToLocalDisplay(this DateTime utc, string format = "yyyy/MM/dd HH:mm") =>
            DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString(format);

        public static string ToLocalDisplay(this DateTime? utc, string format = "yyyy/MM/dd HH:mm") =>
            utc is null ? "—" : utc.Value.ToLocalDisplay(format);

        public static string ToRelative(this DateTime utc)
        {
            var span = DateTime.UtcNow - DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            if (span.TotalMinutes < 1) return "الآن";
            if (span.TotalMinutes < 60) return $"منذ {(int)span.TotalMinutes} دقيقة";
            if (span.TotalHours < 24) return $"منذ {(int)span.TotalHours} ساعة";
            if (span.TotalDays < 30) return $"منذ {(int)span.TotalDays} يوم";
            return utc.ToLocalDisplay("yyyy/MM/dd");
        }
    }
}
