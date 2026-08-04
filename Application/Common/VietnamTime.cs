namespace Application.Common
{
    public static class VietnamTime
    {
        private static readonly TimeZoneInfo TimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZone);
    }
}
