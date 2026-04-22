namespace VillaRentalApp.Helpers
{
    /// <summary>
    /// Helper class for DateTime ↔ String conversions for SQLite compatibility
    /// SQLite doesn't handle DateTime well, so we store as strings in ISO format
    /// </summary>
    public static class DateTimeHelper
    {
        // ✅ Standard format for SQLite: "yyyy-MM-dd HH:mm:ss"
        private const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
        private const string DateOnlyFormat = "yyyy-MM-dd";

        /// <summary>
        /// Convert DateTime to SQLite string format
        /// </summary>
        /// <param name="dateTime">DateTime to convert</param>
        /// <returns>String in format "yyyy-MM-dd HH:mm:ss"</returns>
        public static string ToSQLiteString(DateTime dateTime)
        {
            return dateTime.ToString(DateTimeFormat);
        }

        /// <summary>
        /// Convert DateTime to SQLite date-only string format
        /// </summary>
        /// <param name="dateTime">DateTime to convert</param>
        /// <returns>String in format "yyyy-MM-dd"</returns>
        public static string ToSQLiteDateString(DateTime dateTime)
        {
            return dateTime.ToString(DateOnlyFormat);
        }

        /// <summary>
        /// Convert nullable DateTime to SQLite string format
        /// </summary>
        /// <param name="dateTime">Nullable DateTime to convert</param>
        /// <returns>String in format "yyyy-MM-dd HH:mm:ss" or empty string if null</returns>
        public static string ToSQLiteString(DateTime? dateTime)
        {
            return dateTime?.ToString(DateTimeFormat) ?? string.Empty;
        }

        /// <summary>
        /// Parse SQLite string back to DateTime
        /// </summary>
        /// <param name="sqliteString">String from SQLite database</param>
        /// <returns>Parsed DateTime or DateTime.MinValue if parse fails</returns>
        public static DateTime FromSQLiteString(string sqliteString)
        {
            if (string.IsNullOrWhiteSpace(sqliteString))
                return DateTime.MinValue;

            // Try with time first
            if (DateTime.TryParseExact(sqliteString, DateTimeFormat,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime result))
            {
                return result;
            }

            // Try date-only format
            if (DateTime.TryParseExact(sqliteString, DateOnlyFormat,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out result))
            {
                return result;
            }

            // Fallback to standard parsing
            if (DateTime.TryParse(sqliteString, out result))
            {
                return result;
            }

            return DateTime.MinValue;
        }

        /// <summary>
        /// Parse SQLite string back to nullable DateTime
        /// </summary>
        /// <param name="sqliteString">String from SQLite database</param>
        /// <returns>Parsed DateTime or null if parse fails</returns>
        public static DateTime? FromSQLiteStringNullable(string sqliteString)
        {
            if (string.IsNullOrWhiteSpace(sqliteString))
                return null;

            var result = FromSQLiteString(sqliteString);
            return result == DateTime.MinValue ? null : result;
        }

        /// <summary>
        /// Get current DateTime as SQLite string
        /// </summary>
        /// <returns>Current DateTime in SQLite format</returns>
        public static string NowAsSQLiteString()
        {
            return DateTime.Now.ToString(DateTimeFormat);
        }

        /// <summary>
        /// Get today's date as SQLite string (date only, no time)
        /// </summary>
        /// <returns>Today's date in SQLite format</returns>
        public static string TodayAsSQLiteString()
        {
            return DateTime.Today.ToString(DateOnlyFormat);
        }
    }
}
