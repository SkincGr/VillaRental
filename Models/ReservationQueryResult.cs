namespace VillaRentalApp.Models
{
    /// <summary>
    /// Data Transfer Object for Reservation SQL query results
    /// Maps directly to the SQL SELECT statement columns
    /// </summary>
    public class ReservationQueryResult
    {
        public string Reservation_ID { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string PlatformName { get; set; } = string.Empty;
        public string Nationality { get; set; } = string.Empty;
        public string Year { get; set; } = string.Empty;
        public string Month { get; set; } = string.Empty;
        public long StartDateUnixMs { get; set; }

        public string MonthYear { get; set; } = string.Empty;
        public int NumOfVisitors { get; set; }
        public int Kids { get; set; }
        public int Days { get; set; }
        public decimal Fee { get; set; }
        public decimal NetProfit { get; set; }
        public bool TaxAble { get; set; }
        public bool Canceled { get; set; } = false;

        public DateTime StartDate
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(StartDateUnixMs).UtcDateTime;
            set => StartDateUnixMs = ToUnixMs(value);
        }
        public string DisplayCustomerName =>
       Canceled ? "🚫 " + CustomerName : CustomerName;

        public string MonthYearStr => $"{StartDate:MMM yyyy}";

        // Calculate EndDate from StartDate + Days
         public DateTime EndDate => StartDate.AddDays(Days);


        // Additional computed properties for display
        public string DateRangeWithDays => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy} ({Days} days)";

        // Additional computed properties for display


       

        // Persons info
        public string PersonsInfo
        {
            get
            {
                var adults = NumOfVisitors - Kids;
                return Kids > 0
                    ? $"{adults} persons / {Kids} kids"
                    : $"{adults} persons";
            }
        }

        // Detail info for display
        public string DetailInfo => $"{PlatformName} | {Nationality} | {Fee:C} | {PersonsInfo}";

        private static long ToUnixMs(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);

            return new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds();
        }
    }
}